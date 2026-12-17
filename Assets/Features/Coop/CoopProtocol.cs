using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;

[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]

internal enum CoopPacketType : byte
{
    Connect = 1,
    Accept = 2,
    Reject = 3,
    Disconnect = 4,
    Ping = 5,
    ClientState = 10,
    WorldSnapshot = 11,
    FxEvent = 12,
    DiscoveryProbe = 20,
    DiscoveryReply = 21
}

internal enum CoopFxType : byte
{
    ShotFired = 1,
    GrenadeExploded = 2,
    PlayerDamaged = 3,
    GunBroken = 4
}

internal struct CoopClientState
{
    public Vector3 position;
    public Quaternion rotation;
    public Vector3 aim;
    public float aimDistance;
    public float moveSpeed;
    public bool fire;
    public bool action;
    public bool dashing;
    public ushort interactSeq;
}

internal struct CoopOrder
{
    public int id;
    public byte recipe;
    public float remaining;
}

internal struct CoopProgress
{
    public byte index;
    public float amount;
    public Color32 color;

    public static CoopProgress Capture(byte index, StationProgressBar bar) =>
        new() { index = index, amount = bar.Progress, color = bar.BarColor };

    public void Apply(StationProgressBar bar)
    {
        bar.SetProgress(amount);
        bar.SetColor(color);
    }

    public bool ApproximatelyEquals(in CoopProgress other) =>
        index == other.index
        && Mathf.Abs(amount - other.amount) < 0.005f
        && color.r == other.color.r && color.g == other.color.g
        && color.b == other.color.b && color.a == other.color.a;
}

internal struct CoopAnimation
{
    public int state;
    public float time;
    public float weight;
}

internal sealed class CoopEntityState
{
    public int id;
    public short prefab;
    public sbyte slot;
    public bool pistol;
    public bool cooked;
    public bool burnt;
    public bool held;
    public float health;
    public float cooking;
    public float burning;
    public float speed;
    public Vector3 position;
    public Quaternion rotation;
    public Quaternion aim;
    public CoopAnimation[] animation;
    public CoopProgress[] bars;

    public bool SignificantlyDiffersFrom(CoopEntityState other)
    {
        if (other == null) return true;
        if (prefab != other.prefab || slot != other.slot || pistol != other.pistol
            || cooked != other.cooked || burnt != other.burnt || held != other.held) return true;
        if ((position - other.position).sqrMagnitude > 0.000025f) return true; // > 5mm
        if (Quaternion.Angle(rotation, other.rotation) > 0.5f) return true;
        if (slot >= 0 && Quaternion.Angle(aim, other.aim) > 0.5f) return true;
        if (Mathf.Abs(health - other.health) > 0.01f) return true;
        if (Mathf.Abs(cooking - other.cooking) > 0.005f || Mathf.Abs(burning - other.burning) > 0.005f) return true;
        if (Mathf.Abs(speed - other.speed) > 0.05f) return true;

        int animLen = animation?.Length ?? 0;
        int otherAnimLen = other.animation?.Length ?? 0;
        if (animLen != otherAnimLen) return true;
        for (int i = 0; i < animLen; i++)
        {
            if (animation[i].state != other.animation[i].state) return true;
            if (Mathf.Abs(animation[i].weight - other.animation[i].weight) > 0.02f) return true;
            if (Mathf.Abs(animation[i].time - other.animation[i].time) > 0.02f) return true;
        }

        int barLen = bars?.Length ?? 0;
        int otherBarLen = other.bars?.Length ?? 0;
        if (barLen != otherBarLen) return true;
        for (int i = 0; i < barLen; i++)
        {
            if (!bars[i].ApproximatelyEquals(other.bars[i])) return true;
        }

        return false;
    }
}

internal sealed class CoopWorldSnapshot
{
    public uint tick;
    public bool isKeyframe;
    public byte playerSlot;
    public byte players;
    public bool started;
    public byte wave;
    public GameState state;
    public int cash;
    public ushort served;
    public ushort failed;
    public ushort coming;
    public float remaining;
    public float localHealth;
    public string reason;
    public string weapon;
    public CoopOrder[] orders;
    public int[] removedIds;
    public CoopEntityState[] entities;
    public CoopProgress[] bars;
}

internal struct CoopFxEvent
{
    public CoopFxType type;
    public int entityId;
    public byte playerSlot;
    public byte flags; // ShotFired: bit0=isGrenade, bit1=hit, bit2=kill; PlayerDamaged: bit0=isDeath, bit1=isHeavy
    public Vector3 position;
    public Vector3[] starts;
    public Vector3[] ends;
}

internal struct CoopDiscoveryInfo
{
    public string address;
    public ushort port;
    public byte players;
    public byte maxPlayers;
    public float seenAt;
}

internal static class CoopSerializer
{
    public const ushort ProtocolVersion = 3;

    public static byte[] WriteClientState(in CoopClientState state)
    {
        using var ms = new MemoryStream(64);
        using var w = new BinaryWriter(ms, Encoding.UTF8);
        w.Write((byte)CoopPacketType.ClientState);
        WriteVector3(w, state.position);
        WriteQuaternion(w, state.rotation);
        WriteVector3(w, state.aim);
        w.Write(state.aimDistance);
        w.Write(state.moveSpeed);
        byte buttons = 0;
        if (state.fire) buttons |= 1;
        if (state.action) buttons |= 2;
        if (state.dashing) buttons |= 4;
        w.Write(buttons);
        w.Write(state.interactSeq);
        return ms.ToArray();
    }

    public static bool TryReadClientState(byte[] data, out CoopClientState state)
    {
        state = default;
        if (data == null || data.Length < 1) return false;
        try
        {
            using var ms = new MemoryStream(data, false);
            using var r = new BinaryReader(ms, Encoding.UTF8);
            if ((CoopPacketType)r.ReadByte() != CoopPacketType.ClientState) return false;
            state.position = ReadVector3(r);
            state.rotation = ReadQuaternion(r);
            state.aim = ReadVector3(r);
            state.aimDistance = r.ReadSingle();
            state.moveSpeed = r.ReadSingle();
            byte buttons = r.ReadByte();
            state.fire = (buttons & 1) != 0;
            state.action = (buttons & 2) != 0;
            state.dashing = (buttons & 4) != 0;
            state.interactSeq = r.ReadUInt16();

            if (!IsFinite(state.position) || !IsFinite(state.rotation) || !IsFinite(state.aim)
                || !float.IsFinite(state.aimDistance) || !float.IsFinite(state.moveSpeed))
                return false;

            state.aim = new Vector3(state.aim.x, 0f, state.aim.z);
            state.aim = state.aim.sqrMagnitude > 0.0001f ? state.aim.normalized : Vector3.forward;
            state.aimDistance = Mathf.Clamp(state.aimDistance, -1f, 100f);
            state.moveSpeed = Mathf.Clamp(state.moveSpeed, 0f, 30f);
            return true;
        }
        catch (EndOfStreamException)
        {
            return false;
        }
    }

    public static byte[] WriteSnapshot(CoopWorldSnapshot s)
    {
        using var ms = new MemoryStream(1024);
        using var w = new BinaryWriter(ms, Encoding.UTF8);
        w.Write((byte)CoopPacketType.WorldSnapshot);
        w.Write(s.tick);
        byte headerFlags = 0;
        if (s.isKeyframe) headerFlags |= 1;
        if (s.started) headerFlags |= 2;
        w.Write(headerFlags);
        w.Write(s.playerSlot);
        w.Write(s.players);
        w.Write(s.wave);
        w.Write((byte)s.state);
        w.Write(s.cash);
        w.Write(s.served);
        w.Write(s.failed);
        w.Write(s.coming);
        w.Write(s.remaining);
        w.Write(s.localHealth);
        w.Write(s.reason ?? "");
        w.Write(s.weapon ?? "");

        int orderCount = s.orders?.Length ?? 0;
        w.Write((byte)orderCount);
        for (int i = 0; i < orderCount; i++)
        {
            w.Write(s.orders[i].id);
            w.Write(s.orders[i].recipe);
            w.Write(s.orders[i].remaining);
        }

        int removedCount = s.removedIds?.Length ?? 0;
        w.Write((ushort)removedCount);
        for (int i = 0; i < removedCount; i++) w.Write(s.removedIds[i]);

        int entityCount = s.entities?.Length ?? 0;
        w.Write((ushort)entityCount);
        for (int i = 0; i < entityCount; i++) WriteEntityState(w, s.entities[i]);

        int barCount = s.bars?.Length ?? 0;
        w.Write((byte)barCount);
        for (int i = 0; i < barCount; i++) WriteProgress(w, s.bars[i]);

        return ms.ToArray();
    }

    public static bool TryReadSnapshot(byte[] data, out CoopWorldSnapshot s)
    {
        s = null;
        if (data == null || data.Length < 1) return false;
        try
        {
            using var ms = new MemoryStream(data, false);
            using var r = new BinaryReader(ms, Encoding.UTF8);
            if ((CoopPacketType)r.ReadByte() != CoopPacketType.WorldSnapshot) return false;

            s = new CoopWorldSnapshot();
            s.tick = r.ReadUInt32();
            byte headerFlags = r.ReadByte();
            s.isKeyframe = (headerFlags & 1) != 0;
            s.started = (headerFlags & 2) != 0;
            s.playerSlot = r.ReadByte();
            s.players = r.ReadByte();
            s.wave = r.ReadByte();
            s.state = (GameState)r.ReadByte();
            s.cash = r.ReadInt32();
            s.served = r.ReadUInt16();
            s.failed = r.ReadUInt16();
            s.coming = r.ReadUInt16();
            s.remaining = r.ReadSingle();
            s.localHealth = r.ReadSingle();
            s.reason = r.ReadString();
            s.weapon = r.ReadString();

            int orderCount = r.ReadByte();
            s.orders = new CoopOrder[orderCount];
            for (int i = 0; i < orderCount; i++)
            {
                s.orders[i] = new CoopOrder
                {
                    id = r.ReadInt32(),
                    recipe = r.ReadByte(),
                    remaining = r.ReadSingle()
                };
            }

            int removedCount = r.ReadUInt16();
            s.removedIds = new int[removedCount];
            for (int i = 0; i < removedCount; i++) s.removedIds[i] = r.ReadInt32();

            int entityCount = r.ReadUInt16();
            s.entities = new CoopEntityState[entityCount];
            for (int i = 0; i < entityCount; i++) s.entities[i] = ReadEntityState(r);

            int barCount = r.ReadByte();
            s.bars = new CoopProgress[barCount];
            for (int i = 0; i < barCount; i++) s.bars[i] = ReadProgress(r);

            return true;
        }
        catch (EndOfStreamException)
        {
            s = null;
            return false;
        }
    }

    public static byte[] WriteFxEvent(in CoopFxEvent fx)
    {
        using var ms = new MemoryStream(128);
        using var w = new BinaryWriter(ms, Encoding.UTF8);
        w.Write((byte)CoopPacketType.FxEvent);
        w.Write((byte)fx.type);
        w.Write(fx.entityId);
        w.Write(fx.playerSlot);
        w.Write(fx.flags);
        WriteVector3(w, fx.position);
        int count = fx.starts != null && fx.ends != null ? Mathf.Min(fx.starts.Length, fx.ends.Length) : 0;
        w.Write((byte)count);
        for (int i = 0; i < count; i++)
        {
            WriteVector3(w, fx.starts[i]);
            WriteVector3(w, fx.ends[i]);
        }
        return ms.ToArray();
    }

    public static bool TryReadFxEvent(byte[] data, out CoopFxEvent fx)
    {
        fx = default;
        if (data == null || data.Length < 1) return false;
        try
        {
            using var ms = new MemoryStream(data, false);
            using var r = new BinaryReader(ms, Encoding.UTF8);
            if ((CoopPacketType)r.ReadByte() != CoopPacketType.FxEvent) return false;
            fx.type = (CoopFxType)r.ReadByte();
            fx.entityId = r.ReadInt32();
            fx.playerSlot = r.ReadByte();
            fx.flags = r.ReadByte();
            fx.position = ReadVector3(r);
            int count = r.ReadByte();
            if (count > 0)
            {
                fx.starts = new Vector3[count];
                fx.ends = new Vector3[count];
                for (int i = 0; i < count; i++)
                {
                    fx.starts[i] = ReadVector3(r);
                    fx.ends[i] = ReadVector3(r);
                }
            }
            return true;
        }
        catch (EndOfStreamException)
        {
            return false;
        }
    }

    private static void WriteEntityState(BinaryWriter w, CoopEntityState e)
    {
        w.Write(e.id);
        w.Write(e.prefab);
        w.Write(e.slot);
        byte flags = 0;
        if (e.pistol) flags |= 1;
        if (e.cooked) flags |= 2;
        if (e.burnt) flags |= 4;
        if (e.held) flags |= 8;
        bool hasPlayer = e.slot >= 0;
        if (hasPlayer) flags |= 16;
        bool hasCooking = e.cooking > 0f || e.burning > 0f || e.cooked || e.burnt;
        if (hasCooking) flags |= 32;
        w.Write(flags);

        WriteVector3(w, e.position);
        WriteQuaternion(w, e.rotation);
        if (hasPlayer)
        {
            WriteQuaternion(w, e.aim);
            w.Write(e.health);
        }
        if (hasCooking)
        {
            w.Write((byte)Mathf.RoundToInt(Mathf.Clamp01(e.cooking) * 255f));
            w.Write((byte)Mathf.RoundToInt(Mathf.Clamp01(e.burning) * 255f));
        }

        int animCount = e.animation?.Length ?? 0;
        w.Write((byte)animCount);
        if (animCount > 0)
        {
            w.Write(e.speed);
            for (int i = 0; i < animCount; i++)
            {
                w.Write(e.animation[i].state);
                w.Write(e.animation[i].time);
                w.Write((byte)Mathf.RoundToInt(Mathf.Clamp01(e.animation[i].weight) * 255f));
            }
        }

        int barCount = e.bars?.Length ?? 0;
        w.Write((byte)barCount);
        for (int i = 0; i < barCount; i++) WriteProgress(w, e.bars[i]);
    }

    private static CoopEntityState ReadEntityState(BinaryReader r)
    {
        var e = new CoopEntityState
        {
            id = r.ReadInt32(),
            prefab = r.ReadInt16(),
            slot = r.ReadSByte()
        };
        byte flags = r.ReadByte();
        e.pistol = (flags & 1) != 0;
        e.cooked = (flags & 2) != 0;
        e.burnt = (flags & 4) != 0;
        e.held = (flags & 8) != 0;
        bool hasPlayer = (flags & 16) != 0;
        bool hasCooking = (flags & 32) != 0;

        e.position = ReadVector3(r);
        e.rotation = ReadQuaternion(r);
        if (hasPlayer)
        {
            e.aim = ReadQuaternion(r);
            e.health = r.ReadSingle();
        }
        if (hasCooking)
        {
            e.cooking = r.ReadByte() / 255f;
            e.burning = r.ReadByte() / 255f;
        }

        int animCount = r.ReadByte();
        if (animCount > 0)
        {
            e.speed = r.ReadSingle();
            e.animation = new CoopAnimation[animCount];
            for (int i = 0; i < animCount; i++)
            {
                e.animation[i] = new CoopAnimation
                {
                    state = r.ReadInt32(),
                    time = r.ReadSingle(),
                    weight = r.ReadByte() / 255f
                };
            }
        }

        int barCount = r.ReadByte();
        if (barCount > 0)
        {
            e.bars = new CoopProgress[barCount];
            for (int i = 0; i < barCount; i++) e.bars[i] = ReadProgress(r);
        }
        else
        {
            e.bars = Array.Empty<CoopProgress>();
        }
        return e;
    }

    private static void WriteProgress(BinaryWriter w, in CoopProgress p)
    {
        w.Write(p.index);
        w.Write((byte)Mathf.RoundToInt(Mathf.Clamp01(p.amount) * 255f));
        w.Write(p.color.r);
        w.Write(p.color.g);
        w.Write(p.color.b);
        w.Write(p.color.a);
    }

    private static CoopProgress ReadProgress(BinaryReader r) => new()
    {
        index = r.ReadByte(),
        amount = r.ReadByte() / 255f,
        color = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte())
    };

    private static void WriteVector3(BinaryWriter w, Vector3 v)
    {
        w.Write(v.x);
        w.Write(v.y);
        w.Write(v.z);
    }

    private static Vector3 ReadVector3(BinaryReader r) =>
        new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    private static void WriteQuaternion(BinaryWriter w, Quaternion q)
    {
        w.Write(q.x);
        w.Write(q.y);
        w.Write(q.z);
        w.Write(q.w);
    }

    private static Quaternion ReadQuaternion(BinaryReader r) =>
        new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    private static bool IsFinite(Vector3 v) =>
        float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z)
        && Mathf.Abs(v.x) < 10000f && Mathf.Abs(v.y) < 10000f && Mathf.Abs(v.z) < 10000f;

    private static bool IsFinite(Quaternion q) =>
        float.IsFinite(q.x) && float.IsFinite(q.y) && float.IsFinite(q.z) && float.IsFinite(q.w);
}
