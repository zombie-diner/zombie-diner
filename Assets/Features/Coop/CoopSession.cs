using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public sealed class CoopSession : MonoBehaviour
{
    private const ushort Port = 7777;
    private const int GuestCapacity = 3;
    private const float SendInterval = 1f / 30f;
    private const float Timeout = 8f;
    private const float DiscoveryProbeInterval = 1.5f;
    private const uint KeyframeInterval = 30;
    private const short ScenePrefab = -1;
    private const short GuestPrefab = -2;

    [SerializeField] private CoopPlayer hostPlayer;
    [SerializeField] private CoopPlayer guestPrefab;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private MenuController menu;
    [SerializeField] private InputActionAsset actions;
    [SerializeField] private GameObject[] spawnPrefabs;
    [SerializeField] private Carryable[] sceneItems;
    [SerializeField] private StationProgressBar[] sceneBars;
    [SerializeField] private ChoppingBoardProgressBar[] sceneChopDisplays;
    [Header("Start Menu")]
    [SerializeField] private GameObject mainOptions, coopOptions;
    [SerializeField] private Button coopButton, hostButton, joinButton, startMatchButton, backButton;
    [SerializeField] private TMP_InputField hostAddress;
    [SerializeField] private TMP_Text status;

    private sealed class Guest
    {
        public IPEndPoint EndPoint;
        public CoopPlayer Player;
        public int EntityId;
        public byte Slot;
        public float LastStateAt;
        public bool NeedsKeyframe = true;
    }

    private static CoopSession current;
    private static string nextMenuMessage;
    internal static bool IsHost => current != null && current.isHost;
    internal static bool IsClient => current != null && current.clientReady;
    internal static bool IsOnline => IsHost || IsClient;
    internal static bool IsConnecting => current != null && !IsClient && current.connecting;

    private readonly Dictionary<GameObject, short> catalog = new();
    private readonly Dictionary<int, CoopEntity> entities = new();
    private readonly Dictionary<int, CoopEntityState> lastSentEntities = new();
    private readonly Dictionary<IPEndPoint, Guest> guestsByEndPoint = new();
    private readonly List<int> removed = new();
    private readonly List<int> pendingRemovedIds = new();
    private readonly HashSet<int> received = new();
    private readonly Guest[] guests = new Guest[GuestCapacity];
    private CoopProgress[] lastSentBars;

    private int lastEntityId;
    private uint snapshotTick;
    private CoopTransport transport;
    private CoopLanDiscovery discovery;
    private bool isHost;
    private bool connecting;
    private bool clientReady;
    private IPEndPoint hostEndPoint;
    private byte localSlot;
    private float nextSend;
    private float nextDiscoveryProbe;
    private bool autoFilledLanIp;

    private CoopPlayer localPlayer;
    private InputActionAsset clientActions;
    private InputAction fireAction, chopAction, interactAction;
    private ushort clientInteractSeq;
    private bool previousRunInBackground;
    private bool wasHostAddressFocused;
    private bool reopenLobby;

    internal static bool HasLivingGuests
    {
        get
        {
            if (!IsHost) return false;
            foreach (Guest guest in current.guests)
                if (guest?.Player != null && !guest.Player.Health.IsDead) return true;
            return false;
        }
    }

    internal static void ReviveGuests(float health)
    {
        if (!IsHost) return;
        foreach (Guest guest in current.guests)
            if (guest?.Player != null && guest.Player.Health.IsDead)
                guest.Player.Health.SetHealth(health);
    }

    internal static bool IsFriendly(IDamageable target) => IsHost && target is Health;

    internal static T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : UnityEngine.Object
    {
        T instance = Instantiate(prefab, position, rotation);
        if (current != null && !IsClient)
        {
            GameObject source = prefab is Component sourceComponent ? sourceComponent.gameObject : (GameObject)(object)prefab;
            GameObject spawned = instance is Component component ? component.gameObject : (GameObject)(object)instance;
            if (current.catalog.TryGetValue(source, out short prefabId))
                current.Register(spawned, prefabId);
        }
        return instance;
    }

    internal static void NotifyShotFired(PlayerShooting shooter, bool isGrenade, bool hit, bool kill,
        Vector3[] starts, Vector3[] ends)
    {
        if (!IsHost || current.PlayerCount() <= 1) return;
        int entityId = current.FindEntityId(shooter.gameObject);
        if (entityId < 0) return;

        byte flags = 0;
        if (isGrenade) flags |= 1;
        if (hit) flags |= 2;
        if (kill) flags |= 4;

        var fx = new CoopFxEvent
        {
            type = CoopFxType.ShotFired,
            entityId = entityId,
            flags = flags,
            starts = starts,
            ends = ends
        };
        current.BroadcastReliable(CoopSerializer.WriteFxEvent(fx));
    }

    internal static void NotifyGrenadeExploded(Vector3 position)
    {
        if (!IsHost || current.PlayerCount() <= 1) return;
        var fx = new CoopFxEvent
        {
            type = CoopFxType.GrenadeExploded,
            position = position
        };
        current.BroadcastReliable(CoopSerializer.WriteFxEvent(fx));
    }

    internal static void NotifyPlayerDamaged(Health health, bool isDeath, bool isHeavy)
    {
        if (!IsHost || current.PlayerCount() <= 1) return;
        int entityId = current.FindEntityId(health.gameObject);
        if (entityId < 0 || !current.entities.TryGetValue(entityId, out CoopEntity entity)) return;

        byte flags = 0;
        if (isDeath) flags |= 1;
        if (isHeavy) flags |= 2;

        var fx = new CoopFxEvent
        {
            type = CoopFxType.PlayerDamaged,
            entityId = entityId,
            playerSlot = (byte)Mathf.Max(0, entity.Slot),
            flags = flags
        };
        current.BroadcastReliable(CoopSerializer.WriteFxEvent(fx));
    }

    internal static void NotifyGunBroken(PlayerShooting shooter)
    {
        if (!IsHost || current.PlayerCount() <= 1) return;
        int entityId = current.FindEntityId(shooter.gameObject);
        if (entityId < 0) return;

        var fx = new CoopFxEvent
        {
            type = CoopFxType.GunBroken,
            entityId = entityId
        };
        current.BroadcastReliable(CoopSerializer.WriteFxEvent(fx));
    }

    private void Awake()
    {
        current = this;
        previousRunInBackground = Application.runInBackground;
        Application.runInBackground = true;

        for (short i = 0; i < spawnPrefabs.Length; i++) catalog.Add(spawnPrefabs[i], i);
        hostPlayer.Configure(CoopPlayerRole.Local);
        Register(hostPlayer.gameObject, ScenePrefab, 0);
        foreach (Carryable item in sceneItems) Register(item.gameObject, ScenePrefab);
        lastSentBars = new CoopProgress[sceneBars.Length];

        coopButton.onClick.AddListener(OpenLobby);
        hostButton.onClick.AddListener(Host);
        joinButton.onClick.AddListener(Join);
        startMatchButton.onClick.AddListener(menu.StartGame);
        backButton.onClick.AddListener(Back);
        hostAddress.shouldActivateOnSelect = false;

        if (!string.IsNullOrEmpty(nextMenuMessage))
        {
            SetStatus(nextMenuMessage);
            nextMenuMessage = null;
            reopenLobby = true;
        }
    }

    private void OpenLobby()
    {
        mainOptions.SetActive(false);
        coopOptions.SetActive(true);
        Select(hostButton);
        StartClientDiscovery();
    }

    private void StartClientDiscovery()
    {
        if (isHost || discovery != null) return;
        try
        {
            discovery = new CoopLanDiscovery(host: false, Port, (byte)(GuestCapacity + 1));
            discovery.SendProbe();
            nextDiscoveryProbe = Time.unscaledTime + DiscoveryProbeInterval;
        }
        catch (SocketException)
        {
            discovery = null;
        }
    }

    private void StopDiscovery()
    {
        discovery?.Dispose();
        discovery = null;
    }

    private void Back()
    {
        if (isHost)
        {
            if (!menu.InStartMenu)
            {
                SendDisconnect();
                GameManager.Instance.Restart(showStartMenu: true);
                return;
            }

            SendDisconnect();
            for (int i = 0; i < guests.Length; i++)
                if (guests[i] != null) RemoveGuest(i);
            pendingRemovedIds.Clear();
            StopDiscovery();
            transport?.Dispose();
            transport = null;
            isHost = false;
            SetLobbyControls(showSetup: true, showStartMatch: false);
            SetStatus("");
            Select(hostButton);
            StartClientDiscovery();
            return;
        }

        if (clientReady)
        {
            SendDisconnect();
            GameManager.Instance.Restart(showStartMenu: true);
            return;
        }

        if (IsConnecting)
        {
            FailClient("");
            return;
        }

        StopDiscovery();
        SetStatus("");
        coopOptions.SetActive(false);
        mainOptions.SetActive(true);
        Select(coopButton);
    }

    private static void Select(Selectable control)
    {
        EventSystem.current.SetSelectedGameObject(control.gameObject);
    }

    private void SetLobbyControls(bool showSetup, bool showStartMatch)
    {
        hostButton.gameObject.SetActive(showSetup);
        hostAddress.gameObject.SetActive(showSetup);
        joinButton.gameObject.SetActive(showSetup);
        startMatchButton.gameObject.SetActive(showStartMatch);
    }

    private void SetStatus(string message)
    {
        status.text = message;
        status.gameObject.SetActive(message.Length > 0);
    }

    private int Register(GameObject instance, short prefab, sbyte slot = -1)
    {
        int id = ++lastEntityId;
        entities.Add(id, new CoopEntity(instance, id, prefab, slot));
        return id;
    }

    private int FindEntityId(GameObject obj)
    {
        foreach (var pair in entities)
            if (pair.Value.Object == obj) return pair.Key;
        return -1;
    }

    public void Host()
    {
        if (!menu.InStartMenu || IsOnline || IsConnecting) return;
        StopDiscovery();
        try
        {
            transport = new CoopTransport(Port);
            isHost = true;
            try
            {
                discovery = new CoopLanDiscovery(host: true, Port, (byte)(GuestCapacity + 1),
                    () => (byte)PlayerCount());
            }
            catch (SocketException)
            {
                discovery = null;
            }
            SetLobbyControls(showSetup: false, showStartMatch: true);
            Select(startMatchButton);
            UpdateHostStatus();
        }
        catch (SocketException)
        {
            transport?.Dispose();
            transport = null;
            isHost = false;
            SetStatus($"Couldn't host on UDP port {Port}.");
        }
    }

    public void Join()
    {
        if (!menu.InStartMenu || IsOnline || IsConnecting) return;
        string addressText = hostAddress.text.Trim();
        if (addressText.Length == 0)
        {
            SetStatus("Enter the host IP address.");
            Select(hostAddress);
            return;
        }

        if (!TryResolveHost(addressText, Port, out IPEndPoint target))
        {
            SetStatus("Invalid host address.");
            Select(hostAddress);
            return;
        }

        StopDiscovery();
        try
        {
            transport = new CoopTransport(0);
            hostEndPoint = target;
            connecting = true;
            float now = Time.unscaledTime;
            byte[] connectPacket =
            {
                (byte)CoopPacketType.Connect,
                (byte)(CoopSerializer.ProtocolVersion >> 8),
                (byte)CoopSerializer.ProtocolVersion
            };
            transport.SendReliable(hostEndPoint, connectPacket, now);
            nextSend = now;
            SetLobbyControls(showSetup: false, showStartMatch: false);
            SetStatus("Connecting…");
            Select(backButton);
        }
        catch (SocketException)
        {
            FailClient("Couldn't open network socket.");
        }
    }

    private static bool TryResolveHost(string input, ushort defaultPort, out IPEndPoint endPoint)
    {
        endPoint = null;
        string host = input;
        ushort port = defaultPort;
        int colon = input.LastIndexOf(':');
        if (colon > 0 && input.IndexOf(':') == colon && ushort.TryParse(input.Substring(colon + 1), out ushort parsedPort))
        {
            host = input.Substring(0, colon);
            port = parsedPort;
        }

        if (IPAddress.TryParse(host, out IPAddress ip))
        {
            endPoint = new IPEndPoint(ip, port);
            return true;
        }

        try
        {
            IPAddress[] addresses = Dns.GetHostAddresses(host);
            for (int i = 0; i < addresses.Length; i++)
            {
                if (addresses[i].AddressFamily == AddressFamily.InterNetwork)
                {
                    endPoint = new IPEndPoint(addresses[i], port);
                    return true;
                }
            }
        }
        catch (SocketException) { }
        return false;
    }

    private void Update()
    {
        if (reopenLobby && menu.InStartMenu)
        {
            reopenLobby = false;
            OpenLobby();
        }

        if (coopOptions.activeInHierarchy &&
            (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
             Gamepad.current?.buttonEast.wasPressedThisFrame == true))
        {
            if (hostAddress.isFocused || wasHostAddressFocused)
                hostAddress.DeactivateInputField();
            else
                Back();
            wasHostAddressFocused = hostAddress.isFocused;
            return;
        }
        wasHostAddressFocused = hostAddress.isFocused;

        if (isHost)
        {
            discovery?.Poll(Time.unscaledTime);
            UpdateHost();
        }
        else if (connecting || clientReady)
        {
            UpdateClient();
        }
        else
        {
            UpdateLobbyDiscovery();
            PruneDestroyedEntities();
        }
    }

    private void UpdateLobbyDiscovery()
    {
        if (discovery == null || !coopOptions.activeInHierarchy) return;
        float now = Time.unscaledTime;
        discovery.Poll(now);
        if (now >= nextDiscoveryProbe)
        {
            nextDiscoveryProbe = now + DiscoveryProbeInterval;
            discovery.SendProbe();
        }

        if (discovery.LatestHost.HasValue && now - discovery.LatestHost.Value.seenAt < 5f)
        {
            CoopDiscoveryInfo info = discovery.LatestHost.Value;
            if (!hostAddress.isFocused && (string.IsNullOrWhiteSpace(hostAddress.text) || autoFilledLanIp))
            {
                hostAddress.text = info.address;
                autoFilledLanIp = true;
            }
            SetStatus($"LAN host found · {info.address} ({info.players}/{info.maxPlayers})");
        }
    }

    private void PruneDestroyedEntities()
    {
        removed.Clear();
        foreach (var pair in entities)
            if (pair.Value.Object == null && pair.Key > 1 + sceneItems.Length) removed.Add(pair.Key);
        foreach (int id in removed)
        {
            entities.Remove(id);
            lastSentEntities.Remove(id);
            pendingRemovedIds.Add(id);
        }
    }

    private void UpdateHost()
    {
        float now = Time.unscaledTime;
        List<CoopTransport.ReceivedPacket> packets = transport.Poll(now, Timeout, HandleGuestTimeout);

        for (int i = 0; i < packets.Count; i++)
        {
            CoopTransport.ReceivedPacket packet = packets[i];
            if (packet.Payload.Length < 1) continue;
            var type = (CoopPacketType)packet.Payload[0];

            switch (type)
            {
                case CoopPacketType.Connect:
                    HandleConnectRequest(packet.Sender, packet.Payload, now);
                    break;

                case CoopPacketType.Disconnect:
                    if (guestsByEndPoint.TryGetValue(packet.Sender, out Guest leaving))
                        RemoveGuest(leaving.Slot - 1);
                    break;

                case CoopPacketType.ClientState:
                    if (guestsByEndPoint.TryGetValue(packet.Sender, out Guest guest)
                        && CoopSerializer.TryReadClientState(packet.Payload, out CoopClientState clientState))
                    {
                        guest.LastStateAt = now;
                        if (!menu.InStartMenu && GameManager.Instance.State != GameState.GameOver)
                            guest.Player.ApplyRemoteState(clientState);
                    }
                    break;
            }
        }

        // Clear held buttons if a guest stopped sending briefly
        for (int i = 0; i < guests.Length; i++)
        {
            Guest guest = guests[i];
            if (guest != null && now - guest.LastStateAt > 0.35f)
                guest.Player.ClearRemoteInput();
        }
    }

    private void HandleConnectRequest(IPEndPoint sender, byte[] payload, float now)
    {
        if (payload.Length < 3) return;
        ushort version = (ushort)((payload[1] << 8) | payload[2]);
        if (version != CoopSerializer.ProtocolVersion)
        {
            transport.SendReliable(sender, new byte[] { (byte)CoopPacketType.Reject, 1 }, now);
            return;
        }

        // Duplicate Connect from already-connected peer: re-send Accept
        if (guestsByEndPoint.TryGetValue(sender, out Guest existing))
        {
            transport.SendReliable(sender, new byte[] { (byte)CoopPacketType.Accept, existing.Slot }, now);
            existing.NeedsKeyframe = true;
            return;
        }

        int slotIndex = Array.FindIndex(guests, g => g == null);
        if (slotIndex < 0 || GameManager.Instance.State == GameState.GameOver)
        {
            transport.SendReliable(sender, new byte[] { (byte)CoopPacketType.Reject, 2 }, now);
            return;
        }

        byte slot = (byte)(slotIndex + 1);
        CoopPlayer player = SpawnGuestOnHost(slotIndex);
        int entityId = Register(player.gameObject, GuestPrefab, (sbyte)slot);
        var guest = new Guest
        {
            EndPoint = sender,
            Player = player,
            EntityId = entityId,
            Slot = slot,
            LastStateAt = now,
            NeedsKeyframe = true
        };
        guests[slotIndex] = guest;
        guestsByEndPoint[sender] = guest;

        transport.SendReliable(sender, new byte[] { (byte)CoopPacketType.Accept, slot }, now);
        UpdateHostStatus();
    }

    private void HandleGuestTimeout(IPEndPoint sender)
    {
        if (guestsByEndPoint.TryGetValue(sender, out Guest guest))
            RemoveGuest(guest.Slot - 1);
    }

    private CoopPlayer SpawnGuestOnHost(int index)
    {
        Vector3 offset = Quaternion.Euler(0f, 120f * index, 0f) * Vector3.right * 1.2f;
        Vector3 origin = hostPlayer.transform.position;
        Vector3 position = origin;
        if (!Physics.Raycast(origin, offset.normalized, offset.magnitude, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore)) position += offset;

        CoopPlayer player = Instantiate(guestPrefab, position, hostPlayer.transform.rotation);
        player.Configure(CoopPlayerRole.HostRemote);
        player.Health.SetHealth(GameManager.Instance.MaxPlayerHealth);
        player.gameObject.SetActive(true);
        return player;
    }

    private void RemoveGuest(int index)
    {
        if (index < 0 || index >= guests.Length) return;
        Guest guest = guests[index];
        if (guest == null) return;
        guests[index] = null;
        guestsByEndPoint.Remove(guest.EndPoint);
        transport?.RemovePeer(guest.EndPoint);

        if (guest.Player != null)
        {
            guest.Player.DropHeld();
            entities.Remove(guest.EntityId);
            lastSentEntities.Remove(guest.EntityId);
            pendingRemovedIds.Add(guest.EntityId);
            Destroy(guest.Player.gameObject);
            GameManager.Instance.CheckTeamDefeat();
        }
        UpdateHostStatus();
    }

    private void BroadcastReliable(byte[] payload)
    {
        float now = Time.unscaledTime;
        for (int i = 0; i < guests.Length; i++)
        {
            Guest guest = guests[i];
            if (guest != null) transport.SendReliable(guest.EndPoint, payload, now);
        }
    }

    private void UpdateHostStatus() => SetStatus($"Lobby {PlayerCount()}/4 · UDP {Port}");

    private int PlayerCount()
    {
        int count = 1;
        foreach (Guest guest in guests) if (guest?.Player != null) count++;
        return count;
    }

    private void LateUpdate()
    {
        if (isHost && Time.unscaledTime >= nextSend)
        {
            nextSend = Time.unscaledTime + SendInterval;
            if (PlayerCount() > 1) SendSnapshots();
            else PruneDestroyedEntities();
        }

        if (!clientReady) return;
        float blend = 1f - Mathf.Exp(-30f * Time.unscaledDeltaTime);
        foreach (CoopEntity entity in entities.Values) entity.Interpolate(blend);
    }

    private void SendSnapshots()
    {
        GameManager game = GameManager.Instance;
        OrderManager orders = OrderManager.Instance;
        snapshotTick++;
        bool globalKeyframe = (snapshotTick % KeyframeInterval) == 1;

        var fullStates = new List<CoopEntityState>(entities.Count);
        var deltaStates = new List<CoopEntityState>(entities.Count);

        removed.Clear();
        foreach (var entry in entities)
        {
            if (entry.Value.Object == null)
            {
                removed.Add(entry.Key);
                continue;
            }
            CoopEntityState captured = entry.Value.Capture();
            fullStates.Add(captured);

            if (!lastSentEntities.TryGetValue(entry.Key, out CoopEntityState prev)
                || captured.SignificantlyDiffersFrom(prev))
            {
                deltaStates.Add(captured);
                lastSentEntities[entry.Key] = captured;
            }
        }

        foreach (int id in removed)
        {
            entities.Remove(id);
            lastSentEntities.Remove(id);
            pendingRemovedIds.Add(id);
        }

        var fullBars = new CoopProgress[sceneBars.Length];
        var deltaBars = new List<CoopProgress>(sceneBars.Length);
        for (byte i = 0; i < sceneBars.Length; i++)
        {
            CoopProgress bar = CoopProgress.Capture(i, sceneBars[i]);
            fullBars[i] = bar;
            if (!bar.ApproximatelyEquals(lastSentBars[i]))
            {
                deltaBars.Add(bar);
                lastSentBars[i] = bar;
            }
        }

        int[] removedArray = pendingRemovedIds.Count > 0 ? pendingRemovedIds.ToArray() : Array.Empty<int>();
        pendingRemovedIds.Clear();

        CoopOrder[] orderArray = orders.CaptureOrders();
        float now = Time.unscaledTime;

        for (int i = 0; i < guests.Length; i++)
        {
            Guest guest = guests[i];
            if (guest?.Player == null) continue;

            bool keyframe = globalKeyframe || guest.NeedsKeyframe;
            guest.NeedsKeyframe = false;

            var snapshot = new CoopWorldSnapshot
            {
                tick = snapshotTick,
                isKeyframe = keyframe,
                playerSlot = guest.Slot,
                players = (byte)PlayerCount(),
                started = !menu.InStartMenu,
                wave = (byte)game.CurrentWave,
                state = game.State,
                cash = game.Money,
                served = (ushort)game.OrdersServed,
                failed = (ushort)game.OrdersFailed,
                coming = (ushort)orders.OrdersStillToCome,
                remaining = game.IntermissionRemaining,
                localHealth = guest.Player.Health.CurrentHealth,
                reason = game.State == GameState.GameOver ? game.GameOverReason : "",
                weapon = guest.Player.Shooting.WeaponText,
                orders = orderArray,
                removedIds = keyframe ? Array.Empty<int>() : removedArray,
                entities = keyframe ? fullStates.ToArray() : deltaStates.ToArray(),
                bars = keyframe ? fullBars : deltaBars.ToArray()
            };

            byte[] payload = CoopSerializer.WriteSnapshot(snapshot);
            transport.SendUnreliable(guest.EndPoint, payload, now);
        }
    }

    private void UpdateClient()
    {
        float now = Time.unscaledTime;
        List<CoopTransport.ReceivedPacket> packets = transport.Poll(now, Timeout, _ =>
        {
            FailClient(clientReady ? "Disconnected from the host." : "Couldn't reach the host.");
        });

        if (transport == null) return;

        for (int i = 0; i < packets.Count; i++)
        {
            CoopTransport.ReceivedPacket packet = packets[i];
            if (packet.Payload.Length < 1) continue;
            var type = (CoopPacketType)packet.Payload[0];

            switch (type)
            {
                case CoopPacketType.Accept:
                    if (packet.Payload.Length >= 2 && !clientReady)
                    {
                        localSlot = packet.Payload[1];
                        connecting = false;
                        PrepareClient();
                    }
                    break;

                case CoopPacketType.Reject:
                    byte reasonCode = packet.Payload.Length >= 2 ? packet.Payload[1] : (byte)0;
                    FailClient(reasonCode == 1
                        ? "The host is running a different version."
                        : "Couldn't join. The lobby may be full.");
                    return;

                case CoopPacketType.Disconnect:
                    FailClient("Host closed the session.");
                    return;

                case CoopPacketType.WorldSnapshot:
                    if (clientReady && CoopSerializer.TryReadSnapshot(packet.Payload, out CoopWorldSnapshot snapshot))
                        ApplySnapshot(snapshot);
                    break;

                case CoopPacketType.FxEvent:
                    if (clientReady && CoopSerializer.TryReadFxEvent(packet.Payload, out CoopFxEvent fx))
                        ApplyFxEvent(fx);
                    break;
            }
        }

        if (!clientReady || localPlayer == null) return;

        bool canAct = menu.GameplayInputActive && GameManager.Instance.State != GameState.GameOver;
        localPlayer.SetClientLocalInputActive(canAct);
        if (canAct && !localPlayer.Health.IsDead && interactAction.WasPressedThisFrame())
            clientInteractSeq++;

        if (now < nextSend) return;
        nextSend = now + SendInterval;
        SendClientState(now, canAct);
    }

    private void SendClientState(float now, bool canAct)
    {
        Vector3 vel = localPlayer.Body != null ? localPlayer.Body.linearVelocity : Vector3.zero;
        vel.y = 0f;

        float aimDistance = -1f;
        if (localPlayer.Aiming.MouseAimRay is Ray ray)
        {
            var plane = new Plane(Vector3.up, localPlayer.transform.position);
            if (plane.Raycast(ray, out float hitDist))
                aimDistance = Vector3.Distance(localPlayer.transform.position, ray.GetPoint(hitDist));
        }

        var state = new CoopClientState
        {
            position = localPlayer.transform.position,
            rotation = localPlayer.transform.rotation,
            aim = localPlayer.Aiming.AimDirection,
            aimDistance = aimDistance,
            moveSpeed = vel.magnitude,
            fire = canAct && !localPlayer.Health.IsDead && fireAction.IsPressed(),
            action = canAct && !localPlayer.Health.IsDead && chopAction.IsPressed(),
            dashing = localPlayer.Movement.IsDashing,
            interactSeq = clientInteractSeq
        };

        transport.SendUnreliable(hostEndPoint, CoopSerializer.WriteClientState(state), now);
    }

    private void PrepareClient()
    {
        clientReady = true;
        GameManager.Instance.SetPlayerControlsEnabled(false);
        hostPlayer.Configure(CoopPlayerRole.Replica);
        foreach (ChoppingBoardProgressBar display in sceneChopDisplays) display.enabled = false;
        foreach (CoopEntity entity in entities.Values)
            if (entity.Object != null) entity.MakeReplica();

        // Remove shop stock spawned locally before joining so IDs match host
        removed.Clear();
        foreach (var pair in entities)
        {
            if (pair.Key <= 1 + sceneItems.Length) continue;
            Destroy(pair.Value.Object);
            removed.Add(pair.Key);
        }
        foreach (int id in removed) entities.Remove(id);

        clientActions = Instantiate(actions);
        InputActionMap map = clientActions.FindActionMap("Player", throwIfNotFound: true);
        fireAction = map.FindAction("Attack", true);
        chopAction = map.FindAction("Chop", true);
        interactAction = map.FindAction("Interact", true);
        map.Enable();
    }

    private void ApplySnapshot(CoopWorldSnapshot snapshot)
    {
        received.Clear();
        for (int i = 0; i < snapshot.entities.Length; i++)
        {
            CoopEntityState state = snapshot.entities[i];
            received.Add(state.id);
            bool local = snapshot.playerSlot == state.slot;

            if (!entities.TryGetValue(state.id, out CoopEntity entity))
            {
                GameObject instance;
                if (state.prefab == GuestPrefab)
                {
                    CoopPlayer player = Instantiate(guestPrefab, state.position, state.rotation);
                    player.Configure(local ? CoopPlayerRole.ClientLocal : CoopPlayerRole.Replica);
                    player.gameObject.SetActive(true);
                    instance = player.gameObject;
                }
                else
                {
                    instance = Instantiate(spawnPrefabs[state.prefab], state.position, state.rotation);
                }

                entity = new CoopEntity(instance, state.id, state.prefab, state.slot);
                if (local) entity.MakeClientLocalPlayer();
                else entity.MakeReplica();
                entities.Add(state.id, entity);
            }

            entity.Apply(state, local);
            if (local && entity.Player != null)
            {
                localPlayer = entity.Player;
                cameraFollow.Follow(localPlayer.transform);
            }
        }

        // Apply explicit removals on delta snapshots
        if (snapshot.removedIds != null)
        {
            for (int i = 0; i < snapshot.removedIds.Length; i++)
            {
                int id = snapshot.removedIds[i];
                if (entities.TryGetValue(id, out CoopEntity dead))
                {
                    if (dead.Object != null) Destroy(dead.Object);
                    entities.Remove(id);
                }
            }
        }

        // On full keyframes, prune any entity no longer present on the host
        if (snapshot.isKeyframe)
        {
            removed.Clear();
            foreach (var pair in entities)
                if (!received.Contains(pair.Key)) removed.Add(pair.Key);
            foreach (int id in removed)
            {
                if (entities[id].Object != null) Destroy(entities[id].Object);
                entities.Remove(id);
            }
        }

        if (snapshot.started && menu.InStartMenu) menu.ShowGameplay();
        SetStatus($"Waiting for host · {snapshot.players}/4");
        GameManager.Instance.ApplyCoopState(snapshot);
        OrderManager.Instance.ApplyCoopOrders(snapshot.orders, snapshot.coming, snapshot.state == GameState.Wave);
        UIManager.Instance.UpdateWeapon(snapshot.weapon);

        if (snapshot.bars != null)
        {
            for (int i = 0; i < snapshot.bars.Length; i++)
            {
                CoopProgress bar = snapshot.bars[i];
                if (bar.index < sceneBars.Length) bar.Apply(sceneBars[bar.index]);
            }
        }
    }

    private void ApplyFxEvent(in CoopFxEvent fx)
    {
        switch (fx.type)
        {
            case CoopFxType.ShotFired:
                if (entities.TryGetValue(fx.entityId, out CoopEntity shooter) && shooter.Player != null)
                {
                    bool isGrenade = (fx.flags & 1) != 0;
                    bool hit = (fx.flags & 2) != 0;
                    bool kill = (fx.flags & 4) != 0;
                    shooter.Player.Shooting.PlayReplicatedShot(fx.starts, fx.ends, isGrenade, hit, kill);
                }
                break;

            case CoopFxType.GrenadeExploded:
                // Play a subtle blast cue if any grenade prefab has one, or rely on local player's gun sound
                if (localPlayer != null && localPlayer.Shooting.CurrentGun.blastSound != null)
                    SoundManager.Instance.PlayAt(localPlayer.Shooting.CurrentGun.blastSound, fx.position, SoundChannel.Sfx, 0.65f);
                break;

            case CoopFxType.PlayerDamaged:
                if (entities.TryGetValue(fx.entityId, out CoopEntity victim) && victim.Player != null)
                {
                    bool isDeath = (fx.flags & 1) != 0;
                    bool isHeavy = (fx.flags & 2) != 0;
                    bool flashLocal = fx.playerSlot == localSlot;
                    victim.Player.Health.PlayDamageFx(isDeath, isHeavy, flashLocal);
                }
                break;

            case CoopFxType.GunBroken:
                if (entities.TryGetValue(fx.entityId, out CoopEntity holder) && holder.Player != null)
                    holder.Player.Shooting.PlayGunBreakFx();
                break;
        }
    }

    private void FailClient(string message)
    {
        if (clientReady)
        {
            nextMenuMessage = message;
            GameManager.Instance.Restart(showStartMenu: true);
            return;
        }

        transport?.Dispose();
        transport = null;
        connecting = false;
        clientReady = false;
        SetLobbyControls(showSetup: true, showStartMatch: false);
        SetStatus(message);
        Select(joinButton);
        StartClientDiscovery();
    }

    private void SendDisconnect()
    {
        if (transport == null) return;
        float now = Time.unscaledTime;
        byte[] packet = { (byte)CoopPacketType.Disconnect };
        if (isHost)
        {
            for (int i = 0; i < guests.Length; i++)
                if (guests[i] != null) transport.SendUnreliable(guests[i].EndPoint, packet, now);
        }
        else if (hostEndPoint != null)
        {
            transport.SendUnreliable(hostEndPoint, packet, now);
        }
    }

    private void OnDestroy()
    {
        SendDisconnect();
        StopDiscovery();
        transport?.Dispose();
        transport = null;
        if (clientActions != null) Destroy(clientActions);
        if (current == this)
        {
            current = null;
            Application.runInBackground = previousRunInBackground;
        }
    }
}
