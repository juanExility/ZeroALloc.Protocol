using System;
using System.Buffers;

namespace ZeroAlloc.Protocol;

/// <summary>Allocation-free frame parser. Operates on <see cref="ReadOnlySequence{T}"/> so frames may straddle segments.</summary>
public static class FrameParser
{
    public const int DefaultMaxPayloadLength = 1 << 20;

    /// <summary>
    /// Tries to parse one frame from the front of <paramref name="buffer"/>. On <see cref="ParseStatus.Ok"/> the buffer is
    /// advanced past the frame. On any other status the buffer is left untouched.
    /// </summary>
    public static ParseStatus TryParse(
        ref ReadOnlySequence<byte> buffer,
        out Frame frame,
        int maxPayloadLength = DefaultMaxPayloadLength)
    {
        frame = default;
        if (buffer.Length < FrameHeader.Size) return ParseStatus.NeedMoreData;

        // Fast path: header is inside the first segment. Slow path: copy 12 bytes to the stack.
        Span<byte> scratch = stackalloc byte[FrameHeader.Size];
        ReadOnlySpan<byte> headerBytes;
        ReadOnlySpan<byte> first = buffer.FirstSpan;
        if (first.Length >= FrameHeader.Size)
        {
            headerBytes = first.Slice(0, FrameHeader.Size);
        }
        else
        {
            buffer.Slice(0, FrameHeader.Size).CopyTo(scratch);
            headerBytes = scratch;
        }

        // Validate before waiting for the payload: bad magic / oversize frames are rejected immediately.
        ParseStatus status = FrameHeader.TryRead(headerBytes, maxPayloadLength, out FrameHeader header);
        if (status != ParseStatus.Ok) return status;

        long total = FrameHeader.Size + (long)header.PayloadLength;
        if (buffer.Length < total) return ParseStatus.NeedMoreData;

        frame = new Frame(header, buffer.Slice(FrameHeader.Size, header.PayloadLength));
        buffer = buffer.Slice(total);
        return ParseStatus.Ok;
    }

    /// <summary>Contiguous-memory variant, handy when you already hold the bytes in a single span.</summary>
    public static ParseStatus TryParse(
        ReadOnlySpan<byte> input,
        out FrameHeader header,
        out ReadOnlySpan<byte> payload,
        out int bytesConsumed,
        int maxPayloadLength = DefaultMaxPayloadLength)
    {
        payload = default;
        bytesConsumed = 0;

        ParseStatus status = FrameHeader.TryRead(input, maxPayloadLength, out header);
        if (status != ParseStatus.Ok) return status;

        int total = FrameHeader.Size + header.PayloadLength;
        if (input.Length < total) return ParseStatus.NeedMoreData;

        payload = input.Slice(FrameHeader.Size, header.PayloadLength);
        bytesConsumed = total;
        return ParseStatus.Ok;
    }
}
