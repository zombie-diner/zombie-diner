using System;
using System.Collections.Generic;
using System.Net;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine;

public sealed class CoopTests
{
    [Test]
    public void ClientState_BinaryRoundTrip_PreservesFieldsAndClampsValidValues()
    {
        var input = new CoopClientState
        {
            position = new Vector3(12.5f, 0.5f, -8.25f),
            rotation = Quaternion.Euler(0f, 135f, 0f),
            aim = new Vector3(0.6f, 0f, 0.8f),
            aimDistance = 7.4f,
            moveSpeed = 5.2f,
            fire = true,
            action = false,
            dashing = true,
            interactSeq = 42
        };

        byte[] bytes = CoopSerializer.WriteClientState(input);
        Assert.Less(bytes.Length, 64, "ClientState binary packet should be compact.");
        Assert.IsTrue(CoopSerializer.TryReadClientState(bytes, out CoopClientState output));

        Assert.AreEqual(input.position.x, output.position.x, 0.0001f);
        Assert.AreEqual(input.position.y, output.position.y, 0.0001f);
        Assert.AreEqual(input.position.z, output.position.z, 0.0001f);
        Assert.Less(Quaternion.Angle(input.rotation, output.rotation), 0.01f);
        Assert.AreEqual(input.aim.normalized.x, output.aim.x, 0.0001f);
        Assert.AreEqual(input.aim.normalized.z, output.aim.z, 0.0001f);
        Assert.AreEqual(input.aimDistance, output.aimDistance, 0.0001f);
        Assert.AreEqual(input.moveSpeed, output.moveSpeed, 0.0001f);
        Assert.IsTrue(output.fire);
        Assert.IsFalse(output.action);
        Assert.IsTrue(output.dashing);
        Assert.AreEqual(42, output.interactSeq);
    }

    [Test]
    public void ClientState_RejectsNaNAndTruncatedPackets()
    {
        var bad = new CoopClientState
        {
            position = new Vector3(float.NaN, 0f, 0f),
            rotation = Quaternion.identity,
            aim = Vector3.forward
        };
        byte[] bytes = CoopSerializer.WriteClientState(bad);
        Assert.IsFalse(CoopSerializer.TryReadClientState(bytes, out _));
        Assert.IsFalse(CoopSerializer.TryReadClientState(new byte[] { (byte)CoopPacketType.ClientState, 1, 2 }, out _));
    }

    [Test]
    public void WorldSnapshot_BinaryRoundTrip_PreservesKeyframeAndEntities()
    {
        var snapshot = new CoopWorldSnapshot
        {
            tick = 99,
            isKeyframe = true,
            playerSlot = 2,
            players = 3,
            started = true,
            wave = 4,
            state = GameState.Wave,
            cash = 250,
            served = 11,
            failed = 1,
            coming = 2,
            remaining = 0f,
            localHealth = 75.5f,
            reason = "",
            weapon = "Shotgun | 4 / 6",
            orders = new[]
            {
                new CoopOrder { id = 7, recipe = 2, remaining = 18.5f }
            },
            removedIds = new[] { 15, 22 },
            entities = new[]
            {
                new CoopEntityState
                {
                    id = 5,
                    prefab = -2,
                    slot = 2,
                    pistol = false,
                    held = false,
                    health = 75.5f,
                    position = new Vector3(3f, 0f, -4f),
                    rotation = Quaternion.Euler(0f, 90f, 0f),
                    aim = Quaternion.Euler(0f, 45f, 0f),
                    speed = 4.5f,
                    animation = new[]
                    {
                        new CoopAnimation { state = 12345, time = 0.5f, weight = 1f }
                    },
                    bars = Array.Empty<CoopProgress>()
                }
            },
            bars = new[]
            {
                new CoopProgress { index = 1, amount = 0.6f, color = new Color32(255, 128, 0, 255) }
            }
        };

        byte[] bytes = CoopSerializer.WriteSnapshot(snapshot);
        Assert.IsTrue(CoopSerializer.TryReadSnapshot(bytes, out CoopWorldSnapshot decoded));

        Assert.AreEqual(99u, decoded.tick);
        Assert.IsTrue(decoded.isKeyframe);
        Assert.AreEqual(2, decoded.playerSlot);
        Assert.AreEqual(3, decoded.players);
        Assert.IsTrue(decoded.started);
        Assert.AreEqual(4, decoded.wave);
        Assert.AreEqual(GameState.Wave, decoded.state);
        Assert.AreEqual(250, decoded.cash);
        Assert.AreEqual(11, decoded.served);
        Assert.AreEqual(1, decoded.failed);
        Assert.AreEqual(2, decoded.coming);
        Assert.AreEqual(75.5f, decoded.localHealth, 0.01f);
        Assert.AreEqual("Shotgun | 4 / 6", decoded.weapon);
        Assert.AreEqual(1, decoded.orders.Length);
        Assert.AreEqual(7, decoded.orders[0].id);
        Assert.AreEqual(2, decoded.orders[0].recipe);
        Assert.AreEqual(2, decoded.removedIds.Length);
        Assert.AreEqual(22, decoded.removedIds[1]);
        Assert.AreEqual(1, decoded.entities.Length);
        Assert.AreEqual(5, decoded.entities[0].id);
        Assert.AreEqual(12345, decoded.entities[0].animation[0].state);
        Assert.AreEqual(1, decoded.bars.Length);
        Assert.AreEqual(1, decoded.bars[0].index);
        Assert.AreEqual(0.6f, decoded.bars[0].amount, 0.01f);
    }

    [Test]
    public void FxEvent_ShotFiredWithMultiplePellets_RoundTrips()
    {
        var fx = new CoopFxEvent
        {
            type = CoopFxType.ShotFired,
            entityId = 10,
            flags = 1 | 2,
            starts = new[] { Vector3.zero, Vector3.one },
            ends = new[] { new Vector3(5f, 0f, 0f), new Vector3(5f, 0f, 2f) }
        };

        byte[] bytes = CoopSerializer.WriteFxEvent(fx);
        Assert.IsTrue(CoopSerializer.TryReadFxEvent(bytes, out CoopFxEvent decoded));
        Assert.AreEqual(CoopFxType.ShotFired, decoded.type);
        Assert.AreEqual(10, decoded.entityId);
        Assert.AreEqual(3, decoded.flags);
        Assert.AreEqual(2, decoded.starts.Length);
        Assert.AreEqual(new Vector3(5f, 0f, 2f), decoded.ends[1]);
    }

    [Test]
    public void EntityState_DeltaDetection_IgnoresSubMillimeterJitterAndCatchesChanges()
    {
        var a = new CoopEntityState
        {
            id = 1, prefab = 0, slot = -1,
            position = new Vector3(1f, 0f, 2f),
            rotation = Quaternion.identity,
            bars = Array.Empty<CoopProgress>()
        };
        var jitter = new CoopEntityState
        {
            id = 1, prefab = 0, slot = -1,
            position = new Vector3(1.001f, 0f, 2.001f),
            rotation = Quaternion.Euler(0f, 0.1f, 0f),
            bars = Array.Empty<CoopProgress>()
        };
        var moved = new CoopEntityState
        {
            id = 1, prefab = 0, slot = -1,
            position = new Vector3(1.1f, 0f, 2f),
            rotation = Quaternion.identity,
            bars = Array.Empty<CoopProgress>()
        };

        Assert.IsFalse(jitter.SignificantlyDiffersFrom(a));
        Assert.IsTrue(moved.SignificantlyDiffersFrom(a));
    }

    [Test]
    public void UdpTransport_ReliableChannel_DeliversAllUnder30PercentPacketLoss()
    {
        using var host = new CoopTransport(0);
        using var client = new CoopTransport(0);
        host.SimulatedDropRate = 0.30f;
        client.SimulatedDropRate = 0.30f;

        var hostEp = new IPEndPoint(IPAddress.Loopback, host.LocalPort);
        const int totalMessages = 25;
        var receivedIds = new HashSet<int>();
        float now = 0f;

        for (int i = 0; i < totalMessages; i++)
            client.SendReliable(hostEp, new byte[] { (byte)CoopPacketType.FxEvent, (byte)i }, now);

        for (int step = 0; step < 80 && receivedIds.Count < totalMessages; step++)
        {
            now += 0.05f;
            var hostPackets = host.Poll(now, 10f);
            foreach (var p in hostPackets)
            {
                Assert.IsTrue(p.Reliable);
                bool added = receivedIds.Add(p.Payload[1]);
                Assert.IsTrue(added, $"Duplicate reliable packet {p.Payload[1]} was delivered!");
            }
            client.Poll(now, 10f);
            Thread.Sleep(2);
        }

        Assert.AreEqual(totalMessages, receivedIds.Count, "All reliable packets should eventually arrive despite 30% loss.");
    }

    [Test]
    public void UdpTransport_TimeoutCallbackFires_WhenPeerGoesSilent()
    {
        using var host = new CoopTransport(0);
        using var client = new CoopTransport(0);
        var hostEp = new IPEndPoint(IPAddress.Loopback, host.LocalPort);

        client.SendUnreliable(hostEp, new byte[] { (byte)CoopPacketType.Ping }, 0f);
        Thread.Sleep(5);

        var packets = host.Poll(0.1f, 2f);
        Assert.AreEqual(1, packets.Count);

        bool timedOut = false;
        host.Poll(3.0f, 2f, _ => timedOut = true);
        Assert.IsTrue(timedOut, "Host should time out silent peer after timeout threshold.");
    }

    [Test]
    public void LanDiscovery_ClientFindsHostOnLoopback()
    {
        const int testDiscoveryPort = 17778;
        using var hostDiscovery = new CoopLanDiscovery(host: true, gamePort: 7777, maxPlayers: 4,
            playerCountProvider: () => 2, discoveryPort: testDiscoveryPort);
        using var clientDiscovery = new CoopLanDiscovery(host: false, gamePort: 7777, maxPlayers: 4,
            discoveryPort: testDiscoveryPort);

        clientDiscovery.SendProbe(IPAddress.Loopback);
        for (int i = 0; i < 10 && !clientDiscovery.LatestHost.HasValue; i++)
        {
            hostDiscovery.Poll(i * 0.05f);
            clientDiscovery.Poll(i * 0.05f);
            Thread.Sleep(5);
        }

        Assert.IsTrue(clientDiscovery.LatestHost.HasValue, "Client should discover host over UDP.");
        CoopDiscoveryInfo info = clientDiscovery.LatestHost.Value;
        Assert.AreEqual(7777, info.port);
        Assert.AreEqual(2, info.players);
        Assert.AreEqual(4, info.maxPlayers);
    }

    [Test]
    public void GameplayScripts_HaveNoCoopPlayerFieldCoupling()
    {
        Type[] playerScripts =
        {
            typeof(PlayerMovement),
            typeof(PlayerAiming),
            typeof(PlayerShooting),
            typeof(PlayerInteractor),
            typeof(Health)
        };

        foreach (Type script in playerScripts)
        {
            foreach (FieldInfo field in script.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                Assert.AreNotEqual(typeof(CoopPlayer), field.FieldType,
                    $"{script.Name}.{field.Name} should not directly reference CoopPlayer.");
            }
        }
    }
}
