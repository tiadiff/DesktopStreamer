# Desktop Streamer: watch your Windows screen on an iPhone, iPad or any browser

[![Latest release](https://img.shields.io/github/v/release/tiadiff/DesktopStreamer)](https://github.com/tiadiff/DesktopStreamer/releases/latest)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6)
[![MIT license](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

A small Windows app that sends the screen and the sound of your PC to a browser on the same network. There is nothing to install on the phone or tablet: open the address that the app shows, and you see and hear the computer.

<img src="docs/images/desktop-streamer-windows.png" width="442" alt="The window of Desktop Streamer: the button to start, the address to open on an iPhone and the one with the IP">

**[Download](https://github.com/tiadiff/DesktopStreamer/releases/latest)** · [How to use it](#how-to-use-it) · [Good to know](#good-to-know) · [How it works](#how-it-works) · [Code signing policy](#code-signing-policy) · [Privacy policy](PRIVACY.md)

## Features

- **Screen and system audio together,** on any device with a modern browser. The page is made for iPhone and iPad.
- **On the home screen.** *Share > Add to Home Screen* in Safari opens the stream full screen, like an app.
- **You decide when it starts.** Nothing is captured until you press *Start Streaming*.
- **Reconnects by itself** when the Wi-Fi drops or the stream is stopped and started again.
- **Only on your network.** No account and no server in between.

## How to use it

1. Install the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) and the [ASP.NET Core 8 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0). The app needs both.
2. Download the ZIP from the [latest release](https://github.com/tiadiff/DesktopStreamer/releases/latest), extract it and start `DesktopStreamer.exe`. Allow it in the Windows firewall if asked.
3. Press *Start Streaming*.
4. On the phone, connected to the same Wi-Fi, open the address in the window, such as `http://my-pc.local:5000`.
5. Tap *Start Experience* to turn on the sound. Browsers do not play audio before a tap.

## Good to know

- **Anyone on the same network can watch while the stream is on.** There is no password and the connection is not encrypted, so do not use it on public Wi-Fi.
- The picture is 854 × 480 at up to 30 frames per second, taken from the main monitor. It is made to follow a video or a program from another room, not to read small text.
- It only shows the screen. You cannot control the PC from the phone.
- If the `.local` address does not open, use the numeric one below it.

## How it works

The app copies the main monitor, reduces it to 480p and sends each frame as a JPEG over a WebSocket. The sound is captured with WASAPI loopback and sent uncompressed over a second WebSocket, and the page plays it with the Web Audio API. The web server is ASP.NET Core, on port 5000.

## Build from source

You need Windows and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/tiadiff/DesktopStreamer.git
cd DesktopStreamer
dotnet run -c Release
```

Written in C# with WPF, ASP.NET Core and [NAudio](https://github.com/naudio/NAudio).

## Code signing policy

**Current status: preparation only.** Desktop Streamer by tiadiff is preparing an application to the [SignPath Foundation](https://signpath.org/). No approval or SignPath signature is claimed for the existing releases. The [Windows build](.github/workflows/windows.yml) produces an unsigned test package, not a public release.

If the project is accepted, the following policy will apply:

- Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).
- Author, committer and reviewer: [tiadiff](https://github.com/tiadiff). Changes from other contributors must be reviewed before merging.
- Release approver: [tiadiff](https://github.com/tiadiff). Each signing request requires manual approval. Anyone with signing or repository write access must use multi-factor authentication.
- Only project binaries built from this repository on GitHub-hosted runners may be submitted. Third-party libraries are not signed with the project's certificate.
- See the [Privacy policy](PRIVACY.md) for details on screen sharing, system audio and how to stop capture.

## Contributing

Bug reports and pull requests are welcome in the [issues](https://github.com/tiadiff/DesktopStreamer/issues).

## License

[MIT](LICENSE)
