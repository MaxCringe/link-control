using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace LinkControl.Core
{
    internal sealed class RelayClient : IDisposable
    {
        private readonly SemaphoreSlim _sendGate = new SemaphoreSlim(1, 1);
        private ClientWebSocket _socket;

        public bool IsOpen
        {
            get { return _socket != null && _socket.State == WebSocketState.Open; }
        }

        public async Task ConnectAsync(Uri uri, int timeoutMs)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            _socket = new ClientWebSocket();
            _socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);
            using (CancellationTokenSource cts = new CancellationTokenSource(timeoutMs))
            {
                await _socket.ConnectAsync(uri, cts.Token).ConfigureAwait(false);
            }
        }

        public async Task SendAsync(byte[] data)
        {
            if (data == null || data.Length == 0) return;
            await _sendGate.WaitAsync().ConfigureAwait(false);
            try
            {
                ClientWebSocket ws = _socket;
                if (ws == null || ws.State != WebSocketState.Open) return;
                await ws.SendAsync(new ArraySegment<byte>(data), WebSocketMessageType.Binary, true, CancellationToken.None)
                    .ConfigureAwait(false);
            }
            catch (Exception)
            {
                // The receive loop owns teardown.
            }
            finally
            {
                _sendGate.Release();
            }
        }

        public async Task ReceiveLoopAsync(Action<byte[]> onMessage, Action onClosed)
        {
            byte[] buffer = new byte[64 * 1024];
            try
            {
                while (_socket != null && _socket.State == WebSocketState.Open)
                {
                    using (MemoryStream ms = new MemoryStream())
                    {
                        WebSocketReceiveResult result;
                        do
                        {
                            result = await _socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None)
                                .ConfigureAwait(false);
                            if (result.MessageType == WebSocketMessageType.Close)
                            {
                                onClosed();
                                return;
                            }
                            if (result.Count > 0) ms.Write(buffer, 0, result.Count);
                        }
                        while (!result.EndOfMessage);

                        if (result.MessageType == WebSocketMessageType.Binary && ms.Length > 0)
                        {
                            onMessage(ms.ToArray());
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Falls through to the closed callback.
            }
            onClosed();
        }

        public void Close()
        {
            try
            {
                if (_socket != null && _socket.State == WebSocketState.Open)
                {
                    _socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None)
                        .Wait(800);
                }
            }
            catch (Exception) { }
            try { if (_socket != null) _socket.Dispose(); } catch (Exception) { }
            _socket = null;
        }

        public void Dispose()
        {
            Close();
            _sendGate.Dispose();
        }
    }

    public interface IHostSink
    {
        void OnLinkState(bool connected);
        void OnAuthed(bool pro, int monitors);
        void OnRelayClosed(string reason);
        void OnClipboard(string text);
        void OnStats(int clients, int width, int height, double fps);
        void OnFileSaved(string path);
        void OnCrisp(bool on);
        void OnNote(string message);
    }

    internal sealed class HostSession
    {
        private readonly string _relayBase;
        private readonly string _pin;
        private readonly string _deviceId;
        private readonly bool _isPro;
        private readonly IHostSink _sink;

        private RelayClient _relay;
        private SessionCrypto _crypto;
        private CaptureEngine _capture;
        private Task _pump;
        private bool _running;
        private bool _authed;
        private bool _crisp;
        private bool _sharpSent;
        private int _failures;
        private int _clients;
        private int _inflight;
        private DateTime _lockUntil;
        private DateTime _lastSend;
        private DateTime _lastCursor;
        private DateTime _lastChange;
        private uint _seq;
        private int _pumpGeneration;

        private FileStream _incoming;
        private string _incomingPath;
        private readonly object _captureLock = new object();

        public HostSession(string relayBase, string pin, string deviceId, bool isPro, IHostSink sink)
        {
            _relayBase = relayBase;
            _pin = OnlyDigits(pin);
            _deviceId = OnlyDigits(deviceId);
            _isPro = isPro;
            _sink = sink;
        }

        private static string OnlyDigits(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            StringBuilder builder = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] >= '0' && value[i] <= '9') builder.Append(value[i]);
            }
            return builder.ToString();
        }

        public bool IsAuthed { get { return _authed; } }
        public int Clients { get { return _clients; } }
        public bool Crisp { get { return _crisp; } }
        public bool InputEnabled = true;
        public bool ClipboardEnabled = true;

        public async Task StartAsync()
        {
            _running = true;
            _authed = false;
            _inflight = 0;
            _sharpSent = false;

            _capture = new CaptureEngine();
            _capture.RefreshMonitors();
            _capture.SelectMonitor(0);

            _relay = new RelayClient();
            string url = _relayBase.TrimEnd('/') + "/ws/" + Uri.EscapeDataString(_deviceId) + "?role=host";
            await _relay.ConnectAsync(new Uri(url), 12000).ConfigureAwait(false);
            _sink.OnLinkState(true);

            Task loop = _relay.ReceiveLoopAsync(OnPacket, OnRelayClosed);
            Task ignored = loop;
        }

        public void Stop()
        {
            _running = false;
            _authed = false;
            _clients = 0;
            if (_crypto != null)
            {
                _crypto.Dispose();
                _crypto = null;
            }
            if (_relay != null)
            {
                _relay.Close();
            }
            CloseIncoming(false);
            Win32.SetThreadExecutionState(Win32.ES_CONTINUOUS);
            _sink.OnLinkState(false);
        }

        public async Task SendClipboardAsync(string text)
        {
            if (!_authed || text == null) return;
            await SendPlainAsync(Proto.ClipboardPacket(Encoding.UTF8.GetBytes(text))).ConfigureAwait(false);
        }

        public async Task SendFileAsync(string path)
        {
            if (!_authed || !_isPro || !File.Exists(path)) return;
            try
            {
                byte[] data = File.ReadAllBytes(path);
                ushort id = (ushort)(Environment.TickCount & 0xFFFF);
                await SendPlainAsync(Proto.FileMetaPacket(id, (uint)data.Length, Path.GetFileName(path))).ConfigureAwait(false);
                int offset = 0;
                while (offset < data.Length)
                {
                    int count = Math.Min(Msg.FileChunkSize, data.Length - offset);
                    await SendPlainAsync(Proto.FileChunkPacket(id, (uint)offset, data, count)).ConfigureAwait(false);
                    offset += count;
                    await Task.Delay(16).ConfigureAwait(false);
                }
                await SendPlainAsync(Proto.FileEndPacket(id, true)).ConfigureAwait(false);
                _sink.OnNote("File sent: " + Path.GetFileName(path));
            }
            catch (Exception ex)
            {
                _sink.OnNote("File error: " + ex.Message);
            }
        }

        private void OnRelayClosed()
        {
            bool wasRunning = _running;
            _running = false;
            _authed = false;
            if (_crypto != null)
            {
                _crypto.Dispose();
                _crypto = null;
            }
            Win32.SetThreadExecutionState(Win32.ES_CONTINUOUS);
            _sink.OnLinkState(false);
            if (wasRunning) _sink.OnRelayClosed("relay closed");
        }

        private void OnPacket(byte[] data)
        {
            if (data == null || data.Length == 0) return;
            try
            {
                if (data[0] == Msg.HelloClient)
                {
                    OnHelloClient();
                    return;
                }
                if (data[0] == Msg.Envelope)
                {
                    OnEnvelope(data);
                }
            }
            catch (Exception ex)
            {
                _sink.OnNote(ex.Message);
            }
        }

        private void OnHelloClient()
        {
            if (_lockUntil > DateTime.UtcNow) return;
            _authed = false;
            Interlocked.Increment(ref _pumpGeneration);
            _failures = 0;
            _inflight = 0;
            _sharpSent = false;
            if (_crypto != null)
            {
                _crypto.Dispose();
                _crypto = null;
            }
            _clients = Math.Min(2, _clients + 1);
            byte[] salt = SessionCrypto.NewSalt();
            _crypto = new SessionCrypto(_pin, _deviceId, salt);
            PostRaw(Proto.HelloHost(salt));
            _sink.OnStats(_clients, _capture == null ? 0 : _capture.Width, _capture == null ? 0 : _capture.Height, 0);
        }

        private void OnEnvelope(byte[] envelope)
        {
            if (_lockUntil > DateTime.UtcNow) return;
            if (_crypto == null) return;

            byte[] payload = _crypto.Decrypt(envelope);
            if (payload == null)
            {
                _failures++;
                if (_failures >= 5)
                {
                    _lockUntil = DateTime.UtcNow.AddSeconds(30);
                    PostRaw(Proto.Locked());
                    _authed = false;
                    _sink.OnNote("Locked for 30s");
                }
                return;
            }
            if (payload.Length == 0) return;

            if (!_authed)
            {
                if (payload[0] == Msg.AuthReq && payload.Length >= 5 &&
                    payload[1] == (byte)'L' && payload[2] == (byte)'C' &&
                    payload[3] == (byte)'0' && payload[4] == (byte)'1')
                {
                    _authed = true;
                    _failures = 0;
                    Post(Proto.AuthOk(_isPro, _capture.MonitorCount, _capture.ActiveIndex, _capture.Width, _capture.Height));
                    _sink.OnAuthed(_isPro, _capture.MonitorCount);
                    StartPump();
                }
                return;
            }

            switch (payload[0])
            {
                case Msg.FrameAck:
                    if (payload.Length >= 5)
                    {
                        int next = Interlocked.Decrement(ref _inflight);
                        if (next < 0) Interlocked.Exchange(ref _inflight, 0);
                    }
                    break;
                case Msg.InputMouse:
                    if (payload.Length >= 9 && InputEnabled) HandleMouse(payload);
                    break;
                case Msg.InputKey:
                    if (payload.Length >= 7 && InputEnabled) HandleKey(payload);
                    break;
                case Msg.Clipboard:
                    if (ClipboardEnabled) _sink.OnClipboard(Encoding.UTF8.GetString(payload, 1, payload.Length - 1));
                    break;
                case Msg.ProCmd:
                    if (payload.Length >= 3 && _isPro) HandlePro(payload[1], payload[2]);
                    break;
                case Msg.FileMeta:
                    HandleFileMeta(payload);
                    break;
                case Msg.FileChunk:
                    HandleFileChunk(payload);
                    break;
                case Msg.FileEnd:
                    CloseIncoming(payload.Length >= 4 && payload[3] == 1);
                    break;
            }
        }

        private void HandleMouse(byte[] p)
        {
            int nx = p[3] | (p[4] << 8);
            int ny = p[5] | (p[6] << 8);
            short wheel = (short)(p[7] | (p[8] << 8));

            System.Drawing.Rectangle b = _capture != null ? _capture.ActiveBounds : new System.Drawing.Rectangle(0, 0, 1920, 1080);
            int vx = Win32.GetSystemMetrics(Win32.SM_XVIRTUALSCREEN);
            int vy = Win32.GetSystemMetrics(Win32.SM_YVIRTUALSCREEN);
            int vw = Math.Max(2, Win32.GetSystemMetrics(Win32.SM_CXVIRTUALSCREEN));
            int vh = Math.Max(2, Win32.GetSystemMetrics(Win32.SM_CYVIRTUALSCREEN));
            double px = b.X + (nx / 65535.0) * Math.Max(1, b.Width - 1);
            double py = b.Y + (ny / 65535.0) * Math.Max(1, b.Height - 1);
            int vnx = Math.Max(0, Math.Min(65535, (int)Math.Round(((px - vx) / (vw - 1.0)) * 65535.0)));
            int vny = Math.Max(0, Math.Min(65535, (int)Math.Round(((py - vy) / (vh - 1.0)) * 65535.0)));
            InputInjector.Mouse(p[1], p[2], vnx, vny, wheel);
        }

        private void HandleKey(byte[] p)
        {
            int vk = p[2] | (p[3] << 8);
            int len = p[5] | (p[6] << 8);
            string text = null;
            if (len > 0 && p.Length >= 7 + len)
            {
                text = Encoding.UTF8.GetString(p, 7, len);
            }
            InputInjector.Key(p[1], vk, p[4], text);
        }

        private void HandlePro(byte cmd, byte arg)
        {
            switch (cmd)
            {
                case 1:
                    lock (_captureLock)
                    {
                        if (_capture.MonitorCount > 1) _capture.SelectMonitor((_capture.ActiveIndex + 1) % _capture.MonitorCount);
                    }
                    Post(Proto.AuthOk(_isPro, _capture.MonitorCount, _capture.ActiveIndex, _capture.Width, _capture.Height));
                    _sharpSent = false;
                    break;
                case 2:
                    _crisp = arg == 1;
                    _sharpSent = false;
                    _sink.OnCrisp(_crisp);
                    break;
                case 3:
                    Win32.LockWorkStation();
                    break;
                case 4:
                    InputInjector.Combo(0x5B, 0x44);
                    break;
                case 5:
                    InputInjector.Key(0, 0xAF, 0, null);
                    InputInjector.Key(1, 0xAF, 0, null);
                    break;
                case 6:
                    InputInjector.Key(0, 0xAE, 0, null);
                    InputInjector.Key(1, 0xAE, 0, null);
                    break;
                case 7:
                    InputInjector.Key(0, 0xAD, 0, null);
                    InputInjector.Key(1, 0xAD, 0, null);
                    break;
                case 8:
                    _sharpSent = false;
                    break;
            }
        }

        private void HandleFileMeta(byte[] p)
        {
            if (!_isPro || p.Length < 9) return;
            int id = p[1] | (p[2] << 8);
            uint total = (uint)(p[3] | (p[4] << 8) | (p[5] << 16) | (p[6] << 24));
            int nameLen = p[7] | (p[8] << 8);
            if (p.Length < 9 + nameLen) return;
            string name = Encoding.UTF8.GetString(p, 9, nameLen);
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "LinkControl");
            Directory.CreateDirectory(dir);
            _incomingPath = Path.Combine(dir, name);
            CloseIncoming(false);
            _incoming = new FileStream(_incomingPath, FileMode.Create, FileAccess.Write, FileShare.Read);
            _sink.OnNote("Receiving " + name + " (" + total + " B)");
            GC.KeepAlive(id);
        }

        private void HandleFileChunk(byte[] p)
        {
            if (_incoming == null || p.Length < 9) return;
            int len = p[7] | (p[8] << 8);
            if (p.Length < 9 + len) return;
            _incoming.Write(p, 9, len);
        }

        private void CloseIncoming(bool ok)
        {
            if (_incoming == null) return;
            try { _incoming.Flush(); _incoming.Dispose(); } catch (Exception) { }
            _incoming = null;
            if (ok && _incomingPath != null) _sink.OnFileSaved(_incomingPath);
        }

        private void StartPump()
        {
            int generation = _pumpGeneration;
            _pump = Task.Run(new Func<Task>(delegate { return PumpAsync(generation); }));
        }

        private async Task PumpAsync(int generation)
        {
            try
            {
                Win32.SetThreadExecutionState(Win32.ES_CONTINUOUS | Win32.ES_DISPLAY_REQUIRED | Win32.ES_SYSTEM_REQUIRED);
                _lastChange = DateTime.UtcNow;
                _sharpSent = false;
                int frames = 0;
                DateTime fpsAt = DateTime.UtcNow;
                while (_running && _authed && generation == _pumpGeneration)
                {
                    int inflight = Interlocked.CompareExchange(ref _inflight, 0, 0);
                    if (inflight >= 3)
                    {
                        if ((DateTime.UtcNow - _lastSend).TotalMilliseconds > 1200)
                        {
                            Interlocked.Exchange(ref _inflight, 0);
                        }
                        else
                        {
                            await Task.Delay(8).ConfigureAwait(false);
                            continue;
                        }
                    }

                    bool reset;
                    int quality;
                    List<Tile> tiles;
                    lock (_captureLock)
                    {
                        reset = _capture.ConsumeReset();
                        quality = _crisp ? 56 : 52;
                        tiles = _capture.Diff(quality, reset);
                    }

                    if (tiles.Count > 0)
                    {
                        await SendFrameAsync(tiles, reset, quality).ConfigureAwait(false);
                        _lastChange = DateTime.UtcNow;
                        _sharpSent = false;
                        frames++;
                    }
                    else if (!_sharpSent && (DateTime.UtcNow - _lastChange).TotalMilliseconds > 250)
                    {
                        int sharpQuality = _crisp ? 90 : 82;
                        List<Tile> sharp;
                        lock (_captureLock)
                        {
                            sharp = _capture.DiffCrisp(sharpQuality);
                        }
                        if (sharp.Count > 0)
                        {
                            await SendFrameAsync(sharp, false, sharpQuality).ConfigureAwait(false);
                            _sharpSent = true;
                        }
                    }

                    if ((DateTime.UtcNow - _lastCursor).TotalMilliseconds > 100)
                    {
                        _lastCursor = DateTime.UtcNow;
                        POINT point;
                        if (Win32.GetCursorPos(out point))
                        {
                            System.Drawing.Rectangle b = _capture.ActiveBounds;
                            int cx = Math.Max(0, Math.Min(Math.Max(0, b.Width - 1), point.X - b.X));
                            int cy = Math.Max(0, Math.Min(Math.Max(0, b.Height - 1), point.Y - b.Y));
                            bool vis = point.X >= b.X && point.X < b.X + b.Width && point.Y >= b.Y && point.Y < b.Y + b.Height;
                            Post(Proto.Cursor(cx, cy, vis));
                        }
                    }

                    if ((DateTime.UtcNow - fpsAt).TotalMilliseconds >= 1000)
                    {
                        double fps = frames * 1000.0 / Math.Max(1.0, (DateTime.UtcNow - fpsAt).TotalMilliseconds);
                        _sink.OnStats(_clients, _capture.Width, _capture.Height, fps);
                        frames = 0;
                        fpsAt = DateTime.UtcNow;
                    }

                    await Task.Delay(8).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _sink.OnNote("capture: " + ex.Message);
            }
            finally
            {
                Win32.SetThreadExecutionState(Win32.ES_CONTINUOUS);
            }
        }

        private async Task SendFrameAsync(List<Tile> tiles, bool reset, int quality)
        {
            if (tiles == null || tiles.Count == 0) return;
            uint seq = ++_seq;
            List<byte[]> packets = BuildFrameChunks(tiles, reset, seq);
            for (int i = 0; i < packets.Count; i++)
            {
                await SendPlainAsync(packets[i]).ConfigureAwait(false);
            }
            Interlocked.Increment(ref _inflight);
            _lastSend = DateTime.UtcNow;
        }

        /// <summary>
        /// One logical frame may need several 0x30 packets: Cloudflare caps a
        /// WebSocket message at 1 MiB, so tiles are grouped by ~800 KB / 120 tiles.
        /// Every packet keeps the same sequence number; bit1 marks "more chunks".
        /// </summary>
        private List<byte[]> BuildFrameChunks(List<Tile> tiles, bool reset, uint seq)
        {
            const int maxChunkBytes = 800000;
            const int maxChunkTiles = 60;

            List<byte[]> packets = new List<byte[]>();
            int index = 0;
            bool first = true;

            while (index < tiles.Count)
            {
                List<Tile> chunk = new List<Tile>();
                int bytes = 12;

                while (index < tiles.Count && chunk.Count < maxChunkTiles)
                {
                    int add = 12 + tiles[index].Jpeg.Length;
                    if (chunk.Count > 0 && bytes + add > maxChunkBytes) break;
                    chunk.Add(tiles[index]);
                    bytes += add;
                    index++;
                }

                bool last = index >= tiles.Count;
                FramePacket frame = new FramePacket();
                frame.Seq = seq;
                frame.FullReset = reset && first;
                frame.MoreChunks = !last;
                frame.Width = _capture.Width;
                frame.Height = _capture.Height;
                frame.Tiles.AddRange(chunk);
                packets.Add(frame.Build());
                first = false;
            }

            return packets;
        }

        private async Task SendPlainAsync(byte[] payload)
        {
            SessionCrypto crypto = _crypto;
            RelayClient relay = _relay;
            if (crypto == null || relay == null) return;
            await relay.SendAsync(crypto.Encrypt(payload)).ConfigureAwait(false);
        }

        private void Post(byte[] payload)
        {
            SessionCrypto crypto = _crypto;
            RelayClient relay = _relay;
            if (crypto == null || relay == null) return;
            Task ignored = relay.SendAsync(crypto.Encrypt(payload));
        }

        private void PostRaw(byte[] data)
        {
            RelayClient relay = _relay;
            if (relay == null) return;
            Task ignored = relay.SendAsync(data);
        }
    }
}
