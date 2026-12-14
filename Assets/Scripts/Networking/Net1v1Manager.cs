using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Lightweight zero-dependency UDP 1v1 networking for LAN / Direct-IP duels.
    /// Supports Host & Join on port 7777, 60Hz snapshot interpolation, hitscan/rocket sync, and ping RTT.
    /// </summary>
    public class Net1v1Manager : MonoBehaviour
    {
        public static Net1v1Manager Instance { get; private set; }

        private enum PacketType : byte
        {
            Hello = 1,
            Welcome = 2,
            Snapshot = 3,
            FireBeam = 4,
            FireRocket = 5,
            Damage = 6,
            FragEvent = 7,
            Ping = 8,
            Pong = 9,
            ThrowGrenade = 10,
            RoundReset = 11,
            MapSync = 12,
            MeleeSwing = 13,
            PlantTripmine = 14,
            MatchConfigSync = 15,
            MapVote = 16,
            FireArrow = 17,
            KickedBanned = 18,
            FireDisc = 19,
            ThrowVortex = 20,
            Taunt = 21,
            QuadState = 22,
            ChatMessage = 23,
            VoipAudio = 24,
            PeerLeft = 25,
            GrantEffects = 26
        }

        private const byte LAN_SCAN_REQ = 235;
        private const byte LAN_HOST_BEACON = 236;
        private const byte MM_QUEUE = 240;
        private const byte MM_MATCHED = 241;
        private const byte MM_LEAVE = 242;
        private const byte MM_RELAY = 243;
        private const byte MM_PEER_LEFT = 244;
        private const byte LAN_DISCOVER = 245;
        private const byte LAN_OFFER = 246;
        private const byte MM_BAN = 247;
        private const byte MM_UNBAN = 248;
        private const byte MM_BANNED = 249;
        private const byte MM_HOST_LOBBY = 250;
        private const byte MM_HOST_ACK = 251;
        private const byte MM_JOIN_CODE = 252;
        private const byte MM_LOBBY_ERR = 253;
        private const byte MM_LIST_LOBBIES = 254;
        private const byte MM_LOBBY_LIST = 255;
        private const int LanDiscoveryPort = 7779;
        private const string CodeAlphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

        public struct DiscoveredLobby
        {
            public string roomCode;
            public string hostCallsign;
            public int hostElo;
            public ArenaMapId mapId;
            public bool isLan;
            public IPEndPoint lanEndpoint;
            public float expiresAt;
        }

        public bool IsOnlineSession { get; private set; }
        public bool IsSearchingRandom { get; private set; }
        public bool IsHostingLobby { get; private set; }
        public bool IsJoiningByCode { get; private set; }
        public string CurrentRoomCode { get; private set; } = "";
        public IReadOnlyList<DiscoveredLobby> DiscoveredLobbies => _discoveredLobbies;
        public bool IsHost { get; private set; }
        public bool IsConnected { get; private set; }
        public bool UsingRelay => _usingRelay;
        public float SearchElapsed { get; private set; }
        public int PingMs { get; private set; }
        public string StatusText { get; private set; } = "Offline";
        public string LocalCallsign { get; set; } = "PLAYER";
        public string RemoteCallsign { get; private set; } = "OPPONENT";
        public string LocalUuid => PlayerIdentity.PlayerUuid;
        public string RemoteUuid { get; private set; } = "";
        public int RemoteElo { get; private set; } = 1000;
        public int RemoteVisorIdx { get; private set; }
        public int RemoteTrailIdx { get; private set; }
        public bool RemoteQuadActive { get; private set; }
        public PlayerEffectFlags RemoteGrantedEffects { get; private set; }
        public string RemoteShortUuid => string.IsNullOrEmpty(RemoteUuid) ? "--------" : (RemoteUuid.Length >= 8 ? RemoteUuid.Substring(0, 8).ToUpperInvariant() : RemoteUuid.ToUpperInvariant());
        public float LastRemoteMeleeSwingTime { get; private set; } = -10f;

        private UdpClient _udp;
        private UdpClient _lanBeaconUdp;
        private UdpClient _browserUdp;
        private UdpClient _browserBeaconUdp;
        private Thread _recvThread;
        private Thread _beaconThread;
        private volatile bool _running;
        private IPEndPoint _remoteEndpoint;
        private IPEndPoint _matchmakerEndpoint;
        private bool _usingRelay;
        private uint _relayRoomId;
        private uint _myToken;
        private int _boundGamePort;
        private ArenaMapId _hostedMapId;
        private bool _hostedPublic = true;
        private float _lobbyPulseTimer;
        private float _browserPollTimer;
        private string _lastLobbyError = "";
        private readonly List<DiscoveredLobby> _discoveredLobbies = new List<DiscoveredLobby>(16);
        private readonly ConcurrentQueue<(byte[] data, IPEndPoint sender)> _inbox = new ConcurrentQueue<(byte[], IPEndPoint)>();

        private Transform _localPlayer;
        private QuakeMovement _localMove;
        private PlayerHealth _localHealth;
        private WeaponController _localWeapons;

        private Transform _remotePlayer;
        private PlayerHealth _remoteHealth;
        private OpponentVisual _remoteVisual;

        private Vector3 _remoteTargetPos;
        private Vector3 _remoteVel;
        private float _remoteYaw;
        private float _sendTimer;
        private float _pingTimer;
        private float _lastPacketTime;
        private int _pendingResetRetries;
        private float _resetRetryTimer;
        private int _pendingResetRoundId;
        private ArenaMapId _pendingResetMap;
        private int _pendingFragRetries;
        private float _fragRetryTimer;
        private string _pendingFragWep = "";
        private string _pendingFragTag = "";
        private int _pendingFragRoundId;
        private int _pendingMapSyncRetries;
        private float _mapSyncRetryTimer;
        private ArenaMapId _pendingMapSyncId;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void BindPlayers(
            Transform localRoot, QuakeMovement localMove, PlayerHealth localHealth, WeaponController localWeapons,
            Transform remoteRoot, PlayerHealth remoteHealth, OpponentVisual remoteVisual)
        {
            _localPlayer = localRoot;
            _localMove = localMove;
            _localHealth = localHealth;
            _localWeapons = localWeapons;
            _remotePlayer = remoteRoot;
            _remoteHealth = remoteHealth;
            _remoteVisual = remoteVisual;
            _remoteTargetPos = remoteRoot != null ? remoteRoot.position : Vector3.zero;
        }

        private static IPEndPoint ResolveEndpoint(string host, int port)
        {
            if (string.IsNullOrWhiteSpace(host)) return null;
            try
            {
                IPAddress[] addrs = Dns.GetHostAddresses(host.Trim());
                foreach (var a in addrs)
                {
                    if (a.AddressFamily == AddressFamily.InterNetwork)
                        return new IPEndPoint(a, port);
                }
            }
            catch { }
            return null;
        }

        private static string GenerateRoomCode()
        {
            char[] chars = new char[5];
            for (int i = 0; i < chars.Length; i++)
                chars[i] = CodeAlphabet[UnityEngine.Random.Range(0, CodeAlphabet.Length)];
            return new string(chars);
        }

        public bool HostLobby(bool isPublic, ArenaMapId mapId, string matchmakerIp, int matchmakerPort = 7778, int gamePort = 7777)
        {
            StopNetwork();
            try
            {
                try { _udp = new UdpClient(gamePort); }
                catch { _udp = new UdpClient(0); }

                _udp.Client.ReceiveTimeout = 400;
                _udp.EnableBroadcast = true;
                _boundGamePort = ((IPEndPoint)_udp.Client.LocalEndPoint).Port;
                _matchmakerEndpoint = ResolveEndpoint(matchmakerIp, matchmakerPort);

                try
                {
                    _lanBeaconUdp = new UdpClient(LanDiscoveryPort);
                    _lanBeaconUdp.Client.ReceiveTimeout = 400;
                    _lanBeaconUdp.EnableBroadcast = true;
                }
                catch { _lanBeaconUdp = null; }

                CurrentRoomCode = GenerateRoomCode();
                _hostedMapId = mapId;
                _hostedPublic = isPublic;
                IsHost = true;
                IsHostingLobby = true;
                IsOnlineSession = true;
                IsConnected = false;
                _usingRelay = false;
                _lobbyPulseTimer = 0f;
                StatusText = $"Room {CurrentRoomCode} — waiting for opponent";

                StartReceiveThread();
                if (_lanBeaconUdp != null)
                    StartBeaconThread();

                SendHostLobbyPulse();
                return true;
            }
            catch (Exception ex)
            {
                StatusText = $"Host failed: {ex.Message}";
                StopNetwork();
                return false;
            }
        }

        public bool JoinByRoomCode(string roomCode, string matchmakerIp, int matchmakerPort = 7778)
        {
            string cleanCode = string.IsNullOrWhiteSpace(roomCode) ? "" : roomCode.Trim().ToUpperInvariant();
            if (cleanCode.Length < 3)
            {
                StatusText = "Enter a valid Room Code";
                return false;
            }

            // If already discovered on LAN, connect directly right away
            for (int i = 0; i < _discoveredLobbies.Count; i++)
            {
                if (_discoveredLobbies[i].isLan &&
                    string.Equals(_discoveredLobbies[i].roomCode, cleanCode, StringComparison.OrdinalIgnoreCase) &&
                    _discoveredLobbies[i].lanEndpoint != null)
                {
                    ArenaMapId foundMap = _discoveredLobbies[i].mapId;
                    if (ConnectToHost(_discoveredLobbies[i].lanEndpoint.Address.ToString(), _discoveredLobbies[i].lanEndpoint.Port))
                    {
                        CurrentRoomCode = cleanCode;
                        ArenaMatchManager.Instance?.OnLobbyMatchFound(false, foundMap);
                        return true;
                    }
                }
            }

            StopNetwork();
            try
            {
                _udp = new UdpClient(0);
                _udp.Client.ReceiveTimeout = 400;
                _udp.EnableBroadcast = true;
                _boundGamePort = ((IPEndPoint)_udp.Client.LocalEndPoint).Port;
                _matchmakerEndpoint = ResolveEndpoint(matchmakerIp, matchmakerPort);

                CurrentRoomCode = cleanCode;
                IsHost = false;
                IsJoiningByCode = true;
                IsOnlineSession = true;
                IsConnected = false;
                _usingRelay = false;
                SearchElapsed = 0f;
                _lobbyPulseTimer = 0f;
                _lastLobbyError = "";
                StatusText = $"Joining room {cleanCode}...";

                StartReceiveThread();
                SendJoinCodePulse();
                return true;
            }
            catch (Exception ex)
            {
                StatusText = $"Join failed: {ex.Message}";
                StopNetwork();
                return false;
            }
        }

        public void JoinDiscoveredLobby(DiscoveredLobby lobby, string matchmakerIp, int matchmakerPort = 7778)
        {
            if (lobby.isLan && lobby.lanEndpoint != null)
            {
                if (ConnectToHost(lobby.lanEndpoint.Address.ToString(), lobby.lanEndpoint.Port))
                {
                    CurrentRoomCode = lobby.roomCode;
                    ArenaMatchManager.Instance?.OnLobbyMatchFound(false, lobby.mapId);
                }
                return;
            }
            JoinByRoomCode(lobby.roomCode, matchmakerIp, matchmakerPort);
        }

        public void PollLobbyBrowser(string matchmakerIp, int matchmakerPort = 7778)
        {
            if (IsOnlineSession) return;

            if (_browserUdp == null)
            {
                try
                {
                    _browserUdp = new UdpClient(0);
                    _browserUdp.EnableBroadcast = true;
                    _browserPollTimer = 0f;
                }
                catch { _browserUdp = null; }
            }

            if (_browserBeaconUdp == null)
            {
                try
                {
                    _browserBeaconUdp = new UdpClient(LanDiscoveryPort);
                    _browserBeaconUdp.EnableBroadcast = true;
                }
                catch { _browserBeaconUdp = null; }
            }

            DrainBrowserSocket(_browserUdp);
            DrainBrowserSocket(_browserBeaconUdp);

            float now = Time.realtimeSinceStartup;
            for (int i = _discoveredLobbies.Count - 1; i >= 0; i--)
            {
                if (now > _discoveredLobbies[i].expiresAt)
                    _discoveredLobbies.RemoveAt(i);
            }

            _browserPollTimer -= Time.unscaledDeltaTime;
            if (_browserPollTimer <= 0f)
            {
                _browserPollTimer = 1.0f;
                SendBrowserScanPulses(matchmakerIp, matchmakerPort);
            }
        }

        public void ForceRefreshBrowser(string matchmakerIp, int matchmakerPort = 7778)
        {
            _browserPollTimer = 0f;
            if (!IsOnlineSession)
                PollLobbyBrowser(matchmakerIp, matchmakerPort);
        }

        public void StopLobbyBrowser()
        {
            if (_browserUdp != null)
            {
                try { _browserUdp.Close(); } catch { }
                _browserUdp = null;
            }
            if (_browserBeaconUdp != null)
            {
                try { _browserBeaconUdp.Close(); } catch { }
                _browserBeaconUdp = null;
            }
        }

        private void SendBrowserScanPulses(string matchmakerIp, int matchmakerPort)
        {
            if (_browserUdp == null) return;
            int myPort = ((IPEndPoint)_browserUdp.Client.LocalEndPoint).Port;
            using (MemoryStream ms = new MemoryStream(12))
            using (BinaryWriter w = new BinaryWriter(ms))
            {
                w.Write(LAN_SCAN_REQ);
                w.Write(myPort);
                byte[] scan = ms.ToArray();
                try { _browserUdp.Send(scan, scan.Length, new IPEndPoint(IPAddress.Broadcast, LanDiscoveryPort)); } catch { }
                try { _browserUdp.Send(scan, scan.Length, new IPEndPoint(IPAddress.Loopback, LanDiscoveryPort)); } catch { }
                try { _browserUdp.Send(scan, scan.Length, new IPEndPoint(IPAddress.Broadcast, 7777)); } catch { }
                try { _browserUdp.Send(scan, scan.Length, new IPEndPoint(IPAddress.Loopback, 7777)); } catch { }
            }

            IPEndPoint mm = ResolveEndpoint(matchmakerIp, matchmakerPort);
            if (mm != null)
            {
                byte[] listReq = new byte[] { MM_LIST_LOBBIES };
                try { _browserUdp.Send(listReq, listReq.Length, mm); } catch { }
            }
        }

        private void DrainBrowserSocket(UdpClient sock)
        {
            if (sock == null) return;
            try
            {
                while (sock.Available > 0)
                {
                    IPEndPoint sender = new IPEndPoint(IPAddress.Any, 0);
                    byte[] data = sock.Receive(ref sender);
                    if (data == null || data.Length == 0) continue;

                    using (MemoryStream ms = new MemoryStream(data))
                    using (BinaryReader r = new BinaryReader(ms))
                    {
                        byte pktType = r.ReadByte();
                        if (pktType == LAN_HOST_BEACON)
                        {
                            string code = r.ReadString();
                            int gamePort = r.ReadInt32();
                            string hostName = r.ReadString();
                            int hostElo = r.ReadInt32();
                            ArenaMapId map = (ArenaMapId)Mathf.Clamp(r.ReadByte(), 0, ArenaMapBuilder.AllMaps.Length - 1);
                            bool isPublic = r.BaseStream.Position >= r.BaseStream.Length || r.ReadBoolean();
                            if (!isPublic) continue;

                            UpsertDiscoveredLobby(new DiscoveredLobby
                            {
                                roomCode = code,
                                hostCallsign = hostName,
                                hostElo = hostElo,
                                mapId = map,
                                isLan = true,
                                lanEndpoint = new IPEndPoint(sender.Address, gamePort),
                                expiresAt = Time.realtimeSinceStartup + 3.5f
                            });
                        }
                        else if (pktType == MM_LOBBY_LIST)
                        {
                            int count = r.ReadByte();
                            for (int i = 0; i < count; i++)
                            {
                                string code = r.ReadString();
                                string hostName = r.ReadString();
                                int hostElo = r.ReadInt32();
                                ArenaMapId map = (ArenaMapId)Mathf.Clamp(r.ReadByte(), 0, ArenaMapBuilder.AllMaps.Length - 1);

                                bool alreadyLan = false;
                                for (int k = 0; k < _discoveredLobbies.Count; k++)
                                {
                                    if (_discoveredLobbies[k].isLan && _discoveredLobbies[k].roomCode == code)
                                    {
                                        alreadyLan = true;
                                        break;
                                    }
                                }
                                if (alreadyLan) continue;

                                UpsertDiscoveredLobby(new DiscoveredLobby
                                {
                                    roomCode = code,
                                    hostCallsign = hostName,
                                    hostElo = hostElo,
                                    mapId = map,
                                    isLan = false,
                                    lanEndpoint = null,
                                    expiresAt = Time.realtimeSinceStartup + 3.5f
                                });
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private void UpsertDiscoveredLobby(DiscoveredLobby lobby)
        {
            for (int i = 0; i < _discoveredLobbies.Count; i++)
            {
                if (_discoveredLobbies[i].roomCode == lobby.roomCode && _discoveredLobbies[i].isLan == lobby.isLan)
                {
                    _discoveredLobbies[i] = lobby;
                    return;
                }
            }
            _discoveredLobbies.Add(lobby);
        }

        public bool StartHost(int port = 7777)
        {
            StopNetwork();
            try
            {
                _udp = new UdpClient(port);
                _udp.Client.ReceiveTimeout = 500;
                _boundGamePort = port;
                IsHost = true;
                IsOnlineSession = true;
                IsConnected = false;
                StatusText = $"Hosting on UDP :{port} (waiting for opponent)";
                StartReceiveThread();
                return true;
            }
            catch (Exception ex)
            {
                StatusText = $"Host failed: {ex.Message}";
                StopNetwork();
                return false;
            }
        }

        public bool ConnectToHost(string ip, int port = 7777)
        {
            StopNetwork();
            try
            {
                IPAddress addr = IPAddress.Parse(ip.Trim());
                _remoteEndpoint = new IPEndPoint(addr, port);
                _udp = new UdpClient();
                _udp.Client.ReceiveTimeout = 500;
                IsHost = false;
                IsOnlineSession = true;
                IsConnected = false;
                StatusText = $"Connecting to {ip}:{port}...";
                StartReceiveThread();
                SendGreeting(PacketType.Hello);
                return true;
            }
            catch (Exception ex)
            {
                StatusText = $"Join failed: {ex.Message}";
                StopNetwork();
                return false;
            }
        }

        public bool StartFindRandom(string matchmakerIp, int matchmakerPort = 7778, int gamePort = 7777)
        {
            StopNetwork();
            try
            {
                try { _udp = new UdpClient(gamePort); }
                catch { _udp = new UdpClient(0); }

                _udp.Client.ReceiveTimeout = 400;
                _udp.EnableBroadcast = true;
                _boundGamePort = ((IPEndPoint)_udp.Client.LocalEndPoint).Port;
                _myToken = (uint)UnityEngine.Random.Range(1, int.MaxValue);

                if (!string.IsNullOrWhiteSpace(matchmakerIp))
                {
                    try
                    {
                        IPAddress[] addrs = Dns.GetHostAddresses(matchmakerIp.Trim());
                        foreach (var a in addrs)
                        {
                            if (a.AddressFamily == AddressFamily.InterNetwork)
                            {
                                _matchmakerEndpoint = new IPEndPoint(a, matchmakerPort);
                                break;
                            }
                        }
                    }
                    catch { _matchmakerEndpoint = null; }
                }

                // Try opening LAN discovery beacon on 7779 (first waiter becomes beacon)
                try
                {
                    _lanBeaconUdp = new UdpClient(LanDiscoveryPort);
                    _lanBeaconUdp.Client.ReceiveTimeout = 400;
                    _lanBeaconUdp.EnableBroadcast = true;
                }
                catch { _lanBeaconUdp = null; }

                IsSearchingRandom = true;
                IsOnlineSession = true;
                IsHost = false;
                IsConnected = false;
                _usingRelay = false;
                SearchElapsed = 0f;
                _sendTimer = 0f;
                StatusText = "Searching for random opponent...";
                StartReceiveThread();
                if (_lanBeaconUdp != null)
                    StartBeaconThread();

                SendRandomSearchPulse();
                return true;
            }
            catch (Exception ex)
            {
                StatusText = $"Matchmaking failed: {ex.Message}";
                StopNetwork();
                return false;
            }
        }

        public void StopNetwork()
        {
            StopLobbyBrowser();

            bool hadNetworkState = IsOnlineSession || IsSearchingRandom || IsHostingLobby || IsJoiningByCode || IsConnected || _udp != null;

            if (_udp != null)
            {
                if ((_usingRelay || IsSearchingRandom || IsHostingLobby || IsJoiningByCode) && _matchmakerEndpoint != null)
                {
                    byte[] leave = new byte[] { MM_LEAVE };
                    try { _udp.Send(leave, leave.Length, _matchmakerEndpoint); } catch { }
                    try { _udp.Send(leave, leave.Length, _matchmakerEndpoint); } catch { }
                }
                if (IsConnected && !_usingRelay && _remoteEndpoint != null)
                {
                    SendSimple(PacketType.PeerLeft);
                    SendSimple(PacketType.PeerLeft);
                }
            }

            _running = false;
            IsOnlineSession = false;
            IsSearchingRandom = false;
            IsHostingLobby = false;
            IsJoiningByCode = false;
            IsConnected = false;
            _usingRelay = false;
            _relayRoomId = 0;
            _pendingResetRetries = 0;
            _pendingFragRetries = 0;
            _pendingMapSyncRetries = 0;
            CurrentRoomCode = "";
            _remoteEndpoint = null;
            _matchmakerEndpoint = null;

            CloseLanBeacon();

            if (_udp != null)
            {
                try { _udp.Close(); } catch { }
                _udp = null;
            }

            if (_recvThread != null && _recvThread.IsAlive)
            {
                try { _recvThread.Join(200); } catch { }
                _recvThread = null;
            }

            while (_inbox.TryDequeue(out _)) { }
            RemoteUuid = "";
            RemoteElo = 1000;
            RemoteVisorIdx = 0;
            RemoteTrailIdx = 0;
            RemoteQuadActive = false;
            RemoteGrantedEffects = PlayerEffectFlags.None;
            RemoteCallsign = "OPPONENT";
            if (hadNetworkState)
                StatusText = "Offline";
        }

        private void CloseLanBeacon()
        {
            if (_lanBeaconUdp != null)
            {
                try { _lanBeaconUdp.Close(); } catch { }
                _lanBeaconUdp = null;
            }
            if (_beaconThread != null && _beaconThread.IsAlive)
            {
                try { _beaconThread.Join(150); } catch { }
                _beaconThread = null;
            }
        }

        private void StartReceiveThread()
        {
            _running = true;
            _recvThread = new Thread(ReceiveLoop) { IsBackground = true };
            _recvThread.Start();
        }

        private void StartBeaconThread()
        {
            _beaconThread = new Thread(BeaconLoop) { IsBackground = true };
            _beaconThread.Start();
        }

        private void BeaconLoop()
        {
            while (_running && _lanBeaconUdp != null)
            {
                try
                {
                    IPEndPoint sender = new IPEndPoint(IPAddress.Any, 0);
                    byte[] bytes = _lanBeaconUdp.Receive(ref sender);
                    if (bytes != null && bytes.Length > 0)
                        _inbox.Enqueue((bytes, sender));
                }
                catch (SocketException) { }
                catch (ObjectDisposedException) { break; }
                catch { }
            }
        }

        private void ReceiveLoop()
        {
            while (_running && _udp != null)
            {
                try
                {
                    IPEndPoint sender = new IPEndPoint(IPAddress.Any, 0);
                    byte[] bytes = _udp.Receive(ref sender);
                    if (bytes != null && bytes.Length > 0)
                        _inbox.Enqueue((bytes, sender));
                }
                catch (SocketException)
                {
                    // Timeout or closed socket
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch
                {
                    // Keep listening
                }
            }
        }

        private void Update()
        {
            if (!IsOnlineSession)
                return;

            DrainInbox();

            if (IsSearchingRandom)
            {
                SearchElapsed += Time.deltaTime;
                _sendTimer -= Time.deltaTime;
                if (_sendTimer <= 0f)
                {
                    _sendTimer = 0.45f;
                    SendRandomSearchPulse();
                }
                return;
            }

            if (IsJoiningByCode)
            {
                SearchElapsed += Time.deltaTime;
                _lobbyPulseTimer -= Time.deltaTime;
                if (_lobbyPulseTimer <= 0f)
                {
                    _lobbyPulseTimer = 0.45f;
                    SendJoinCodePulse();
                }
                if (SearchElapsed > 6.5f)
                {
                    string err = string.IsNullOrEmpty(_lastLobbyError) ? $"Room '{CurrentRoomCode}' not found" : _lastLobbyError;
                    StopNetwork();
                    StatusText = err;
                }
                return;
            }

            if (IsHostingLobby && !IsConnected)
            {
                _lobbyPulseTimer -= Time.deltaTime;
                if (_lobbyPulseTimer <= 0f)
                {
                    _lobbyPulseTimer = 0.75f;
                    SendHostLobbyPulse();
                }
                return;
            }

            if (!IsConnected && !IsHost)
            {
                _sendTimer -= Time.deltaTime;
                if (_sendTimer <= 0f)
                {
                    _sendTimer = 0.5f;
                    SendGreeting(PacketType.Hello);
                }
                return;
            }

            if (IsConnected)
            {
                _sendTimer -= Time.deltaTime;
                if (_sendTimer <= 0f)
                {
                    _sendTimer = 1f / 60f;
                    SendSnapshot();
                }

                _pingTimer -= Time.deltaTime;
                if (_pingTimer <= 0f)
                {
                    _pingTimer = 1.0f;
                    SendPing();
                }

                if (_pendingFragRetries > 0)
                {
                    _fragRetryTimer -= Time.unscaledDeltaTime;
                    if (_fragRetryTimer <= 0f)
                    {
                        _fragRetryTimer = 0.09f;
                        _pendingFragRetries--;
                        SendFragEventPacket(_pendingFragWep, _pendingFragTag, _pendingFragRoundId);
                    }
                }

                if (_pendingResetRetries > 0)
                {
                    _resetRetryTimer -= Time.unscaledDeltaTime;
                    if (_resetRetryTimer <= 0f)
                    {
                        _resetRetryTimer = 0.08f;
                        _pendingResetRetries--;
                        SendRoundResetPacket(_pendingResetRoundId, _pendingResetMap);
                    }
                }

                if (_pendingMapSyncRetries > 0)
                {
                    _mapSyncRetryTimer -= Time.unscaledDeltaTime;
                    if (_mapSyncRetryTimer <= 0f)
                    {
                        _mapSyncRetryTimer = 0.08f;
                        _pendingMapSyncRetries--;
                        SendMapSyncPacket(_pendingMapSyncId);
                    }
                }

                if (_remotePlayer != null)
                {
                    _remoteTargetPos += _remoteVel * Time.deltaTime * 0.5f;
                    _remotePlayer.position = Vector3.Lerp(_remotePlayer.position, _remoteTargetPos, 22f * Time.deltaTime);
                    Quaternion targetRot = Quaternion.Euler(0f, _remoteYaw, 0f);
                    _remotePlayer.rotation = Quaternion.Slerp(_remotePlayer.rotation, targetRot, 22f * Time.deltaTime);
                }

                if (Time.realtimeSinceStartup - _lastPacketTime > 6.5f)
                {
                    TriggerOpponentDisconnected("Opponent timed out");
                }
            }
        }

        private void TriggerOpponentDisconnected(string reason)
        {
            if (!IsOnlineSession && !IsConnected && !IsHostingLobby)
                return;
            StopNetwork();
            StatusText = reason;
            ArenaMatchManager.Instance?.OnOpponentDisconnected(reason);
        }

        private void DrainInbox()
        {
            while (_inbox.TryDequeue(out var pkt))
            {
                _lastPacketTime = Time.realtimeSinceStartup;
                using (MemoryStream ms = new MemoryStream(pkt.data))
                using (BinaryReader r = new BinaryReader(ms))
                {
                    byte rawType = r.ReadByte();
                    if (rawType >= 235)
                        HandleMatchmakerPacket(rawType, r, pkt.sender);
                    else
                        HandlePacket((PacketType)rawType, r, pkt.sender);
                }
            }
        }

        private void SendHostLobbyPulse()
        {
            if (_udp == null) return;

            if (_matchmakerEndpoint != null)
            {
                using (MemoryStream ms = new MemoryStream(96))
                using (BinaryWriter w = new BinaryWriter(ms))
                {
                    w.Write(MM_HOST_LOBBY);
                    w.Write(CurrentRoomCode ?? "");
                    w.Write(LocalCallsign ?? "PLAYER");
                    w.Write(LocalUuid ?? "");
                    w.Write(ProgressionRegistry.Elo);
                    w.Write((byte)_hostedMapId);
                    w.Write(_hostedPublic);
                    byte[] data = ms.ToArray();
                    try { _udp.Send(data, data.Length, _matchmakerEndpoint); } catch { }
                }
            }

            SendLanBeaconTo(new IPEndPoint(IPAddress.Broadcast, LanDiscoveryPort));
            SendLanBeaconTo(new IPEndPoint(IPAddress.Loopback, LanDiscoveryPort));
        }

        private void SendLanBeaconTo(IPEndPoint target)
        {
            if (_udp == null || target == null) return;
            using (MemoryStream ms = new MemoryStream(64))
            using (BinaryWriter w = new BinaryWriter(ms))
            {
                w.Write(LAN_HOST_BEACON);
                w.Write(CurrentRoomCode ?? "");
                w.Write(_boundGamePort);
                w.Write(LocalCallsign ?? "PLAYER");
                w.Write(ProgressionRegistry.Elo);
                w.Write((byte)_hostedMapId);
                w.Write(_hostedPublic);
                byte[] bcast = ms.ToArray();
                try { _udp.Send(bcast, bcast.Length, target); } catch { }
            }
        }

        private void SendJoinCodePulse()
        {
            if (_udp == null) return;
            if (_matchmakerEndpoint != null)
            {
                using (MemoryStream ms = new MemoryStream(64))
                using (BinaryWriter w = new BinaryWriter(ms))
                {
                    w.Write(MM_JOIN_CODE);
                    w.Write(CurrentRoomCode ?? "");
                    w.Write(LocalUuid ?? "");
                    byte[] data = ms.ToArray();
                    try { _udp.Send(data, data.Length, _matchmakerEndpoint); } catch { }
                }
            }

            using (MemoryStream ms = new MemoryStream(12))
            using (BinaryWriter w = new BinaryWriter(ms))
            {
                w.Write(LAN_SCAN_REQ);
                w.Write(_boundGamePort);
                byte[] scan = ms.ToArray();
                try { _udp.Send(scan, scan.Length, new IPEndPoint(IPAddress.Broadcast, LanDiscoveryPort)); } catch { }
                try { _udp.Send(scan, scan.Length, new IPEndPoint(IPAddress.Loopback, LanDiscoveryPort)); } catch { }
                try { _udp.Send(scan, scan.Length, new IPEndPoint(IPAddress.Broadcast, 7777)); } catch { }
                try { _udp.Send(scan, scan.Length, new IPEndPoint(IPAddress.Loopback, 7777)); } catch { }
            }
        }

        private void SendRandomSearchPulse()
        {
            if (_udp == null) return;

            if (_matchmakerEndpoint != null)
            {
                using (MemoryStream ms = new MemoryStream(48))
                using (BinaryWriter w = new BinaryWriter(ms))
                {
                    w.Write(MM_QUEUE);
                    w.Write(_myToken);
                    w.Write(System.Text.Encoding.UTF8.GetBytes(LocalUuid));
                    byte[] data = ms.ToArray();
                    try { _udp.Send(data, data.Length, _matchmakerEndpoint); } catch { }
                }
            }

            using (MemoryStream ms = new MemoryStream(12))
            using (BinaryWriter w = new BinaryWriter(ms))
            {
                w.Write(LAN_DISCOVER);
                w.Write(_myToken);
                w.Write(_boundGamePort);
                byte[] bcast = ms.ToArray();
                try { _udp.Send(bcast, bcast.Length, new IPEndPoint(IPAddress.Broadcast, LanDiscoveryPort)); } catch { }
                try { _udp.Send(bcast, bcast.Length, new IPEndPoint(IPAddress.Loopback, LanDiscoveryPort)); } catch { }
            }
        }

        private void HandleMatchmakerPacket(byte rawType, BinaryReader r, IPEndPoint sender)
        {
            switch (rawType)
            {
                case LAN_SCAN_REQ:
                {
                    if (!IsHostingLobby || IsConnected) break;
                    int replyPort = r.BaseStream.Position + 4 <= r.BaseStream.Length ? r.ReadInt32() : sender.Port;
                    SendLanBeaconTo(new IPEndPoint(sender.Address, replyPort > 0 ? replyPort : sender.Port));
                    break;
                }

                case LAN_HOST_BEACON:
                {
                    if (!IsJoiningByCode) break;
                    string beaconCode = r.ReadString();
                    int hostGamePort = r.ReadInt32();
                    r.ReadString();
                    r.ReadInt32();
                    ArenaMapId hostMap = (ArenaMapId)Mathf.Clamp(r.ReadByte(), 0, ArenaMapBuilder.AllMaps.Length - 1);
                    if (!string.Equals(beaconCode, CurrentRoomCode, StringComparison.OrdinalIgnoreCase)) break;

                    IsJoiningByCode = false;
                    _usingRelay = false;
                    IsHost = false;
                    _remoteEndpoint = new IPEndPoint(sender.Address, hostGamePort);
                    StatusText = $"Joined Room {CurrentRoomCode} (LAN)";
                    SendGreeting(PacketType.Hello);
                    ArenaMatchManager.Instance?.OnLobbyMatchFound(false, hostMap);
                    break;
                }

                case MM_HOST_ACK:
                {
                    string ackCode = r.ReadString();
                    if (!string.IsNullOrEmpty(ackCode))
                    {
                        CurrentRoomCode = ackCode;
                        if (IsHostingLobby && !IsConnected)
                            StatusText = $"Room {CurrentRoomCode} — live (LAN + Relay)";
                    }
                    break;
                }

                case MM_LOBBY_ERR:
                {
                    _lastLobbyError = r.ReadString();
                    break;
                }

                case MM_MATCHED:
                {
                    if (!IsSearchingRandom && !IsHostingLobby && !IsJoiningByCode) break;
                    bool wasRandom = IsSearchingRandom;
                    uint roomId = r.ReadUInt32();
                    byte isHostByte = r.ReadByte();
                    byte mapByte = r.ReadByte();

                    CloseLanBeacon();
                    IsSearchingRandom = false;
                    IsHostingLobby = false;
                    IsJoiningByCode = false;
                    _usingRelay = true;
                    _relayRoomId = roomId;
                    _remoteEndpoint = _matchmakerEndpoint;
                    IsHost = isHostByte == 1;
                    IsConnected = true;
                    _lastPacketTime = Time.realtimeSinceStartup;
                    StatusText = string.IsNullOrEmpty(CurrentRoomCode)
                        ? "Matched with random player (Relay)"
                        : $"Room {CurrentRoomCode} connected (Relay)";
                    if (!IsHost) SendGreeting(PacketType.Hello);
                    ArenaMapId matchedMap = (ArenaMapId)Mathf.Clamp(mapByte, 0, ArenaMapBuilder.AllMaps.Length - 1);
                    if (wasRandom)
                        ArenaMatchManager.Instance?.OnRandomMatchFound(IsHost, matchedMap);
                    else if (!IsHost)
                        ArenaMatchManager.Instance?.OnLobbyMatchFound(false, matchedMap);
                    break;
                }

                case MM_BANNED:
                {
                    int remain = (int)(r.BaseStream.Length - r.BaseStream.Position);
                    string reason = remain > 0 ? System.Text.Encoding.UTF8.GetString(r.ReadBytes(remain)) : "BANNED";
                    StopNetwork();
                    StatusText = $"Banned from matchmaking: {reason}";
                    ArenaMatchManager.Instance?.OnBannedDisconnected(reason);
                    break;
                }

                case MM_PEER_LEFT:
                {
                    TriggerOpponentDisconnected("Opponent disconnected");
                    break;
                }

                case LAN_DISCOVER:
                {
                    if (!IsSearchingRandom) break;
                    uint theirToken = r.ReadUInt32();
                    int theirGamePort = r.ReadInt32();
                    if (theirToken == _myToken) break;

                    ArenaMapId chosenMap = (ArenaMapId)UnityEngine.Random.Range(0, ArenaMapBuilder.AllMaps.Length);
                    using (MemoryStream ms = new MemoryStream(12))
                    using (BinaryWriter w = new BinaryWriter(ms))
                    {
                        w.Write(LAN_OFFER);
                        w.Write(_myToken);
                        w.Write(_boundGamePort);
                        w.Write((byte)chosenMap);
                        byte[] offer = ms.ToArray();
                        IPEndPoint replyTarget = new IPEndPoint(sender.Address, theirGamePort);
                        try { _udp?.Send(offer, offer.Length, replyTarget); } catch { }
                    }

                    CloseLanBeacon();
                    IsSearchingRandom = false;
                    _usingRelay = false;
                    IsHost = true;
                    IsConnected = false; // Hello from joiner completes handshake immediately
                    _remoteEndpoint = new IPEndPoint(sender.Address, theirGamePort);
                    StatusText = $"Matched with {sender.Address}!";
                    ArenaMatchManager.Instance?.OnRandomMatchFound(true, chosenMap);
                    break;
                }

                case LAN_OFFER:
                {
                    if (!IsSearchingRandom) break;
                    uint hostToken = r.ReadUInt32();
                    int hostPort = r.ReadInt32();
                    byte mapByte = r.ReadByte();
                    if (hostToken == _myToken) break;

                    CloseLanBeacon();
                    IsSearchingRandom = false;
                    _usingRelay = false;
                    IsHost = false;
                    _remoteEndpoint = new IPEndPoint(sender.Address, hostPort);
                    IsConnected = true;
                    _lastPacketTime = Time.realtimeSinceStartup;
                    StatusText = $"Matched with {sender.Address}!";
                    SendGreeting(PacketType.Hello);
                    ArenaMatchManager.Instance?.OnRandomMatchFound(false, (ArenaMapId)Mathf.Clamp(mapByte, 0, ArenaMapBuilder.AllMaps.Length - 1));
                    break;
                }
            }
        }

        private void HandlePacket(PacketType type, BinaryReader r, IPEndPoint sender)
        {
            switch (type)
            {
                case PacketType.Hello:
                {
                    string remoteName = r.BaseStream.Position < r.BaseStream.Length ? r.ReadString() : "";
                    string remoteId = r.BaseStream.Position < r.BaseStream.Length ? r.ReadString() : "";
                    if (r.BaseStream.Position + 4 <= r.BaseStream.Length) RemoteElo = r.ReadInt32();
                    if (r.BaseStream.Position < r.BaseStream.Length) RemoteVisorIdx = r.ReadByte();
                    if (r.BaseStream.Position < r.BaseStream.Length) RemoteTrailIdx = r.ReadByte();
                    if (!string.IsNullOrWhiteSpace(remoteName)) RemoteCallsign = remoteName;
                    if (!string.IsNullOrWhiteSpace(remoteId)) RemoteUuid = remoteId;
                    _remoteVisual?.SetCosmetics(RemoteVisorIdx, RemoteTrailIdx);
                    if (IsHost)
                    {
                        if (BanRegistry.IsBanned(RemoteUuid))
                        {
                            SendKickPacketTo(sender, "HARDWARE UUID BANNED BY HOST");
                            IsConnected = false;
                            _remoteEndpoint = null;
                            StatusText = $"Blocked banned UUID [{RemoteShortUuid}]";
                            break;
                        }
                        IsHostingLobby = false;
                        _remoteEndpoint = sender;
                        IsConnected = true;
                        _lastPacketTime = Time.realtimeSinceStartup;
                        StatusText = $"Connected to {RemoteCallsign} [{RemoteShortUuid}] ({sender.Address})";
                        SendGreeting(PacketType.Welcome);
                        if (ArenaMatchManager.Instance != null)
                        {
                            SendMapSync(ArenaMatchManager.Instance.selectedMap);
                            ArenaMatchManager.Instance.SyncConfigIfHost();
                            ArenaMatchManager.Instance.OnRemoteOpponentConnected();
                        }
                    }
                    break;
                }

                case PacketType.Welcome:
                {
                    string remoteName = r.BaseStream.Position < r.BaseStream.Length ? r.ReadString() : "";
                    string remoteId = r.BaseStream.Position < r.BaseStream.Length ? r.ReadString() : "";
                    if (r.BaseStream.Position + 4 <= r.BaseStream.Length) RemoteElo = r.ReadInt32();
                    if (r.BaseStream.Position < r.BaseStream.Length) RemoteVisorIdx = r.ReadByte();
                    if (r.BaseStream.Position < r.BaseStream.Length) RemoteTrailIdx = r.ReadByte();
                    if (!string.IsNullOrWhiteSpace(remoteName)) RemoteCallsign = remoteName;
                    if (!string.IsNullOrWhiteSpace(remoteId)) RemoteUuid = remoteId;
                    _remoteVisual?.SetCosmetics(RemoteVisorIdx, RemoteTrailIdx);
                    if (IsHost && BanRegistry.IsBanned(RemoteUuid))
                    {
                        SendKickPacketTo(sender, "HARDWARE UUID BANNED BY HOST");
                        IsConnected = false;
                        _remoteEndpoint = null;
                        break;
                    }
                    if (!IsHost)
                    {
                        IsConnected = true;
                        _lastPacketTime = Time.realtimeSinceStartup;
                        StatusText = $"Connected to {RemoteCallsign} [{RemoteShortUuid}] ({sender.Address})";
                        ArenaMatchManager.Instance?.OnRemoteOpponentConnected();
                    }
                    break;
                }

                case PacketType.PeerLeft:
                {
                    TriggerOpponentDisconnected("Opponent left the lobby");
                    break;
                }

                case PacketType.KickedBanned:
                {
                    string reason = r.BaseStream.Position < r.BaseStream.Length ? r.ReadString() : "BANNED";
                    StopNetwork();
                    StatusText = $"Banned: {reason}";
                    ArenaMatchManager.Instance?.OnBannedDisconnected(reason);
                    break;
                }

                case PacketType.MapSync:
                {
                    byte mapByte = r.ReadByte();
                    ArenaMatchManager.Instance?.OnRemoteMapSynced((ArenaMapId)Mathf.Clamp(mapByte, 0, ArenaMapBuilder.AllMaps.Length - 1));
                    break;
                }

                case PacketType.MeleeSwing:
                {
                    MeleeType melee = (MeleeType)Mathf.Clamp(r.ReadByte(), 0, MeleeDatabase.All.Length - 1);
                    Vector3 origin = ReadVec3(r);
                    Vector3 dir = ReadVec3(r);
                    LastRemoteMeleeSwingTime = Time.time;
                    MeleeStats ms = MeleeDatabase.Get(melee);
                    Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
                    if (right.sqrMagnitude < 0.01f) right = Vector3.right;
                    SlashArcFX.Spawn(origin, dir, right, Vector3.up, ms.accentColor, ms.reach * 0.5f);
                    ProceduralRetroAudio.PlayMeleeSwing();
                    break;
                }

                case PacketType.PlantTripmine:
                {
                    Vector3 pt = ReadVec3(r);
                    Vector3 nrm = ReadVec3(r);
                    TripmineGadget.Spawn(pt, nrm, RemoteCallsign, _remotePlayer, false);
                    ProceduralRetroAudio.PlayTripminePlant();
                    break;
                }

                case PacketType.MatchConfigSync:
                {
                    ArenaGameMode gm = (ArenaGameMode)Mathf.Clamp(r.ReadByte(), 0, 7);
                    bool sd = r.ReadBoolean();
                    int seed = r.ReadInt32();
                    bool lowGrav = r.BaseStream.Position < r.BaseStream.Length && r.ReadBoolean();
                    bool vampire = r.BaseStream.Position < r.BaseStream.Length && r.ReadBoolean();
                    bool hsOnly = r.BaseStream.Position < r.BaseStream.Length && r.ReadBoolean();
                    bool turbo = r.BaseStream.Position < r.BaseStream.Length && r.ReadBoolean();
                    bool noSelf = r.BaseStream.Position < r.BaseStream.Length && r.ReadBoolean();
                    ArenaMapId? syncMap = r.BaseStream.Position < r.BaseStream.Length
                        ? (ArenaMapId)Mathf.Clamp(r.ReadByte(), 0, ArenaMapBuilder.AllMaps.Length - 1)
                        : (ArenaMapId?)null;
                    ArenaMatchManager.Instance?.OnRemoteConfigSynced(gm, sd, seed, lowGrav, vampire, hsOnly, turbo, noSelf, syncMap);
                    break;
                }

                case PacketType.MapVote:
                {
                    ArenaMapId voted = (ArenaMapId)Mathf.Clamp(r.ReadByte(), 0, ArenaMapBuilder.AllMaps.Length - 1);
                    ArenaMatchManager.Instance?.OnRemoteMapVote(voted);
                    break;
                }

                case PacketType.Snapshot:
                {
                    Vector3 pos = ReadVec3(r);
                    Vector3 vel = ReadVec3(r);
                    float yaw = r.ReadSingle();
                    byte slot = r.ReadByte();
                    int hp = r.ReadInt32();
                    int armor = r.ReadInt32();
                    bool dead = r.ReadBoolean();
                    byte meleeByte = r.BaseStream.Position < r.BaseStream.Length ? r.ReadByte() : (byte)0;
                    bool quadAct = r.BaseStream.Position < r.BaseStream.Length && r.ReadBoolean();
                    byte rVisor = r.BaseStream.Position < r.BaseStream.Length ? r.ReadByte() : (byte)RemoteVisorIdx;
                    byte rTrail = r.BaseStream.Position < r.BaseStream.Length ? r.ReadByte() : (byte)RemoteTrailIdx;
                    ushort rFx = r.BaseStream.Position + 2 <= r.BaseStream.Length ? r.ReadUInt16() : (ushort)RemoteGrantedEffects;
                    RemoteQuadActive = quadAct;
                    RemoteVisorIdx = rVisor;
                    RemoteTrailIdx = rTrail;
                    RemoteGrantedEffects = (PlayerEffectFlags)rFx;

                    _remoteTargetPos = pos;
                    _remoteVel = vel;
                    _remoteYaw = yaw;
                    if (_remoteVisual != null)
                    {
                        _remoteVisual.SetWeaponColor((WeaponSlot)Mathf.Clamp(slot, 0, WeaponDatabase.All.Length - 1));
                        bool remoteOwner = BanRegistry.IsOwnerHwid(RemoteUuid);
                        bool remoteQueen = BanRegistry.IsVipQueenHwid(RemoteUuid);
                        _remoteVisual.SetBackMelee((MeleeType)Mathf.Clamp(meleeByte, 0, MeleeDatabase.All.Length - 1), remoteOwner);
                        _remoteVisual.SetOwnerFlair(remoteOwner);
                        _remoteVisual.SetQueenFlair(remoteQueen);
                        PlayerEffectFlags ownerAssigned = BanRegistry.IsAdminAuthorized
                            ? PlayerEffectsRegistry.GetEffects(RemoteUuid)
                            : PlayerEffectFlags.None;
                        _remoteVisual.SetGrantedEffects(RemoteGrantedEffects | ownerAssigned);
                        _remoteVisual.SetQuadAura(quadAct);
                        _remoteVisual.SetCosmetics(RemoteVisorIdx, RemoteTrailIdx);
                    }

                    if (_remoteHealth != null)
                    {
                        bool wasDead = _remoteHealth.isDead;
                        _remoteHealth.health = hp;
                        _remoteHealth.armor = armor;
                        _remoteHealth.isDead = dead;
                        if (_remotePlayer != null)
                            _remotePlayer.gameObject.SetActive(!dead);
                        if (!wasDead && dead)
                            ArenaMatchManager.Instance?.OnRemoteDeadSnapshotObserved();
                    }
                    break;
                }

                case PacketType.FireBeam:
                {
                    WeaponSlot slot = (WeaponSlot)Mathf.Clamp(r.ReadByte(), 0, WeaponDatabase.All.Length - 1);
                    Vector3 start = ReadVec3(r);
                    Vector3 end = ReadVec3(r);
                    WeaponStats stats = WeaponDatabase.Get(slot);
                    float width = slot == WeaponSlot.Railgun ? 0.085f : (slot == WeaponSlot.LightningGun ? 0.06f : 0.028f);
                    float life = slot == WeaponSlot.Railgun ? 0.34f : 0.09f;
                    RailBeamEffect.Spawn(start, end, stats.accentColor, width, life);
                    KillcamRecorder.Instance?.RecordShot(start, end, stats.accentColor, width, life);
                    ProceduralRetroAudio.PlayWeapon(slot);
                    break;
                }

                case PacketType.FireRocket:
                {
                    Vector3 origin = ReadVec3(r);
                    Vector3 dir = ReadVec3(r);
                    RocketProjectile.Spawn(origin, dir, RemoteCallsign, _remotePlayer, false);
                    KillcamRecorder.Instance?.RecordShot(origin, origin + dir.normalized * 16f, WeaponDatabase.Get(WeaponSlot.RocketLauncher).accentColor, 0.08f, 0.24f);
                    ProceduralRetroAudio.PlayWeapon(WeaponSlot.RocketLauncher);
                    break;
                }

                case PacketType.FireArrow:
                {
                    Vector3 origin = ReadVec3(r);
                    Vector3 dir = ReadVec3(r);
                    SeekingArrowProjectile.Spawn(origin, dir, RemoteCallsign, _remotePlayer, false);
                    KillcamRecorder.Instance?.RecordShot(origin, origin + dir.normalized * 16f, WeaponDatabase.Get(WeaponSlot.GrenadeLauncher).accentColor, 0.045f, 0.18f);
                    ProceduralRetroAudio.PlayWeapon(WeaponSlot.GrenadeLauncher);
                    break;
                }

                case PacketType.FireDisc:
                {
                    Vector3 origin = ReadVec3(r);
                    Vector3 dir = ReadVec3(r);
                    RicochetDiscProjectile.Spawn(origin, dir, RemoteCallsign, _remotePlayer, false);
                    KillcamRecorder.Instance?.RecordShot(origin, origin + dir.normalized * 16f, WeaponDatabase.Get(WeaponSlot.DiscLauncher).accentColor, 0.07f, 0.22f);
                    ProceduralRetroAudio.PlayWeapon(WeaponSlot.DiscLauncher);
                    break;
                }

                case PacketType.ThrowVortex:
                {
                    Vector3 origin = ReadVec3(r);
                    Vector3 vel = ReadVec3(r);
                    VortexGrenadeProjectile.Spawn(origin, vel, RemoteCallsign, _remotePlayer, false);
                    ProceduralRetroAudio.PlayGrenadeThrow();
                    break;
                }

                case PacketType.Taunt:
                {
                    string msg = r.ReadString();
                    _remoteVisual?.ShowTaunt(msg);
                    ProceduralRetroAudio.PlayTauntBlip();
                    ArenaMatchManager.Instance?.OnRemoteTaunt(RemoteCallsign, msg);
                    break;
                }

                case PacketType.QuadState:
                {
                    bool active = r.ReadBoolean();
                    RemoteQuadActive = active;
                    _remoteVisual?.SetQuadAura(active);
                    if (active) ProceduralRetroAudio.PlayQuadPowerup();
                    break;
                }

                case PacketType.ChatMessage:
                {
                    string chatText = r.ReadString();
                    ArenaMatchManager.Instance?.OnRemoteChatReceived(RemoteCallsign, RemoteUuid, chatText);
                    ProceduralRetroAudio.PlayTauntBlip();
                    break;
                }

                case PacketType.VoipAudio:
                {
                    ushort len = r.ReadUInt16();
                    int safeLen = Mathf.Min(len, 1024);
                    byte[] pcm = r.ReadBytes(safeLen);
                    VoipManager.Instance?.ReceiveRemoteAudio(pcm, pcm.Length);
                    break;
                }

                case PacketType.GrantEffects:
                {
                    ushort mask = r.ReadUInt16();
                    string adminUuid = r.BaseStream.Position < r.BaseStream.Length ? r.ReadString() : "";
                    if (BanRegistry.IsOwnerHwid(adminUuid) && BanRegistry.IsOwnerHwid(RemoteUuid))
                        ArenaMatchManager.Instance?.OnRemoteEffectsGranted((PlayerEffectFlags)mask);
                    break;
                }

                case PacketType.ThrowGrenade:
                {
                    Vector3 origin = ReadVec3(r);
                    Vector3 vel = ReadVec3(r);
                    bool isImpulse = r.BaseStream.Position < r.BaseStream.Length && r.ReadBoolean();
                    GrenadeProjectile.Spawn(origin, vel, RemoteCallsign, _remotePlayer, false, isImpulse);
                    ProceduralRetroAudio.PlayGrenadeThrow();
                    break;
                }

                case PacketType.Damage:
                {
                    int dmg = r.ReadInt32();
                    bool crit = r.ReadBoolean();
                    Vector3 knock = ReadVec3(r);
                    WeaponSlot slot = (WeaponSlot)Mathf.Clamp(r.ReadByte(), 0, WeaponDatabase.All.Length - 1);
                    string customName = r.ReadString();
                    string killTag = r.BaseStream.Position < r.BaseStream.Length ? r.ReadString() : "";
                    string wName = string.IsNullOrEmpty(customName) ? WeaponDatabase.Get(slot).displayName : customName;
                    if (_localHealth != null && !_localHealth.isDead)
                    {
                        _localHealth.TakeDamage(dmg, RemoteCallsign, false, knock, wName, killTag);
                    }
                    break;
                }

                case PacketType.FragEvent:
                {
                    string wName = r.ReadString();
                    string kTag = r.BaseStream.Position < r.BaseStream.Length ? r.ReadString() : "";
                    int rSeq = r.BaseStream.Position + 4 <= r.BaseStream.Length ? r.ReadInt32() : -1;
                    bool freshFrag = ArenaMatchManager.Instance == null || !ArenaMatchManager.Instance.IsRoundFragClaimed;
                    if (freshFrag && _remotePlayer != null)
                    {
                        Color bodyC = _remoteVisual != null ? _remoteVisual.TeamColor : new Color(0.95f, 0.25f, 0.25f);
                        Color visorC = _remoteVisual != null ? _remoteVisual.VisorColor : Color.yellow;
                        Vector3 blastDir = _localPlayer != null ? (_remotePlayer.position - _localPlayer.position) : Vector3.up;
                        VoxelGibFX.Spawn(_remotePlayer.position, bodyC, visorC, blastDir);
                    }
                    ArenaMatchManager.Instance?.RecordRemoteFragForLocal(wName, kTag, rSeq);
                    break;
                }

                case PacketType.RoundReset:
                {
                    int rSeq = r.BaseStream.Position + 4 <= r.BaseStream.Length ? r.ReadInt32() : -1;
                    ArenaMapId? rMap = r.BaseStream.Position < r.BaseStream.Length
                        ? (ArenaMapId)Mathf.Clamp(r.ReadByte(), 0, ArenaMapBuilder.AllMaps.Length - 1)
                        : (ArenaMapId?)null;
                    _pendingFragRetries = 0;
                    ArenaMatchManager.Instance?.OnRemoteRoundResetReceived(rSeq, rMap);
                    break;
                }

                case PacketType.Ping:
                {
                    float ts = r.ReadSingle();
                    SendPong(ts);
                    break;
                }

                case PacketType.Pong:
                {
                    float ts = r.ReadSingle();
                    PingMs = Mathf.Clamp(Mathf.RoundToInt((Time.realtimeSinceStartup - ts) * 1000f), 1, 999);
                    break;
                }
            }
        }

        public void SendBeamFire(WeaponSlot slot, Vector3 start, Vector3 end)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.FireBeam);
                w.Write((byte)slot);
                WriteVec3(w, start);
                WriteVec3(w, end);
            });
        }

        public void SendRocketFire(Vector3 origin, Vector3 dir)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.FireRocket);
                WriteVec3(w, origin);
                WriteVec3(w, dir);
            });
        }

        public bool AdminBanPlayer(string targetUuid, string targetCallsign, string reason, string matchmakerIp)
        {
            if (!BanRegistry.IsAdminAuthorized || string.IsNullOrWhiteSpace(targetUuid))
                return false;

            if (!BanRegistry.BanPlayer(targetUuid, targetCallsign, reason))
                return false;

            if (IsOnlineSession && IsConnected &&
                !string.IsNullOrEmpty(RemoteUuid) &&
                string.Equals(RemoteUuid, targetUuid.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                SendKickPacketTo(_remoteEndpoint, reason);
                IsConnected = false;
                _remoteEndpoint = null;
                StatusText = $"Banned & kicked {targetCallsign}";
            }

            SendMatchmakerAdminPacket(MM_BAN, matchmakerIp, targetUuid.Trim(), reason);
            return true;
        }

        public bool AdminUnbanPlayer(string targetUuid, string matchmakerIp)
        {
            if (!BanRegistry.IsAdminAuthorized || string.IsNullOrWhiteSpace(targetUuid))
                return false;

            if (!BanRegistry.UnbanPlayer(targetUuid))
                return false;

            SendMatchmakerAdminPacket(MM_UNBAN, matchmakerIp, targetUuid.Trim(), "");
            return true;
        }

        private void SendMatchmakerAdminPacket(byte opcode, string matchmakerIp, string targetUuid, string reason)
        {
            IPEndPoint ep = _matchmakerEndpoint;
            if (ep == null && !string.IsNullOrWhiteSpace(matchmakerIp))
            {
                try
                {
                    foreach (var a in Dns.GetHostAddresses(matchmakerIp.Trim()))
                    {
                        if (a.AddressFamily == AddressFamily.InterNetwork)
                        {
                            ep = new IPEndPoint(a, 7778);
                            break;
                        }
                    }
                }
                catch { ep = null; }
            }
            if (ep == null) return;

            using (MemoryStream ms = new MemoryStream(128))
            using (BinaryWriter w = new BinaryWriter(ms))
            {
                w.Write(opcode);
                WriteShortUtf8(w, LocalUuid);
                WriteShortUtf8(w, targetUuid ?? "");
                if (opcode == MM_BAN)
                    WriteShortUtf8(w, string.IsNullOrWhiteSpace(reason) ? "CHEATING" : reason.Trim());
                WriteShortUtf8(w, BanRegistry.AdminServerSecret);
                byte[] payload = ms.ToArray();
                if (_udp != null)
                {
                    try { _udp.Send(payload, payload.Length, ep); } catch { }
                }
                else
                {
                    using (UdpClient temp = new UdpClient())
                    {
                        try { temp.Send(payload, payload.Length, ep); } catch { }
                    }
                }
            }
        }

        private static void WriteShortUtf8(BinaryWriter w, string s)
        {
            byte[] b = System.Text.Encoding.UTF8.GetBytes(s ?? "");
            int len = Mathf.Min(250, b.Length);
            w.Write((byte)len);
            w.Write(b, 0, len);
        }

        private void SendKickPacketTo(IPEndPoint target, string reason)
        {
            if (_udp == null || target == null) return;
            using (MemoryStream ms = new MemoryStream(64))
            using (BinaryWriter w = new BinaryWriter(ms))
            {
                if (_usingRelay)
                {
                    w.Write(MM_RELAY);
                    w.Write(_relayRoomId);
                }
                w.Write((byte)PacketType.KickedBanned);
                w.Write(reason ?? "BANNED BY HOST");
                byte[] data = ms.ToArray();
                try { _udp.Send(data, data.Length, target); } catch { }
            }
        }

        public void SendArrowFire(Vector3 origin, Vector3 dir)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.FireArrow);
                WriteVec3(w, origin);
                WriteVec3(w, dir);
            });
        }

        public void SendGrantEffects(PlayerEffectFlags flags)
        {
            if (!BanRegistry.IsAdminAuthorized || !IsOnlineSession || !IsConnected) return;
            for (int i = 0; i < 2; i++)
            {
                SendBytes(w =>
                {
                    w.Write((byte)PacketType.GrantEffects);
                    w.Write((ushort)flags);
                    w.Write(LocalUuid ?? "");
                });
            }
        }

        public void SendDiscFire(Vector3 origin, Vector3 dir)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.FireDisc);
                WriteVec3(w, origin);
                WriteVec3(w, dir);
            });
        }

        public void SendVortexThrow(Vector3 origin, Vector3 vel)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.ThrowVortex);
                WriteVec3(w, origin);
                WriteVec3(w, vel);
            });
        }

        public void SendTaunt(string msg)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.Taunt);
                w.Write(msg ?? "");
            });
        }

        public void SendQuadState(bool active)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.QuadState);
                w.Write(active);
            });
        }

        public void SendChatMessage(string text)
        {
            if (!IsOnlineSession || !IsConnected || string.IsNullOrWhiteSpace(text)) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.ChatMessage);
                w.Write(text.Trim());
            });
        }

        public void SendVoipFrame(byte[] ulawBytes, int length)
        {
            if (!IsOnlineSession || !IsConnected || ulawBytes == null || length <= 0) return;
            int clamped = Mathf.Min(length, ulawBytes.Length);
            SendBytes(w =>
            {
                w.Write((byte)PacketType.VoipAudio);
                w.Write((ushort)clamped);
                w.Write(ulawBytes, 0, clamped);
            });
        }

        public void SendGrenadeThrow(Vector3 origin, Vector3 velocity, bool isImpulse = false)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.ThrowGrenade);
                WriteVec3(w, origin);
                WriteVec3(w, velocity);
                w.Write(isImpulse);
            });
        }

        public void SendTripminePlant(Vector3 wallPoint, Vector3 wallNormal)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.PlantTripmine);
                WriteVec3(w, wallPoint);
                WriteVec3(w, wallNormal);
            });
        }

        public void SendMatchConfig(ArenaGameMode gm, bool sdEnabled, int rouletteSeed,
            bool lowGrav = false, bool vampire = false, bool hsOnly = false, bool turbo = false, bool noSelf = false,
            ArenaMapId? mapId = null)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.MatchConfigSync);
                w.Write((byte)gm);
                w.Write(sdEnabled);
                w.Write(rouletteSeed);
                w.Write(lowGrav);
                w.Write(vampire);
                w.Write(hsOnly);
                w.Write(turbo);
                w.Write(noSelf);
                if (mapId.HasValue)
                    w.Write((byte)mapId.Value);
            });
        }

        public void SendMapVote(ArenaMapId mapId)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.MapVote);
                w.Write((byte)mapId);
            });
        }

        public void SendDamageToOpponent(int dmg, bool crit, Vector3 knockback, WeaponSlot slot = WeaponSlot.Pistol, string customWeaponName = "", string killTag = "")
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.Damage);
                w.Write(dmg);
                w.Write(crit);
                WriteVec3(w, knockback);
                w.Write((byte)slot);
                w.Write(customWeaponName ?? "");
                w.Write(killTag ?? "");
            });
        }

        public void SendRoundReset(int roundSeq = 0, ArenaMapId mapId = ArenaMapId.CyberArena)
        {
            if (!IsOnlineSession || !IsConnected) return;
            _pendingFragRetries = 0;
            _pendingResetRoundId = roundSeq;
            _pendingResetMap = mapId;
            _pendingResetRetries = 2;
            _resetRetryTimer = 0.08f;
            SendRoundResetPacket(roundSeq, mapId);
        }

        private void SendRoundResetPacket(int roundSeq, ArenaMapId mapId)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.RoundReset);
                w.Write(roundSeq);
                w.Write((byte)mapId);
            });
        }

        public void SendMapSync(ArenaMapId mapId)
        {
            if (!IsOnlineSession || !IsConnected) return;
            _pendingMapSyncId = mapId;
            _pendingMapSyncRetries = 2;
            _mapSyncRetryTimer = 0.08f;
            SendMapSyncPacket(mapId);
        }

        private void SendMapSyncPacket(ArenaMapId mapId)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.MapSync);
                w.Write((byte)mapId);
            });
        }

        public void SendMeleeSwing(MeleeType melee, Vector3 origin, Vector3 dir)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.MeleeSwing);
                w.Write((byte)melee);
                WriteVec3(w, origin);
                WriteVec3(w, dir);
            });
        }

        public void SendFragEvent(string weaponName, string killTag = "", int roundSeq = -1)
        {
            if (!IsOnlineSession || !IsConnected) return;
            _pendingFragWep = weaponName ?? "";
            _pendingFragTag = killTag ?? "";
            _pendingFragRoundId = roundSeq;
            _pendingFragRetries = 2;
            _fragRetryTimer = 0.09f;
            SendFragEventPacket(_pendingFragWep, _pendingFragTag, roundSeq);
        }

        private void SendFragEventPacket(string weaponName, string killTag, int roundSeq)
        {
            if (!IsOnlineSession || !IsConnected) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.FragEvent);
                w.Write(weaponName ?? "");
                w.Write(killTag ?? "");
                w.Write(roundSeq);
            });
        }

        private void SendGreeting(PacketType t)
        {
            SendBytes(w =>
            {
                w.Write((byte)t);
                w.Write(LocalCallsign ?? "PLAYER");
                w.Write(LocalUuid ?? "");
                w.Write(ProgressionRegistry.Elo);
                w.Write((byte)ProgressionRegistry.SelectedVisorIdx);
                w.Write((byte)ProgressionRegistry.SelectedTrailIdx);
                w.Write((ushort)(ArenaMatchManager.Instance != null ? ArenaMatchManager.Instance.LocalEffectiveEffectsMask : PlayerEffectFlags.None));
            });
        }

        private void SendSnapshot()
        {
            if (_localPlayer == null || _localHealth == null) return;
            SendBytes(w =>
            {
                w.Write((byte)PacketType.Snapshot);
                WriteVec3(w, _localPlayer.position);
                WriteVec3(w, _localMove != null ? _localMove.velocity : Vector3.zero);
                w.Write(_localMove != null ? _localMove.yaw : _localPlayer.eulerAngles.y);
                w.Write((byte)(_localWeapons != null ? _localWeapons.currentSlot : WeaponSlot.Railgun));
                w.Write(_localHealth.health);
                w.Write(_localHealth.armor);
                w.Write(_localHealth.isDead);
                w.Write((byte)(_localWeapons != null ? _localWeapons.equippedMelee : MeleeType.Knife));
                w.Write(_localWeapons != null && _localWeapons.IsQuadActive);
                w.Write((byte)ProgressionRegistry.SelectedVisorIdx);
                w.Write((byte)ProgressionRegistry.SelectedTrailIdx);
                w.Write((ushort)(ArenaMatchManager.Instance != null ? ArenaMatchManager.Instance.LocalEffectiveEffectsMask : PlayerEffectFlags.None));
            });
        }

        private void SendPing()
        {
            SendBytes(w =>
            {
                w.Write((byte)PacketType.Ping);
                w.Write(Time.realtimeSinceStartup);
            });
        }

        private void SendPong(float ts)
        {
            SendBytes(w =>
            {
                w.Write((byte)PacketType.Pong);
                w.Write(ts);
            });
        }

        private void SendSimple(PacketType t)
        {
            SendBytes(w => w.Write((byte)t));
        }

        private void SendBytes(Action<BinaryWriter> writeAction)
        {
            if (_udp == null || _remoteEndpoint == null) return;
            using (MemoryStream ms = new MemoryStream(64))
            using (BinaryWriter w = new BinaryWriter(ms))
            {
                if (_usingRelay)
                {
                    w.Write(MM_RELAY);
                    w.Write(_relayRoomId);
                }
                writeAction(w);
                byte[] data = ms.ToArray();
                try { _udp.Send(data, data.Length, _remoteEndpoint); } catch { }
            }
        }

        private static void WriteVec3(BinaryWriter w, Vector3 v)
        {
            w.Write(v.x);
            w.Write(v.y);
            w.Write(v.z);
        }

        private static Vector3 ReadVec3(BinaryReader r)
        {
            return new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        }

        private void OnApplicationQuit()
        {
            StopNetwork();
        }

        private void OnDestroy()
        {
            StopNetwork();
        }
    }
}
