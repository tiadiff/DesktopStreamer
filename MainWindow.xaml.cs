using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace DesktopStreamer;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private WebServer _webServer;

    public MainWindow()
    {
        InitializeComponent();
        _webServer = new WebServer();
        this.Loaded += MainWindow_Loaded;
        this.Closed += MainWindow_Closed;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            StatusText.Text = "Starting server...";
            await _webServer.StartAsync();
            StatusText.Text = "Server ready. Stream is inactive.";
            string hostName = Environment.MachineName.ToLower() + ".local";
            InstructionsText.Text = $"Open this URL on your iPhone (Recommended for Home Screen):\nhttp://{hostName}:{_webServer.Port}\n\nFallback IP URL:\nhttp://{_webServer.LocalIpAddress}:{_webServer.Port}";
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Failed to start server: {ex.Message}");
            StatusText.Text = "Server failed to start.";
            ToggleStreamButton.IsEnabled = false;
        }
    }

    private void ToggleStreamButton_Click(object sender, RoutedEventArgs e)
    {
        if (_webServer.IsStreaming)
        {
            _webServer.IsStreaming = false;
            StatusText.Text = "Server ready. Stream is inactive.";
            ToggleStreamButton.Content = "Start Streaming";
        }
        else
        {
            _webServer.IsStreaming = true;
            StatusText.Text = "Streamer is running.";
            ToggleStreamButton.Content = "Stop Streaming";
        }
    }

    private async void MainWindow_Closed(object? sender, EventArgs e)
    {
        if (_webServer.IsRunning)
        {
            await _webServer.StopAsync();
        }
    }
}