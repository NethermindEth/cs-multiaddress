using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using BinaryEncoding;
using Multiformats.Address.Protocols;
using Multiformats.Hash;
using Xunit;

namespace Multiformats.Address.Tests;

public class EncodingCompatibilityTests
{
    private const string PeerId = "12D3KooW9tJMax94Lrqw7Y5Qw36viGQAS2gTEPQ5Wg1vTk7xPfQs";
    private const string LegacyPeerId = "QmcgpsyWgH8Y8ajJz1Cu72KnS5uo2Aa2LpzU7kinSupNKC";
    private const string Certhash1 = "uEiABAgMEBQYHCAkKCwwNDg8QERITFBUWFxgZGhscHR4fIA";
    private const string Certhash2 = "uEiAhIiMkJSYnKCkqKywtLi8wMTIzNDU2Nzg5Ojs8PT4_QA";

    public static IEnumerable<object[]> Vectors()
    {
        string[] vectors =
        {
            "/ip4/1.2.3.4",
            "/ip4/0.0.0.0",
            "/ip6/::1",
            "/ip6/2601:9:4f81:9700:803e:ca65:66e8:c21",
            "/onion/timaq4ygg2iegci7:1234",
            "/onion/timaq4ygg2iegci7:80/http",
            "/udp/0",
            "/tcp/0",
            "/sctp/0",
            "/dccp/1234",
            "/udp/65535",
            "/tcp/65535",
            $"/p2p/{LegacyPeerId}",
            $"/p2p/{PeerId}",
            "/udp/1234/sctp/1234",
            "/udp/1234/udt",
            "/udp/1234/utp",
            "/tcp/1234/http",
            "/tcp/1234/https",
            $"/p2p/{LegacyPeerId}/tcp/1234",
            "/ip4/127.0.0.1/udp/1234",
            "/ip4/127.0.0.1/tcp/1234",
            $"/ip4/127.0.0.1/tcp/4001/p2p/{PeerId}",
            $"/ip6/2001:db8::1/udp/4001/quic-v1/p2p/{PeerId}",
            $"/ip4/127.0.0.1/udp/4001/quic/p2p/{LegacyPeerId}",
            "/unix/a/b/c/d/e",
            "/unix/stdio",
            "/ip4/1.2.3.4/tcp/80/unix/a/b/c/d/e/f",
            "/dns/www.google.com",
            "/dns4/www.google.com",
            "/dns6/www.google.com",
            "/dnsaddr/bootstrap.libp2p.io",
            $"/p2p-circuit/p2p/{LegacyPeerId}",
            $"/ip4/1.2.3.4/tcp/4001/p2p/{PeerId}/p2p-circuit/p2p/{LegacyPeerId}",
            "/p2p-webrtc-star/dns/www.google.com",
            "/p2p-webrtc-direct/dns/www.google.com",
            "/p2p-websocket-star/dns/www.google.com",
            "/quic/dns/www.google.com",
            "/ws/dns/www.google.com",
            "/wss/dns/www.google.com",
            "/dns4/example.com/tcp/443/wss",
            "/http/dns/www.google.com",
            "/https/dns/www.google.com",
            "/ip4/127.0.0.1/udp/1234/webrtc",
            $"/ip4/127.0.0.1/udp/1234/webrtc-direct/certhash/{Certhash1}",
            $"/ip4/127.0.0.1/udp/1234/quic-v1/webtransport/certhash/{Certhash1}/certhash/{Certhash2}",
        };

        return vectors.Select(v => new object[] { v });
    }

    private static byte[] LegacyToBytes(Multiaddress address) => address.Protocols.SelectMany(LegacyEncodeProtocol).ToArray();

    private static IEnumerable<byte> LegacyEncodeProtocol(MultiaddressProtocol p)
    {
        byte[] code = Binary.Varint.GetBytes((ulong)p.Code);

        if (p.Size == 0)
            return code;

        byte[] bytes = p.ToBytes();

        if (p.Size > 0)
            return code.Concat(bytes);

        byte[] prefix = Binary.Varint.GetBytes((ulong)bytes.Length);

        return code.Concat(prefix).Concat(bytes);
    }

    private static int LegacyCompare(Multiaddress a, Multiaddress b) =>
        b is not null ? LegacyToBytes(a).AsSpan().SequenceCompareTo(LegacyToBytes(b).AsSpan()) : 1;

    [Theory]
    [MemberData(nameof(Vectors))]
    public void ToBytes_MatchesLegacyAndRoundTrips(string vector)
    {
        Multiaddress decoded = Multiaddress.Decode(vector);
        byte[] bytes = decoded.ToBytes();

        Assert.Equal(LegacyToBytes(decoded), bytes);

        Multiaddress fromBytes = Multiaddress.Decode(bytes);
        Assert.Equal(bytes, fromBytes.ToBytes());
        Assert.True(decoded.Equals(fromBytes));
        Assert.Equal(0, decoded.CompareTo(fromBytes));
    }

    // Bytes from go-multiaddr v0.16.1.
    [Theory]
    [InlineData("/udp/0", "91020000")]
    [InlineData("/udp/65535", "9102ffff")]
    [InlineData("/ip4/127.0.0.1/udp/1234", "047f000001910204d2")]
    [InlineData("/ip4/127.0.0.1/udp/1234/ip4/127.0.0.1/tcp/4321", "047f000001910204d2047f0000010610e1")]
    [InlineData("/ip4/127.0.0.1/udp/4001/quic-v1", "047f00000191020fa1cd03")]
    [InlineData($"/ip6/2001:db8::1/udp/4001/quic-v1/p2p/{PeerId}", "2920010db800000000000000000000000191020fa1cd03a503260024080112200102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f20")]
    [InlineData("/ip4/127.0.0.1/udp/1234/webrtc", "047f000001910204d29902")]
    [InlineData($"/ip4/127.0.0.1/udp/1234/webrtc-direct/certhash/{Certhash1}", "047f000001910204d29802d2032212200102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f20")]
    [InlineData("/quic-v1/webtransport", "cd03d103")]
    [InlineData($"/quic-v1/webtransport/certhash/{Certhash1}", "cd03d103d2032212200102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f20")]
    [InlineData($"/quic-v1/webtransport/certhash/{Certhash1}/certhash/{Certhash2}", "cd03d103d2032212200102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f20d2032212202122232425262728292a2b2c2d2e2f303132333435363738393a3b3c3d3e3f40")]
    [InlineData($"/quic-v1/webtransport/certhash/{Certhash1}/certhash/{Certhash2}/p2p/{PeerId}", "cd03d103d2032212200102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f20d2032212202122232425262728292a2b2c2d2e2f303132333435363738393a3b3c3d3e3f40a503260024080112200102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f20")]
    [InlineData("/ip4/127.0.0.1/udp/1234/quic-v1/webtransport", "047f000001910204d2cd03d103")]
    [InlineData($"/ip4/127.0.0.1/udp/1234/quic-v1/webtransport/certhash/{Certhash1}/certhash/{Certhash2}", "047f000001910204d2cd03d103d2032212200102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f20d2032212202122232425262728292a2b2c2d2e2f303132333435363738393a3b3c3d3e3f40")]
    [InlineData($"/ip4/127.0.0.1/udp/1234/quic-v1/webtransport/certhash/{Certhash1}/certhash/{Certhash2}/p2p/{PeerId}", "047f000001910204d2cd03d103d2032212200102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f20d2032212202122232425262728292a2b2c2d2e2f303132333435363738393a3b3c3d3e3f40a503260024080112200102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f20")]
    public void Encoding_MatchesGoMultiaddr(string address, string hex)
    {
        byte[] bytes = Convert.FromHexString(hex);

        Assert.Equal(bytes, Multiaddress.Decode(address).ToBytes());
        Assert.Equal(address, Multiaddress.Decode(bytes).ToString());
    }

    [Fact]
    public void CompareTo_MatchesLegacyForAllPairs()
    {
        List<Multiaddress> addresses = Vectors().Select(v => Multiaddress.Decode((string)v[0])).ToList();
        addresses.Add(new Multiaddress());
        addresses.Add(new Multiaddress().Add<IP4>("1.2.3.4").Add<TCP>(1));
        addresses.Add(new Multiaddress().Add<IP4>("1.2.3.4").Add<TCP>(256));

        foreach (Multiaddress a in addresses)
        {
            Assert.Equal(1, a.CompareTo(null));
            foreach (Multiaddress b in addresses)
            {
                Assert.Equal(Math.Sign(LegacyCompare(a, b)), Math.Sign(a.CompareTo(b)));
                Assert.Equal(LegacyCompare(a, b) == 0, a.Equals(b));
            }
        }
    }

    [Fact]
    public void ToBytes_Empty_ReturnsEmpty()
    {
        Assert.Empty(new Multiaddress().ToBytes());
    }

    [Fact]
    public void ToBytes_LongAddress_MatchesLegacy()
    {
        Multiaddress address = new Multiaddress();
        for (int i = 0; i < 20; i++)
            address.Add<DNS>(new string('a', 40 + i)).Add<TCP>(i).Add<P2P>(PeerId);

        Assert.Equal(LegacyToBytes(address), address.ToBytes());
        Assert.Equal(0, address.CompareTo(Multiaddress.Decode(address.ToBytes())));
    }

    [Fact]
    public void Decode_SkipsUnknownCodes()
    {
        byte[] ip4 = Multiaddress.Decode("/ip4/1.2.3.4").ToBytes();
        byte[] bytes = new byte[] { 0x01 }.Concat(ip4).ToArray();

        Multiaddress decoded = Multiaddress.Decode(bytes);

        Assert.Equal("/ip4/1.2.3.4", decoded.ToString());
    }

    // Bytes from go-multiaddr v0.16.1.
    [Theory]
    [InlineData(LegacyPeerId, "a202a503221220d52ebb89d85b02a284948203a62ff28389c57c9f42beec4ec20db76a68911c0b")]
    [InlineData(PeerId, "a202a503260024080112200102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f20")]
    public void Decode_NormalizesIpfsToP2P(string peerId, string hex)
    {
        Multiaddress decoded = Multiaddress.Decode($"/p2p-circuit/ipfs/{peerId}");
        string canonical = $"/p2p-circuit/p2p/{peerId}";
        byte[] bytes = Convert.FromHexString(hex);

        Assert.Equal(canonical, decoded.ToString());
        Assert.Equal(bytes, decoded.ToBytes());
        Assert.Equal(bytes, Multiaddress.Decode(canonical).ToBytes());
        Assert.Equal(canonical, Multiaddress.Decode(bytes).ToString());
    }

    [Fact]
    public void Decode_ReadsLegacyUdpCode()
    {
        Multiaddress decoded = Multiaddress.Decode(Convert.FromHexString("047f0000011104d2"));

        Assert.Equal("/ip4/127.0.0.1/udp/1234", decoded.ToString());
        Assert.Equal(Convert.FromHexString("047f000001910204d2"), decoded.ToBytes());
    }

    [Fact]
    public void Get_And_Has_KeepSemantics()
    {
        Multiaddress address = Multiaddress.Decode($"/ip4/1.2.3.4/tcp/80/p2p/{PeerId}");

        Assert.True(address.Has<TCP>());
        Assert.False(address.Has<UDP>());
        Assert.True(address.Has<IP>());
        Assert.Equal(80, address.Get<TCP>().Port);
        Assert.Null(address.Get<UDP>());
        Assert.Equal(IPAddress.Parse("1.2.3.4"), address.Get<IP>().Address);
        Assert.Equal(Multihash.FromB58String(PeerId), (Multihash)address.Get<P2P>().Value);

        Multiaddress twoPorts = Multiaddress.Decode("/tcp/1/tcp/2");
        Assert.Throws<InvalidOperationException>(() => twoPorts.Get<TCP>());
    }
}
