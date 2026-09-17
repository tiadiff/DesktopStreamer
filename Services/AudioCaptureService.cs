using System;
using NAudio.Wave;

namespace DesktopStreamer.Services;

public class AudioCaptureService : IDisposable
{
    private WasapiLoopbackCapture? _capture;
    
    // Web Audio API works well with 32-bit IEEE float.
    // WasapiLoopbackCapture defaults to the system's mix format (often 32-bit float, 48kHz, stereo).
    public int SampleRate => _capture?.WaveFormat.SampleRate ?? 48000;
    public int Channels => _capture?.WaveFormat.Channels ?? 2;
    public int BitsPerSample => _capture?.WaveFormat.BitsPerSample ?? 32;
    public string Encoding => _capture?.WaveFormat.Encoding.ToString() ?? "IeeeFloat";

    public event EventHandler<byte[]>? AudioDataAvailable;

    public void Start()
    {
        if (_capture != null) return;

        try
        {
            _capture = new WasapiLoopbackCapture();
            _capture.DataAvailable += Capture_DataAvailable;
            _capture.RecordingStopped += Capture_RecordingStopped;
            _capture.StartRecording();
            Console.WriteLine($"Audio capture started: {SampleRate}Hz, {Channels} channels, {_capture.WaveFormat.BitsPerSample}-bit");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to start audio capture: {ex.Message}");
        }
    }

    private void Capture_DataAvailable(object? sender, WaveInEventArgs e)
    {
        if (e.BytesRecorded > 0)
        {
            var buffer = new byte[e.BytesRecorded];
            Buffer.BlockCopy(e.Buffer, 0, buffer, 0, e.BytesRecorded);
            AudioDataAvailable?.Invoke(this, buffer);
        }
    }

    private void Capture_RecordingStopped(object? sender, StoppedEventArgs e)
    {
        Console.WriteLine("Audio capture stopped.");
    }

    public void Stop()
    {
        if (_capture != null)
        {
            _capture.StopRecording();
            _capture.Dispose();
            _capture = null;
        }
    }

    public void Dispose()
    {
        Stop();
    }
}
