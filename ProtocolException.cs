using System;

namespace ZeroAlloc.Protocol;

/// <summary>Thrown by <see cref="FrameSession"/> when the peer violates the wire protocol. Never thrown on the happy path.</summary>
public sealed class ProtocolException : Exception
{
    public ProtocolException(ParseStatus status) : base(Describe(status)) => Status = status;

    public ParseStatus Status { get; }

    private static string Describe(ParseStatus status) => status switch
    {
        ParseStatus.InvalidMagic => "Invalid frame magic byte.",
        ParseStatus.UnsupportedVersion => "Unsupported protocol version.",
        ParseStatus.PayloadTooLarge => "Frame payload exceeds the configured maximum.",
        ParseStatus.UnexpectedEndOfStream => "Connection closed in the middle of a frame.",
        _ => $"Protocol violation: {status}.",
    };
}
