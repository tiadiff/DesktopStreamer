using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using DesktopStreamer.Services;
using System.IO;
using System.Threading.Tasks;
using System.Threading;
using System;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Linq;

namespace DesktopStreamer;

public class WebServer
{
    private WebApplication? _app;
    public string LocalIpAddress { get; private set; } = "127.0.0.1";
    public int Port { get; private set; } = 5000;

    public bool IsStreaming { get; set; } = false;

    public async Task StartAsync()
    {
        LocalIpAddress = GetLocalIPAddress();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            WebRootPath = "wwwroot"
        });

        builder.WebHost.UseUrls($"http://0.0.0.0:{Port}");

        builder.Services.AddSingleton<ScreenCaptureService>();
        builder.Services.AddSingleton<AudioCaptureService>();
        
        // Setup CORS if needed
        builder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
            });
        });

        _app = builder.Build();

        _app.UseWebSockets();
        _app.UseCors();
        _app.UseDefaultFiles();
        _app.UseStaticFiles();

        _app.MapGet("/status", () =>
        {
            return Results.Ok(new { isStreaming = IsStreaming });
        });

        _app.MapGet("/stream", async (HttpContext context, ScreenCaptureService captureService) =>
        {
            if (!IsStreaming)
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                await context.Response.WriteAsync("Stream is inactive.");
                return;
            }

            context.Response.Headers.Append("Content-Type", "multipart/x-mixed-replace; boundary=frame");
            var cancellationToken = context.RequestAborted;

            while (!cancellationToken.IsCancellationRequested && IsStreaming)
            {
                try
                {
                    var imageBytes = captureService.CaptureScreen();
                    
                    var header = $"--frame\r\nContent-Type: image/jpeg\r\nContent-Length: {imageBytes.Length}\r\n\r\n";
                    var headerBytes = System.Text.Encoding.UTF8.GetBytes(header);
                    
                    await context.Response.Body.WriteAsync(headerBytes, cancellationToken);
                    await context.Response.Body.WriteAsync(imageBytes, cancellationToken);
                    await context.Response.Body.WriteAsync(System.Text.Encoding.UTF8.GetBytes("\r\n"), cancellationToken);
                    await context.Response.Body.FlushAsync(cancellationToken);

                    // Cap framerate at roughly 30 fps
                    await Task.Delay(33, cancellationToken);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Stream error: " + ex.Message);
                    break;
                }
            }
        });

        _app.MapGet("/audio", async (HttpContext context, AudioCaptureService audioService) =>
        {
            if (!IsStreaming)
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return;
            }

            if (context.WebSockets.IsWebSocketRequest)
            {
                using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
                var cancellationToken = context.RequestAborted;
                
                // First, send the format info (SampleRate, Channels) as JSON string
                var formatJson = $"{{\"sampleRate\": {audioService.SampleRate}, \"channels\": {audioService.Channels}, \"bitsPerSample\": {audioService.BitsPerSample}, \"encoding\": \"{audioService.Encoding}\"}}";
                var formatBytes = System.Text.Encoding.UTF8.GetBytes(formatJson);
                await webSocket.SendAsync(new ArraySegment<byte>(formatBytes), System.Net.WebSockets.WebSocketMessageType.Text, true, cancellationToken);

                // Setup event handler to forward bytes
                void OnAudioDataAvailable(object? sender, byte[] e)
                {
                    try
                    {
                        if (webSocket.State == System.Net.WebSockets.WebSocketState.Open && IsStreaming)
                        {
                            webSocket.SendAsync(new ArraySegment<byte>(e), System.Net.WebSockets.WebSocketMessageType.Binary, true, CancellationToken.None).GetAwaiter().GetResult();
                        }
                    }
                    catch
                    {
                        // Ignore send errors during streaming
                    }
                }

                audioService.AudioDataAvailable += OnAudioDataAvailable;
                audioService.Start();

                try
                {
                    // Keep the socket open until client disconnects
                    var buffer = new byte[1024];
                    while (webSocket.State == System.Net.WebSockets.WebSocketState.Open && !cancellationToken.IsCancellationRequested && IsStreaming)
                    {
                        var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                        if (result.MessageType == System.Net.WebSockets.WebSocketMessageType.Close)
                        {
                            break;
                        }
                    }
                }
                catch
                {
                    // Connection closed or aborted
                }
                finally
                {
                    audioService.AudioDataAvailable -= OnAudioDataAvailable;
                    // Note: We don't stop the AudioCaptureService here because other clients might be connected.
                    // A proper implementation might refcount the connections.
                }
            }
            else
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
            }
        });

        await _app.StartAsync();
    }

    public async Task StopAsync()
    {
        if (_app != null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
            _app = null;
        }
    }

    public bool IsRunning => _app != null;

    private string GetLocalIPAddress()
    {
        var activeInterface = NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(ni => 
                ni.OperationalStatus == OperationalStatus.Up && 
                ni.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                ni.GetIPProperties().GatewayAddresses.Any());

        if (activeInterface != null)
        {
            var ipInfo = activeInterface.GetIPProperties().UnicastAddresses
                .FirstOrDefault(ip => ip.Address.AddressFamily == AddressFamily.InterNetwork);
            
            if (ipInfo != null)
            {
                return ipInfo.Address.ToString();
            }
        }

        // Fallback
        var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
        foreach (var ip in host.AddressList)
        {
            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                return ip.ToString();
            }
        }
        return "127.0.0.1";
    }
}
