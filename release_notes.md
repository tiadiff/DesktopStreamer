### Version 1.0.3

- **0-Latency Streaming**: Replaced HTTP MJPEG `multipart/x-mixed-replace` with a pure binary WebSocket approach for video transmission. This eliminates iOS Safari buffering issues and "fast-forward" glitches on unstable Wi-Fi connections.
- **Background Decoupling**: Moved the screen capture and JPEG compression logic into a dedicated background thread, completely decoupling the capture loop from network stalls.
- **Memory Optimization**: Implemented a memory-safe ping-pong buffer technique using pre-allocated `MemoryStream` objects. This achieves 0 memory allocations per frame, eliminating Garbage Collection stutters completely.
- **CPU Optimization**: Cached expensive OS-level COM calls (`Screen.PrimaryScreen.Bounds` and `CURSORINFO` marshaling) to improve CPU efficiency during high-framerate captures.
