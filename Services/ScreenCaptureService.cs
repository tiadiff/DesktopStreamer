using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace DesktopStreamer.Services;

public class ScreenCaptureService
{
    private readonly int _targetWidth = 1280;
    private readonly int _targetHeight = 720;
    
    // We reuse bitmaps to avoid heavy allocations during streaming
    private Bitmap? _screenBitmap;
    private Graphics? _screenGraphics;
    private Bitmap? _resizedBitmap;
    private Graphics? _resizedGraphics;

    public byte[] CaptureScreen()
    {
        // Get the primary screen bounds (can be modified to support multiple screens)
        var bounds = System.Windows.Forms.Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
        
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
        _screenGraphics.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);

        // 2. Draw cursor (optional but useful)
        DrawCursor(_screenGraphics, bounds.X, bounds.Y);

        // 3. Resize to 720p
        _resizedGraphics!.DrawImage(_screenBitmap, new Rectangle(0, 0, _targetWidth, _targetHeight), new Rectangle(0, 0, bounds.Width, bounds.Height), GraphicsUnit.Pixel);

        // 4. Compress to JPEG
        using var ms = new MemoryStream();
        
        // Use a specific JPEG encoder to control quality
        var jpegEncoder = GetEncoder(ImageFormat.Jpeg);
        var encoderParameters = new EncoderParameters(1);
        encoderParameters.Param[0] = new EncoderParameter(Encoder.Quality, 60L); // 60% quality is a good balance for streaming

        if (jpegEncoder != null)
        {
            _resizedBitmap.Save(ms, jpegEncoder, encoderParameters);
        }
        else
        {
            _resizedBitmap.Save(ms, ImageFormat.Jpeg);
        }

        return ms.ToArray();
    }
    
    private void DrawCursor(Graphics g, int screenX, int screenY)
    {
        try
        {
            var cursorInfo = new CURSORINFO();
            cursorInfo.cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(CURSORINFO));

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
}
