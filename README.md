# ZeroAlloc.Protocol

[![.NET](https://shields.io)](https://microsoft.com)
[![License: MIT](https://shields.io)](LICENSE)

A zero-allocation binary protocol framing parser for .NET built on `Span<T>`, `ReadOnlySequence<byte>`, and `System.IO.Pipelines`. Designed to decode variable-length network frames across fragmented TCP buffer segments with zero heap allocations on the hot path.

---

## Features

* **Zero Heap Allocations:** Parses headers and slices payloads using `readonly struct` views (`Frame`, `FrameHeader`) and `ReadOnlySequence<byte>` without copying payload data.
* **Fragmentation Resilient:** Seamlessly handles frames that straddle multiple non-contiguous memory segments via a `stackalloc` slow path for split headers and `GetPayloadSpan(Span<byte>)` for split payloads.
* **Status-Driven Validation:** Returns explicit `ParseStatus` codes (`NeedMoreData`, `InvalidMagic`, `UnsupportedVersion`, `PayloadTooLarge`) rather than throwing exceptions during normal or malformed network reads.
* **Fail-Fast Header Inspection:** Validates magic bytes, protocol version, and maximum payload bounds before waiting for the full payload to arrive over the wire.
* **Request/Response Multiplexing Ready:** Built-in 32-bit `CorrelationId` and `FrameFlags` support concurrent in-flight operations over a single stream.

---

## Wire Format

Every frame consists of a fixed **12-byte big-endian header** followed by a variable-length payload (`0` to `DefaultMaxPayloadLength` bytes, defaulting to `1 MiB`).

```text
 0                   1                   2                   3
 0 1 2 3 4 5 6 7 8 9 0 1 2 3 4 5 6 7 8 9 0 1 2 3 4 5 6 7 8 9 0 1
+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+

|  Magic (0x5A) |  Version (1)  |  MessageType  |  FrameFlags   |
+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+

|                        Correlation ID                         |
+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+

|                        Payload Length                         |
+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+

|                                                               |
|                   Payload (0 .. N bytes) ...                  |
|                                                               |
+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+-+
```

| Offset | Field | Size | Description |
| :--- | :--- | :--- | :--- |
| `0` | **Magic** | 1 byte | Fixed protocol identifier (`0x5A` / ASCII `'Z'`). |
| `1` | **Version** | 1 byte | Wire protocol version (currently `1`). |
| `2` | **MessageType** | 1 byte | Frame discriminator (`Ping = 1`, `Pong = 2`, `Data = 3`, `Error = 4`, or custom values). |
| `3` | **FrameFlags** | 1 byte | Bitmask flags (`None = 0`, `Compressed = 1`, `EndOfStream = 2`). |
| `4..7` | **CorrelationId** | 4 bytes | Big-endian `uint` used to correlate requests and responses. |
| `8..11` | **PayloadLength** | 4 bytes | Big-endian `uint` specifying the payload size in bytes. |

---

## Quick Start

### Writing a Frame

```csharp
using System;
using System.Text;
using ZeroAlloc.Protocol;

ReadOnlySpan<byte> body = "ping"u8;
var header = new FrameHeader(
    type: MessageType.Ping,
    flags: FrameFlags.None,
    correlationId: 42,
    payloadLength: body.Length);

Span<byte> wireBuffer = stackalloc byte[FrameHeader.Size + body.Length];
header.WriteTo(wireBuffer);
body.CopyTo(wireBuffer.Slice(FrameHeader.Size));
```

### Parsing from a `PipeReader` (`ReadOnlySequence<byte>`)

`Frame.Payload` is a zero-copy view into the underlying `PipeReader` buffer and remains valid until `PipeReader.AdvanceTo` is called.

```csharp
using System;
using System.Buffers;
using System.IO.Pipelines;
using System.Threading;
using System.Threading.Tasks;
using ZeroAlloc.Protocol;

async Task ReadFramesAsync(PipeReader reader, CancellationToken ct)
{
    while (!ct.IsCancellationRequested)
    {
        ReadResult result = await reader.ReadAsync(ct);
        ReadOnlySequence<byte> buffer = result.Buffer;

        while (true)
        {
            ParseStatus status = FrameParser.TryParse(ref buffer, out Frame frame);

            if (status == ParseStatus.Ok)
            {
                HandleFrame(frame);
                continue;
            }

            if (status == ParseStatus.NeedMoreData)
            {
                break;
            }

            throw new ProtocolException(status);
        }

        reader.AdvanceTo(buffer.Start, buffer.End);

        if (result.IsCompleted)
        {
            if (!buffer.IsEmpty)
                throw new ProtocolException(ParseStatus.UnexpectedEndOfStream);
            break;
        }
    }
}

void HandleFrame(in Frame frame)
{
    // Fast path: zero-copy when the payload sits in a single memory segment
    if (frame.TryGetContiguousPayload(out ReadOnlySpan<byte> payload))
    {
        ProcessPayload(frame.Header, payload);
        return;
    }

    // Slow path: linearize multi-segment payload into a stack or pooled buffer
    Span<byte> scratch = stackalloc byte[frame.Header.PayloadLength];
    ProcessPayload(frame.Header, frame.GetPayloadSpan(scratch));
}

void ProcessPayload(FrameHeader header, ReadOnlySpan<byte> payload)
{
    // Handle decoded frame
}
```

---

## Building

Requires the [.NET 8.0 SDK](https://microsoft.com) or later.

```bash
dotnet build -c Release
```

---

## License

This project is licensed under the [MIT License](LICENSE).
