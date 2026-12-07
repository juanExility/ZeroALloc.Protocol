using System;
using System.Buffers;

namespace ZeroAlloc.Protocol;

/// <summary>
/// A parsed frame. <see cref="Payload"/> is a <i>view</i> into the connection's receive buffer: it is only valid
/// until the handler returns. Copy what you need to keep.
/// </summary>
public readonly struct Frame
{
    public Frame(FrameHeader header, ReadOnlySequence<byte> payload)
    {
        Header = header;
        Payload = payload;
    }

    public FrameHeader Header { get; }

    /// <summary>The payload; may span several non-contiguous buffer segments when a frame straddles TCP reads.</summary>
    public ReadOnlySequence<byte> Payload { get; }

    /// <summary>True (and the span) when the payload sits in a single contiguous segment, which is the common case.</summary>
    public bool TryGetContiguousPayload(out ReadOnlySpan<byte> payload)
    {
        ReadOnlySequence<byte> sequence = Payload;
        if (sequence.IsSingleSegment)
        {
            payload = sequence.FirstSpan;
            return true;
        }

        payload = default;
        return false;
    }

    /// <summary>
    /// Returns the payload as one contiguous span. Zero-copy when the payload is single-segment; otherwise the payload is
    /// copied into <paramref name="scratch"/> (typically a <c>stackalloc</c> or pooled buffer) first.
    /// </summary>
    public ReadOnlySpan<byte> GetPayloadSpan(Span<byte> scratch)
    {
        ReadOnlySequence<byte> sequence = Payload;
        if (sequence.IsSingleSegment) return sequence.FirstSpan;

        int length = checked((int)sequence.Length);
        if (scratch.Length < length)
            throw new ArgumentException("Scratch buffer is smaller than the payload.", nameof(scratch));

        sequence.CopyTo(scratch);
        return scratch.Slice(0, length);
    }
}
