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
        this.Closed += MainWindow_Closed;
    }

    private async void ToggleStreamButton_Click(object sender, RoutedEventArgs e)
    {
        ToggleStreamButton.IsEnabled = false;

        if (_webServer.IsRunning)
        {
            StatusText.Text = "Stopping server...";
            await _webServer.StopAsync();
            StatusText.Text = "Streamer is stopped.";
            ToggleStreamButton.Content = "Start Streaming";
            InstructionsText.Text = "";
        }
        else
        {
            StatusText.Text = "Starting server...";
            try
            {
                await _webServer.StartAsync();
                StatusText.Text = "Streamer is running.";
                ToggleStreamButton.Content = "Stop Streaming";
                InstructionsText.Text = $"Open this URL on your iPhone:\nhttp://{_webServer.LocalIpAddress}:{_webServer.Port}";
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Failed to start server: {ex.Message}");
                StatusText.Text = "Streamer is stopped.";
                ToggleStreamButton.Content = "Start Streaming";
            }
        }

        ToggleStreamButton.IsEnabled = true;
    }

    private async void MainWindow_Closed(object? sender, EventArgs e)
    {
        if (_webServer.IsRunning)
        {
            await _webServer.StopAsync();
        }
    }
}