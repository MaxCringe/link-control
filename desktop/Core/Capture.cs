using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LinkControl.Core
{
    internal sealed class CaptureEngine : IDisposable
    {
        private IntPtr _screenDc;
        private IntPtr _memDc;
        private IntPtr _dib;
        private IntPtr _oldDib;
        private IntPtr _bits;
        private int _w;
        private int _h;
        private byte[] _prev;
        private byte[] _cur;
        private bool[] _dirtySinceSharp;
        private int _cols;
        private Rectangle[] _screens;
        private int _active;
        private bool _reset = true;
        private static ImageCodecInfo _jpeg;

        public int Width { get { return _w; } }
        public int Height { get { return _h; } }
        public int ActiveIndex { get { return _active; } }
        public int MonitorCount { get { return _screens == null ? 1 : _screens.Length; } }

        public Rectangle ActiveBounds
        {
            get
            {
                if (_screens == null || _screens.Length == 0) return Rectangle.Empty;
                if (_active < 0 || _active >= _screens.Length) return Rectangle.Empty;
                return _screens[_active];
            }
        }

        public void RefreshMonitors()
        {
            Screen[] screens = Screen.AllScreens;
            _screens = new Rectangle[Math.Max(1, screens.Length)];
            for (int i = 0; i < screens.Length; i++) _screens[i] = screens[i].Bounds;
            if (screens.Length == 0) _screens[0] = new Rectangle(0, 0, 1920, 1080);
        }

        public void SelectMonitor(int index)
        {
            if (_screens == null || _screens.Length == 0) RefreshMonitors();
            if (index < 0 || index >= _screens.Length) index = 0;
            Rectangle bounds = _screens[index];
            if (_active == index && _w == bounds.Width && _h == bounds.Height && _memDc != IntPtr.Zero) return;
            _active = index;
            Release();
            Allocate(bounds.Width, bounds.Height);
            _reset = true;
        }

        private void Allocate(int width, int height)
        {
            _w = Math.Max(1, width);
            _h = Math.Max(1, height);
            _prev = new byte[_w * _h * 4];
            _cur = new byte[_w * _h * 4];
            _cols = (_w + Msg.TileSize - 1) / Msg.TileSize;
            int rows = (_h + Msg.TileSize - 1) / Msg.TileSize;
            _dirtySinceSharp = new bool[Math.Max(1, _cols * rows)];

            _screenDc = Win32.GetDC(IntPtr.Zero);
            _memDc = Win32.CreateCompatibleDC(_screenDc);

            BITMAPINFO info = new BITMAPINFO();
            info.bmiHeader.biSize = Marshal.SizeOf(typeof(BITMAPINFOHEADER));
            info.bmiHeader.biWidth = _w;
            info.bmiHeader.biHeight = -_h;
            info.bmiHeader.biPlanes = 1;
            info.bmiHeader.biBitCount = 32;
            info.bmiHeader.biCompression = 0;

            _dib = Win32.CreateDIBSection(_memDc, ref info, 0, out _bits, IntPtr.Zero, 0);
            _oldDib = Win32.SelectObject(_memDc, _dib);
        }

        private void Release()
        {
            if (_memDc != IntPtr.Zero && _oldDib != IntPtr.Zero)
            {
                Win32.SelectObject(_memDc, _oldDib);
                _oldDib = IntPtr.Zero;
            }
            if (_dib != IntPtr.Zero)
            {
                Win32.DeleteObject(_dib);
                _dib = IntPtr.Zero;
            }
            if (_memDc != IntPtr.Zero)
            {
                Win32.DeleteDC(_memDc);
                _memDc = IntPtr.Zero;
            }
            if (_screenDc != IntPtr.Zero)
            {
                Win32.ReleaseDC(IntPtr.Zero, _screenDc);
                _screenDc = IntPtr.Zero;
            }
            _bits = IntPtr.Zero;
            _w = 0;
            _h = 0;
            _prev = null;
            _cur = null;
        }

        public bool ConsumeReset()
        {
            bool value = _reset;
            _reset = false;
            return value;
        }

        public List<Tile> Diff(int quality, bool forceFull)
        {
            List<Tile> tiles = new List<Tile>();
            if (_cur == null) return tiles;

            CaptureFrame();

            for (int y = 0; y < _h; y += Msg.TileSize)
            {
                for (int x = 0; x < _w; x += Msg.TileSize)
                {
                    int tw = Math.Min(Msg.TileSize, _w - x);
                    int th = Math.Min(Msg.TileSize, _h - y);
                    if (!forceFull && !Changed(x, y, tw, th)) continue;
                    int index = (y / Msg.TileSize) * _cols + (x / Msg.TileSize);
                    if (index >= 0 && index < _dirtySinceSharp.Length) _dirtySinceSharp[index] = true;
                    tiles.Add(Encode(x, y, tw, th, quality));
                }
            }

            Buffer.BlockCopy(_cur, 0, _prev, 0, _cur.Length);
            return tiles;
        }

        /// <summary>
        /// Re-encodes only the tiles that changed since the previous sharp pass.
        /// Used after ~300 ms of stillness instead of resending the whole screen.
        /// </summary>
        public List<Tile> SharpTiles(int quality)
        {
            List<Tile> tiles = new List<Tile>();
            if (_cur == null || _dirtySinceSharp == null) return tiles;

            CaptureFrame();

            for (int y = 0; y < _h; y += Msg.TileSize)
            {
                for (int x = 0; x < _w; x += Msg.TileSize)
                {
                    int index = (y / Msg.TileSize) * _cols + (x / Msg.TileSize);
                    if (index < 0 || index >= _dirtySinceSharp.Length || !_dirtySinceSharp[index]) continue;
                    _dirtySinceSharp[index] = false;
                    int tw = Math.Min(Msg.TileSize, _w - x);
                    int th = Math.Min(Msg.TileSize, _h - y);
                    tiles.Add(Encode(x, y, tw, th, quality));
                }
            }
            return tiles;
        }

        private void CaptureFrame()
        {
            Rectangle bounds = _screens[_active];
            Win32.BitBlt(_memDc, 0, 0, _w, _h, _screenDc, bounds.X, bounds.Y, Win32.SRCCOPY);
            Marshal.Copy(_bits, _cur, 0, _cur.Length);
        }

        private unsafe bool Changed(int x, int y, int w, int h)
        {
            int stride = _w * 4;
            fixed (byte* cur = _cur)
            fixed (byte* prev = _prev)
            {
                for (int row = 0; row < h; row++)
                {
                    byte* a = cur + (y + row) * stride + x * 4;
                    byte* b = prev + (y + row) * stride + x * 4;
                    int bytes = w * 4;
                    int i = 0;
                    while (i + 8 <= bytes)
                    {
                        if (*(ulong*)(a + i) != *(ulong*)(b + i)) return true;
                        i += 8;
                    }
                    while (i < bytes)
                    {
                        if (a[i] != b[i]) return true;
                        i++;
                    }
                }
            }
            return false;
        }

        private Tile Encode(int x, int y, int w, int h, int quality)
        {
            Tile tile = new Tile();
            tile.X = x;
            tile.Y = y;
            tile.W = w;
            tile.H = h;

            using (MemoryStream ms = new MemoryStream(8192))
            {
                GCHandle handle = GCHandle.Alloc(_cur, GCHandleType.Pinned);
                try
                {
                    IntPtr start = IntPtr.Add(handle.AddrOfPinnedObject(), (y * _w + x) * 4);
                    using (Bitmap bmp = new Bitmap(w, h, _w * 4, PixelFormat.Format32bppRgb, start))
                    {
                        bmp.Save(ms, JpegCodec, QualityParams(quality));
                    }
                }
                finally
                {
                    handle.Free();
                }
                tile.Jpeg = ms.ToArray();
            }
            return tile;
        }

        private static ImageCodecInfo JpegCodec
        {
            get
            {
                if (_jpeg == null)
                {
                    ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();
                    for (int i = 0; i < codecs.Length; i++)
                    {
                        if (codecs[i].MimeType == "image/jpeg") { _jpeg = codecs[i]; break; }
                    }
                }
                return _jpeg;
            }
        }

        private static EncoderParameters QualityParams(int quality)
        {
            EncoderParameters parameters = new EncoderParameters(1);
            parameters.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)quality);
            return parameters;
        }

        public void Dispose()
        {
            Release();
        }
    }
}
