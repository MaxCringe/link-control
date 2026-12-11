using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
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
        private int _cols;
        private int _rows;
        private byte[] _prev;
        private bool[] _sharpDirty;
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
                if (_screens != null && _active >= 0 && _active < _screens.Length) return _screens[_active];
                return new Rectangle(0, 0, Math.Max(1, _w), Math.Max(1, _h));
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
            _cols = (_w + Msg.TileSize - 1) / Msg.TileSize;
            _rows = (_h + Msg.TileSize - 1) / Msg.TileSize;
            _prev = new byte[_w * _h * 4];
            _sharpDirty = new bool[_cols * _rows];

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
            if (_memDc != IntPtr.Zero && _oldDib != IntPtr.Zero) { Win32.SelectObject(_memDc, _oldDib); _oldDib = IntPtr.Zero; }
            if (_dib != IntPtr.Zero) { Win32.DeleteObject(_dib); _dib = IntPtr.Zero; }
            if (_memDc != IntPtr.Zero) { Win32.DeleteDC(_memDc); _memDc = IntPtr.Zero; }
            if (_screenDc != IntPtr.Zero) { Win32.ReleaseDC(IntPtr.Zero, _screenDc); _screenDc = IntPtr.Zero; }
            _bits = IntPtr.Zero;
            _w = 0; _h = 0; _prev = null; _sharpDirty = null;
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
            if (_bits == IntPtr.Zero || _prev == null) return tiles;

            Rectangle bounds = _screens[_active];
            Win32.BitBlt(_memDc, 0, 0, _w, _h, _screenDc, bounds.X, bounds.Y, Win32.SRCCOPY);

            int changed = 0;
            int minX = _w, minY = _h, maxX = 0, maxY = 0;
            List<Rectangle> small = new List<Rectangle>(4);

            for (int by = 0; by < _rows; by++)
            {
                int y = by * Msg.TileSize;
                int th = Math.Min(Msg.TileSize, _h - y);
                for (int bx = 0; bx < _cols; bx++)
                {
                    int x = bx * Msg.TileSize;
                    int tw = Math.Min(Msg.TileSize, _w - x);
                    if (!forceFull && !Changed(x, y, tw, th)) continue;

                    changed++;
                    _sharpDirty[by * _cols + bx] = true;
                    CopyBlockToPrev(x, y, tw, th);
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x + tw > maxX) maxX = x + tw;
                    if (y + th > maxY) maxY = y + th;
                    if (!forceFull && small.Count < 4) small.Add(new Rectangle(x, y, tw, th));
                }
            }

            if (changed == 0) return tiles;

            if (!forceFull && changed <= 4)
            {
                for (int i = 0; i < small.Count; i++)
                {
                    Rectangle r = small[i];
                    EncodeSplit(tiles, r.X, r.Y, r.Width, r.Height, quality, false);
                }
            }
            else
            {
                int bw = maxX - minX;
                int bh = maxY - minY;
                bool scaleDown = !forceFull && (bw * bh > 960 * 600);
                EncodeSplit(tiles, minX, minY, bw, bh, quality, scaleDown);
            }
            return tiles;
        }

        public List<Tile> DiffCrisp(int quality)
        {
            List<Tile> tiles = new List<Tile>();
            if (_bits == IntPtr.Zero || _sharpDirty == null) return tiles;

            int minX = _w, minY = _h, maxX = 0, maxY = 0;
            bool any = false;
            for (int by = 0; by < _rows; by++)
            {
                int y = by * Msg.TileSize;
                int th = Math.Min(Msg.TileSize, _h - y);
                for (int bx = 0; bx < _cols; bx++)
                {
                    int idx = by * _cols + bx;
                    if (!_sharpDirty[idx]) continue;
                    _sharpDirty[idx] = false;
                    any = true;
                    int x = bx * Msg.TileSize;
                    int tw = Math.Min(Msg.TileSize, _w - x);
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x + tw > maxX) maxX = x + tw;
                    if (y + th > maxY) maxY = y + th;
                }
            }
            if (!any) return tiles;
            EncodeSplit(tiles, minX, minY, maxX - minX, maxY - minY, quality, false);
            return tiles;
        }

        private unsafe bool Changed(int x, int y, int w, int h)
        {
            int stride = _w * 4;
            byte* cur = (byte*)_bits.ToPointer();
            fixed (byte* prev = _prev)
            {
                for (int row = 0; row < h; row++)
                {
                    int off = (y + row) * stride + x * 4;
                    byte* a = cur + off;
                    byte* b = prev + off;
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

        private unsafe void CopyBlockToPrev(int x, int y, int w, int h)
        {
            int stride = _w * 4;
            byte* cur = (byte*)_bits.ToPointer();
            fixed (byte* prev = _prev)
            {
                for (int row = 0; row < h; row++)
                {
                    int off = (y + row) * stride + x * 4;
                    byte* s = cur + off;
                    byte* d = prev + off;
                    int bytes = w * 4;
                    int i = 0;
                    while (i + 8 <= bytes) { *(ulong*)(d + i) = *(ulong*)(s + i); i += 8; }
                    while (i < bytes) { d[i] = s[i]; i++; }
                }
            }
        }

        private void EncodeSplit(List<Tile> outTiles, int x, int y, int w, int h, int quality, bool scaleDown)
        {
            byte[] jpg = EncodeBox(x, y, w, h, quality, scaleDown);
            if (jpg.Length > 720000 && h > Msg.TileSize)
            {
                int h1 = h / 2;
                int h2 = h - h1;
                EncodeSplit(outTiles, x, y, w, h1, quality, scaleDown);
                EncodeSplit(outTiles, x, y + h1, w, h2, quality, scaleDown);
                return;
            }
            Tile tile = new Tile();
            tile.X = x; tile.Y = y; tile.W = w; tile.H = h; tile.Jpeg = jpg;
            outTiles.Add(tile);
        }

        private byte[] EncodeBox(int x, int y, int w, int h, int quality, bool scaleDown)
        {
            using (MemoryStream ms = new MemoryStream(32768))
            using (EncoderParameters ep = new EncoderParameters(1))
            {
                ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)quality);
                IntPtr start = IntPtr.Add(_bits, (y * _w + x) * 4);
                using (Bitmap src = new Bitmap(w, h, _w * 4, PixelFormat.Format32bppRgb, start))
                {
                    if (!scaleDown)
                    {
                        src.Save(ms, JpegCodec, ep);
                    }
                    else
                    {
                        int sw = Math.Max(1, (int)(w * 0.7));
                        int sh = Math.Max(1, (int)(h * 0.7));
                        using (Bitmap dst = new Bitmap(sw, sh, PixelFormat.Format24bppRgb))
                        using (Graphics g = Graphics.FromImage(dst))
                        {
                            g.CompositingMode = CompositingMode.SourceCopy;
                            g.CompositingQuality = CompositingQuality.HighSpeed;
                            g.InterpolationMode = InterpolationMode.Bilinear;
                            g.PixelOffsetMode = PixelOffsetMode.Half;
                            g.DrawImage(src, new Rectangle(0, 0, sw, sh), new Rectangle(0, 0, w, h), GraphicsUnit.Pixel);
                            dst.Save(ms, JpegCodec, ep);
                        }
                    }
                }
                return ms.ToArray();
            }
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

        public void Dispose() { Release(); }
    }
}
