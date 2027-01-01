# Desktop Streamer privacy policy

Last updated: January 1, 2027

This policy covers [Desktop Streamer 1.0.4](https://github.com/tiadiff/DesktopStreamer/releases/tag/v1.0.4) for Windows and its built-in browser viewer, published by tiadiff.

Desktop Streamer sends your screen and system sound directly from your PC to connected devices for live playback. It requires no account, uses no cloud relay, and does not send your stream or usage data to the developer, advertisers, or analytics services.

> [!WARNING]
> **Anyone who can reach your PC's streaming server can watch and listen while streaming is on.** There is no password, pairing, or approval for individual viewers. The app uses HTTP and WebSockets without encryption. Use it only on a trusted private network. Do not expose the server to the internet.

## What the app accesses and when

**When you open the app**, it starts a web server on port 5000 on all IPv4 network interfaces. It uses your PC's name and local IP address to show you how to connect. The server processes connecting devices' IP addresses and web requests to serve the viewer and report whether streaming is on. The page and status are available before capture starts.

**When you select Start Streaming**, the app captures the entire main display, including the pointer, messages, and notifications, even if no viewer is connected. The browser viewer requests video automatically when it detects an active stream, before you select **Start Experience**.

**When a device first requests audio during streaming**, the app starts capturing sound played through the PC's default audio output. This can include calls and alerts. The app does not access the microphone directly. In the built-in viewer, **Start Experience** requests audio. The PC sends the sound and its playback format to connected audio viewers.

Hide private content and get permission before sharing other people's information or conversations.

## How to stop sharing

Select **Stop Streaming** on the PC to stop screen capture and transmission of both video and audio. In version 1.0.4, once audio capture starts, it can continue locally while streaming is off. **Close the Windows app to end audio capture and shut down the server.**

Closing a browser tab does not stop the stream for other viewers. A viewer left open can reconnect automatically when you start streaming again.

## What is retained

The app and viewer buffer images and sound in memory for playback. Neither saves a recording. Recent frames can remain in memory until replaced or the app exits. Viewers can make their own copies, which the app cannot delete.

The viewer does not set tracking cookies. Your browser may keep the page address and cached files. Windows and .NET may keep local diagnostics such as request paths and errors. Your browser and system settings control how long these records are kept.

## Privacy questions

Contact tiadiff through [Desktop Streamer issues on GitHub](https://github.com/tiadiff/DesktopStreamer/issues). Issues are public. Do not post personal information, network addresses, or private screenshots.
