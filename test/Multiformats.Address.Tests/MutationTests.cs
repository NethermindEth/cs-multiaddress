using Multiformats.Address.Protocols;
using Xunit;

namespace Multiformats.Address.Tests;

public class MutationTests
{
    [Fact]
    public void TestReplacement()
    {
        var m = Multiaddress.Decode("/ip4/127.0.0.1/udp/1234");
        Assert.Equal("/ip4/0.0.0.0/udp/1234", m.ReplaceOrAdd<IP4>("0.0.0.0"));
        Assert.Equal("/ip4/0.0.0.0/udp/5678", m.ReplaceOrAdd<UDP>(5678));
        Assert.Equal("/ip4/0.0.0.0/udp/5678/p2p/QmcgpsyWgH8Y8ajJz1Cu72KnS5uo2Aa2LpzU7kinSupNKC", m.ReplaceOrAdd<P2P>("QmcgpsyWgH8Y8ajJz1Cu72KnS5uo2Aa2LpzU7kinSupNKC"));
    }

    [Fact]
    public void TestValuelessProtocolReplacement()
    {
        var m = Multiaddress.Decode("/ip4/127.0.0.1/udp/1234/quic-v1");
        Assert.Equal("/ip4/127.0.0.1/udp/1234/webrtc", m.Replace<QUICv1, Webrtc>(null));
        Assert.Equal("/ip4/127.0.0.1/udp/1234/webrtc", m.ReplaceOrAdd<Webrtc>(null));
        Assert.Equal(2, m.Remove<Webrtc>());
        Assert.Equal("/ip4/127.0.0.1/udp/1234", m);
    }

    [Fact]
    public void TestWebTransportRemoval()
    {
        var m = Multiaddress.Decode("/ip4/127.0.0.1/udp/1234/quic-v1/webtransport");
        Assert.Equal(3, m.Remove<WebTransport>());
        Assert.Equal("/ip4/127.0.0.1/udp/1234/quic-v1", m);
    }

    [Fact]
    public void TestWebTransportReplacement()
    {
        var m = Multiaddress.Decode("/ip4/127.0.0.1/udp/1234/quic-v1/webtransport");
        Assert.Equal("/ip4/127.0.0.1/udp/5678/quic-v1/webtransport", m.ReplaceOrAdd<UDP>(5678));
        Assert.Equal("/ip4/127.0.0.1/udp/5678/quic-v1/webrtc-direct", m.Replace<WebTransport, WebrtcDirect>(null));
    }

    [Theory]
    [InlineData("/ip4/127.0.0.1/udp/1234/quic-v1", "/quic-v1", "/ip4/127.0.0.1/udp/1234")]
    [InlineData("/ip4/127.0.0.1/udp/1234/webrtc", "/webrtc", "/ip4/127.0.0.1/udp/1234")]
    [InlineData("/ip4/127.0.0.1/udp/1234/webrtc-direct", "/webrtc-direct", "/ip4/127.0.0.1/udp/1234")]
    [InlineData("/ip4/127.0.0.1/udp/1234/quic-v1/webtransport", "/webtransport", "/ip4/127.0.0.1/udp/1234/quic-v1")]
    public void TestValuelessProtocolDecapsulation(string address, string suffix, string expected)
    {
        Assert.Equal(expected, Multiaddress.Decode(address).Decapsulate(suffix));
    }

    [Fact]
    public void TestProtocolNotEqualToNull()
    {
        Assert.False(new QUICv1().Equals(null));
    }
}
