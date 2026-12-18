namespace Multiformats.Address.Protocols;

public class WebTransport : MultiaddressProtocol
{
    public WebTransport()
        : base("webtransport", 465, 0)
    {
    }

    public override void Decode(string value)
    {
    }

    public override void Decode(byte[] bytes)
    {
    }

    public override byte[] ToBytes() => EmptyBuffer;
}
