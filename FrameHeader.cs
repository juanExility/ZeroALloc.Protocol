using System;
using System.Buffers.Binary;

namespace ZeroAlloc.Protocol;

/// <summary>
/// Fixed 12-byte frame header (all multi-byte integers big-endian):
/// <code>
///  0       1        2       3       4..7             8..11
/// +-------+--------+-------+-------+----------------+----------------+
/// | magic | version| type  | flags | correlation id | payload length |
/// +-------+--------+-------+-------+----------------+----------------+
/// </code>
/// </summary>
public readonly struct FrameHeader
{
    public const int Size = 12;
    public const byte Magic = 0x5A; // 'Z'
    public const byte CurrentVersion = 1;

    public FrameHeader(MessageType type, FrameFlags flags, uint correlationId, int payloadLength)
        : this(CurrentVersion, type, flags, correlationId, payloadLength)
    {
    }

    private FrameHeader(byte version, MessageType type, FrameFlags flags, uint correlationId, int payloadLength)
    {
        Version = version;
        Type = type;
        Flags = flags;
        CorrelationId = correlationId;
        PayloadLength = payloadLength;
    }

    public byte Version { get; }
    public MessageType Type { get; }
    public FrameFlags Flags { get; }
    public uint CorrelationId { get; }
    public int PayloadLength { get; }

    /// <summary>Validates and decodes a header from <paramref name="source"/>.</summary>
    public static ParseStatus TryRead(ReadOnlySpan<byte> source, int maxPayloadLength, out FrameHeader header)
    {
        header = default;
        if (source.Length < Size) return ParseStatus.NeedMoreData;
        if (source[0] != Magic) return ParseStatus.InvalidMagic;

        byte version = source[1];
        if (version != CurrentVersion) return ParseStatus.UnsupportedVersion;

        uint length = BinaryPrimitives.ReadUInt32BigEndian(source.Slice(8));
        if (length > (uint)maxPayloadLength) return ParseStatus.PayloadTooLarge;

        header = new FrameHeader(
            version,
            (MessageType)source[2],
            (FrameFlags)source[3],
            BinaryPrimitives.ReadUInt32BigEndian(source.Slice(4)),
            (int)length);
        return ParseStatus.Ok;
    }

    public void WriteTo(Span<byte> destination)
    {
        destination[0] = Magic;
        destination[1] = Version;
        destination[2] = (byte)Type;
        destination[3] = (byte)Flags;
        BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(4), CorrelationId);
        BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(8), (uint)PayloadLength);
    }
}
