using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

// Lightweight UDP transport with two channels:
// - UnreliableSequenced: drops stale out-of-order packets (no TCP head-of-line blocking).
// - Reliable: selective ACK bitmask + automatic retransmission until acknowledged.
internal sealed class CoopTransport : IDisposable
{
    private const byte Magic = 0x5A;
    private const int HeaderSize = 10;
    private const float ResendInterval = 0.08f;
    private const float HeartbeatInterval = 1.0f;

    private const byte FlagReliable = 1;
    private const byte FlagAckOnly = 2;

    internal sealed class Peer
    {
        public readonly IPEndPoint EndPoint;
        public ushort NextUnreliableSeq = 1;
        public ushort LastRecvUnreliableSeq;
        public bool HasUnreliableSeq;

        public ushort NextReliableSeq = 1;
        public ushort LastRecvReliableSeq;
        public uint RecvReliableMask;
        public bool HasReliableSeq;
        public bool AckDirty;

        public float LastReceivedAt;
        public float LastSentAt;

        public readonly List<PendingPacket> PendingReliable = new();

        public Peer(IPEndPoint endPoint, float now)
        {
            EndPoint = endPoint;
            LastReceivedAt = now;
            LastSentAt = now;
        }
    }

    internal sealed class PendingPacket
    {
        public ushort Seq;
        public byte[] Frame;
        public float LastSentAt;
    }

    internal readonly struct ReceivedPacket
    {
        public readonly IPEndPoint Sender;
        public readonly byte[] Payload;
        public readonly bool Reliable;

        public ReceivedPacket(IPEndPoint sender, byte[] payload, bool reliable)
        {
            Sender = sender;
            Payload = payload;
            Reliable = reliable;
        }
    }

    private readonly UdpClient udp;
    private readonly Dictionary<IPEndPoint, Peer> peers = new();
    private readonly List<ReceivedPacket> inbox = new();
    private readonly List<IPEndPoint> timedOut = new();
    private readonly Random dropRng = new(1337);

    internal float SimulatedDropRate;
    public int LocalPort => ((IPEndPoint)udp.Client.LocalEndPoint).Port;

    public CoopTransport(int port, bool reuseAddress = true)
    {
        udp = new UdpClient();
        if (reuseAddress)
            udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        udp.Client.ReceiveBufferSize = 256 * 1024;
        udp.Client.SendBufferSize = 256 * 1024;
        udp.Client.Bind(new IPEndPoint(IPAddress.Any, port));
        udp.Client.Blocking = false;
    }

    public Peer GetOrAddPeer(IPEndPoint endPoint, float now)
    {
        if (!peers.TryGetValue(endPoint, out Peer peer))
        {
            peer = new Peer(endPoint, now);
            peers.Add(endPoint, peer);
        }
        return peer;
    }

    public void RemovePeer(IPEndPoint endPoint)
    {
        peers.Remove(endPoint);
    }

    public void SendUnreliable(IPEndPoint target, byte[] payload, float now)
    {
        Peer peer = GetOrAddPeer(target, now);
        ushort seq = peer.NextUnreliableSeq++;
        if (peer.NextUnreliableSeq == 0) peer.NextUnreliableSeq = 1;
        byte[] frame = BuildFrame(0, seq, peer.LastRecvReliableSeq, peer.RecvReliableMask, payload);
        peer.AckDirty = false;
        peer.LastSentAt = now;
        SendRaw(target, frame);
    }

    public void SendReliable(IPEndPoint target, byte[] payload, float now)
    {
        Peer peer = GetOrAddPeer(target, now);
        ushort seq = peer.NextReliableSeq++;
        if (peer.NextReliableSeq == 0) peer.NextReliableSeq = 1;
        byte[] frame = BuildFrame(FlagReliable, seq, peer.LastRecvReliableSeq, peer.RecvReliableMask, payload);
        peer.PendingReliable.Add(new PendingPacket { Seq = seq, Frame = frame, LastSentAt = now });
        peer.AckDirty = false;
        peer.LastSentAt = now;
        SendRaw(target, frame);
    }

    public List<ReceivedPacket> Poll(float now, float timeout, Action<IPEndPoint> onTimeout = null)
    {
        inbox.Clear();
        DrainSocket(now);

        timedOut.Clear();
        foreach (var pair in peers)
        {
            Peer peer = pair.Value;
            if (timeout > 0f && now - peer.LastReceivedAt > timeout)
            {
                timedOut.Add(pair.Key);
                continue;
            }

            // Resend unacknowledged reliable packets
            for (int i = 0; i < peer.PendingReliable.Count; i++)
            {
                PendingPacket pending = peer.PendingReliable[i];
                if (now - pending.LastSentAt < ResendInterval) continue;
                UpdateAckHeader(pending.Frame, peer.LastRecvReliableSeq, peer.RecvReliableMask);
                pending.LastSentAt = now;
                peer.AckDirty = false;
                peer.LastSentAt = now;
                SendRaw(peer.EndPoint, pending.Frame);
            }

            // Send standalone ACK or keepalive if needed
            if (peer.AckDirty || now - peer.LastSentAt >= HeartbeatInterval)
            {
                byte[] ackFrame = BuildFrame(FlagAckOnly, 0, peer.LastRecvReliableSeq, peer.RecvReliableMask, null);
                peer.AckDirty = false;
                peer.LastSentAt = now;
                SendRaw(peer.EndPoint, ackFrame);
            }
        }

        for (int i = 0; i < timedOut.Count; i++)
        {
            IPEndPoint ep = timedOut[i];
            peers.Remove(ep);
            onTimeout?.Invoke(ep);
        }

        return inbox;
    }

    private void DrainSocket(float now)
    {
        while (udp.Available > 0)
        {
            IPEndPoint remote = new(IPAddress.Any, 0);
            byte[] frame;
            try
            {
                frame = udp.Receive(ref remote);
            }
            catch (SocketException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }

            if (frame == null || frame.Length < HeaderSize || frame[0] != Magic) continue;
            byte flags = frame[1];
            ushort seq = ReadUShort(frame, 2);
            ushort ack = ReadUShort(frame, 4);
            uint ackBits = ReadUInt(frame, 6);

            Peer peer = GetOrAddPeer(remote, now);
            peer.LastReceivedAt = now;
            ProcessAcks(peer, ack, ackBits);

            if ((flags & FlagAckOnly) != 0) continue;

            int payloadLen = frame.Length - HeaderSize;
            if (payloadLen <= 0) continue;

            bool reliable = (flags & FlagReliable) != 0;
            if (reliable)
            {
                peer.AckDirty = true;
                if (!AcceptReliableSeq(peer, seq)) continue;
            }
            else
            {
                if (peer.HasUnreliableSeq && !IsNewer(seq, peer.LastRecvUnreliableSeq)) continue;
                peer.HasUnreliableSeq = true;
                peer.LastRecvUnreliableSeq = seq;
            }

            byte[] payload = new byte[payloadLen];
            Buffer.BlockCopy(frame, HeaderSize, payload, 0, payloadLen);
            inbox.Add(new ReceivedPacket(remote, payload, reliable));
        }
    }

    private static void ProcessAcks(Peer peer, ushort ack, uint ackBits)
    {
        if (ack == 0 || peer.PendingReliable.Count == 0) return;
        for (int i = peer.PendingReliable.Count - 1; i >= 0; i--)
        {
            ushort seq = peer.PendingReliable[i].Seq;
            if (IsAcked(seq, ack, ackBits))
                peer.PendingReliable.RemoveAt(i);
        }
    }

    private static bool IsAcked(ushort seq, ushort ack, uint ackBits)
    {
        if (seq == ack) return true;
        int diff = SequenceDiff(ack, seq);
        return diff > 0 && diff <= 32 && (ackBits & (1u << (diff - 1))) != 0;
    }

    private static bool AcceptReliableSeq(Peer peer, ushort seq)
    {
        if (seq == 0) return false;
        if (!peer.HasReliableSeq)
        {
            peer.HasReliableSeq = true;
            peer.LastRecvReliableSeq = seq;
            peer.RecvReliableMask = 0;
            return true;
        }

        if (seq == peer.LastRecvReliableSeq) return false;

        int diff = SequenceDiff(seq, peer.LastRecvReliableSeq);
        if (diff > 0)
        {
            if (diff < 32)
                peer.RecvReliableMask = (peer.RecvReliableMask << diff) | (1u << (diff - 1));
            else if (diff == 32)
                peer.RecvReliableMask = 1u << 31;
            else
                peer.RecvReliableMask = 0;
            peer.LastRecvReliableSeq = seq;
            return true;
        }

        int back = -diff;
        if (back > 32) return false;
        uint bit = 1u << (back - 1);
        if ((peer.RecvReliableMask & bit) != 0) return false;
        peer.RecvReliableMask |= bit;
        return true;
    }

    internal static bool IsNewer(ushort a, ushort b) => SequenceDiff(a, b) > 0;

    private static int SequenceDiff(ushort a, ushort b)
    {
        int diff = a - b;
        if (diff > 32768) diff -= 65536;
        else if (diff < -32768) diff += 65536;
        return diff;
    }

    private static byte[] BuildFrame(byte flags, ushort seq, ushort ack, uint ackBits, byte[] payload)
    {
        int len = HeaderSize + (payload?.Length ?? 0);
        byte[] frame = new byte[len];
        frame[0] = Magic;
        frame[1] = flags;
        WriteUShort(frame, 2, seq);
        WriteUShort(frame, 4, ack);
        WriteUInt(frame, 6, ackBits);
        if (payload != null && payload.Length > 0)
            Buffer.BlockCopy(payload, 0, frame, HeaderSize, payload.Length);
        return frame;
    }

    private static void UpdateAckHeader(byte[] frame, ushort ack, uint ackBits)
    {
        WriteUShort(frame, 4, ack);
        WriteUInt(frame, 6, ackBits);
    }

    private void SendRaw(IPEndPoint target, byte[] frame)
    {
        if (SimulatedDropRate > 0f && dropRng.NextDouble() < SimulatedDropRate) return;
        try
        {
            udp.Send(frame, frame.Length, target);
        }
        catch (SocketException) { }
        catch (ObjectDisposedException) { }
    }

    private static void WriteUShort(byte[] buf, int offset, ushort val)
    {
        buf[offset] = (byte)(val >> 8);
        buf[offset + 1] = (byte)val;
    }

    private static ushort ReadUShort(byte[] buf, int offset) =>
        (ushort)((buf[offset] << 8) | buf[offset + 1]);

    private static void WriteUInt(byte[] buf, int offset, uint val)
    {
        buf[offset] = (byte)(val >> 24);
        buf[offset + 1] = (byte)(val >> 16);
        buf[offset + 2] = (byte)(val >> 8);
        buf[offset + 3] = (byte)val;
    }

    private static uint ReadUInt(byte[] buf, int offset) =>
        ((uint)buf[offset] << 24) | ((uint)buf[offset + 1] << 16) | ((uint)buf[offset + 2] << 8) | buf[offset + 3];

    public void Dispose()
    {
        udp.Dispose();
    }
}

// UDP broadcast discovery so LAN players find hosts without typing an IP.
internal sealed class CoopLanDiscovery : IDisposable
{
    private const byte Magic = 0x5A;
    private const int DefaultDiscoveryPort = 7778;

    private readonly UdpClient udp;
    private readonly bool isHost;
    private readonly int discoveryPort;
    private readonly ushort gamePort;
    private readonly Func<byte> playerCountProvider;
    private readonly byte maxPlayers;

    public CoopDiscoveryInfo? LatestHost { get; private set; }

    public CoopLanDiscovery(bool host, ushort gamePort, byte maxPlayers, Func<byte> playerCountProvider = null,
        int discoveryPort = DefaultDiscoveryPort)
    {
        isHost = host;
        this.gamePort = gamePort;
        this.maxPlayers = maxPlayers;
        this.playerCountProvider = playerCountProvider;
        this.discoveryPort = discoveryPort;

        udp = new UdpClient();
        udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        udp.EnableBroadcast = true;
        udp.Client.Bind(new IPEndPoint(IPAddress.Any, host ? discoveryPort : 0));
        udp.Client.Blocking = false;
    }

    public void SendProbe(IPAddress targetAddress = null)
    {
        if (isHost) return;
        byte[] packet =
        {
            Magic,
            (byte)CoopPacketType.DiscoveryProbe,
            (byte)(CoopSerializer.ProtocolVersion >> 8),
            (byte)CoopSerializer.ProtocolVersion
        };
        try
        {
            udp.Send(packet, packet.Length, new IPEndPoint(targetAddress ?? IPAddress.Broadcast, discoveryPort));
        }
        catch (SocketException) { }
    }

    public void Poll(float now)
    {
        while (udp.Available > 0)
        {
            IPEndPoint sender = new(IPAddress.Any, 0);
            byte[] data;
            try { data = udp.Receive(ref sender); }
            catch (SocketException) { break; }
            catch (ObjectDisposedException) { break; }

            if (data == null || data.Length < 4 || data[0] != Magic) continue;
            var type = (CoopPacketType)data[1];
            ushort version = (ushort)((data[2] << 8) | data[3]);
            if (version != CoopSerializer.ProtocolVersion) continue;

            if (isHost && type == CoopPacketType.DiscoveryProbe)
            {
                byte players = playerCountProvider != null ? playerCountProvider() : (byte)1;
                byte[] reply =
                {
                    Magic,
                    (byte)CoopPacketType.DiscoveryReply,
                    (byte)(CoopSerializer.ProtocolVersion >> 8),
                    (byte)CoopSerializer.ProtocolVersion,
                    (byte)(gamePort >> 8),
                    (byte)gamePort,
                    players,
                    maxPlayers
                };
                try { udp.Send(reply, reply.Length, sender); }
                catch (SocketException) { }
            }
            else if (!isHost && type == CoopPacketType.DiscoveryReply && data.Length >= 8)
            {
                LatestHost = new CoopDiscoveryInfo
                {
                    address = sender.Address.ToString(),
                    port = (ushort)((data[4] << 8) | data[5]),
                    players = data[6],
                    maxPlayers = data[7],
                    seenAt = now
                };
            }
        }
    }

    public void Dispose()
    {
        udp.Dispose();
    }
}
