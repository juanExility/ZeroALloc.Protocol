namespace ZeroAlloc.Protocol;

/// <summary>Frame type discriminator. Values outside this list are legal on the wire and are passed through to handlers.</summary>
public enum MessageType : byte
{
    Ping = 1,
    Pong = 2,
    Data = 3,
    Error = 4,
}
