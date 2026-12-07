using System;

namespace ZeroAlloc.Protocol;

[Flags]
public enum FrameFlags : byte
{
    None = 0,
    /// <summary>Reserved: payload is compressed.</summary>
    Compressed = 1,
    /// <summary>Reserved: last frame of a logical stream.</summary>
    EndOfStream = 2,
}
