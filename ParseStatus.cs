namespace ZeroAlloc.Protocol;

/// <summary>
/// Result of a parse attempt. A status code (rather than an exception) keeps the hot path allocation-free
/// and cheap even when the peer misbehaves.
/// </summary>
public enum ParseStatus
{
    Ok = 0,
    NeedMoreData,
    InvalidMagic,
    UnsupportedVersion,
    PayloadTooLarge,
    /// <summary>Never returned by the parser; raised by <see cref="FrameSession"/> when the peer closes mid-frame.</summary>
    UnexpectedEndOfStream,
}
