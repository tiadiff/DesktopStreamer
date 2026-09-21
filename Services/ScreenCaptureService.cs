using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace DesktopStreamer.Services;

public class ScreenCaptureService : IDisposable
{
    private readonly int _targetWidth = 854;
    private readonly int _targetHeight = 480;
    
    // We reuse bitmaps to avoid heavy allocations during streaming
    private Bitmap? _screenBitmap;
    private Graphics? _screenGraphics;
    private Bitmap? _resizedBitmap;
    private Graphics? _resizedGraphics;
    
    private ImageCodecInfo? _jpegEncoder;
    private EncoderParameters _encoderParameters;

    private MemoryStream _ms1 = new MemoryStream(1024 * 512);
    private MemoryStream _ms2 = new MemoryStream(1024 * 512);
    private bool _useMs1 = true;
    
    private byte[] _latestBuffer = Array.Empty<byte>();
    private int _latestLength = 0;
    private bool _isCapturing = false;
    private Task? _captureTask;
    private CancellationTokenSource? _cts;
    private readonly object _lock = new object();

    private int _cursorInfoSize;
    private Rectangle _primaryScreenBounds;

    public ScreenCaptureService()
    {
        _jpegEncoder = GetEncoder(ImageFormat.Jpeg);
        _encoderParameters = new EncoderParameters(1);
        _encoderParameters.Param[0] = new EncoderParameter(Encoder.Quality, 60L);
        
        _cursorInfoSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(CURSORINFO));
        _primaryScreenBounds = System.Windows.Forms.Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
    }

    public void Start()
    {
        if (_isCapturing) return;
        _isCapturing = true;
        _cts = new CancellationTokenSource();
        _captureTask = Task.Run(() => CaptureLoop(_cts.Token));
    }

    public void Stop()
    {
        if (!_isCapturing) return;
        _isCapturing = false;
        _cts?.Cancel();
        try
        {
            _captureTask?.Wait(1000);
        }
        catch { }
        _cts?.Dispose();
        _cts = null;
    }

    public (byte[] Buffer, int Length) GetLatestFrame()
    {
        lock (_lock)
        {
            return (_latestBuffer, _latestLength);
        }
    }

    private void CaptureLoop(CancellationToken token)
    {
        var sw = new System.Diagnostics.Stopwatch();
        while (!token.IsCancellationRequested)
        {
            sw.Restart();
            var frame = CaptureScreenInternal();
            if (frame.Buffer != null && frame.Length > 0)
            {
                lock (_lock)
                {
                    _latestBuffer = frame.Buffer;
                    _latestLength = frame.Length;
                }
            }
            
            var delay = 33 - (int)sw.ElapsedMilliseconds;
            if (delay > 0)
            {
                try
                {
                    Task.Delay(delay, token).Wait(token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private (byte[] Buffer, int Length) CaptureScreenInternal()
    {
        // Get the primary screen bounds (can be modified to support multiple screens)
        var bounds = _primaryScreenBounds;
        
        // Initialize bitmaps if needed or if resolution changed
        if (_screenBitmap == null || _screenBitmap.Width != bounds.Width || _screenBitmap.Height != bounds.Height)
        {
            _screenGraphics?.Dispose();
            _screenBitmap?.Dispose();
            _resizedGraphics?.Dispose();
            _resizedBitmap?.Dispose();

            _screenBitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
            _screenGraphics = Graphics.FromImage(_screenBitmap);

            _resizedBitmap = new Bitmap(_targetWidth, _targetHeight, PixelFormat.Format32bppArgb);
            _resizedGraphics = Graphics.FromImage(_resizedBitmap);
            
            // Set high quality interpolation for scaling
            _resizedGraphics.InterpolationMode = InterpolationMode.Bilinear;
            _resizedGraphics.SmoothingMode = SmoothingMode.None;
            _resizedGraphics.PixelOffsetMode = PixelOffsetMode.None;
            _resizedGraphics.CompositingQuality = CompositingQuality.HighSpeed;
        }

        // 1. Capture the screen
        try
        {
            _screenGraphics.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
        }
        catch
        {
            // If capture fails (e.g., UAC prompt, locked screen), output a black frame
            _screenGraphics.Clear(Color.Black);
        }

        // 2. Draw cursor (optional but useful)
        DrawCursor(_screenGraphics, bounds.X, bounds.Y);

        // 3. Resize to 480p
        _resizedGraphics!.DrawImage(_screenBitmap, new Rectangle(0, 0, _targetWidth, _targetHeight), new Rectangle(0, 0, bounds.Width, bounds.Height), GraphicsUnit.Pixel);

        // 4. Compress to JPEG
        var ms = _useMs1 ? _ms1 : _ms2;
        _useMs1 = !_useMs1;
        ms.SetLength(0); // Reset position and length to 0
        
        if (_jpegEncoder != null)
        {
            _resizedBitmap!.Save(ms, _jpegEncoder, _encoderParameters);
        }
        else
        {
            _resizedBitmap!.Save(ms, ImageFormat.Jpeg);
        }

        return (ms.GetBuffer(), (int)ms.Length);
    }
    
    private void DrawCursor(Graphics g, int screenX, int screenY)
    {
        try
        {
            var cursorInfo = new CURSORINFO();
            cursorInfo.cbSize = _cursorInfoSize;

            if (GetCursorInfo(out cursorInfo) && cursorInfo.flags == CURSOR_SHOWING)
            {
                var hicon = CopyIcon(cursorInfo.hCursor);
                if (hicon != IntPtr.Zero)
                {
                    using (var icon = Icon.FromHandle(hicon))
                    {
                        var rect = new Rectangle(cursorInfo.ptScreenPos.x - screenX, cursorInfo.ptScreenPos.y - screenY, icon.Width, icon.Height);
                        g.DrawIcon(icon, rect);
                    }
                    DestroyIcon(hicon);
                }
            }
        }
        catch 
        {
            // Ignore cursor drawing errors
        }
    }

    private ImageCodecInfo? GetEncoder(ImageFormat format)
    {
        var codecs = ImageCodecInfo.GetImageDecoders();
        foreach (var codec in codecs)
        {
            if (codec.FormatID == format.Guid)
            {
                return codec;
            }
        }
        return null;
    }

    // P/Invoke for cursor
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct POINT
    {
        public int x;
        public int y;
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct CURSORINFO
    {
        public int cbSize;
        public int flags;
        public IntPtr hCursor;
        public POINT ptScreenPos;
    }

    private const int CURSOR_SHOWING = 0x00000001;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCursorInfo(out CURSORINFO pci);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr CopyIcon(IntPtr hIcon);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public void Dispose()
    {
        Stop();
        _screenGraphics?.Dispose();
        _screenBitmap?.Dispose();
        _resizedGraphics?.Dispose();
        _resizedBitmap?.Dispose();
        _encoderParameters?.Dispose();
        _ms1.Dispose();
        _ms2.Dispose();
    }
}
