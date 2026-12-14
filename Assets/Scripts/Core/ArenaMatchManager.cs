using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    public enum MatchMode
    {
        Sandbox,
        Bot1v1,
        OnlineHost,
        OnlineJoin
    }

    public enum MatchState
    {
        Menu,
        Playing,
        MatchOver
    }

    public enum ArenaGameMode
    {
        ClassicDuel = 0,
        LoadoutRoulette = 1,
        Instagib = 2,
        GunGame = 3,
        TimeTrial = 4,
        OneInChamber = 5,
        HotSwap = 6,
        BladeDuel = 7
    }

    public enum CrosshairStyle
    {
        Cross = 0,
        Dot = 1,
        Circle = 2,
        Chevron = 3
    }

    /// <summary>
    /// Coordinates 1v1 match rules, spawns, HUD, retro menu, and settings.
    /// </summary>
    public class ArenaMatchManager : MonoBehaviour
    {
        public static ArenaMatchManager Instance { get; private set; }

        public ArenaMapBuilder mapBuilder;
        public ArenaMapId selectedMap = ArenaMapId.CyberArena;
        public MatchMode mode = MatchMode.Bot1v1;
        public MatchState state = MatchState.Menu;
        public ArenaGameMode activeGameMode = ArenaGameMode.ClassicDuel;
        public BotDifficulty botDifficulty = BotDifficulty.Arena;

        public int fragLimit = 5;
        public int roundsToWinMap = 2; // Best of 3 rounds per map
        public int mapsToWinMatch = 3; // First to 3 map wins
        public bool autoRotateMaps = true;
        public bool suddenDeathEnabled = true;
        public float suddenDeathDelay = 42f;
        public float matchDuration = 180f;
        public float respawnDelay = 2.0f;
        public int CurrentRouletteSeed { get; private set; } = 1337;

        // Pre-match Mutators (synced over UDP)
        public bool mutLowGravity;
        public bool mutVampire;
        public bool mutHeadshotOnly;
        public bool mutTurboSpeed;
        public bool mutNoSelfDamage;

        private static readonly WeaponSlot[] GunGameOrder =
        {
            WeaponSlot.Railgun,
            WeaponSlot.LightningGun,
            WeaponSlot.RocketLauncher,
            WeaponSlot.Shotgun,
            WeaponSlot.SMG,
            WeaponSlot.Pistol
        };

        private static readonly Color[] CrosshairColors =
        {
            new Color(0.20f, 0.95f, 1.0f),
            new Color(0.28f, 1.0f, 0.45f),
            new Color(1.0f, 0.85f, 0.20f),
            new Color(1.0f, 0.28f, 0.35f),
            Color.white
        };

        private int _localScore;
        private int _opponentScore;
        private int _localMapWins;
        private int _oppMapWins;
        private int _localGunTier;
        private int _oppGunTier;
        private float _timeRemaining;
        private float _roundElapsed;
        private float _localRespawnTimer;
        private float _opponentRespawnTimer;
        private string _winnerText = "";

        private float _fragBannerTimer;
        private string _fragBannerText = "";
        private string _deathAttackerText = "";
        private string _deathWeaponText = "";
        private bool _pendingRoundReset;
        private bool _pendingMapChange;
        private ArenaMapId _nextRandomMap;
        private float _roundResetTimer;
        private int _roundSeq;
        private bool _roundFragClaimed;
        private float _roundResetGraceTimer;
        public bool IsRoundFragClaimed => _roundFragClaimed;
        private float _slowMoTimer;
        private float _hotSwapTimer;
        private int _lastMatchEloDelta;
        private bool _hasMatchEloDelta;
        private string _nemesisBannerText = "";
        private string _localTauntToast = "";
        private float _localTauntTimer;
        private bool _chatOpen;
        private float _chatOpenedAt;
        private string _chatInput = "";
        private float _uuidCopiedUntil;
        private string _uuidCopiedTag = "";
        public bool IsTypingChat => _chatOpen;

        private struct ChatEntry
        {
            public string sender;
            public string text;
            public bool isLocal;
            public bool isOwner;
            public bool isQueen;
            public bool isVipFx;
            public bool isSystem;
            public float expiresAt;
        }
        private readonly List<ChatEntry> _chatMessages = new List<ChatEntry>(16);

        private string _callsign = "RUNNER";
        private string _roomCodeInput = "";
        private bool _hostPublicLobby = true;
        private bool _showAdvancedNet;
        private string _joinIp = "127.0.0.1";
        private string _portText = "7777";
        private const string DefaultMatchmakerHost = "play.deadsys.dev";
        private string _matchmakerHost = DefaultMatchmakerHost;
        private Vector2 _menuScroll;
        private Vector2 _mapListScroll;
        private int _menuTab; // 0 = Play, 1 = Online, 2 = Profile & Gear, 3 = Settings, 4 = Keybinds, 5 = Owner Moderation
        private GameBindAction? _listeningBind;
        private int _listenStartFrame;
        private bool _hasActiveMatch;
        private string _banNotice = "";
        private string _banReasonInput = "CHEATING";
        private string _manualBanUuid = "";
        private string _lastSeenRemoteUuid = "";
        private string _lastSeenRemoteCallsign = "";
        private int _adminSubTab; // 0 = Player Effects, 1 = Ban Console
        private PlayerEffectFlags _remoteGrantedLocalEffects;
        private PlayerEffectFlags _botGrantedEffects;
        private float _localRegenAccum;
        private float _botRegenAccum;
        private float _localSparkleTimer;

        public PlayerEffectFlags LocalEffectiveEffectsMask =>
            PlayerEffectsRegistry.GetEffects(PlayerIdentity.PlayerUuid) | _remoteGrantedLocalEffects;

        public string ActiveOrLastOpponentUuid =>
            Net1v1Manager.Instance != null && !string.IsNullOrEmpty(Net1v1Manager.Instance.RemoteUuid)
                ? Net1v1Manager.Instance.RemoteUuid
                : _lastSeenRemoteUuid;

        public string ActiveOrLastOpponentName =>
            Net1v1Manager.Instance != null && !string.IsNullOrEmpty(Net1v1Manager.Instance.RemoteUuid)
                ? Net1v1Manager.Instance.RemoteCallsign
                : (string.IsNullOrEmpty(_lastSeenRemoteCallsign) ? "AI BOT" : _lastSeenRemoteCallsign);

        public PlayerEffectFlags GetCurrentOpponentGrantedEffects()
        {
            string oppUuid = ActiveOrLastOpponentUuid;
            if (!string.IsNullOrEmpty(oppUuid))
            {
                PlayerEffectFlags netFx = Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession
                    ? Net1v1Manager.Instance.RemoteGrantedEffects
                    : PlayerEffectFlags.None;
                return netFx | PlayerEffectsRegistry.GetEffects(oppUuid);
            }
            return _botGrantedEffects;
        }

        public void SetBotEffects(PlayerEffectFlags flags)
        {
            _botGrantedEffects = flags;
            ApplyPhysicsModifiersFromEffects();
            if (_opponentVisual != null && (mode == MatchMode.Bot1v1 || !IsOnlineMatchMode))
                _opponentVisual.SetGrantedEffects(flags);
        }

        private bool IsOnlineMatchMode => mode == MatchMode.OnlineHost || mode == MatchMode.OnlineJoin;

        public void NotifyPlayerEffectsUpdated(string targetUuid, bool isSelfTarget, PlayerEffectFlags newFlags)
        {
            if (isSelfTarget)
            {
                ApplyPhysicsModifiersFromEffects();
                if (_localPlayerGo != null && state == MatchState.Playing && newFlags != PlayerEffectFlags.None)
                    DeathBurstFX.Spawn(_localPlayerGo.transform.position + Vector3.forward * 1.8f + Vector3.up, new Color(1f, 0.82f, 0.30f));
                return;
            }

            if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsConnected &&
                !string.IsNullOrEmpty(targetUuid) &&
                string.Equals(Net1v1Manager.Instance.RemoteUuid, targetUuid, System.StringComparison.OrdinalIgnoreCase))
            {
                _opponentVisual?.SetGrantedEffects(newFlags);
                Net1v1Manager.Instance.SendGrantEffects(newFlags);
            }
        }

        public void OnRemoteEffectsGranted(PlayerEffectFlags flags)
        {
            _remoteGrantedLocalEffects = flags;
            ApplyPhysicsModifiersFromEffects();

            if (_localPlayerGo != null && state == MatchState.Playing)
            {
                DeathBurstFX.Spawn(_localPlayerGo.transform.position + Vector3.forward * 2f + Vector3.up,
                    (flags & PlayerEffectFlags.SakuraCrown) != 0 ? new Color(1f, 0.45f, 0.78f) : new Color(1f, 0.84f, 0.28f));
                ProceduralRetroAudio.PlayPickup();
            }

            if (flags == PlayerEffectFlags.None)
            {
                _fragBannerText = "OWNER CLEARED YOUR VIP EFFECTS";
                _fragBannerTimer = 2.2f;
                AddKillfeed("[OWNER] EXTRA EFFECTS CLEARED");
            }
            else
            {
                string summary = PlayerEffectsRegistry.FormatSummary(flags);
                _fragBannerText = $"★ OWNER GRANTED FX: {summary}";
                _fragBannerTimer = 3.2f;
                AddKillfeed($"★ [OWNER FX] {summary}");
            }
        }

        private CrosshairStyle _crosshairStyle = CrosshairStyle.Cross;
        private int _crosshairColorIdx;
        private float _crosshairSize = 5f;
        private ViewmodelHand _vmHand = ViewmodelHand.Right;
        private float _fovSetting = 98f;
        private float _sensSetting = 2.2f;
        private bool _autoBhopSetting = true;
        private bool _invertYSetting;
        private bool _strafeTiltSetting = true;
        private bool _toggleAdsSetting;
        private LowFiPreset _resPresetSetting = LowFiPreset.Sharp_540p;
        private float _ditherSetting = 0.18f;
        private float _colorStepsSetting = 40f;
        private int _fpsCap = 144;
        private bool _vsyncSetting;
        private bool _showFpsCounter = true;
        private bool _movementTrainerEnabled = true;
        private bool _killcamEnabled = true;
        private float _smoothedFps = 60f;
        private readonly float[] _upsHistory = new float[44];
        private int _upsHistIdx;
        private float _upsSampleTimer;

        // Session & Persistent Stats
        private int _statWins, _statKills, _statDeaths, _statHeadshots, _statAirshots, _statParries;
        private float _statBestUps;

        // End-of-match 3-card Map Vote
        private readonly ArenaMapId[] _voteChoices = new ArenaMapId[3];
        private int _localVoteIdx = -1;
        private ArenaMapId? _remoteVoteMap;
        private float _voteCountdown;

        private SuddenDeathRing _suddenDeathRing;
        private TimeTrialCourse _timeTrialCourse;
        private KillcamRecorder _killcam;
        private OwnerDevConsole _ownerConsole;

        public QuakeMovement LocalMoveRef => _localMove;
        public PlayerHealth LocalHealthRef => _localHealth;
        public WeaponController LocalWeaponsRef => _localWeapons;
        public ArenaBotAI BotAIRef => _botAI;
        public GameObject OpponentGoRef => _opponentGo;
        public PlayerHealth OpponentHealthRef => _opponentHealth;
        public LowFiCameraEffect LowFiCamRef => _lowFiCam;
        public SuddenDeathRing SuddenDeathRef => _suddenDeathRing;
        public Transform LocalPlayerTransform => _localPlayerGo != null ? _localPlayerGo.transform : null;
        public string LocalCallsign => _callsign;
        public bool DebugTelemetryEnabled { get; set; }
        public bool DebugHideHud { get; set; }

        private struct DamagePopup
        {
            public Vector3 worldPos;
            public string text;
            public Color color;
            public float life;
        }
        private readonly List<DamagePopup> _damagePopups = new List<DamagePopup>(24);

        private GameObject _localPlayerGo;
        private QuakeMovement _localMove;
        private PlayerHealth _localHealth;
        private WeaponController _localWeapons;
        private LowFiCameraEffect _lowFiCam;
        private Camera _menuCam;
        private LowFiCameraEffect _menuLowFiCam;
        private float _menuCamTimer;
        private float _menuTourCountdown = 10.5f;
        private ArenaMapId _showcaseMap;
        private bool _menuAutoCycleMaps = true;
        private bool _menuHideCard;
        private bool _showTitleScreen;
        private float _titleShownAt;
        private bool _needsCallsignSetup;
        private string _firstLaunchNameInput = "";
        private string _firstLaunchNameError = "";
        private bool _focusFirstLaunchInput;
        private static readonly string[] RandomCallsignPresets =
        {
            "APEX", "VORTEX", "BLITZ", "STRIDER", "SPECTRE", "NOVA", "VECTOR", "PHANTOM", "KINETIC", "PULSE"
        };

        private GameObject _opponentGo;
        private PlayerHealth _opponentHealth;
        private OpponentVisual _opponentVisual;
        private ArenaBotAI _botAI;

        private struct KillfeedEntry
        {
            public string text;
            public float expiresAt;
        }
        private readonly List<KillfeedEntry> _killfeed = new List<KillfeedEntry>();

        private Texture2D _whiteTex;
        private Texture2D _scopeMaskTex;
        private GUIStyle _boldStyle;
        private GUIStyle _bigNumStyle;
        private GUIStyle _centerStyle;
        private bool _worldInitialized;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (!_worldInitialized)
                SetupWorld();
        }

        public void SetupWorld()
        {
            if (_worldInitialized)
                return;
            _worldInitialized = true;
            _matchmakerHost = PlayerPrefs.GetString("LowFi_MMHost", DefaultMatchmakerHost);
            if (string.IsNullOrWhiteSpace(_matchmakerHost) || _matchmakerHost == "127.0.0.1")
            {
                _matchmakerHost = DefaultMatchmakerHost;
                PlayerPrefs.SetString("LowFi_MMHost", _matchmakerHost);
            }
            bool hasSavedCallsign = PlayerPrefs.HasKey("LowFi_Callsign") &&
                                    !string.IsNullOrWhiteSpace(PlayerPrefs.GetString("LowFi_Callsign", ""));
            _needsCallsignSetup = !hasSavedCallsign;
            _callsign = hasSavedCallsign ? PlayerPrefs.GetString("LowFi_Callsign", "RUNNER").Trim().ToUpperInvariant() : "RUNNER";
            _firstLaunchNameInput = _needsCallsignSetup ? "" : _callsign;
            _firstLaunchNameError = "";
            _focusFirstLaunchInput = _needsCallsignSetup;
            _crosshairStyle = (CrosshairStyle)Mathf.Clamp(PlayerPrefs.GetInt("LowFi_XStyle", 0), 0, 3);
            _crosshairColorIdx = Mathf.Clamp(PlayerPrefs.GetInt("LowFi_XCol", 0), 0, CrosshairColors.Length - 1);
            _crosshairSize = Mathf.Clamp(PlayerPrefs.GetFloat("LowFi_XSize", 5f), 2f, 12f);
            _vmHand = (ViewmodelHand)Mathf.Clamp(PlayerPrefs.GetInt("LowFi_VMHand", 0), 0, 2);
            _fovSetting = Mathf.Clamp(PlayerPrefs.GetFloat("LowFi_FOV", 98f), 80f, 120f);
            _sensSetting = Mathf.Clamp(PlayerPrefs.GetFloat("LowFi_Sens", 2.2f), 0.3f, 8.0f);
            _autoBhopSetting = PlayerPrefs.GetInt("LowFi_Bhop", 1) == 1;
            _invertYSetting = PlayerPrefs.GetInt("LowFi_InvertY", 0) == 1;
            _strafeTiltSetting = PlayerPrefs.GetInt("LowFi_Tilt", 1) == 1;
            _toggleAdsSetting = PlayerPrefs.GetInt("LowFi_ToggleAds", 0) == 1;
            _resPresetSetting = (LowFiPreset)Mathf.Clamp(PlayerPrefs.GetInt("LowFi_Res", (int)LowFiPreset.Sharp_540p), 0, 3);
            _ditherSetting = Mathf.Clamp01(PlayerPrefs.GetFloat("LowFi_Dither", 0.18f));
            _colorStepsSetting = Mathf.Clamp(PlayerPrefs.GetFloat("LowFi_ColorSteps", 40f), 8f, 64f);
            _fpsCap = PlayerPrefs.GetInt("LowFi_FpsCap", 144);
            _vsyncSetting = PlayerPrefs.GetInt("LowFi_VSync", 0) == 1;
            _showFpsCounter = PlayerPrefs.GetInt("LowFi_ShowFps", 1) == 1;
            _movementTrainerEnabled = PlayerPrefs.GetInt("LowFi_TrainerHud", 1) == 1;
            _killcamEnabled = PlayerPrefs.GetInt("LowFi_Killcam", 1) == 1;
            ApplyGraphicsSettings();
            LoadStats();

            ProceduralRetroAudio.EnsureInitialized();
            VoipManager.EnsureInitialized();
            KeybindsConfig.EnsureLoaded();

            if (mapBuilder == null)
                mapBuilder = FindObjectOfType<ArenaMapBuilder>();

            if (mapBuilder == null)
            {
                GameObject mapGo = new GameObject("DuelArenaMap");
                mapBuilder = mapGo.AddComponent<ArenaMapBuilder>();
            }

            if (mapBuilder.spawnA == null || mapBuilder.spawnB == null)
                mapBuilder.BuildArena(selectedMap);
            else
                selectedMap = mapBuilder.currentMap;

            if (Net1v1Manager.Instance == null)
            {
                GameObject netGo = new GameObject("Net1v1Manager");
                netGo.AddComponent<Net1v1Manager>();
            }
            Net1v1Manager.Instance.LocalCallsign = _callsign;

            if (_suddenDeathRing == null)
            {
                GameObject sdGo = new GameObject("SuddenDeathRing");
                _suddenDeathRing = sdGo.AddComponent<SuddenDeathRing>();
                _suddenDeathRing.Deactivate();
            }

            if (_timeTrialCourse == null)
            {
                GameObject ttGo = new GameObject("TimeTrialCourse");
                _timeTrialCourse = ttGo.AddComponent<TimeTrialCourse>();
            }

            if (_killcam == null)
            {
                GameObject kcGo = new GameObject("KillcamRecorder");
                _killcam = kcGo.AddComponent<KillcamRecorder>();
            }

            if (_ownerConsole == null && BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid))
                _ownerConsole = gameObject.AddComponent<OwnerDevConsole>();

            BuildLocalPlayer();
            BuildOpponent();

            _killcam?.Bind(_localPlayerGo.transform, _localMove, _localWeapons, _opponentGo.transform, _opponentVisual);
            Net1v1Manager.Instance.BindPlayers(
                _localPlayerGo.transform, _localMove, _localHealth, _localWeapons,
                _opponentGo.transform, _opponentHealth, _opponentVisual);

            _showTitleScreen = true;
            _titleShownAt = Time.unscaledTime;
            EnterMenu();
        }

        private void LoadStats()
        {
            _statWins = PlayerPrefs.GetInt("LowFi_StatWins", 0);
            _statKills = PlayerPrefs.GetInt("LowFi_StatKills", 0);
            _statDeaths = PlayerPrefs.GetInt("LowFi_StatDeaths", 0);
            _statHeadshots = PlayerPrefs.GetInt("LowFi_StatHeadshots", 0);
            _statAirshots = PlayerPrefs.GetInt("LowFi_StatAirshots", 0);
            _statParries = PlayerPrefs.GetInt("LowFi_StatParries", 0);
            _statBestUps = PlayerPrefs.GetFloat("LowFi_StatBestUps", 0f);
        }

        private void SaveStats()
        {
            PlayerPrefs.SetInt("LowFi_StatWins", _statWins);
            PlayerPrefs.SetInt("LowFi_StatKills", _statKills);
            PlayerPrefs.SetInt("LowFi_StatDeaths", _statDeaths);
            PlayerPrefs.SetInt("LowFi_StatHeadshots", _statHeadshots);
            PlayerPrefs.SetInt("LowFi_StatAirshots", _statAirshots);
            PlayerPrefs.SetInt("LowFi_StatParries", _statParries);
            PlayerPrefs.SetFloat("LowFi_StatBestUps", _statBestUps);
            PlayerPrefs.Save();
        }

        public void RecordAirshot() { _statAirshots++; SaveStats(); }
        public void RecordHeadshot() { _statHeadshots++; SaveStats(); }
        public void RecordParry() { _statParries++; SaveStats(); }

        public void AddDamagePopup(Vector3 worldPos, string text, Color color)
        {
            _damagePopups.Add(new DamagePopup
            {
                worldPos = worldPos + Vector3.up * 0.45f,
                text = text,
                color = color,
                life = 0.85f
            });
            if (_damagePopups.Count > 24)
                _damagePopups.RemoveAt(0);
        }

        public void OnRemoteTaunt(string who, string msg)
        {
            AddKillfeed($"[{who}]: {msg}");
        }

        public void OnRemoteChatReceived(string callsign, string uuid, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            _chatMessages.Add(new ChatEntry
            {
                sender = string.IsNullOrWhiteSpace(callsign) ? "OPPONENT" : callsign,
                text = text.Trim(),
                isLocal = false,
                isOwner = BanRegistry.IsOwnerHwid(uuid),
                isQueen = BanRegistry.IsVipQueenHwid(uuid),
                isVipFx = ((PlayerEffectsRegistry.GetEffects(uuid) | (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession ? Net1v1Manager.Instance.RemoteGrantedEffects : PlayerEffectFlags.None)) & PlayerEffectFlags.VipTag) != 0,
                expiresAt = Time.time + 10.0f
            });
            if (_chatMessages.Count > 7)
                _chatMessages.RemoveAt(0);
        }

        private void AddSystemChat(string msg)
        {
            _chatMessages.Add(new ChatEntry
            {
                sender = "SYS",
                text = msg,
                isSystem = true,
                expiresAt = Time.time + 12.0f
            });
            while (_chatMessages.Count > 8)
                _chatMessages.RemoveAt(0);
        }

        private void SubmitChatMessage(string text)
        {
            string clean = string.IsNullOrWhiteSpace(text) ? "" : text.Trim();
            if (string.IsNullOrEmpty(clean)) return;

            if (clean.StartsWith("/"))
            {
                HandlePlayerCommand(clean);
                return;
            }

            SendPublicChat(clean);
        }

        private void SendPublicChat(string clean)
        {
            _chatMessages.Add(new ChatEntry
            {
                sender = _callsign,
                text = clean,
                isLocal = true,
                isOwner = BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid),
                isQueen = BanRegistry.IsVipQueenHwid(PlayerIdentity.PlayerUuid),
                isVipFx = (LocalEffectiveEffectsMask & PlayerEffectFlags.VipTag) != 0,
                expiresAt = Time.time + 10.0f
            });
            while (_chatMessages.Count > 8)
                _chatMessages.RemoveAt(0);

            ProceduralRetroAudio.PlayTauntBlip();

            if (mode == MatchMode.OnlineHost || mode == MatchMode.OnlineJoin)
            {
                Net1v1Manager.Instance?.SendChatMessage(clean);
            }
            else if (mode == MatchMode.Bot1v1 && _opponentHealth != null)
            {
                string low = clean.ToLowerInvariant();
                string reply = low.Contains("gg") ? "GGWP!" :
                               (low.Contains("ns") || low.Contains("nice") ? "THANKS!" :
                               (low.Contains("hi") || low.Contains("hello") ? "GLHF RUNNER!" : "TRY CATCHING ME!"));
                OnRemoteChatReceived(_opponentHealth.playerName, "", reply);
            }
        }

        private void HandlePlayerCommand(string raw)
        {
            string[] parts = raw.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            string cmd = parts[0].ToLowerInvariant();
            ProceduralRetroAudio.PlayTauntBlip();

            switch (cmd)
            {
                case "/help":
                case "/?":
                    AddSystemChat("CMDS: /elo  /rank  /stats  /vs  /ping  /id  /gg  /glhf");
                    AddSystemChat("UTIL: /fov <80-120>  /sens <0.3-8>  /mute  /suicide  /clear");
                    break;

                case "/elo":
                {
                    int myElo = ProgressionRegistry.Elo;
                    string myRank = ProgressionRegistry.GetRankTier(myElo);
                    string line = $"ELO: {myElo} [{myRank}]  •  STREAK: {ProgressionRegistry.WinStreak} (BEST {ProgressionRegistry.BestStreak})";
                    if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession && Net1v1Manager.Instance.IsConnected)
                    {
                        int oppElo = Net1v1Manager.Instance.RemoteElo;
                        string oppRank = ProgressionRegistry.GetRankTier(oppElo);
                        line += $"  |  {Net1v1Manager.Instance.RemoteCallsign}: {oppElo} [{oppRank}]";
                    }
                    AddSystemChat(line);
                    break;
                }

                case "/rank":
                {
                    int elo = ProgressionRegistry.Elo;
                    string rank = ProgressionRegistry.GetRankTier(elo);
                    string nextInfo = elo >= 1500 ? "MAX TIER ACHIEVED!" :
                        (elo >= 1300 ? $"{1500 - elo} TO APEX" :
                        (elo >= 1125 ? $"{1300 - elo} TO CYBER" :
                        (elo >= 950 ? $"{1125 - elo} TO GOLD" : $"{950 - elo} TO SILVER")));
                    AddSystemChat($"RANK: {rank} ({elo} ELO)  •  {nextInfo}");
                    break;
                }

                case "/stats":
                {
                    float kd = _statDeaths > 0 ? (float)_statKills / _statDeaths : _statKills;
                    AddSystemChat($"W:{_statWins}  K:{_statKills}  D:{_statDeaths} ({kd:0.00} K/D)  •  MAX {Mathf.RoundToInt(_statBestUps)} u/s");
                    AddSystemChat($"HS:{_statHeadshots}  AIR:{_statAirshots}  PARRY:{_statParries}");
                    break;
                }

                case "/vs":
                {
                    Net1v1Manager net = Net1v1Manager.Instance;
                    if (net != null && net.IsOnlineSession && !string.IsNullOrEmpty(net.RemoteUuid))
                    {
                        AddSystemChat(ProgressionRegistry.GetVsSummary(net.RemoteUuid, net.RemoteCallsign));
                    }
                    else
                    {
                        var recs = ProgressionRegistry.NemesisRecords;
                        if (recs.Count > 0)
                        {
                            NemesisRecord last = recs[0];
                            string name = string.IsNullOrEmpty(last.lastCallsign) ? last.uuid : last.lastCallsign;
                            AddSystemChat($"LAST NEMESIS: {name} ({last.wins}W - {last.losses}L)");
                        }
                        else
                        {
                            AddSystemChat("NO ONLINE NEMESIS HISTORY YET.");
                        }
                    }
                    break;
                }

                case "/ping":
                {
                    Net1v1Manager net = Net1v1Manager.Instance;
                    if (net != null && net.IsOnlineSession)
                        AddSystemChat($"PING: {net.PingMs} ms  ({(net.UsingRelay ? "RELAY" : "DIRECT UDP")})");
                    else
                        AddSystemChat($"OFFLINE ({mode})  •  0 ms LOCAL");
                    break;
                }

                case "/id":
                case "/uuid":
                    GUIUtility.systemCopyBuffer = PlayerIdentity.PlayerUuid;
                    AddSystemChat($"UUID [{PlayerIdentity.ShortUuid}]: {PlayerIdentity.PlayerUuid} (COPIED)");
                    break;

                case "/fov":
                    if (parts.Length >= 2 && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float fovVal))
                    {
                        _fovSetting = Mathf.Clamp(fovVal, 80f, 120f);
                        PlayerPrefs.SetFloat("LowFi_FOV", _fovSetting);
                        PlayerPrefs.Save();
                        if (_localMove != null) _localMove.baseFov = _fovSetting;
                        AddSystemChat($"FOV SET TO {Mathf.RoundToInt(_fovSetting)}");
                    }
                    else
                    {
                        AddSystemChat($"CURRENT FOV: {Mathf.RoundToInt(_fovSetting)} (USAGE: /fov 80-120)");
                    }
                    break;

                case "/sens":
                    if (parts.Length >= 2 && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float sensVal))
                    {
                        _sensSetting = Mathf.Clamp(sensVal, 0.3f, 8.0f);
                        PlayerPrefs.SetFloat("LowFi_Sens", _sensSetting);
                        PlayerPrefs.Save();
                        if (_localMove != null) _localMove.mouseSensitivity = _sensSetting;
                        AddSystemChat($"MOUSE SENS SET TO {_sensSetting:0.00}");
                    }
                    else
                    {
                        AddSystemChat($"CURRENT SENS: {_sensSetting:0.00} (USAGE: /sens 0.3-8.0)");
                    }
                    break;

                case "/mute":
                {
                    bool nextMute = !ProceduralRetroAudio.IsMuted;
                    ProceduralRetroAudio.SetVolumes(
                        ProceduralRetroAudio.MasterVolume,
                        ProceduralRetroAudio.SfxVolume,
                        ProceduralRetroAudio.HitVolume,
                        ProceduralRetroAudio.WindVolume,
                        ProceduralRetroAudio.MusicVolume,
                        ProceduralRetroAudio.MusicEnabled,
                        nextMute);
                    AddSystemChat(nextMute ? "AUDIO MUTED" : "AUDIO UNMUTED");
                    break;
                }

                case "/suicide":
                case "/kill":
                    if (state == MatchState.Playing && _localHealth != null && !_localHealth.isDead)
                    {
                        _localHealth.godMode = false;
                        _localHealth.armor = 0;
                        _localHealth.TakeDamage(9999, _callsign, false, Vector3.up * 5f, "SELF");
                    }
                    break;

                case "/clear":
                    _chatMessages.Clear();
                    break;

                case "/gg":
                    SendPublicChat("GGWP!");
                    break;

                case "/glhf":
                    SendPublicChat("GLHF!");
                    break;

                default:
                    AddSystemChat($"UNKNOWN COMMAND '{cmd}' — TYPE /help");
                    break;
            }
        }

        public void OnOwnerConsoleToggled(bool open)
        {
            if (state == MatchState.Playing)
            {
                SetInputLocked(open);
                Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = open;
            }
        }

        public void TriggerSuddenDeathNow()
        {
            if (_suddenDeathRing != null && !_suddenDeathRing.isActive)
            {
                _suddenDeathRing.Activate();
                AddKillfeed("[OWNER] CYBER STORM TRIGGERED!");
            }
        }

        public void HotSwapRandomArenaLive()
        {
            HotSwapArenaLive(PickRandomNextMap());
        }

        public void HotSwapArenaLive(ArenaMapId targetMap)
        {
            SelectMap(targetMap);
            if (state == MatchState.Playing)
            {
                ResetRound(mode == MatchMode.OnlineHost);
                if (mode == MatchMode.OnlineHost)
                    Net1v1Manager.Instance?.SendMapSync(targetMap);
            }
        }

        public void DebugResetRound()
        {
            if (state == MatchState.Playing)
                ResetRound(mode == MatchMode.OnlineHost);
        }

        public void DebugRespawnBot()
        {
            if (_botAI != null && _opponentHealth != null && _opponentGo != null)
            {
                _opponentGo.SetActive(true);
                SpawnOpponent();
            }
        }

        public void DebugForceWinRound()
        {
            if (state != MatchState.Playing) return;
            if (mode == MatchMode.OnlineHost || mode == MatchMode.OnlineJoin)
                RecordRemoteFragForLocal("DEV COMMAND");
            else if (_opponentHealth != null)
            {
                _opponentHealth.armor = 0;
                _opponentHealth.godMode = false;
                _opponentHealth.TakeDamage(9999, _callsign, false, Vector3.up * 14f, "DEV SMITE");
            }
        }

        public void DebugForceWinMatch()
        {
            if (state == MatchState.Playing)
                EndMatch("YOU WIN THE DUEL! [DEV]");
        }

        public void DebugClearProjectiles()
        {
            foreach (var r in FindObjectsOfType<RocketProjectile>()) Destroy(r.gameObject);
            foreach (var g in FindObjectsOfType<GrenadeProjectile>()) Destroy(g.gameObject);
            foreach (var m in FindObjectsOfType<TripmineGadget>()) Destroy(m.gameObject);
            foreach (var tk in FindObjectsOfType<ThrowingKnifeProjectile>()) Destroy(tk.gameObject);
            foreach (var arr in FindObjectsOfType<SeekingArrowProjectile>()) Destroy(arr.gameObject);
            foreach (var disc in FindObjectsOfType<RicochetDiscProjectile>()) Destroy(disc.gameObject);
            foreach (var vort in FindObjectsOfType<VortexGrenadeProjectile>()) Destroy(vort.gameObject);
        }

        public void DebugAdjustProgression(int eloDelta, int killsAdd, int winsAdd)
        {
            if (!BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid)) return;
            int nextElo = Mathf.Clamp(ProgressionRegistry.Elo + eloDelta, 100, 4000);
            PlayerPrefs.SetInt("LowFi_Elo", nextElo);
            _statKills = Mathf.Max(0, _statKills + killsAdd);
            _statWins = Mathf.Max(0, _statWins + winsAdd);
            SaveStats();
        }

        private void TriggerQuickTaunt(string msg)
        {
            _localTauntToast = msg;
            _localTauntTimer = 2.0f;
            ProceduralRetroAudio.PlayTauntBlip();
            AddKillfeed($"[YOU]: {msg}");
            Net1v1Manager.Instance?.SendTaunt(msg);
        }

        public void SyncConfigIfHost()
        {
            if (mode == MatchMode.OnlineHost)
                Net1v1Manager.Instance?.SendMatchConfig(
                    activeGameMode, suddenDeathEnabled, CurrentRouletteSeed,
                    mutLowGravity, mutVampire, mutHeadshotOnly, mutTurboSpeed, mutNoSelfDamage, selectedMap);
        }

        private void BuildLocalPlayer()
        {
            if (_localPlayerGo != null) Destroy(_localPlayerGo);

            _localPlayerGo = new GameObject("LocalPlayer");
            CapsuleCollider cc = _localPlayerGo.AddComponent<CapsuleCollider>();
            cc.radius = 0.44f;
            cc.height = 1.85f;

            _localHealth = _localPlayerGo.AddComponent<PlayerHealth>();
            _localHealth.playerName = _callsign;
            _localHealth.isLocalPlayer = true;
            _localHealth.OnKilled += HandlePlayerKilled;

            _localMove = _localPlayerGo.AddComponent<QuakeMovement>();
            _localMove.baseFov = _fovSetting;
            _localMove.mouseSensitivity = _sensSetting;
            _localMove.autoBhop = _autoBhopSetting;
            _localMove.invertY = _invertYSetting;
            _localMove.strafeTiltEnabled = _strafeTiltSetting;

            GameObject pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(_localPlayerGo.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            _localMove.cameraPivot = pivot.transform;

            // Reuse existing Main Camera if present
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.transform.SetParent(pivot.transform, false);
            cam.transform.localPosition = Vector3.zero;
            cam.transform.localRotation = Quaternion.identity;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 180f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;

            _lowFiCam = cam.GetComponent<LowFiCameraEffect>();
            if (_lowFiCam == null)
                _lowFiCam = cam.gameObject.AddComponent<LowFiCameraEffect>();
            _lowFiCam.preset = _resPresetSetting;
            _lowFiCam.ditherStrength = _ditherSetting;
            _lowFiCam.colorSteps = _colorStepsSetting;

            _localMove.playerCamera = cam;

            GameObject vmGo = new GameObject("WeaponViewmodel");
            vmGo.transform.SetParent(pivot.transform, false);
            WeaponViewmodel vm = vmGo.AddComponent<WeaponViewmodel>();
            vm.handPlacement = _vmHand;
            vm.useBambooMelee = BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid);
            vm.BuildViewmodels();

            _localWeapons = _localPlayerGo.AddComponent<WeaponController>();
            _localWeapons.viewmodel = vm;
            _localWeapons.playerCamera = cam;
            _localWeapons.ownerHealth = _localHealth;
            _localWeapons.movement = _localMove;
            _localWeapons.toggleAds = _toggleAdsSetting;
            _localMove.inputLocked = true;
            _localWeapons.inputLocked = true;

            _localMove.RefreshOwnColliders();
            _localWeapons.RefreshColliders();
        }

        private void BuildOpponent()
        {
            if (_opponentGo != null) Destroy(_opponentGo);

            _opponentGo = new GameObject("Opponent");
            _opponentHealth = _opponentGo.AddComponent<PlayerHealth>();
            _opponentHealth.playerName = "BOT";
            _opponentHealth.isLocalPlayer = false;
            _opponentHealth.OnKilled += HandlePlayerKilled;

            _opponentVisual = _opponentGo.AddComponent<OpponentVisual>();
            _opponentVisual.BuildVisual(_opponentHealth, new Color(0.95f, 0.22f, 0.26f));

            _botAI = _opponentGo.AddComponent<ArenaBotAI>();
            _botAI.Initialize(_opponentHealth, _localPlayerGo.transform, botDifficulty);
            _botAI.visual = _opponentVisual;
        }

        public void EnterMenu(bool clearMatch = true)
        {
            Time.timeScale = 1f;
            _slowMoTimer = 0f;
            _ownerConsole?.SetOpen(false);
            _listeningBind = null;
            _chatOpen = false;
            _chatInput = "";
            _menuHideCard = false;
            state = MatchState.Menu;
            SetInputLocked(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (clearMatch)
            {
                _hasActiveMatch = false;
                _remoteGrantedLocalEffects = PlayerEffectFlags.None;
                _suddenDeathRing?.Deactivate();
                _timeTrialCourse?.ClearCourse();
                _killcam?.ResetBuffer();
                ProceduralRetroAudio.SetMusicIntensity(false);
                Net1v1Manager.Instance?.StopNetwork();

                if (_localMove != null && mapBuilder != null && mapBuilder.spawnA != null)
                    _localMove.Teleport(mapBuilder.spawnA.position, mapBuilder.spawnA.eulerAngles.y);

                if (_opponentGo != null)
                    _opponentGo.SetActive(false);
            }
            else if (_botAI != null && _botAI.enabled)
            {
                _botAI.enabled = false;
            }

            _showcaseMap = mapBuilder != null ? mapBuilder.currentMap : selectedMap;
            _menuTourCountdown = 10.5f;
            SetMenuShowcaseActive(true);
            SnapMenuCameraToOrbit();
        }

        public void StartMatch(MatchMode chosenMode)
        {
            if (!_worldInitialized)
                SetupWorld();
            _ownerConsole?.SetOpen(false);
            _chatOpen = false;
            _chatInput = "";
            _menuHideCard = false;
            _showTitleScreen = false;
            _remoteGrantedLocalEffects = PlayerEffectFlags.None;
            _chatMessages.Clear();
            Time.timeScale = _ownerConsole != null ? _ownerConsole.DesiredTimeScale : 1f;
            _slowMoTimer = 0f;
            _hasActiveMatch = true;
            mode = chosenMode;
            if (activeGameMode == ArenaGameMode.TimeTrial)
                mode = MatchMode.Sandbox;

            _localScore = 0;
            _opponentScore = 0;
            _localMapWins = 0;
            _oppMapWins = 0;
            _localGunTier = 0;
            _oppGunTier = 0;
            _timeRemaining = matchDuration;
            _roundElapsed = 0f;
            _localRespawnTimer = 0f;
            _opponentRespawnTimer = 0f;
            _pendingRoundReset = false;
            _pendingMapChange = false;
            _roundFragClaimed = false;
            _roundSeq = 1;
            _roundResetGraceTimer = 0.6f;
            _roundResetTimer = 0f;
            _fragBannerTimer = 0f;
            _fragBannerText = "";
            _deathAttackerText = "";
            _deathWeaponText = "";
            _winnerText = "";
            _nemesisBannerText = "";
            _hasMatchEloDelta = false;
            _hotSwapTimer = 15f;
            _damagePopups.Clear();
            _killfeed.Clear();
            CurrentRouletteSeed = Random.Range(100, 999999);
            if (_localHealth != null) _localHealth.playerName = _callsign;

            if (mode != MatchMode.OnlineHost && mode != MatchMode.OnlineJoin)
                Net1v1Manager.Instance?.StopNetwork();

            if (mapBuilder != null && mapBuilder.currentMap != selectedMap)
                mapBuilder.BuildArena(selectedMap);

            state = MatchState.Playing;
            SetMenuShowcaseActive(false);
            SetInputLocked(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            _suddenDeathRing?.Deactivate();
            _timeTrialCourse?.ClearCourse();
            _killcam?.ResetBuffer();
            ProceduralRetroAudio.SetMusicIntensity(false);
            mapBuilder?.ResetAllPickups();
            SpawnLocalPlayer();

            if (activeGameMode == ArenaGameMode.TimeTrial)
            {
                _opponentGo.SetActive(false);
                _timeTrialCourse?.BuildCourse(mapBuilder, _localPlayerGo.transform, _localMove);
                AddKillfeed("TIME TRIAL - HIT ALL 4 GATES! [R] RESTART");
            }
            else if (mode == MatchMode.Sandbox)
            {
                _opponentGo.SetActive(false);
                AddKillfeed("MOVEMENT SANDBOX - PRACTICE BHOP, SURF, GRAPPLE & WALL-KICK");
            }
            else if (mode == MatchMode.Bot1v1)
            {
                _opponentHealth.playerName = $"BOT ({botDifficulty})";
                _opponentGo.SetActive(true);
                _botAI.enabled = true;
                _botAI.difficulty = botDifficulty;
                SpawnOpponent();
                AddKillfeed($"{activeGameMode} VS {_opponentHealth.playerName}");
            }
            else
            {
                _opponentHealth.playerName = Net1v1Manager.Instance != null ? Net1v1Manager.Instance.RemoteCallsign : "OPPONENT";
                _botAI.enabled = false;
                _opponentGo.SetActive(Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsConnected);
                SpawnOpponent();
                AddKillfeed(Net1v1Manager.Instance.StatusText);
            }

            if (mode == MatchMode.OnlineHost)
                SyncConfigIfHost();

            TriggerPandaEasterEgg();
            if (mode == MatchMode.Bot1v1 && _opponentVisual != null)
                _opponentVisual.SetGrantedEffects(_botGrantedEffects);
            RefreshLocalBambooMeleeSkin();
            ProceduralRetroAudio.PlayHorn();
        }

        private void RefreshLocalBambooMeleeSkin()
        {
            if (_localWeapons == null || _localWeapons.viewmodel == null) return;
            bool shouldUseBamboo = BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid);
            _localWeapons.viewmodel.SetBambooMelee(shouldUseBamboo);
        }

        public static bool IsDeadPandaCallsign(string callsign)
        {
            return !string.IsNullOrWhiteSpace(callsign) &&
                   callsign.Trim().Equals("ADEADPANDA", System.StringComparison.OrdinalIgnoreCase);
        }

        private void TriggerPandaEasterEgg()
        {
            bool localPanda = IsDeadPandaCallsign(_callsign);
            bool remotePanda = Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession &&
                               IsDeadPandaCallsign(Net1v1Manager.Instance.RemoteCallsign);
            bool localQueen = BanRegistry.IsVipQueenHwid(PlayerIdentity.PlayerUuid);
            bool remoteQueen = Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession &&
                               BanRegistry.IsVipQueenHwid(Net1v1Manager.Instance.RemoteUuid);

            if (_opponentVisual != null)
            {
                _opponentVisual.SetPandaSkin(remotePanda);
                _opponentVisual.SetQueenFlair(remoteQueen);
            }

            if (!localPanda && !remotePanda && !localQueen && !remoteQueen)
                return;

            ProceduralRetroAudio.PlayMeleeParry();
            ProceduralRetroAudio.PlayFrag();

            Vector3 burstOrigin = _localPlayerGo != null ? _localPlayerGo.transform.position : Vector3.up * 2f;
            if (localPanda || remotePanda)
            {
                DeathBurstFX.Spawn(burstOrigin + Vector3.forward * 2.5f, new Color(0.22f, 1f, 0.45f));
                DeathBurstFX.Spawn(burstOrigin + Vector3.right * 2f + Vector3.up, Color.white);
                DeathBurstFX.Spawn(burstOrigin - Vector3.right * 2f + Vector3.up, new Color(0.08f, 0.08f, 0.1f));
            }
            if (localQueen || remoteQueen)
            {
                DeathBurstFX.Spawn(burstOrigin + Vector3.forward * 2.5f, new Color(1f, 0.42f, 0.78f));
                DeathBurstFX.Spawn(burstOrigin + Vector3.right * 2.2f + Vector3.up * 1.1f, new Color(1f, 0.78f, 0.62f));
                DeathBurstFX.Spawn(burstOrigin - Vector3.right * 2.2f + Vector3.up * 1.1f, Color.white);
            }

            string whoPanda = localPanda && remotePanda ? "DOUBLE ADEADPANDA" : "ADEADPANDA";
            string whoQueen = localQueen
                ? _callsign
                : (Net1v1Manager.Instance != null && !string.IsNullOrWhiteSpace(Net1v1Manager.Instance.RemoteCallsign)
                    ? Net1v1Manager.Instance.RemoteCallsign
                    : "QUEEN VIP");

            if ((localPanda || remotePanda) && (localQueen || remoteQueen))
            {
                _fragBannerText = $"♥ ROYAL PANDA DUO: {whoPanda} & {whoQueen} ♥";
                _fragBannerTimer = 3.6f;
                AddKillfeed($"♥ [VIP DUO] {whoPanda} & {whoQueen} ENTERED THE ARENA");
            }
            else if (localPanda || remotePanda)
            {
                _fragBannerText = $"BAMBOO PROTOCOL: {whoPanda} ENTERED!";
                _fragBannerTimer = 3.2f;
                AddKillfeed($"[VIP] {whoPanda} — BAMBOO PROTOCOL ACTIVATED");
            }
            else
            {
                _fragBannerText = $"♥ ROYAL SAKURA: {whoQueen} ENTERED THE ARENA! ♥";
                _fragBannerTimer = 3.6f;
                AddKillfeed($"♥ [ROYAL VIP] {whoQueen} — SAKURA CROWN & TRAIL ACTIVE");
            }
        }

        public void OnRemoteConfigSynced(ArenaGameMode gm, bool sd, int seed,
            bool lowGrav = false, bool vampire = false, bool hsOnly = false, bool turbo = false, bool noSelf = false,
            ArenaMapId? syncMap = null)
        {
            activeGameMode = gm;
            suddenDeathEnabled = sd;
            CurrentRouletteSeed = seed;
            mutLowGravity = lowGrav;
            mutVampire = vampire;
            mutHeadshotOnly = hsOnly;
            mutTurboSpeed = turbo;
            mutNoSelfDamage = noSelf;
            if (syncMap.HasValue && mode == MatchMode.OnlineJoin && mapBuilder != null && mapBuilder.currentMap != syncMap.Value)
            {
                SelectMap(syncMap.Value);
                if (state == MatchState.Playing)
                    SpawnLocalPlayer();
            }
            if (state == MatchState.Playing)
                ApplyModeLoadoutsToLocalAndBot();
        }

        public void OnRemoteMapVote(ArenaMapId votedMap)
        {
            _remoteVoteMap = votedMap;
            AddKillfeed($"{Net1v1Manager.Instance?.RemoteCallsign ?? "OPPONENT"} VOTED: {ArenaMapBuilder.AllMaps[(int)votedMap].name}");
        }

        public void SelectMap(ArenaMapId mapId)
        {
            selectedMap = mapId;
            _showcaseMap = mapId;
            _menuTourCountdown = 12.0f;
            if (mapBuilder != null && mapBuilder.currentMap != mapId)
                mapBuilder.BuildArena(mapId);

            if (_menuCam != null)
                _menuCam.backgroundColor = RenderSettings.fogColor;
            if (state == MatchState.Menu)
                SnapMenuCameraToOrbit();

            if (_localMove != null && mapBuilder != null && mapBuilder.spawnA != null)
                _localMove.Teleport(mapBuilder.spawnA.position, mapBuilder.spawnA.eulerAngles.y);
        }

        public void OnRemoteMapSynced(ArenaMapId mapId)
        {
            _pendingMapChange = false;
            _pendingRoundReset = false;
            if (state == MatchState.MatchOver)
            {
                SelectMap(mapId);
                StartMatch(mode);
                AddKillfeed($"NEW MATCH: {ArenaMapBuilder.AllMaps[(int)mapId].name}");
                return;
            }
            if (state == MatchState.Playing)
            {
                if (mapBuilder != null && mapBuilder.currentMap == mapId)
                    return;
                _localScore = 0;
                _opponentScore = 0;
                _timeRemaining = matchDuration;
                SelectMap(mapId);
                ResetRound(false);
                AddKillfeed($"NEXT MAP: {ArenaMapBuilder.AllMaps[(int)mapId].name}");
                return;
            }
            SelectMap(mapId);
        }

        public void OnRemoteOpponentConnected()
        {
            if (_opponentGo != null)
                _opponentGo.SetActive(true);
            _localScore = 0;
            _opponentScore = 0;
            _localMapWins = 0;
            _oppMapWins = 0;
            _timeRemaining = matchDuration;
            _pendingRoundReset = false;
            _pendingMapChange = false;
            _roundFragClaimed = false;
            _roundSeq = 1;
            _roundResetGraceTimer = 0.6f;
            mapBuilder?.ResetAllPickups();
            SpawnLocalPlayer();
            if (_opponentHealth != null && Net1v1Manager.Instance != null)
            {
                _opponentHealth.playerName = Net1v1Manager.Instance.RemoteCallsign;
                if (!string.IsNullOrEmpty(Net1v1Manager.Instance.RemoteUuid))
                {
                    _lastSeenRemoteUuid = Net1v1Manager.Instance.RemoteUuid;
                    _lastSeenRemoteCallsign = Net1v1Manager.Instance.RemoteCallsign;
                }
            }
            TriggerPandaEasterEgg();
            if (BanRegistry.IsAdminAuthorized && Net1v1Manager.Instance != null && !string.IsNullOrEmpty(Net1v1Manager.Instance.RemoteUuid))
            {
                PlayerEffectFlags savedFx = PlayerEffectsRegistry.GetEffects(Net1v1Manager.Instance.RemoteUuid);
                if (savedFx != PlayerEffectFlags.None)
                {
                    _opponentVisual?.SetGrantedEffects(savedFx);
                    Net1v1Manager.Instance.SendGrantEffects(savedFx);
                }
            }
            if (Net1v1Manager.Instance != null && !string.IsNullOrEmpty(Net1v1Manager.Instance.RemoteUuid))
            {
                _nemesisBannerText = ProgressionRegistry.GetVsSummary(Net1v1Manager.Instance.RemoteUuid, Net1v1Manager.Instance.RemoteCallsign);
                if (!string.IsNullOrEmpty(_nemesisBannerText))
                {
                    _fragBannerText = _nemesisBannerText;
                    _fragBannerTimer = 3.0f;
                    AddKillfeed(_nemesisBannerText);
                }
            }
            AddKillfeed($"{Net1v1Manager.Instance?.RemoteCallsign ?? "OPPONENT"} CONNECTED - DUEL LIVE!");
            ProceduralRetroAudio.PlayHorn();
        }

        public void OnRandomMatchFound(bool asHost, ArenaMapId mapId)
        {
            selectedMap = mapId;
            StartMatch(asHost ? MatchMode.OnlineHost : MatchMode.OnlineJoin);
            ProceduralRetroAudio.PlayFrag();
            AddKillfeed($"RANDOM MATCH FOUND! ({ArenaMapBuilder.AllMaps[(int)mapId].name})");
        }

        public void OnLobbyMatchFound(bool asHost, ArenaMapId mapId)
        {
            selectedMap = mapId;
            StartMatch(asHost ? MatchMode.OnlineHost : MatchMode.OnlineJoin);
            ProceduralRetroAudio.PlayFrag();
            string code = Net1v1Manager.Instance?.CurrentRoomCode ?? "";
            AddKillfeed(string.IsNullOrEmpty(code)
                ? $"JOINED DUEL ({ArenaMapBuilder.AllMaps[(int)mapId].name})"
                : $"JOINED ROOM {code} ({ArenaMapBuilder.AllMaps[(int)mapId].name})");
        }

        public void OnBannedDisconnected(string reason)
        {
            _banNotice = $"DISCONNECTED — {reason}";
            _showTitleScreen = false;
            EnterMenu(true);
            ProceduralRetroAudio.PlayDeath();
        }

        public void OnOpponentDisconnected(string reason)
        {
            if (mode != MatchMode.OnlineHost && mode != MatchMode.OnlineJoin && !_hasActiveMatch)
                return;
            string cleanReason = string.IsNullOrWhiteSpace(reason) ? "OPPONENT DISCONNECTED" : reason.Trim().ToUpperInvariant();
            _banNotice = $"LOBBY CLOSED — {cleanReason}";
            _showTitleScreen = false;
            _menuTab = 1;
            EnterMenu(true);
            ProceduralRetroAudio.PlayDeath();
        }

        public void OnRemoteDeadSnapshotObserved()
        {
            if (state != MatchState.Playing || _roundResetGraceTimer > 0f) return;
            if (mode != MatchMode.OnlineHost && mode != MatchMode.OnlineJoin) return;
            if (_roundFragClaimed || _pendingRoundReset) return;
            RecordRemoteFragForLocal("ELIMINATED", "", _roundSeq);
        }

        public void RecordRemoteFragForLocal(string weaponName = "", string killTag = "", int fragRoundSeq = -1)
        {
            if (state != MatchState.Playing) return;
            if (fragRoundSeq >= 0 && fragRoundSeq != _roundSeq) return;
            if (_roundFragClaimed || _pendingRoundReset) return;
            _roundFragClaimed = true;
            _localScore++;
            _statKills++;
            SaveStats();
            TriggerKillSlowMo();

            string wTag = string.IsNullOrEmpty(weaponName) ? "" : $" [{weaponName}]";
            string kTag = string.IsNullOrEmpty(killTag) ? "" : $" [{killTag}]";
            _fragBannerText = $"ELIMINATED OPPONENT{wTag}{kTag}";
            _fragBannerTimer = 2.2f;
            ProceduralRetroAudio.PlayFrag();
            AddKillfeed($"YOU FRAGGED {Net1v1Manager.Instance?.RemoteCallsign ?? "OPPONENT"}{wTag}{kTag}");

            if (activeGameMode == ArenaGameMode.GunGame)
            {
                if (_localGunTier + 1 >= GunGameOrder.Length)
                {
                    EndMatch("GUN GAME CHAMPION!");
                    return;
                }
                _localGunTier++;
                _localWeapons.AdvanceGunGameWeapon(GunGameOrder[_localGunTier]);
            }

            CheckWinCondition();

            if (state == MatchState.Playing)
            {
                float roundDelay = respawnDelay;
                if (_killcamEnabled && _killcam != null && _opponentGo != null && _localPlayerGo != null &&
                    activeGameMode != ArenaGameMode.TimeTrial && mode != MatchMode.Sandbox)
                {
                    Time.timeScale = 1f;
                    _slowMoTimer = 0f;
                    string oppCall = Net1v1Manager.Instance?.RemoteCallsign ?? "OPPONENT";
                    _killcam.StartReplay(false, _opponentGo.transform.position, _localPlayerGo.transform.position,
                        $"{_callsign}  ->  {oppCall}", weaponName + kTag);
                    roundDelay = Mathf.Max(respawnDelay, 3.1f);
                }
                _pendingRoundReset = true;
                _roundResetTimer = roundDelay;
                _opponentRespawnTimer = roundDelay;
            }
        }

        public void OnRemoteRoundResetReceived(int newRoundSeq = -1, ArenaMapId? forcedMap = null)
        {
            if (state != MatchState.Playing) return;
            bool mapMismatch = forcedMap.HasValue && mapBuilder != null && mapBuilder.currentMap != forcedMap.Value;
            if (!mapMismatch && newRoundSeq >= 0 && newRoundSeq <= _roundSeq) return;
            _pendingRoundReset = false;
            _pendingMapChange = false;
            if (mapMismatch)
            {
                _localScore = 0;
                _opponentScore = 0;
                _timeRemaining = matchDuration;
                SelectMap(forcedMap.Value);
                AddKillfeed($"NEXT MAP: {ArenaMapBuilder.AllMaps[(int)forcedMap.Value].name}");
            }
            ResetRound(false, newRoundSeq);
        }

        private void ResetRound(bool broadcastIfHost = true, int forcedRoundSeq = -1)
        {
            foreach (var r in FindObjectsOfType<RocketProjectile>())
                Destroy(r.gameObject);
            foreach (var g in FindObjectsOfType<GrenadeProjectile>())
                Destroy(g.gameObject);
            foreach (var m in FindObjectsOfType<TripmineGadget>())
                Destroy(m.gameObject);
            foreach (var tk in FindObjectsOfType<ThrowingKnifeProjectile>())
                Destroy(tk.gameObject);
            foreach (var arr in FindObjectsOfType<SeekingArrowProjectile>())
                Destroy(arr.gameObject);
            foreach (var disc in FindObjectsOfType<RicochetDiscProjectile>())
                Destroy(disc.gameObject);
            foreach (var vort in FindObjectsOfType<VortexGrenadeProjectile>())
                Destroy(vort.gameObject);

            _roundElapsed = 0f;
            _hotSwapTimer = 15f;
            _pendingRoundReset = false;
            _roundFragClaimed = false;
            _roundResetGraceTimer = 0.6f;
            _roundSeq = forcedRoundSeq >= 0 ? forcedRoundSeq : (_roundSeq + 1);
            _suddenDeathRing?.Deactivate();
            _killcam?.ResetBuffer();
            ProceduralRetroAudio.SetMusicIntensity(false);
            if (mode != MatchMode.OnlineJoin)
                CurrentRouletteSeed = Random.Range(100, 999999);

            mapBuilder?.ResetAllPickups();
            SpawnLocalPlayer();

            if (mode == MatchMode.Bot1v1)
                SpawnOpponent();
            else if (mode == MatchMode.OnlineHost || mode == MatchMode.OnlineJoin)
            {
                _opponentHealth.ResetVitals();
                _opponentGo.SetActive(Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsConnected);
                if (broadcastIfHost && Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsHost)
                {
                    SyncConfigIfHost();
                    Net1v1Manager.Instance.SendRoundReset(_roundSeq, selectedMap);
                }
            }

            ProceduralRetroAudio.PlayHorn();
            AddKillfeed($"NEW ROUND - {GetModeRoundHeadline()}");
        }

        private string GetModeRoundHeadline()
        {
            switch (activeGameMode)
            {
                case ArenaGameMode.LoadoutRoulette: return "LOADOUT ROULETTE";
                case ArenaGameMode.Instagib: return "INSTAGIB RAIL + KATANA";
                case ArenaGameMode.GunGame: return $"GUN GAME TIER {_localGunTier + 1}/{GunGameOrder.Length}";
                case ArenaGameMode.TimeTrial: return "TIME TRIAL";
                case ArenaGameMode.OneInChamber: return "ONE IN THE CHAMBER";
                case ArenaGameMode.HotSwap: return "HOT-SWAP ARSENAL";
                case ArenaGameMode.BladeDuel: return "BLADE DUEL (MELEE)";
                default: return "PISTOL START";
            }
        }

        private void ApplyPhysicsModifiersFromEffects()
        {
            bool localPanda = IsDeadPandaCallsign(_callsign);
            float turboMult = mutTurboSpeed ? 1.42f : 1f;
            float gravMult = mutLowGravity ? 0.55f : 1f;
            PlayerEffectFlags localFx = LocalEffectiveEffectsMask;

            if (_localMove != null)
            {
                float fxSpeed = (localFx & PlayerEffectFlags.SpeedBoost) != 0 ? 1.30f : 1f;
                float fxGrav = (localFx & PlayerEffectFlags.LowGravity) != 0 ? 0.55f : 1f;
                float fxJump = (localFx & PlayerEffectFlags.SuperJump) != 0 ? 1.45f : 1f;
                _localMove.moveSpeedScale = (localPanda ? 1.25f : 1f) * turboMult * fxSpeed;
                _localMove.gravityScaleOverride = gravMult * fxGrav;
                _localMove.jumpSpeed = 9.2f * fxJump;
                _localMove.dashCooldownDuration = activeGameMode == ArenaGameMode.BladeDuel ? 1.25f : 2.6f;
            }
            if (_botAI != null)
            {
                float botSpeedFx = (_botGrantedEffects & PlayerEffectFlags.SpeedBoost) != 0 ? 1.30f : 1f;
                float botGravFx = (_botGrantedEffects & PlayerEffectFlags.LowGravity) != 0 ? 0.55f : 1f;
                _botAI.speedScale = turboMult * botSpeedFx;
                _botAI.gravityScaleOverride = gravMult * botGravFx;
                _botAI.dashCooldownDuration = activeGameMode == ArenaGameMode.BladeDuel ? 1.5f : 2.8f;
            }
            _ownerConsole?.OnRoundLoadoutApplied();
        }

        private void ApplyModeLoadoutsToLocalAndBot()
        {
            bool localPanda = IsDeadPandaCallsign(_callsign);
            ApplyPhysicsModifiersFromEffects();
            if (_localWeapons != null)
            {
                _localWeapons.damageMultiplier = localPanda ? 1.6f : 1f;
                _localWeapons.fireRateScale = localPanda ? 0.72f : 1f;
                _localWeapons.grappleCooldownDuration = localPanda ? 0.75f : 4.2f;
                _localWeapons.zeroSelfDamage = localPanda || mutNoSelfDamage;
                _localWeapons.vampireHealRatio = mutVampire ? 0.35f : 0f;
                _localWeapons.headshotOnlyMode = mutHeadshotOnly;
                _localWeapons.oneInChamberMode = activeGameMode == ArenaGameMode.OneInChamber;
            }
            if (_botAI != null)
            {
                _botAI.vampireHealRatio = mutVampire ? 0.35f : 0f;
                _botAI.headshotOnlyMode = mutHeadshotOnly;
                _botAI.zeroSelfDamage = mutNoSelfDamage;
                _botAI.meleeOnlyMode = activeGameMode == ArenaGameMode.BladeDuel;
                _botAI.oneInChamberMode = activeGameMode == ArenaGameMode.OneInChamber;
                _botAI.lockWeaponPickups = activeGameMode == ArenaGameMode.Instagib ||
                                           activeGameMode == ArenaGameMode.GunGame ||
                                           activeGameMode == ArenaGameMode.OneInChamber ||
                                           activeGameMode == ArenaGameMode.BladeDuel;
            }

            if (localPanda && activeGameMode != ArenaGameMode.GunGame &&
                activeGameMode != ArenaGameMode.OneInChamber && activeGameMode != ArenaGameMode.BladeDuel)
            {
                _localWeapons.SetCustomLoadout(WeaponSlot.GrenadeLauncher, WeaponSlot.Railgun, MeleeType.Katana, 3, 2, 2, true);
                if (_botAI != null && _botAI.enabled && mode == MatchMode.Bot1v1)
                {
                    if (activeGameMode == ArenaGameMode.Instagib)
                        _botAI.SetCustomLoadout(WeaponSlot.Railgun, null, MeleeType.Katana, 0, true);
                    else if (activeGameMode == ArenaGameMode.LoadoutRoulette || activeGameMode == ArenaGameMode.HotSwap)
                    {
                        System.Random rng = new System.Random(CurrentRouletteSeed);
                        WeaponSlot primary = (WeaponSlot)rng.Next(0, WeaponDatabase.All.Length);
                        WeaponSlot? secondary = rng.Next(0, 2) == 0 ? (WeaponSlot?)((WeaponSlot)((int)(primary + 1 + rng.Next(0, 4)) % WeaponDatabase.All.Length)) : null;
                        MeleeType melee = (MeleeType)rng.Next(0, MeleeDatabase.All.Length);
                        _botAI.SetCustomLoadout(primary, secondary, melee, 2, false);
                    }
                    else
                        _botAI.ResetLoadout();
                }
                return;
            }

            if (mode == MatchMode.Sandbox || activeGameMode == ArenaGameMode.TimeTrial)
            {
                _localWeapons.ResetWeapons(true);
                if (localPanda)
                    _localWeapons.GrantMeleePickup(MeleeType.Katana);
                return;
            }

            switch (activeGameMode)
            {
                case ArenaGameMode.Instagib:
                    _localWeapons.SetCustomLoadout(WeaponSlot.Railgun, null, MeleeType.Katana, 0, 1, 0, true);
                    if (_botAI != null && _botAI.enabled)
                        _botAI.SetCustomLoadout(WeaponSlot.Railgun, null, MeleeType.Katana, 0, true);
                    break;

                case ArenaGameMode.LoadoutRoulette:
                case ArenaGameMode.HotSwap:
                {
                    System.Random rng = new System.Random(CurrentRouletteSeed);
                    WeaponSlot primary = (WeaponSlot)rng.Next(0, WeaponDatabase.All.Length);
                    WeaponSlot? secondary = rng.Next(0, 2) == 0 ? (WeaponSlot?)((WeaponSlot)((int)(primary + 1 + rng.Next(0, 4)) % WeaponDatabase.All.Length)) : null;
                    MeleeType melee = (MeleeType)rng.Next(0, MeleeDatabase.All.Length);
                    _localWeapons.SetCustomLoadout(primary, secondary, melee, 2, 1, 1, false);
                    if (_botAI != null && _botAI.enabled)
                        _botAI.SetCustomLoadout(primary, secondary, melee, 2, false);
                    break;
                }

                case ArenaGameMode.OneInChamber:
                    _localWeapons.ResetWeapons(false);
                    _localWeapons.SetSingleChamberAmmo(WeaponSlot.Pistol, 1);
                    _localWeapons.GrantMeleePickup(MeleeType.Knife);
                    if (_botAI != null && _botAI.enabled)
                    {
                        _botAI.SetCustomLoadout(WeaponSlot.Pistol, null, MeleeType.Knife, 0, false);
                        _botAI.SetSingleChamberAmmo(WeaponSlot.Pistol, 1);
                    }
                    break;

                case ArenaGameMode.BladeDuel:
                    _localWeapons.SetCustomLoadout(WeaponSlot.Pistol, null, MeleeType.Katana, 0, 2, 0, false);
                    _localWeapons.ammoByWeapon[(int)WeaponSlot.Pistol] = 0;
                    _localWeapons.EquipMelee(true);
                    if (_botAI != null && _botAI.enabled)
                    {
                        _botAI.SetCustomLoadout(WeaponSlot.Pistol, null, MeleeType.Katana, 0, false);
                        _botAI.SetSingleChamberAmmo(WeaponSlot.Pistol, 0);
                    }
                    break;

                case ArenaGameMode.GunGame:
                {
                    WeaponSlot localSlot = GunGameOrder[Mathf.Clamp(_localGunTier, 0, GunGameOrder.Length - 1)];
                    WeaponSlot botSlot = GunGameOrder[Mathf.Clamp(_oppGunTier, 0, GunGameOrder.Length - 1)];
                    _localWeapons.SetCustomLoadout(localSlot, null, MeleeType.Knife, 1, 1, 0, true);
                    if (_botAI != null && _botAI.enabled)
                        _botAI.SetCustomLoadout(botSlot, null, MeleeType.Knife, 1, true);
                    break;
                }

                default:
                    _localWeapons.ResetWeapons(false);
                    if (_botAI != null && _botAI.enabled)
                        _botAI.ResetLoadout();
                    break;
            }
        }

        private void SpawnLocalPlayer()
        {
            Transform sp = (mode == MatchMode.OnlineJoin && mapBuilder.spawnB != null)
                ? mapBuilder.spawnB
                : mapBuilder.spawnA;

            bool localPanda = IsDeadPandaCallsign(_callsign);
            _localHealth.maxHealth = localPanda ? 250 : 100;
            _localHealth.maxArmor = localPanda ? 200 : 100;
            _localHealth.ResetVitals();
            if (localPanda)
            {
                _localHealth.health = 250;
                _localHealth.armor = 200;
            }
            ApplyModeLoadoutsToLocalAndBot();
            _ownerConsole?.OnRoundLoadoutApplied();
            _localMove.Teleport(sp.position, sp.eulerAngles.y);
        }

        private void SpawnOpponent()
        {
            Transform sp = (mode == MatchMode.OnlineJoin && mapBuilder.spawnA != null)
                ? mapBuilder.spawnA
                : mapBuilder.spawnB;

            _opponentHealth.ResetVitals();
            if (_botAI != null && _botAI.enabled)
            {
                ApplyModeLoadoutsToLocalAndBot();
                _botAI.Teleport(sp.position, sp.eulerAngles.y);
            }
            else
                _opponentGo.transform.position = sp.position + Vector3.up * 0.95f;
            _opponentGo.SetActive(true);
        }

        private void TriggerKillSlowMo()
        {
            _slowMoTimer = 0.85f;
            Time.timeScale = 0.34f;
        }

        private void HandlePlayerKilled(PlayerHealth victim, string attackerName)
        {
            if (state != MatchState.Playing)
                return;
            if ((mode == MatchMode.OnlineHost || mode == MatchMode.OnlineJoin) && _roundFragClaimed)
                return;
            _roundFragClaimed = true;

            string weaponUsed = string.IsNullOrEmpty(victim.lastAttackerWeapon) ? "" : victim.lastAttackerWeapon;
            string weaponTag = string.IsNullOrEmpty(weaponUsed) ? "" : $" [{weaponUsed}]";
            string extraTag = string.IsNullOrEmpty(victim.lastAttackerTag) ? "" : $" [{victim.lastAttackerTag}]";
            bool isMeleeKill = weaponUsed.Contains("KNIFE") || weaponUsed.Contains("KATANA") || weaponUsed.Contains("HAMMER") || weaponUsed.Contains("DEFLECTOR");

            if (victim == _localHealth)
            {
                _opponentScore++;
                _statDeaths++;
                SaveStats();
                _localRespawnTimer = respawnDelay;
                _deathAttackerText = attackerName;
                _deathWeaponText = (string.IsNullOrEmpty(weaponUsed) ? "ARENA" : weaponUsed) + extraTag;
                ProceduralRetroAudio.PlayDeath();
                AddKillfeed($"{attackerName} FRAGGED YOU{weaponTag}{extraTag}");

                if (mode == MatchMode.OnlineHost || mode == MatchMode.OnlineJoin)
                    Net1v1Manager.Instance?.SendFragEvent(string.IsNullOrEmpty(weaponUsed) ? "ARENA" : weaponUsed, victim.lastAttackerTag, _roundSeq);

                if (_botAI != null && _botAI.enabled && _botAI.oneInChamberMode)
                    _botAI.GrantOneInChamberRound();

                if (activeGameMode == ArenaGameMode.GunGame)
                {
                    if (isMeleeKill && _localGunTier > 0) _localGunTier--;
                    if (_oppGunTier + 1 >= GunGameOrder.Length)
                    {
                        EndMatch($"{_opponentHealth.playerName} WINS GUN GAME!");
                        return;
                    }
                    _oppGunTier++;
                    if (_botAI != null && _botAI.enabled)
                        _botAI.AdvanceGunGameWeapon(GunGameOrder[Mathf.Clamp(_oppGunTier, 0, GunGameOrder.Length - 1)]);
                }
            }
            else
            {
                _localScore++;
                _statKills++;
                SaveStats();
                _opponentRespawnTimer = respawnDelay;
                Color bodyC = _opponentVisual != null ? _opponentVisual.TeamColor : new Color(0.95f, 0.25f, 0.25f);
                Color visorC = _opponentVisual != null ? _opponentVisual.VisorColor : Color.yellow;
                Vector3 blastDir = _localPlayerGo != null ? (victim.transform.position - _localPlayerGo.transform.position) : Vector3.up;
                VoxelGibFX.Spawn(victim.transform.position, bodyC, visorC, blastDir);
                _opponentGo.SetActive(false);
                if (_localWeapons != null && _localWeapons.oneInChamberMode)
                    _localWeapons.GrantOneInChamberRound();
                _fragBannerText = $"ELIMINATED {victim.playerName}{weaponTag}{extraTag}";
                _fragBannerTimer = 2.2f;
                ProceduralRetroAudio.PlayFrag();
                AddKillfeed($"YOU FRAGGED {victim.playerName}{weaponTag}{extraTag}");

                if (activeGameMode == ArenaGameMode.GunGame)
                {
                    if (isMeleeKill && _oppGunTier > 0) _oppGunTier--;
                    if (_localGunTier + 1 >= GunGameOrder.Length)
                    {
                        EndMatch("GUN GAME CHAMPION!");
                        return;
                    }
                    _localGunTier++;
                }
            }

            if (mode != MatchMode.Sandbox)
                TriggerKillSlowMo();

            CheckWinCondition();

            if (state == MatchState.Playing)
            {
                float roundDelay = respawnDelay;
                if (_killcamEnabled && _killcam != null && _localPlayerGo != null &&
                    activeGameMode != ArenaGameMode.TimeTrial && mode != MatchMode.Sandbox)
                {
                    Time.timeScale = 1f;
                    _slowMoTimer = 0f;
                    bool localDied = victim == _localHealth;
                    Vector3 kPos = localDied
                        ? (_opponentGo != null ? _opponentGo.transform.position : victim.transform.position + Vector3.forward * 5f)
                        : _localPlayerGo.transform.position;
                    string headline = localDied ? $"{attackerName}  ->  {_callsign}" : $"{_callsign}  ->  {victim.playerName}";
                    _killcam.StartReplay(localDied, victim.transform.position, kPos, headline, (string.IsNullOrEmpty(weaponUsed) ? "ARENA" : weaponUsed) + extraTag);
                    roundDelay = Mathf.Max(respawnDelay, 3.1f);
                }

                _pendingRoundReset = true;
                _roundResetTimer = roundDelay;
                _localRespawnTimer = roundDelay;
                _opponentRespawnTimer = roundDelay;
            }
        }

        private ArenaMapId PickRandomNextMap()
        {
            int count = ArenaMapBuilder.AllMaps.Length;
            if (count <= 1) return selectedMap;

            int currentIdx = (int)selectedMap;
            int offset = Random.Range(1, count);
            return ArenaMapBuilder.AllMaps[(currentIdx + offset) % count].id;
        }

        private void CheckWinCondition()
        {
            if (activeGameMode == ArenaGameMode.Instagib || activeGameMode == ArenaGameMode.GunGame)
            {
                int goal = activeGameMode == ArenaGameMode.GunGame ? GunGameOrder.Length : fragLimit;
                if (_localScore >= goal) EndMatch("YOU WIN THE DUEL!");
                else if (_opponentScore >= goal) EndMatch($"{_opponentHealth.playerName} WINS!");
                return;
            }

            if (autoRotateMaps)
            {
                if (_localScore >= roundsToWinMap)
                {
                    _localMapWins++;
                    if (_localMapWins >= mapsToWinMatch)
                    {
                        EndMatch("YOU WIN THE SERIES!");
                        return;
                    }
                    QueueNextRandomMap("YOU WON THE MAP!");
                }
                else if (_opponentScore >= roundsToWinMap)
                {
                    _oppMapWins++;
                    if (_oppMapWins >= mapsToWinMatch)
                    {
                        EndMatch($"{_opponentHealth.playerName} WINS THE SERIES!");
                        return;
                    }
                    QueueNextRandomMap($"{_opponentHealth.playerName} WON THE MAP!");
                }
                return;
            }

            if (_localScore >= fragLimit)
                EndMatch("YOU WIN THE DUEL!");
            else if (_opponentScore >= fragLimit)
                EndMatch($"{_opponentHealth.playerName} WINS!");
        }

        private void QueueNextRandomMap(string headline)
        {
            _nextRandomMap = PickRandomNextMap();
            _pendingMapChange = true;
            _fragBannerText = $"{headline} — NEXT: {ArenaMapBuilder.AllMaps[(int)_nextRandomMap].name}";
            _fragBannerTimer = 2.6f;
            AddKillfeed(_fragBannerText);
        }

        private void EndMatch(string text)
        {
            bool localWon = text.Contains("YOU WIN") || text.Contains("CHAMPION");
            if (localWon)
            {
                _statWins++;
                SaveStats();
                if (IsDeadPandaCallsign(_callsign))
                    text = "ALL BAMBOO BELONGS TO ADEADPANDA!";
            }

            if (mode == MatchMode.OnlineHost || mode == MatchMode.OnlineJoin)
            {
                int oppElo = Net1v1Manager.Instance != null ? Net1v1Manager.Instance.RemoteElo : 1000;
                string oppId = Net1v1Manager.Instance != null ? Net1v1Manager.Instance.RemoteUuid : "";
                string oppName = Net1v1Manager.Instance != null ? Net1v1Manager.Instance.RemoteCallsign : "OPPONENT";
                _lastMatchEloDelta = ProgressionRegistry.RecordMatchOutcome(localWon, oppElo, oppId, oppName);
                _hasMatchEloDelta = true;
            }
            else if (mode == MatchMode.Bot1v1 && activeGameMode != ArenaGameMode.TimeTrial)
            {
                int botElo = botDifficulty == BotDifficulty.Sweaty ? 1280 : (botDifficulty == BotDifficulty.Arena ? 1020 : 850);
                _lastMatchEloDelta = ProgressionRegistry.RecordMatchOutcome(localWon, botElo, "", "");
                _hasMatchEloDelta = true;
            }

            _killcam?.StopPlayback();
            _ownerConsole?.SetOpen(false);
            ProceduralRetroAudio.SetMusicIntensity(false);

            state = MatchState.MatchOver;
            _winnerText = text;
            SetInputLocked(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _suddenDeathRing?.Deactivate();
            ProceduralRetroAudio.PlayHorn();

            // Roll 3 random candidate map vote cards
            _localVoteIdx = -1;
            _remoteVoteMap = null;
            _voteCountdown = 7.0f;
            int count = ArenaMapBuilder.AllMaps.Length;
            int offset = Random.Range(0, count);
            for (int i = 0; i < 3; i++)
                _voteChoices[i] = ArenaMapBuilder.AllMaps[(offset + i * 7) % count].id;
        }

        private void SetInputLocked(bool locked)
        {
            if (_localMove != null) _localMove.inputLocked = locked;
            if (_localWeapons != null) _localWeapons.inputLocked = locked;
        }

        private void AddKillfeed(string msg)
        {
            _killfeed.Add(new KillfeedEntry { text = msg, expiresAt = Time.time + 4.5f });
            if (_killfeed.Count > 4)
                _killfeed.RemoveAt(0);
        }

        private void Update()
        {
            if (Time.unscaledDeltaTime > 0.0001f)
                _smoothedFps = Mathf.Lerp(_smoothedFps, 1f / Time.unscaledDeltaTime, 0.08f);

            if (_slowMoTimer > 0f)
            {
                _slowMoTimer -= Time.unscaledDeltaTime;
                if (_slowMoTimer <= 0f)
                    Time.timeScale = _ownerConsole != null ? _ownerConsole.DesiredTimeScale : 1f;
            }

            if (_ownerConsole != null && BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid) &&
                (Input.GetKeyDown(KeyCode.BackQuote) || Input.GetKeyDown(KeyCode.F8)))
            {
                _ownerConsole.Toggle();
            }

            if (_listeningBind.HasValue)
            {
                if (Time.frameCount > _listenStartFrame)
                {
                    if (Input.GetKeyDown(KeyCode.Escape))
                    {
                        _listeningBind = null;
                        return;
                    }
                    KeyCode[] specialKeys =
                    {
                        KeyCode.Mouse0, KeyCode.Mouse1, KeyCode.Mouse2, KeyCode.Mouse3, KeyCode.Mouse4,
                        KeyCode.LeftShift, KeyCode.RightShift, KeyCode.LeftControl, KeyCode.RightControl,
                        KeyCode.LeftAlt, KeyCode.RightAlt
                    };
                    for (int sk = 0; sk < specialKeys.Length; sk++)
                    {
                        if (Input.GetKeyDown(specialKeys[sk]))
                        {
                            KeybindsConfig.SetBind(_listeningBind.Value, specialKeys[sk]);
                            _listeningBind = null;
                            return;
                        }
                    }
                }
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_chatOpen)
                {
                    SetChatOpen(false);
                }
                else if (_ownerConsole != null && _ownerConsole.IsOpen)
                    _ownerConsole.SetOpen(false);
                else if (state == MatchState.Playing)
                    EnterMenu(false);
                else if (state == MatchState.Menu && _hasActiveMatch && _localPlayerGo != null)
                    ResumeFromMenu();
            }

            if (state == MatchState.MatchOver)
            {
                _voteCountdown -= Time.unscaledDeltaTime;
                if (_voteCountdown <= 0f && mode != MatchMode.OnlineJoin)
                {
                    ArenaMapId chosen = _localVoteIdx >= 0 ? _voteChoices[_localVoteIdx] : (_remoteVoteMap ?? _voteChoices[0]);
                    SelectMap(chosen);
                    StartMatch(mode);
                    if (mode == MatchMode.OnlineHost)
                        Net1v1Manager.Instance?.SendMapSync(chosen);
                }
                return;
            }

            if (state != MatchState.Playing)
            {
                if (state == MatchState.Menu)
                {
                    UpdateMenuCameraPan();
                    if (_showTitleScreen && !_needsCallsignSetup && Time.unscaledTime - _titleShownAt > 0.25f && Input.anyKeyDown &&
                        !Input.GetKeyDown(KeyCode.Mouse0) && !Input.GetKeyDown(KeyCode.Mouse1) && !Input.GetKeyDown(KeyCode.Mouse2))
                    {
                        _showTitleScreen = false;
                        ProceduralRetroAudio.PlayTauntBlip();
                    }

                    if (_menuTab == 1 && !_hasActiveMatch && !_showTitleScreen)
                        Net1v1Manager.Instance?.PollLobbyBrowser(_matchmakerHost);
                    else
                        Net1v1Manager.Instance?.StopLobbyBrowser();
                }
                return;
            }

            // Handle open/submit text chat when not inside Dev Console or Killcam
            bool consoleBusy = _ownerConsole != null && _ownerConsole.IsOpen;
            if (!consoleBusy && (_killcam == null || !_killcam.IsPlaying))
            {
                if (_chatOpen)
                {
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                    {
                        SubmitChatMessage(_chatInput);
                        SetChatOpen(false);
                    }
                }
                else if (KeybindsConfig.GetKeyDown(GameBindAction.OpenChat) ||
                         Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    SetChatOpen(true);
                }
            }

            // Keep cursor locked on click during gameplay (unless Console or Chat is open)
            if (!consoleBusy && !_chatOpen &&
                Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            // Track Peak Horizontal Speed (u/s) & Trainer Graph
            if (_localMove != null)
            {
                float ups = _localMove.HorizontalSpeed * 32f;
                if (ups > _statBestUps) _statBestUps = ups;
                _upsSampleTimer += Time.deltaTime;
                if (_upsSampleTimer >= 0.06f)
                {
                    _upsSampleTimer = 0f;
                    _upsHistory[_upsHistIdx] = ups;
                    _upsHistIdx = (_upsHistIdx + 1) % _upsHistory.Length;
                }
            }

            if (_localTauntTimer > 0f)
                _localTauntTimer = Mathf.Max(0f, _localTauntTimer - Time.unscaledDeltaTime);

            for (int i = _damagePopups.Count - 1; i >= 0; i--)
            {
                DamagePopup dp = _damagePopups[i];
                dp.life -= Time.unscaledDeltaTime;
                dp.worldPos += Vector3.up * (1.25f * Time.unscaledDeltaTime);
                if (dp.life <= 0f) _damagePopups.RemoveAt(i);
                else _damagePopups[i] = dp;
            }

            // Quick Taunts (disabled while typing in chat or console)
            if (!_chatOpen && (_ownerConsole == null || !_ownerConsole.IsOpen))
            {
                if (KeybindsConfig.GetKeyDown(GameBindAction.Taunt1)) TriggerQuickTaunt("NICE SHOT!");
                else if (KeybindsConfig.GetKeyDown(GameBindAction.Taunt2)) TriggerQuickTaunt("TOO SLOW!");
                else if (KeybindsConfig.GetKeyDown(GameBindAction.Taunt3)) TriggerQuickTaunt("PARRY THIS!");
                else if (KeybindsConfig.GetKeyDown(GameBindAction.Taunt4)) TriggerQuickTaunt("GG!");
            }

            // Hot-Swap Mode: cycle weapon & melee every 15s mid-round
            if (activeGameMode == ArenaGameMode.HotSwap && !_pendingRoundReset && mode != MatchMode.Sandbox && mode != MatchMode.OnlineJoin)
            {
                _hotSwapTimer -= Time.deltaTime;
                if (_hotSwapTimer <= 0f)
                {
                    _hotSwapTimer = 15f;
                    CurrentRouletteSeed = Random.Range(100, 999999);
                    ApplyModeLoadoutsToLocalAndBot();
                    SyncConfigIfHost();
                    _fragBannerText = "HOT-SWAP! NEW ARSENAL ROLLED!";
                    _fragBannerTimer = 1.6f;
                    ProceduralRetroAudio.PlayPickup();
                }
            }

            // Sync chiptune music intensity with Sudden Death / Hot-Swap / Low HP
            bool intense = (_suddenDeathRing != null && _suddenDeathRing.isActive) ||
                           (_localWeapons != null && _localWeapons.IsQuadActive);
            ProceduralRetroAudio.SetMusicIntensity(intense);

            // Time Trial quick restart hotkey
            if (activeGameMode == ArenaGameMode.TimeTrial && !_chatOpen && KeybindsConfig.GetKeyDown(GameBindAction.TimeTrialReset))
            {
                SpawnLocalPlayer();
                _timeTrialCourse?.ResetRun();
                ProceduralRetroAudio.PlayHorn();
            }

            if (mode != MatchMode.Sandbox && activeGameMode != ArenaGameMode.TimeTrial)
            {
                _timeRemaining -= Time.deltaTime;
                if (!_pendingRoundReset)
                {
                    _roundElapsed += Time.deltaTime;
                    if (suddenDeathEnabled && _suddenDeathRing != null && !_suddenDeathRing.isActive && _roundElapsed >= suddenDeathDelay)
                    {
                        _suddenDeathRing.Activate();
                        AddKillfeed("CYBER STORM CLOSING - MOVE TO CENTER!");
                    }
                }

                if (_timeRemaining <= 0f)
                {
                    _timeRemaining = 0f;
                    string msg = _localScore > _opponentScore ? "YOU WIN ON TIME!" :
                                 (_opponentScore > _localScore ? $"{_opponentHealth.playerName} WINS ON TIME!" : "OVERTIME DRAW!");
                    EndMatch(msg);
                    return;
                }
            }

            if (_roundResetGraceTimer > 0f)
                _roundResetGraceTimer = Mathf.Max(0f, _roundResetGraceTimer - Time.unscaledDeltaTime);

            // Active granted effects (Regen + Sparkle Fireworks)
            PlayerEffectFlags localFx = LocalEffectiveEffectsMask;
            if ((localFx & PlayerEffectFlags.Regen) != 0 && _localHealth != null && !_localHealth.isDead && _localHealth.health < _localHealth.maxHealth)
            {
                _localRegenAccum += Time.deltaTime * 5f;
                if (_localRegenAccum >= 1f)
                {
                    int tick = Mathf.FloorToInt(_localRegenAccum);
                    _localRegenAccum -= tick;
                    _localHealth.health = Mathf.Min(_localHealth.maxHealth, _localHealth.health + tick);
                }
            }
            if ((localFx & PlayerEffectFlags.SparkleBurst) != 0 && _localPlayerGo != null)
            {
                _localSparkleTimer -= Time.deltaTime;
                if (_localSparkleTimer <= 0f)
                {
                    _localSparkleTimer = 1.45f;
                    DeathBurstFX.Spawn(_localPlayerGo.transform.position + _localPlayerGo.transform.forward * 1.4f + Vector3.up * 0.6f,
                        Color.HSVToRGB(Random.value, 0.85f, 1f));
                }
            }
            if (mode == MatchMode.Bot1v1 && (_botGrantedEffects & PlayerEffectFlags.Regen) != 0 &&
                _opponentHealth != null && !_opponentHealth.isDead && _opponentHealth.health < _opponentHealth.maxHealth)
            {
                _botRegenAccum += Time.deltaTime * 5f;
                if (_botRegenAccum >= 1f)
                {
                    int tick = Mathf.FloorToInt(_botRegenAccum);
                    _botRegenAccum -= tick;
                    _opponentHealth.health = Mathf.Min(_opponentHealth.maxHealth, _opponentHealth.health + tick);
                }
            }

            if (_pendingRoundReset)
            {
                // Allow skipping Killcam cleanly with [Space] regardless of script execution order
                if (_killcam != null && _killcam.IsPlaying && KeybindsConfig.GetKeyDown(GameBindAction.Jump))
                {
                    _killcam.StopPlayback();
                    if (mode != MatchMode.OnlineJoin && _roundResetTimer > 0.35f)
                        _roundResetTimer = 0.25f;
                }

                _roundResetTimer -= Time.unscaledDeltaTime;
                _localRespawnTimer = Mathf.Max(0f, _roundResetTimer);
                _opponentRespawnTimer = Mathf.Max(0f, _roundResetTimer);

                if (mode != MatchMode.OnlineJoin && _roundResetTimer <= 0f)
                {
                    Time.timeScale = 1f;
                    _slowMoTimer = 0f;
                    _pendingRoundReset = false;
                    if (_pendingMapChange)
                    {
                        _pendingMapChange = false;
                        _localScore = 0;
                        _opponentScore = 0;
                        _timeRemaining = matchDuration;
                        SelectMap(_nextRandomMap);
                    }
                    ResetRound(true);
                }
                else if (mode == MatchMode.OnlineJoin && _roundResetTimer <= -0.85f)
                {
                    Time.timeScale = 1f;
                    _slowMoTimer = 0f;
                    _pendingRoundReset = false;
                    if (_pendingMapChange)
                    {
                        _pendingMapChange = false;
                        _localScore = 0;
                        _opponentScore = 0;
                        _timeRemaining = matchDuration;
                        SelectMap(_nextRandomMap);
                    }
                    ResetRound(false);
                }
            }
            else if (_localHealth != null && _localHealth.isDead)
            {
                _localRespawnTimer -= Time.unscaledDeltaTime;
                if (_localRespawnTimer <= 0f)
                    SpawnLocalPlayer();
            }

            if (_fragBannerTimer > 0f)
                _fragBannerTimer = Mathf.Max(0f, _fragBannerTimer - Time.unscaledDeltaTime);

            for (int i = _killfeed.Count - 1; i >= 0; i--)
            {
                if (Time.time >= _killfeed[i].expiresAt)
                    _killfeed.RemoveAt(i);
            }
        }

        private void EnsureMenuCamera()
        {
            if (_menuCam != null) return;
            GameObject camGo = new GameObject("MenuShowcaseCamera");
            _menuCam = camGo.AddComponent<Camera>();
            _menuCam.nearClipPlane = 0.12f;
            _menuCam.farClipPlane = 220f;
            _menuCam.fieldOfView = 76f;
            _menuCam.clearFlags = CameraClearFlags.SolidColor;
            _menuCam.backgroundColor = RenderSettings.fogColor;
            _menuCam.enabled = false;

            _menuLowFiCam = camGo.AddComponent<LowFiCameraEffect>();
            SyncMenuCameraSettings();
        }

        private void SyncMenuCameraSettings()
        {
            if (_menuLowFiCam == null) return;
            _menuLowFiCam.preset = _resPresetSetting;
            _menuLowFiCam.ditherStrength = _ditherSetting;
            _menuLowFiCam.colorSteps = _colorStepsSetting;
        }

        private void SetMenuShowcaseActive(bool active)
        {
            if (active) EnsureMenuCamera();
            if (_menuCam != null)
            {
                _menuCam.enabled = active;
                _menuCam.backgroundColor = RenderSettings.fogColor;
            }
            if (_localWeapons != null)
            {
                if (_localWeapons.playerCamera != null)
                {
                    _localWeapons.playerCamera.enabled = !active;
                    if (!active)
                        _localWeapons.playerCamera.backgroundColor = RenderSettings.fogColor;
                }
                if (_localWeapons.viewmodel != null)
                    _localWeapons.viewmodel.gameObject.SetActive(!active);
            }
        }

        private void ShowcaseMenuMap(ArenaMapId mapId, bool snapCam = true)
        {
            _showcaseMap = mapId;
            _menuTourCountdown = 10.5f;
            if (mapBuilder != null && mapBuilder.currentMap != mapId)
                mapBuilder.BuildArena(mapId);
            if (_menuCam != null)
                _menuCam.backgroundColor = RenderSettings.fogColor;
            if (snapCam)
                SnapMenuCameraToOrbit();
        }

        private void StepMenuShowcaseMap(int delta)
        {
            if (_hasActiveMatch) return;
            int len = ArenaMapBuilder.AllMaps.Length;
            int idx = (((int)_showcaseMap + delta) % len + len) % len;
            ShowcaseMenuMap(ArenaMapBuilder.AllMaps[idx].id, true);
        }

        private Vector3 ComputeMenuOrbitPose(float t, out Vector3 lookTarget)
        {
            float ang = t * 0.21f;
            float radX = 21.5f + Mathf.Sin(t * 0.37f) * 4.2f;
            float radZ = 17.5f + Mathf.Cos(t * 0.29f) * 3.4f;
            float height = 10.8f + Mathf.Sin(t * 0.43f) * 3.0f;

            lookTarget = new Vector3(
                Mathf.Sin(t * 0.25f) * 5.5f,
                2.2f + Mathf.Cos(t * 0.33f) * 1.1f,
                Mathf.Cos(t * 0.19f) * 4.5f);

            Vector3 desiredPos = new Vector3(Mathf.Cos(ang) * radX, height, Mathf.Sin(ang) * radZ);
            Vector3 probeOrigin = lookTarget + Vector3.up * 4.5f;
            Vector3 toCam = desiredPos - probeOrigin;
            float dist = toCam.magnitude;
            if (dist > 1f)
            {
                RaycastHit[] hits = Physics.RaycastAll(probeOrigin, toCam / dist, dist, ~0, QueryTriggerInteraction.Ignore);
                float nearest = dist;
                Vector3 hitNormal = Vector3.zero;
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider c = hits[i].collider;
                    if (c == null) continue;
                    if (_localPlayerGo != null && c.transform.IsChildOf(_localPlayerGo.transform)) continue;
                    if (_opponentGo != null && c.transform.IsChildOf(_opponentGo.transform)) continue;
                    if (hits[i].distance < nearest)
                    {
                        nearest = hits[i].distance;
                        hitNormal = hits[i].normal;
                    }
                }
                if (nearest < dist && nearest > 4f)
                    desiredPos = probeOrigin + (toCam / dist) * (nearest - 1.5f) + hitNormal * 0.5f;
            }
            return desiredPos;
        }

        private void SnapMenuCameraToOrbit()
        {
            EnsureMenuCamera();
            if (_menuCam == null) return;
            Vector3 desired = ComputeMenuOrbitPose(_menuCamTimer, out Vector3 lookTarget);
            _menuCam.transform.position = desired;
            _menuCam.transform.LookAt(lookTarget);
            _menuCam.transform.Rotate(0f, 0f, Mathf.Sin(_menuCamTimer * 0.31f) * 1.6f, Space.Self);
        }

        private void UpdateMenuCameraPan()
        {
            if (_menuCam == null || !_menuCam.enabled) return;

            _menuCamTimer += Time.unscaledDeltaTime;
            _menuCam.backgroundColor = RenderSettings.fogColor;

            Vector3 desired = ComputeMenuOrbitPose(_menuCamTimer, out Vector3 lookTarget);
            _menuCam.transform.position = Vector3.Lerp(_menuCam.transform.position, desired, Mathf.Min(1f, Time.unscaledDeltaTime * 6.5f));
            _menuCam.transform.LookAt(lookTarget);
            _menuCam.transform.Rotate(0f, 0f, Mathf.Sin(_menuCamTimer * 0.31f) * 1.6f, Space.Self);

            bool searching = Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsSearchingRandom;
            if (!_hasActiveMatch && _menuAutoCycleMaps && !searching)
            {
                _menuTourCountdown -= Time.unscaledDeltaTime;
                if (_menuTourCountdown <= 0f)
                    StepMenuShowcaseMap(1);
            }
        }

        private void ResumeFromMenu()
        {
            _menuHideCard = false;
            state = MatchState.Playing;
            SetMenuShowcaseActive(false);
            SetInputLocked(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (mode == MatchMode.Bot1v1 && _botAI != null)
                _botAI.enabled = true;
            if (mode != MatchMode.Sandbox && activeGameMode != ArenaGameMode.TimeTrial && _opponentGo != null)
                _opponentGo.SetActive(true);
        }

        private void EnsureGuiResources()
        {
            if (_whiteTex == null)
                _whiteTex = ProceduralTextures.SolidWhite;

            if (_boldStyle == null)
            {
                _boldStyle = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Bold,
                    fontSize = 14
                };
                _boldStyle.normal.textColor = Color.white;
            }

            if (_bigNumStyle == null)
            {
                _bigNumStyle = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Bold,
                    fontSize = 32,
                    alignment = TextAnchor.MiddleLeft
                };
                _bigNumStyle.normal.textColor = Color.white;
            }

            if (_centerStyle == null)
            {
                _centerStyle = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Bold,
                    fontSize = 16,
                    alignment = TextAnchor.MiddleCenter
                };
                _centerStyle.normal.textColor = Color.white;
            }

            if (_scopeMaskTex == null)
                _scopeMaskTex = BuildScopeMaskTexture(360);
        }

        private static Texture2D BuildScopeMaskTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            float outerR = half * 0.96f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dy = (y + 0.5f) - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / outerR;

                    if (r > 1.0f)
                        pixels[y * size + x] = new Color32(4, 6, 10, 250);
                    else if (r >= 0.978f)
                        pixels[y * size + x] = new Color32(35, 225, 255, 230);
                    else if (r >= 0.945f)
                        pixels[y * size + x] = new Color32(8, 22, 32, 190);
                    else
                        pixels[y * size + x] = new Color32(10, 45, 60, 24);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private void OnGUI()
        {
            EnsureGuiResources();

            if (state == MatchState.Menu)
            {
                DrawMenu();
                return;
            }

            if (!DebugHideHud)
            {
                DrawGameplayHUD();
                DrawChatAndVoipOverlay(Screen.width, Screen.height);
            }

            if (DebugTelemetryEnabled)
                DrawDebugTelemetry();

            if (state == MatchState.MatchOver)
                DrawMatchOverOverlay();
            else if (KeybindsConfig.GetKey(GameBindAction.Scoreboard) && !_chatOpen)
                DrawScoreboard();
        }

        private void SetChatOpen(bool open)
        {
            _chatOpen = open;
            if (open)
            {
                _chatOpenedAt = Time.unscaledTime;
                _chatInput = "";
                SetInputLocked(true);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                _chatInput = "";
                if (state == MatchState.Playing && (_ownerConsole == null || !_ownerConsole.IsOpen))
                {
                    SetInputLocked(false);
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }

        private void DrawChatAndVoipOverlay(float w, float h)
        {
            if (_killcam != null && _killcam.IsPlaying)
                return;

            // Live VOIP Indicators above bottom-left vitals card
            VoipManager voip = VoipManager.Instance;
            float voipY = h - 122f;
            if (voip != null && VoipManager.VoipEnabled)
            {
                bool localActive = voip.IsLocalTransmitting;
                bool remoteActive = voip.IsRemoteSpeaking;

                string micLabel = !voip.HasMicrophone
                    ? "NO MIC"
                    : (localActive ? "MIC LIVE ●" : (VoipManager.PushToTalk ? $"[{KeybindsConfig.ShortLabel(GameBindAction.PushToTalkVoip)}] VOIP" : "VOX ON"));
                Rect micPill = new Rect(18f, voipY, 118f, 22f);
                DrawPanel(micPill,
                    localActive ? new Color(0.08f, 0.28f, 0.14f, 0.90f) : new Color(0.05f, 0.07f, 0.10f, 0.78f),
                    localActive ? new Color(0.28f, 1f, 0.56f) : new Color(0.22f, 0.30f, 0.42f));
                DrawRect(new Rect(micPill.x + 4f, micPill.yMax - 3f, (micPill.width - 8f) * voip.LocalMicLevel, 2f),
                    new Color(0.28f, 1f, 0.56f));
                _centerStyle.fontSize = 10;
                _centerStyle.normal.textColor = localActive ? new Color(0.38f, 1f, 0.62f) : new Color(0.68f, 0.76f, 0.86f);
                GUI.Label(micPill, micLabel, _centerStyle);

                if (remoteActive)
                {
                    string remName = Net1v1Manager.Instance != null ? Net1v1Manager.Instance.RemoteCallsign : "LOOPBACK";
                    Rect remPill = new Rect(142f, voipY, 162f, 22f);
                    DrawPanel(remPill, new Color(0.06f, 0.18f, 0.24f, 0.92f), new Color(0.22f, 0.92f, 1f));
                    DrawRect(new Rect(remPill.x + 4f, remPill.yMax - 3f, (remPill.width - 8f) * voip.RemoteVoiceLevel, 2f),
                        new Color(0.22f, 0.94f, 1f));
                    _centerStyle.normal.textColor = new Color(0.35f, 0.96f, 1f);
                    GUI.Label(remPill, $"♫ {remName} TALKING", _centerStyle);
                }
            }

            // Chat History Lines above VOIP pills
            float chatBaseY = voipY - 8f;
            float inputH = _chatOpen ? 26f : 0f;
            float feedBottomY = chatBaseY - inputH;

            for (int i = _chatMessages.Count - 1; i >= 0; i--)
            {
                int idxFromBottom = _chatMessages.Count - 1 - i;
                ChatEntry ce = _chatMessages[i];
                float alpha = _chatOpen ? 0.95f : Mathf.Clamp01((ce.expiresAt - Time.time) / 1.8f);
                if (alpha <= 0.01f) continue;

                Rect msgRect = new Rect(18f, feedBottomY - (idxFromBottom + 1) * 21f, 445f, 19f);
                DrawRect(msgRect, new Color(0.04f, 0.06f, 0.09f, 0.78f * alpha));
                string labelText;
                if (ce.isSystem)
                {
                    _boldStyle.normal.textColor = new Color(0.35f, 1f, 0.68f, alpha);
                    labelText = $"[SYS] {ce.text}";
                }
                else
                {
                    string vipPrefix = ce.isOwner ? "★ " : (ce.isQueen ? "♥ " : (ce.isVipFx ? "✦ " : ""));
                    _boldStyle.normal.textColor = ce.isOwner
                        ? new Color(1f, 0.86f, 0.30f, alpha)
                        : (ce.isQueen
                            ? new Color(1f, 0.48f, 0.80f, alpha)
                            : (ce.isVipFx
                                ? new Color(0.95f, 0.86f, 0.38f, alpha)
                                : (ce.isLocal ? new Color(0.45f, 0.95f, 1f, alpha) : new Color(1f, 0.72f, 0.42f, alpha))));
                    labelText = $"{vipPrefix}{ce.sender}: {ce.text}";
                }
                _boldStyle.fontSize = 11;
                GUI.Label(new Rect(msgRect.x + 6f, msgRect.y + 1f, msgRect.width - 10f, 18f), labelText, _boldStyle);
            }

            if (_chatOpen)
            {
                Event ev = Event.current;
                bool enterPressed = ev.type == EventType.KeyDown &&
                                    (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter || ev.character == '\n' || ev.character == '\r') &&
                                    (Time.unscaledTime - _chatOpenedAt) > 0.08f;
                if (enterPressed)
                {
                    ev.Use();
                    SubmitChatMessage(_chatInput);
                    SetChatOpen(false);
                    _boldStyle.fontSize = 14;
                    _boldStyle.normal.textColor = Color.white;
                    _centerStyle.fontSize = 16;
                    _centerStyle.normal.textColor = Color.white;
                    return;
                }

                Rect boxRect = new Rect(18f, chatBaseY - 26f, 380f, 26f);
                DrawPanel(boxRect, new Color(0.05f, 0.08f, 0.12f, 0.94f), new Color(0.24f, 0.92f, 1f));
                GUILayout.BeginArea(boxRect);
                GUILayout.BeginHorizontal();
                GUI.SetNextControlName("ChatInputBox");
                _chatInput = GUILayout.TextField(_chatInput, 80, GUILayout.Height(24f));
                if (GUILayout.Button("SEND", GUILayout.Width(54f), GUILayout.Height(24f)))
                {
                    SubmitChatMessage(_chatInput);
                    SetChatOpen(false);
                }
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
                GUI.FocusControl("ChatInputBox");
            }
            else if (state == MatchState.Playing)
            {
                bool remTalking = voip != null && voip.IsRemoteSpeaking;
                float hintX = voip != null && VoipManager.VoipEnabled ? (remTalking ? 310f : 142f) : 18f;
                _boldStyle.fontSize = 10;
                _boldStyle.normal.textColor = new Color(0.58f, 0.68f, 0.78f, 0.75f);
                GUI.Label(new Rect(hintX, voipY + 3f, 200f, 18f), $"[{KeybindsConfig.ShortLabel(GameBindAction.OpenChat)} / ENTER] CHAT (/help)", _boldStyle);
            }

            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;
            _centerStyle.fontSize = 16;
            _centerStyle.normal.textColor = Color.white;
        }

        private void DrawDebugTelemetry()
        {
            if (_localMove == null) return;
            Rect r = new Rect(18f, 64f, 252f, 118f);
            DrawPanel(r, new Color(0.03f, 0.05f, 0.07f, 0.88f), new Color(1f, 0.84f, 0.22f, 0.9f));
            Vector3 p = _localPlayerGo.transform.position;
            Vector3 v = _localMove.velocity;
            float ms = Time.unscaledDeltaTime * 1000f;
            int oppHp = _opponentHealth != null ? _opponentHealth.health : 0;
            int oppArm = _opponentHealth != null ? _opponentHealth.armor : 0;
            _boldStyle.fontSize = 10;
            _boldStyle.normal.textColor = new Color(0.85f, 0.98f, 0.88f);
            GUI.Label(new Rect(r.x + 8f, r.y + 6f, 236f, 18f), $"POS: ({p.x:0.0}, {p.y:0.0}, {p.z:0.0})", _boldStyle);
            GUI.Label(new Rect(r.x + 8f, r.y + 24f, 236f, 18f), $"VEL: ({v.x:0.0}, {v.y:0.0}, {v.z:0.0}) | {Mathf.RoundToInt(_localMove.HorizontalSpeed * 32f)} u/s", _boldStyle);
            GUI.Label(new Rect(r.x + 8f, r.y + 42f, 236f, 18f), $"STATE: {(_localMove.isGrounded ? "GND" : (_localMove.isSurfing ? "SURF" : "AIR"))}  |  FRAME: {ms:0.0}ms", _boldStyle);
            GUI.Label(new Rect(r.x + 8f, r.y + 60f, 236f, 18f), $"OPP: +{oppHp} / A{oppArm}  |  ACT: {(_opponentGo != null && _opponentGo.activeSelf ? "YES" : "NO")}", _boldStyle);
            GUI.Label(new Rect(r.x + 8f, r.y + 78f, 236f, 18f), $"GOD:{(_localHealth != null && _localHealth.godMode)} NOCLIP:{_localMove.noclipMode} FLY:{_localMove.infiniteAirJumps}", _boldStyle);
            GUI.Label(new Rect(r.x + 8f, r.y + 96f, 236f, 18f), $"TIME:{Time.timeScale:0.00}x GRAV:{_localMove.gravityScaleOverride:0.00}x", _boldStyle);
            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;
        }

        private void DrawGameplayHUD()
        {
            float w = Screen.width;
            float h = Screen.height;

            // Dedicated cinematic letterbox HUD during active Killcam playback
            if (_killcam != null && _killcam.IsPlaying)
            {
                DrawKillcamOverlay(w, h);
                return;
            }

            // Red damage flash vignette
            if (_localHealth != null && _localHealth.damageFlashTimer > 0f)
            {
                float a = Mathf.Clamp01(_localHealth.damageFlashTimer / 0.25f) * 0.35f;
                DrawRect(new Rect(0, 0, w, h), new Color(0.95f, 0.1f, 0.1f, a));
            }

            float cx = w * 0.5f;
            float cy = h * 0.5f;

            // Railgun Scope Overlay (drawn under HUD bars/hitmarker)
            bool railScoped = _localWeapons != null && _localWeapons.IsRailgunScoped && (_localHealth == null || !_localHealth.isDead);
            if (railScoped)
                DrawRailgunScope(cx, cy, w, h);

            // Top score & timer capsule
            DrawPanel(new Rect(w * 0.5f - 265f, 10f, 530f, 40f),
                new Color(0.05f, 0.06f, 0.10f, 0.86f),
                new Color(0.24f, 0.34f, 0.48f, 0.90f),
                new Color(0.18f, 0.88f, 1f, 0.85f));
            int mins = Mathf.FloorToInt(_timeRemaining / 60f);
            int secs = Mathf.FloorToInt(_timeRemaining % 60f);
            string topText;
            if (activeGameMode == ArenaGameMode.TimeTrial && _timeTrialCourse != null)
                topText = $"TIME TRIAL  |  {_timeTrialCourse.currentTimer:0.00}s  |  GATE {_timeTrialCourse.nextCheckpointIndex}/{_timeTrialCourse.totalCheckpoints}  |  [{KeybindsConfig.ShortLabel(GameBindAction.TimeTrialReset)}] RESET";
            else if (mode == MatchMode.Sandbox)
                topText = "MOVEMENT SANDBOX";
            else if (activeGameMode == ArenaGameMode.GunGame)
                topText = $"GUN GAME  |  {_callsign} {_localGunTier + 1}/{GunGameOrder.Length}  •  OPP {_oppGunTier + 1}/{GunGameOrder.Length}  |  {mins:0}:{secs:00}";
            else if (autoRotateMaps && activeGameMode != ArenaGameMode.Instagib)
                topText = $"MAPS {_localMapWins}-{_oppMapWins}  |  BO3: {_callsign} {_localScore}-{_opponentScore} OPP  |  {mins:0}:{secs:00}";
            else
                topText = $"{_callsign} {_localScore}   |   {mins:0}:{secs:00}   |   {_opponentScore} OPP";

            GUI.Label(new Rect(w * 0.5f - 265f, 12f, 530f, 36f), topText, _centerStyle);

            if (mapBuilder != null)
            {
                string mapTitle = ArenaMapBuilder.AllMaps[(int)mapBuilder.currentMap].name;
                string modeLabel = activeGameMode == ArenaGameMode.ClassicDuel ? "" : $"  •  {activeGameMode.ToString().ToUpper()}";
                string env = string.IsNullOrEmpty(mapBuilder.environmentTag) ? $"{mapTitle}{modeLabel}" : $"{mapTitle}  •  {mapBuilder.environmentTag}{modeLabel}";
                _centerStyle.fontSize = 11;
                _centerStyle.normal.textColor = new Color(0.70f, 0.88f, 0.98f);
                GUI.Label(new Rect(w * 0.5f - 250f, 52f, 500f, 18f), env, _centerStyle);
                _centerStyle.fontSize = 16;
                _centerStyle.normal.textColor = Color.white;
            }

            if (_suddenDeathRing != null && _suddenDeathRing.isActive)
            {
                float pulse = Mathf.PingPong(Time.unscaledTime * 3f, 1f);
                float sdY = (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession) ? 120f : 98f;
                Rect sdRect = new Rect(w * 0.5f - 180f, sdY, 360f, 24f);
                DrawPanel(sdRect, new Color(0.45f, 0.05f, 0.08f, 0.72f + pulse * 0.2f), new Color(1f, 0.3f, 0.35f));
                _centerStyle.fontSize = 12;
                _centerStyle.normal.textColor = new Color(1f, 0.55f, 0.55f);
                GUI.Label(sdRect, $"CYBER STORM CLOSING  ({Mathf.RoundToInt(_suddenDeathRing.currentRadius)}m SAFE)", _centerStyle);
                _centerStyle.fontSize = 16;
                _centerStyle.normal.textColor = Color.white;
            }

            if (activeGameMode == ArenaGameMode.TimeTrial && _timeTrialCourse != null)
            {
                Rect ttBox = new Rect(18f, 14f, 250f, 80f);
                DrawPanel(ttBox, new Color(0.05f, 0.07f, 0.11f, 0.86f), new Color(0.24f, 0.38f, 0.52f), new Color(0.25f, 0.95f, 0.55f));
                _boldStyle.fontSize = 12;
                float best = _timeTrialCourse.BestTimeSeconds;
                GUI.Label(new Rect(ttBox.x + 12f, ttBox.y + 10f, 226f, 20f),
                    best > 0f ? $"BEST RUN: {best:0.00}s" : "BEST RUN: --.--s", _boldStyle);
                GUI.Label(new Rect(ttBox.x + 12f, ttBox.y + 32f, 226f, 20f),
                    $"PEAK SPEED: {Mathf.RoundToInt(_timeTrialCourse.peakRunUps)} u/s", _boldStyle);
                if (_timeTrialCourse.finishedLastRun)
                {
                    _boldStyle.normal.textColor = new Color(0.35f, 1f, 0.55f);
                    GUI.Label(new Rect(ttBox.x + 12f, ttBox.y + 54f, 226f, 20f),
                        $"FINISHED: {_timeTrialCourse.lastFinishTime:0.00}s!", _boldStyle);
                    _boldStyle.normal.textColor = Color.white;
                }
                _boldStyle.fontSize = 14;
            }

            if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession)
            {
                Net1v1Manager net = Net1v1Manager.Instance;
                _centerStyle.fontSize = 11;
                if (net.IsHostingLobby && !net.IsConnected && !string.IsNullOrEmpty(net.CurrentRoomCode))
                {
                    Rect codePill = new Rect(w * 0.5f - 185f, 70f, 370f, 22f);
                    DrawPanel(codePill, new Color(0.06f, 0.14f, 0.18f, 0.90f), new Color(0.24f, 0.95f, 1f));
                    _centerStyle.normal.textColor = new Color(1f, 0.88f, 0.28f);
                    GUI.Label(codePill, $"ROOM CODE: {net.CurrentRoomCode}   •   WAITING FOR CHALLENGER", _centerStyle);
                }
                else
                {
                    _centerStyle.normal.textColor = new Color(0.4f, 1f, 0.72f);
                    GUI.Label(new Rect(w * 0.5f - 180f, 70f, 360f, 20f),
                        $"{net.StatusText}  ({net.PingMs} ms)", _centerStyle);
                }
                _centerStyle.fontSize = 16;
                _centerStyle.normal.textColor = Color.white;
            }

            // Round / Map Rotation Counter
            if ((_pendingRoundReset || (_opponentHealth != null && _opponentHealth.isDead)) && mode != MatchMode.Sandbox)
            {
                float pillY = (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession) ? 92f : 72f;
                Rect oppRect = new Rect(w * 0.5f - 185f, pillY, 370f, 26f);
                DrawPanel(oppRect, new Color(0.14f, 0.06f, 0.04f, 0.88f), new Color(1f, 0.55f, 0.2f, 0.85f));
                float fill = 1f - Mathf.Clamp01(_roundResetTimer / Mathf.Max(0.1f, respawnDelay));
                DrawRect(new Rect(oppRect.x, oppRect.yMax - 3f, oppRect.width * fill, 3f), new Color(1f, 0.65f, 0.15f));
                _centerStyle.fontSize = 12;
                _centerStyle.normal.textColor = new Color(1f, 0.82f, 0.35f);
                string label = _pendingMapChange
                    ? $"LOADING {ArenaMapBuilder.AllMaps[(int)_nextRandomMap].name} IN {_roundResetTimer:0.0}s"
                    : $"ROUND RESETTING IN {_roundResetTimer:0.0}s";
                GUI.Label(oppRect, label, _centerStyle);
                _centerStyle.fontSize = 16;
                _centerStyle.normal.textColor = Color.white;
            }

            // Frag / Kill Confirmation Banner
            if (_fragBannerTimer > 0f && (_localHealth == null || !_localHealth.isDead))
            {
                float alpha = Mathf.Clamp01(_fragBannerTimer / 0.45f);
                bool queenBanner = _fragBannerText.StartsWith("♥");
                Color bannerAccent = queenBanner ? new Color(1f, 0.45f, 0.78f) : new Color(0.25f, 1f, 0.5f);
                Color bannerBg = queenBanner ? new Color(0.14f, 0.05f, 0.11f, 0.90f * alpha) : new Color(0.05f, 0.11f, 0.08f, 0.88f * alpha);
                Color bannerTextCol = queenBanner ? new Color(1f, 0.72f, 0.88f, alpha) : new Color(0.45f, 1f, 0.65f, alpha);
                Rect fragRect = new Rect(w * 0.5f - 215f, h * 0.21f, 430f, 34f);
                DrawPanel(fragRect, bannerBg, new Color(bannerAccent.r, bannerAccent.g, bannerAccent.b, 0.78f * alpha));
                DrawRect(new Rect(fragRect.x, fragRect.y, 4f, fragRect.height), new Color(bannerAccent.r, bannerAccent.g, bannerAccent.b, alpha));
                _centerStyle.fontSize = 14;
                _centerStyle.normal.textColor = bannerTextCol;
                GUI.Label(fragRect, _fragBannerText, _centerStyle);
                _centerStyle.fontSize = 16;
                _centerStyle.normal.textColor = Color.white;
            }

            // Custom Crosshair (hidden while dead or using Railgun scope)
            if (!railScoped && (_localHealth == null || !_localHealth.isDead))
                DrawCrosshairGraphic(cx, cy, _localWeapons != null ? _localWeapons.adsProgress : 0f);

            // Top-left FPS Badge + Owner Console hint
            if (_showFpsCounter)
            {
                float fpsY = (activeGameMode == ArenaGameMode.TimeTrial && _timeTrialCourse != null) ? 102f : 14f;
                Rect fpsRect = new Rect(18f, fpsY, 82f, 24f);
                DrawPanel(fpsRect, new Color(0.05f, 0.06f, 0.10f, 0.78f), new Color(0.22f, 0.30f, 0.42f));
                _centerStyle.fontSize = 11;
                _centerStyle.normal.textColor = _smoothedFps >= 55f ? new Color(0.35f, 1f, 0.65f) : new Color(1f, 0.65f, 0.25f);
                GUI.Label(fpsRect, $"{Mathf.RoundToInt(_smoothedFps)} FPS", _centerStyle);
                _centerStyle.fontSize = 16;
                _centerStyle.normal.textColor = Color.white;
            }
            if (BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid))
            {
                float conY = (activeGameMode == ArenaGameMode.TimeTrial && _timeTrialCourse != null) ? 130f : 42f;
                _boldStyle.fontSize = 10;
                _boldStyle.normal.textColor = new Color(1f, 0.86f, 0.30f);
                GUI.Label(new Rect(18f, conY, 150f, 18f), "[~ / F8] DEV CONSOLE", _boldStyle);
                _boldStyle.fontSize = 14;
                _boldStyle.normal.textColor = Color.white;
            }

            // Hitmarker
            if (_localWeapons != null && _localWeapons.hitmarkerTimer > 0f)
            {
                Color hmCol = _localWeapons.lastHitWasCrit ? new Color(1f, 0.85f, 0.1f) : Color.white;
                _centerStyle.normal.textColor = hmCol;
                GUI.Label(new Rect(cx - 20f, cy - 20f, 40f, 40f), "X", _centerStyle);
                _centerStyle.normal.textColor = Color.white;
            }

            // Bottom-left: Vitals Card (HP + Armor progress bars)
            if (_localHealth != null)
            {
                bool panda = IsDeadPandaCallsign(_callsign);
                bool queen = BanRegistry.IsVipQueenHwid(PlayerIdentity.PlayerUuid);
                Rect vitalsRect = new Rect(18f, h - 92f, 256f, 74f);
                Color vBorder = panda
                    ? new Color(0.25f, 1f, 0.48f, 0.9f)
                    : (queen ? new Color(1f, 0.45f, 0.78f, 0.92f) : new Color(0.22f, 0.30f, 0.42f, 0.85f));
                Color? vAccent = panda
                    ? new Color(0.22f, 1f, 0.45f)
                    : (queen ? new Color(1f, 0.76f, 0.62f) : (Color?)null);
                DrawPanel(vitalsRect, new Color(0.05f, 0.06f, 0.09f, 0.85f), vBorder, vAccent);

                _bigNumStyle.normal.textColor = _localHealth.health <= 30 ? new Color(1f, 0.3f, 0.3f) : new Color(0.35f, 1f, 0.55f);
                GUI.Label(new Rect(30f, h - 84f, 110f, 44f), $"+{_localHealth.health}", _bigNumStyle);
                _bigNumStyle.normal.textColor = new Color(0.25f, 0.85f, 1f);
                GUI.Label(new Rect(146f, h - 84f, 110f, 44f), $"A{_localHealth.armor}", _bigNumStyle);
                _bigNumStyle.normal.textColor = Color.white;

                float hpFrac = Mathf.Clamp01(_localHealth.health / Mathf.Max(1f, (float)_localHealth.maxHealth));
                float armFrac = Mathf.Clamp01(_localHealth.armor / Mathf.Max(1f, (float)_localHealth.maxArmor));
                DrawRect(new Rect(30f, h - 30f, 108f, 5f), new Color(0.14f, 0.16f, 0.20f));
                DrawRect(new Rect(30f, h - 30f, 108f * hpFrac, 5f), _localHealth.health <= 30 ? new Color(1f, 0.3f, 0.3f) : new Color(0.35f, 1f, 0.55f));
                DrawRect(new Rect(146f, h - 30f, 114f, 5f), new Color(0.14f, 0.16f, 0.20f));
                DrawRect(new Rect(146f, h - 30f, 114f * armFrac, 5f), new Color(0.25f, 0.85f, 1f));
            }

            // Bottom-center: Speedometer Card (u/s + tier bar) + Movement Trainer + Wall-Kick / Dash callouts
            if (_localMove != null)
            {
                if (_localMove.wallKickToastTimer > 0f || _localMove.dashToastTimer > 0f)
                {
                    _centerStyle.fontSize = 12;
                    _centerStyle.normal.textColor = _localMove.dashToastTimer > _localMove.wallKickToastTimer
                        ? new Color(0.28f, 0.92f, 1f)
                        : new Color(0.25f, 1f, 0.72f);
                    GUI.Label(new Rect(cx - 85f, h - (_movementTrainerEnabled ? 132f : 92f), 170f, 20f),
                        _localMove.dashToastTimer > _localMove.wallKickToastTimer ? "AIR DASH!" : "WALL KICK!", _centerStyle);
                    _centerStyle.fontSize = 16;
                    _centerStyle.normal.textColor = Color.white;
                }

                if (_movementTrainerEnabled)
                {
                    Rect trRect = new Rect(cx - 88f, h - 108f, 176f, 36f);
                    DrawPanel(trRect, new Color(0.04f, 0.06f, 0.09f, 0.78f), new Color(0.18f, 0.28f, 0.36f));
                    // 44-sample mini UPS bar graph
                    float barW = (trRect.width - 12f) / _upsHistory.Length;
                    for (int bi = 0; bi < _upsHistory.Length; bi++)
                    {
                        float val = _upsHistory[(_upsHistIdx + bi) % _upsHistory.Length];
                        float hFrac = Mathf.Clamp01(val / 750f);
                        float bh = Mathf.Max(2f, 18f * hFrac);
                        Color bc = val > 520f ? new Color(0.28f, 1f, 0.55f) : (val > 340f ? Color.cyan : new Color(0.55f, 0.65f, 0.78f));
                        DrawRect(new Rect(trRect.x + 6f + bi * barW, trRect.y + 22f - bh, Mathf.Max(1f, barW - 1f), bh), bc);
                    }
                    // Strafe alignment sync bar
                    float sync = _localMove.StrafeAlignmentScore;
                    DrawRect(new Rect(trRect.x + 6f, trRect.yMax - 8f, trRect.width - 12f, 4f), new Color(0.14f, 0.16f, 0.20f));
                    DrawRect(new Rect(trRect.x + 6f, trRect.yMax - 8f, (trRect.width - 12f) * sync, 4f),
                        Color.Lerp(new Color(1f, 0.45f, 0.2f), new Color(0.25f, 1f, 0.6f), sync));
                }

                int ups = Mathf.RoundToInt(_localMove.HorizontalSpeed * 32f);
                Color spdCol = ups > 550
                    ? (IsDeadPandaCallsign(_callsign) ? new Color(0.25f, 1f, 0.48f) : new Color(1f, 0.82f, 0.15f))
                    : (ups > 360 ? Color.cyan : Color.white);
                Rect spdRect = new Rect(cx - 88f, h - 68f, 176f, 50f);
                DrawPanel(spdRect, new Color(0.05f, 0.06f, 0.09f, 0.84f), new Color(0.22f, 0.30f, 0.42f, 0.85f));
                _centerStyle.normal.textColor = spdCol;
                string tag = _localMove.isSurfing ? "SURF " :
                             (_localWeapons != null && _localWeapons.IsGrappling ? "GRAPPLE " :
                             (ups > 550 && IsDeadPandaCallsign(_callsign) ? "BAMBOO " : ""));
                GUI.Label(new Rect(spdRect.x, spdRect.y + 4f, spdRect.width, 32f), $"{tag}{ups} u/s", _centerStyle);
                float spdFrac = Mathf.Clamp01(ups / 800f);
                DrawRect(new Rect(spdRect.x + 10f, spdRect.yMax - 8f, (spdRect.width - 20f) * spdFrac, 3f), spdCol);
                _centerStyle.normal.textColor = Color.white;
            }

            // Projected World Floating Damage Popups + Opponent Hologram Taunt Bubble
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                for (int i = 0; i < _damagePopups.Count; i++)
                {
                    DamagePopup dp = _damagePopups[i];
                    Vector3 sp = mainCam.WorldToScreenPoint(dp.worldPos);
                    if (sp.z > 0.2f)
                    {
                        float alpha = Mathf.Clamp01(dp.life / 0.35f);
                        _centerStyle.fontSize = 15;
                        _centerStyle.normal.textColor = new Color(dp.color.r, dp.color.g, dp.color.b, alpha);
                        GUI.Label(new Rect(sp.x - 45f, h - sp.y - 16f, 90f, 24f), dp.text, _centerStyle);
                    }
                }

                if (_opponentVisual != null && _opponentGo != null && _opponentGo.activeInHierarchy && !string.IsNullOrEmpty(_opponentVisual.ActiveTauntText))
                {
                    Vector3 headWorld = (_opponentVisual.headTransform != null ? _opponentVisual.headTransform.position : _opponentGo.transform.position) + Vector3.up * 0.95f;
                    Vector3 sp = mainCam.WorldToScreenPoint(headWorld);
                    if (sp.z > 0.2f)
                    {
                        Rect bRect = new Rect(sp.x - 75f, h - sp.y - 18f, 150f, 24f);
                        DrawPanel(bRect, new Color(0.06f, 0.08f, 0.14f, 0.92f), new Color(0.28f, 0.95f, 1f));
                        _centerStyle.fontSize = 11;
                        _centerStyle.normal.textColor = new Color(0.45f, 1f, 0.85f);
                        GUI.Label(bRect, _opponentVisual.ActiveTauntText, _centerStyle);
                    }
                }
                _centerStyle.fontSize = 16;
                _centerStyle.normal.textColor = Color.white;
            }

            if (_localTauntTimer > 0f)
            {
                _centerStyle.fontSize = 12;
                _centerStyle.normal.textColor = new Color(0.45f, 1f, 0.85f);
                GUI.Label(new Rect(cx - 120f, h - 156f, 240f, 22f), $"[TAUNT]: {_localTauntToast}", _centerStyle);
                _centerStyle.fontSize = 16;
                _centerStyle.normal.textColor = Color.white;
            }

            // Weapon Swap Prompt (when holding 2 guns and standing on a 3rd)
            if (_localWeapons != null && _localWeapons.nearbySwapPickup != null &&
                _localWeapons.nearbySwapPickup.IsAvailable && (_localHealth == null || !_localHealth.isDead))
            {
                string curName = _localWeapons.CurrentStats.displayName;
                string newName = WeaponDatabase.Get(_localWeapons.nearbySwapPickup.weaponSlot).displayName;
                Rect swapRect = new Rect(cx - 175f, cy + 48f, 350f, 30f);
                DrawRect(swapRect, new Color(0.06f, 0.09f, 0.14f, 0.88f));
                DrawRect(new Rect(swapRect.x, swapRect.y, 4f, swapRect.height), new Color(1f, 0.82f, 0.2f));
                _centerStyle.fontSize = 13;
                _centerStyle.normal.textColor = new Color(1f, 0.9f, 0.35f);
                GUI.Label(swapRect, $"[{KeybindsConfig.ShortLabel(GameBindAction.SwapPickup)}] SWAP {curName}  ->  {newName}", _centerStyle);
                _centerStyle.fontSize = 16;
                _centerStyle.normal.textColor = Color.white;
            }

            // Pickup Toast
            if (_localWeapons != null && _localWeapons.pickupToastTimer > 0f)
            {
                float a = Mathf.Clamp01(_localWeapons.pickupToastTimer / 0.35f);
                Rect toastRect = new Rect(cx - 160f, h - 102f, 320f, 26f);
                DrawRect(toastRect, new Color(0.06f, 0.12f, 0.14f, 0.85f * a));
                _centerStyle.fontSize = 12;
                _centerStyle.normal.textColor = new Color(0.4f, 1f, 0.85f, a);
                GUI.Label(toastRect, _localWeapons.pickupToastText, _centerStyle);
                _centerStyle.fontSize = 16;
                _centerStyle.normal.textColor = Color.white;
            }

            // Bottom-right: Compact non-overlapping 366px tactical cluster
            if (_localWeapons != null)
            {
                const float clusterW = 366f;
                float rx = w - clusterW - 18f;

                // Row 0: Quad Damage active banner & [X] Air-Dash + [B] Vortex pills
                if (_localWeapons.IsQuadActive)
                {
                    Rect qRect = new Rect(rx, h - 236f, clusterW, 24f);
                    DrawPanel(qRect, new Color(0.24f, 0.06f, 0.36f, 0.92f), new Color(0.82f, 0.32f, 1f));
                    _centerStyle.fontSize = 11;
                    _centerStyle.normal.textColor = new Color(0.92f, 0.65f, 1f);
                    GUI.Label(qRect, $"QUAD DAMAGE 3X ACTIVE  •  {_localWeapons.quadDamageTimer:0.0}s", _centerStyle);
                }

                float dashCd = _localMove != null ? _localMove.DashCooldownRemaining : 0f;
                string kDash = KeybindsConfig.ShortLabel(GameBindAction.AirDash);
                Rect dashRect = new Rect(rx, h - 204f, 178f, 28f);
                DrawPanel(dashRect, new Color(0.05f, 0.09f, 0.14f, 0.84f), new Color(0.22f, 0.44f, 0.58f));
                _centerStyle.fontSize = 10;
                _centerStyle.normal.textColor = dashCd <= 0.05f ? new Color(0.28f, 0.92f, 1f) : new Color(0.55f, 0.62f, 0.70f);
                GUI.Label(dashRect, dashCd <= 0.05f ? $"[{kDash}] AIR DASH READY" : $"[{kDash}] DASH {dashCd:0.0}s", _centerStyle);

                string kVort = KeybindsConfig.ShortLabel(GameBindAction.VortexGrenade);
                Rect vortRect = new Rect(rx + 184f, h - 204f, 182f, 28f);
                DrawPanel(vortRect, new Color(0.11f, 0.06f, 0.16f, 0.84f), new Color(0.45f, 0.22f, 0.62f));
                _centerStyle.normal.textColor = _localWeapons.vortexGrenadeCount > 0 ? new Color(0.78f, 0.42f, 1f) : new Color(0.52f, 0.50f, 0.58f);
                GUI.Label(vortRect, $"[{kVort}] VORTEX GREN {_localWeapons.vortexGrenadeCount}", _centerStyle);

                // Row 1: Tactical Utility Pills
                float gCd = _localWeapons.GrappleCooldownRemaining;
                string kGrap = KeybindsConfig.ShortLabel(GameBindAction.GrappleHook);
                Rect grapRect = new Rect(rx, h - 170f, 108f, 30f);
                DrawPanel(grapRect, new Color(0.05f, 0.08f, 0.10f, 0.84f), new Color(0.22f, 0.34f, 0.38f));
                _centerStyle.fontSize = 10;
                _centerStyle.normal.textColor = gCd <= 0.05f ? new Color(0.28f, 1f, 0.75f) : new Color(0.62f, 0.68f, 0.74f);
                GUI.Label(grapRect, gCd <= 0.05f ? $"[{kGrap}] GRAP" : $"[{kGrap}] {gCd:0.0}s", _centerStyle);

                Rect mineRect = new Rect(rx + 112f, h - 170f, 80f, 30f);
                DrawPanel(mineRect, new Color(0.10f, 0.06f, 0.07f, 0.84f), new Color(0.38f, 0.22f, 0.24f));
                _centerStyle.normal.textColor = _localWeapons.tripmineCount > 0 ? new Color(1f, 0.38f, 0.42f) : new Color(0.5f, 0.52f, 0.55f);
                GUI.Label(mineRect, $"[{KeybindsConfig.ShortLabel(GameBindAction.PlantTripmine)}] MINE {_localWeapons.tripmineCount}", _centerStyle);

                Rect impRect = new Rect(rx + 196f, h - 170f, 82f, 30f);
                DrawPanel(impRect, new Color(0.05f, 0.09f, 0.13f, 0.84f), new Color(0.22f, 0.36f, 0.48f));
                _centerStyle.normal.textColor = _localWeapons.impulseGrenadeCount > 0 ? new Color(0.30f, 0.88f, 1f) : new Color(0.5f, 0.52f, 0.55f);
                GUI.Label(impRect, $"[{KeybindsConfig.ShortLabel(GameBindAction.ImpulseGrenade)}] IMP {_localWeapons.impulseGrenadeCount}", _centerStyle);

                Rect grenRect = new Rect(rx + 282f, h - 170f, 84f, 30f);
                DrawPanel(grenRect, new Color(0.05f, 0.10f, 0.07f, 0.84f), new Color(0.24f, 0.42f, 0.28f));
                _centerStyle.normal.textColor = _localWeapons.grenadeCount > 0 ? new Color(0.45f, 1f, 0.45f) : new Color(0.5f, 0.52f, 0.55f);
                GUI.Label(grenRect, $"[{KeybindsConfig.ShortLabel(GameBindAction.FragGrenade)}] FRAG {_localWeapons.grenadeCount}", _centerStyle);

                // Row 2: Active Weapon & Ammo Bar with Cooldown Fill
                Rect ammoRect = new Rect(rx, h - 134f, clusterW, 32f);
                DrawPanel(ammoRect, new Color(0.05f, 0.06f, 0.10f, 0.86f), new Color(0.24f, 0.32f, 0.44f));
                if (_localWeapons.isHoldingMelee)
                {
                    MeleeStats ms = _localWeapons.CurrentMeleeStats;
                    string altTxt = ms.type == MeleeType.Knife ? (_localWeapons.HasThrowingKnifeReady ? "[RMB] THROW READY" : "RECHARGING") :
                                    (ms.type == MeleeType.Hammer ? "[RMB] GRAVITY SLAM" : "[RMB] PARRY GUARD");
                    _centerStyle.fontSize = 12;
                    _centerStyle.normal.textColor = ms.accentColor;
                    GUI.Label(ammoRect, $"{ms.displayName}  •  {altTxt}", _centerStyle);
                }
                else
                {
                    WeaponStats ws = _localWeapons.CurrentStats;
                    int curAmmo = _localWeapons.CurrentAmmo;
                    int maxAmmo = _localWeapons.CurrentMaxAmmo;
                    DrawRect(new Rect(ammoRect.x, ammoRect.yMax - 3f, ammoRect.width * _localWeapons.CooldownNormalized, 3f), ws.accentColor);
                    _centerStyle.fontSize = 13;
                    _centerStyle.normal.textColor = curAmmo == 0
                        ? new Color(1f, 0.30f, 0.30f)
                        : (curAmmo <= Mathf.Max(2, maxAmmo / 4) ? new Color(1f, 0.72f, 0.2f) : Color.white);
                    GUI.Label(ammoRect, curAmmo == 0 ? $"{ws.displayName}  •  NO AMMO" : $"{ws.displayName}  •  {curAmmo} / {maxAmmo}", _centerStyle);
                }

                // Row 3: 3-Slot Weapon Cards ([1] [2] [3/V])
                float slotW = 118f;
                for (int i = 0; i < 2; i++)
                {
                    Rect slotRect = new Rect(rx + i * (slotW + 6f), h - 94f, slotW, 74f);
                    WeaponSlot? held = _localWeapons.heldSlots[i];
                    bool active = !_localWeapons.isHoldingMelee && _localWeapons.activeHandIndex == i && held.HasValue;

                    if (held.HasValue)
                    {
                        WeaponStats ws = WeaponDatabase.Get(held.Value);
                        int slotAmmo = _localWeapons.ammoByWeapon[(int)held.Value];
                        DrawPanel(slotRect,
                            active ? new Color(ws.accentColor.r, ws.accentColor.g, ws.accentColor.b, 0.28f) : new Color(0.06f, 0.08f, 0.12f, 0.82f),
                            active ? ws.accentColor : new Color(0.20f, 0.26f, 0.36f),
                            active ? ws.accentColor : (Color?)null);

                        _centerStyle.fontSize = 10;
                        _centerStyle.normal.textColor = active ? Color.white : new Color(0.75f, 0.80f, 0.88f);
                        string wNum = KeybindsConfig.ShortLabel(i == 0 ? GameBindAction.Weapon1 : GameBindAction.Weapon2);
                        GUI.Label(new Rect(slotRect.x, slotRect.y + 8f, slotRect.width, 24f), $"[{wNum}] {ws.displayName}", _centerStyle);

                        _centerStyle.fontSize = 14;
                        _centerStyle.normal.textColor = slotAmmo == 0 ? new Color(1f, 0.32f, 0.32f) : ws.accentColor;
                        GUI.Label(new Rect(slotRect.x, slotRect.y + 36f, slotRect.width, 26f), $"{slotAmmo} / {ws.maxAmmo}", _centerStyle);
                    }
                    else
                    {
                        DrawPanel(slotRect, new Color(0.04f, 0.05f, 0.08f, 0.65f), new Color(0.16f, 0.20f, 0.28f));
                        _centerStyle.fontSize = 10;
                        _centerStyle.normal.textColor = new Color(0.45f, 0.48f, 0.54f);
                        string wNum = KeybindsConfig.ShortLabel(i == 0 ? GameBindAction.Weapon1 : GameBindAction.Weapon2);
                        GUI.Label(slotRect, $"[{wNum}] EMPTY\nPICKUP GUN", _centerStyle);
                    }
                }

                Rect meleeRect = new Rect(rx + 2f * (slotW + 6f), h - 94f, slotW, 74f);
                MeleeStats mStats = _localWeapons.CurrentMeleeStats;
                bool meleeActive = _localWeapons.isHoldingMelee;
                DrawPanel(meleeRect,
                    meleeActive ? new Color(mStats.accentColor.r, mStats.accentColor.g, mStats.accentColor.b, 0.28f) : new Color(0.06f, 0.08f, 0.12f, 0.82f),
                    meleeActive ? mStats.accentColor : new Color(0.20f, 0.26f, 0.36f),
                    meleeActive ? mStats.accentColor : (Color?)null);
                _centerStyle.fontSize = 10;
                _centerStyle.normal.textColor = meleeActive ? Color.white : new Color(0.75f, 0.80f, 0.88f);
                GUI.Label(new Rect(meleeRect.x, meleeRect.y + 8f, meleeRect.width, 24f),
                    $"[{KeybindsConfig.ShortLabel(GameBindAction.MeleeSlot)}/{KeybindsConfig.ShortLabel(GameBindAction.QuickMelee)}] {mStats.displayName}", _centerStyle);
                _centerStyle.fontSize = 11;
                _centerStyle.normal.textColor = mStats.accentColor;
                GUI.Label(new Rect(meleeRect.x, meleeRect.y + 36f, meleeRect.width, 26f), $"{mStats.damage} DMG / PARRY", _centerStyle);

                _centerStyle.fontSize = 16;
                _centerStyle.normal.textColor = Color.white;
            }

            // Top-right: Killfeed pills with fade-out
            for (int i = 0; i < _killfeed.Count; i++)
            {
                float a = Mathf.Clamp01(_killfeed[i].expiresAt - Time.time);
                Rect kfRect = new Rect(w - 392f, 14f + i * 26f, 374f, 23f);
                DrawPanel(kfRect, new Color(0.05f, 0.06f, 0.09f, 0.72f * a), new Color(0.22f, 0.30f, 0.42f, 0.65f * a));
                DrawRect(new Rect(kfRect.x, kfRect.y, 3f, kfRect.height), new Color(0.25f, 0.92f, 1f, a));
                _boldStyle.fontSize = 12;
                _boldStyle.normal.textColor = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(kfRect.x + 8f, kfRect.y + 2f, kfRect.width - 12f, 20f), _killfeed[i].text, _boldStyle);
                _boldStyle.normal.textColor = Color.white;
                _boldStyle.fontSize = 14;
            }

            if (_localWeapons != null && _localWeapons.equippedMelee == MeleeType.Knife && _localWeapons.isHoldingMelee)
            {
                _centerStyle.fontSize = 11;
                _centerStyle.normal.textColor = _localWeapons.HasThrowingKnifeReady ? new Color(0.75f, 0.95f, 1f) : new Color(0.6f, 0.6f, 0.65f);
                GUI.Label(new Rect(cx - 100f, cy + 28f, 200f, 20f),
                    _localWeapons.HasThrowingKnifeReady ? "[RMB] THROW KNIFE READY" : "THROW RECHARGING...", _centerStyle);
                _centerStyle.fontSize = 16;
                _centerStyle.normal.textColor = Color.white;
            }

            if (_localHealth != null && _localHealth.isDead)
            {
                // Full-screen crimson death tint
                DrawRect(new Rect(0, 0, w, h), new Color(0.32f, 0.02f, 0.03f, 0.42f));

                float boxW = 380f;
                float boxH = 148f;
                Rect deathCard = new Rect(cx - boxW * 0.5f, cy - boxH * 0.5f, boxW, boxH);
                DrawRect(deathCard, new Color(0.06f, 0.04f, 0.06f, 0.92f));
                DrawRect(new Rect(deathCard.x, deathCard.y, boxW, 32f), new Color(0.75f, 0.12f, 0.16f, 0.95f));

                _centerStyle.fontSize = 16;
                _centerStyle.normal.textColor = Color.white;
                GUI.Label(new Rect(deathCard.x, deathCard.y, boxW, 32f), "ELIMINATED", _centerStyle);

                _centerStyle.fontSize = 14;
                _centerStyle.normal.textColor = new Color(1f, 0.78f, 0.78f);
                GUI.Label(new Rect(deathCard.x, deathCard.y + 38f, boxW, 24f),
                    $"BY {_deathAttackerText}   •   {_deathWeaponText}", _centerStyle);

                int ceilSec = Mathf.Max(1, Mathf.CeilToInt(_localRespawnTimer));
                _centerStyle.fontSize = 24;
                _centerStyle.normal.textColor = new Color(1f, 0.9f, 0.35f);
                GUI.Label(new Rect(deathCard.x, deathCard.y + 68f, boxW, 36f),
                    $"RESPAWNING IN {ceilSec}  ({_localRespawnTimer:0.0}s)", _centerStyle);

                float progress = 1f - Mathf.Clamp01(_localRespawnTimer / Mathf.Max(0.1f, respawnDelay));
                Rect barBg = new Rect(deathCard.x + 28f, deathCard.y + 116f, boxW - 56f, 12f);
                DrawRect(barBg, new Color(0.15f, 0.15f, 0.18f, 1f));
                DrawRect(new Rect(barBg.x, barBg.y, barBg.width * progress, barBg.height), new Color(1f, 0.35f, 0.28f, 1f));

                _centerStyle.fontSize = 16;
                _centerStyle.normal.textColor = Color.white;
            }
        }

        private void DrawKillcamOverlay(float w, float h)
        {
            const float barH = 62f;
            DrawRect(new Rect(0f, 0f, w, barH), new Color(0.03f, 0.04f, 0.07f, 0.94f));
            DrawRect(new Rect(0f, barH - 2f, w, 2f), new Color(0.95f, 0.25f, 0.35f, 0.9f));
            DrawRect(new Rect(0f, h - barH, w, barH), new Color(0.03f, 0.04f, 0.07f, 0.94f));
            DrawRect(new Rect(0f, h - barH, w, 2f), new Color(0.20f, 0.88f, 1f, 0.8f));

            // Top bar: REC pulse dot, killer -> victim, weapon tag & replay timeline
            float recBlink = Mathf.PingPong(Time.unscaledTime * 3.5f, 1f);
            DrawRect(new Rect(20f, 20f, 12f, 12f), new Color(1f, 0.2f, 0.25f, 0.35f + recBlink * 0.65f));
            _boldStyle.fontSize = 13;
            _boldStyle.normal.textColor = new Color(1f, 0.42f, 0.46f);
            GUI.Label(new Rect(38f, 16f, 110f, 22f), "REC KILLCAM", _boldStyle);

            _centerStyle.fontSize = 16;
            _centerStyle.normal.textColor = Color.white;
            string sub = string.IsNullOrEmpty(_killcam.SubLabelText) ? "" : $"   •   [{_killcam.SubLabelText}]";
            GUI.Label(new Rect(w * 0.5f - 280f, 12f, 560f, 28f), $"{_killcam.BannerText}{sub}", _centerStyle);

            // Replay timeline track inside top bar
            float tlW = Mathf.Min(520f, w - 80f);
            Rect tlRect = new Rect((w - tlW) * 0.5f, 44f, tlW, 6f);
            DrawRect(tlRect, new Color(0.16f, 0.18f, 0.24f));
            DrawRect(new Rect(tlRect.x, tlRect.y, tlRect.width * _killcam.ProgressNormalized, tlRect.height),
                _killcam.ProgressNormalized > 0.68f ? new Color(1f, 0.32f, 0.36f) : new Color(0.22f, 0.92f, 1f));

            // Bottom bar: camera mode pill + controls
            string povTxt = _killcam.KillerPovMode ? "CAM: KILLER POV" : "CAM: ACTION ORBIT";
            _centerStyle.fontSize = 12;
            _centerStyle.normal.textColor = new Color(0.75f, 0.92f, 1f);
            GUI.Label(new Rect(0f, h - barH + 10f, w, 24f),
                $"{povTxt}   •   [{KeybindsConfig.ShortLabel(GameBindAction.KillcamTogglePov)}] SWITCH ANGLE   •   [{KeybindsConfig.ShortLabel(GameBindAction.Jump)}] SKIP   •   NEXT ROUND IN {_roundResetTimer:0.0}s", _centerStyle);

            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;
            _centerStyle.fontSize = 16;
            _centerStyle.normal.textColor = Color.white;
        }

        private void DrawTitleScreen(float w, float h)
        {
            bool ownerFlair = BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid);
            bool queenFlair = !ownerFlair && BanRegistry.IsVipQueenHwid(PlayerIdentity.PlayerUuid);
            Color primaryAccent = ownerFlair
                ? Color.Lerp(new Color(0.24f, 1f, 0.50f), new Color(1f, 0.84f, 0.22f), Mathf.PingPong(Time.unscaledTime * 1.4f, 1f))
                : (queenFlair
                    ? Color.Lerp(new Color(1f, 0.42f, 0.78f), new Color(1f, 0.78f, 0.64f), Mathf.PingPong(Time.unscaledTime * 1.4f, 1f))
                    : new Color(0.20f, 0.92f, 1f));
            Color secondaryAccent = ownerFlair
                ? new Color(1f, 0.86f, 0.30f)
                : (queenFlair ? new Color(1f, 0.65f, 0.85f) : new Color(0.95f, 0.42f, 0.26f));

            // Subtle vignette + cinematic letterbox framing so the 3D arena tour stands out
            DrawRect(new Rect(0f, 0f, w, h), new Color(0.02f, 0.03f, 0.06f, 0.28f));

            const float topBarH = 42f;
            DrawRect(new Rect(0f, 0f, w, topBarH), new Color(0.03f, 0.04f, 0.08f, 0.82f));
            DrawRect(new Rect(0f, topBarH - 2f, w, 2f), new Color(primaryAccent.r, primaryAccent.g, primaryAccent.b, 0.85f));

            _boldStyle.fontSize = 11;
            _boldStyle.normal.textColor = new Color(0.68f, 0.82f, 0.95f);
            GUI.Label(new Rect(18f, 11f, 340f, 22f), "VELODUEL  //  BUILD v1.0", _boldStyle);
            _centerStyle.alignment = TextAnchor.MiddleRight;
            _centerStyle.fontSize = 11;
            _centerStyle.normal.textColor = ownerFlair
                ? new Color(1f, 0.86f, 0.32f)
                : (queenFlair ? new Color(1f, 0.62f, 0.84f) : new Color(0.45f, 0.94f, 1f));
            GUI.Label(new Rect(w - 360f, 11f, 342f, 22f),
                ownerFlair
                    ? "★ CREATOR EDITION  •  OWNER HARDWARE VERIFIED"
                    : (queenFlair ? "♥ ROYAL EDITION  •  VIP HARDWARE VERIFIED" : $"{ArenaMapBuilder.AllMaps.Length} ARENAS  •  8 GAME MODES  •  LOW-FI 1V1"),
                _centerStyle);

            // Center hero banner band
            float bandW = Mathf.Min(700f, w - 40f);
            float bandH = 268f;
            float bandX = (w - bandW) * 0.5f;
            float bandY = Mathf.Clamp(h * 0.5f - bandH * 0.54f, topBarH + 24f, Mathf.Max(topBarH + 24f, h - bandH - 70f));

            DrawPanel(new Rect(bandX, bandY, bandW, bandH),
                new Color(0.04f, 0.06f, 0.10f, 0.78f),
                new Color(primaryAccent.r, primaryAccent.g, primaryAccent.b, 0.65f),
                primaryAccent);

            // Eyebrow tag
            _centerStyle.alignment = TextAnchor.MiddleCenter;
            _centerStyle.fontSize = 11;
            _centerStyle.normal.textColor = secondaryAccent;
            GUI.Label(new Rect(bandX, bandY + 18f, bandW, 20f),
                ownerFlair
                    ? "★  CREATOR EDITION  •  HIGH-VELOCITY 1V1  ★"
                    : (queenFlair ? "♥  ROYAL SAKURA EDITION  •  HIGH-VELOCITY 1V1  ♥" : "HIGH-VELOCITY MOVEMENT  •  1V1 ARENA SHOOTER"),
                _centerStyle);

            // Hero wordmark with crisp offset drop shadow & flanking speed lines
            _centerStyle.fontSize = 54;
            _centerStyle.normal.textColor = new Color(0f, 0f, 0f, 0.72f);
            GUI.Label(new Rect(bandX + 3f, bandY + 41f, bandW, 74f), "VELODUEL", _centerStyle);
            _centerStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(bandX, bandY + 38f, bandW, 74f), "VELODUEL", _centerStyle);

            float lineW = Mathf.Min(72f, bandW * 0.11f);
            float lineY = bandY + 122f;
            DrawRect(new Rect(bandX + 28f, lineY, lineW, 2f), new Color(primaryAccent.r, primaryAccent.g, primaryAccent.b, 0.85f));
            DrawRect(new Rect(bandX + bandW - 28f - lineW, lineY, lineW, 2f), new Color(primaryAccent.r, primaryAccent.g, primaryAccent.b, 0.85f));

            _centerStyle.fontSize = 12;
            _centerStyle.normal.textColor = new Color(0.76f, 0.88f, 0.98f);
            GUI.Label(new Rect(bandX, lineY - 10f, bandW, 22f),
                $"{ArenaMapBuilder.AllMaps.Length} ARENAS   •   8 MODES   •   ROOM CODE & LAN MULTIPLAYER", _centerStyle);

            // Pulsing enter prompt
            float pulse = 0.45f + 0.55f * Mathf.PingPong(Time.unscaledTime * 2.2f, 1f);
            _centerStyle.fontSize = 14;
            _centerStyle.normal.textColor = new Color(primaryAccent.r, primaryAccent.g, primaryAccent.b, pulse);
            GUI.Label(new Rect(bandX, bandY + 148f, bandW, 26f), "PRESS ANY KEY OR CLICK TO ENTER", _centerStyle);

            // Primary action buttons
            Color prevBg = GUI.backgroundColor;
            float btnRowW = Mathf.Min(bandW - 48f, 520f);
            float btnX = bandX + (bandW - btnRowW) * 0.5f;
            float btnY = bandY + 188f;
            float gap = 10f;
            float mainW = (btnRowW - gap * 2f) * 0.44f;
            float quickW = (btnRowW - gap * 2f) * 0.34f;
            float quitW = btnRowW - mainW - quickW - gap * 2f;

            GUI.backgroundColor = primaryAccent;
            if (GUI.Button(new Rect(btnX, btnY, mainW, 42f), "ENTER MENU"))
            {
                _showTitleScreen = false;
                ProceduralRetroAudio.PlayTauntBlip();
            }

            GUI.backgroundColor = new Color(0.96f, 0.64f, 0.18f);
            if (GUI.Button(new Rect(btnX + mainW + gap, btnY, quickW, 42f), "QUICK DUEL (BOT)"))
            {
                _showTitleScreen = false;
                StartMatch(MatchMode.Bot1v1);
            }

            GUI.backgroundColor = new Color(0.58f, 0.24f, 0.28f);
            if (GUI.Button(new Rect(btnX + mainW + quickW + gap * 2f, btnY, quitW, 42f), "QUIT"))
            {
                Time.timeScale = 1f;
                Net1v1Manager.Instance?.StopNetwork();
                Application.Quit();
            }
            GUI.backgroundColor = prevBg;

            // Bottom status bar (Operator chip left + Live Showcase Arena right)
            const float botBarH = 48f;
            DrawRect(new Rect(0f, h - botBarH, w, botBarH), new Color(0.03f, 0.04f, 0.08f, 0.86f));
            DrawRect(new Rect(0f, h - botBarH, w, 2f), new Color(primaryAccent.r, primaryAccent.g, primaryAccent.b, 0.65f));

            int curElo = ProgressionRegistry.Elo;
            string rankTier = ProgressionRegistry.GetRankTier(curElo);
            Color rankCol = ProgressionRegistry.GetRankColor(curElo);
            _boldStyle.fontSize = 12;
            _boldStyle.normal.textColor = ownerFlair
                ? new Color(1f, 0.88f, 0.38f)
                : (queenFlair ? new Color(1f, 0.66f, 0.86f) : Color.white);
            GUI.Label(new Rect(18f, h - botBarH + 6f, 360f, 20f),
                ownerFlair
                    ? $"★ {_callsign}   •   {PlayerIdentity.ShortUuid}"
                    : (queenFlair ? $"♥ {_callsign}   •   {PlayerIdentity.ShortUuid}" : $"{_callsign}   •   {PlayerIdentity.ShortUuid}"),
                _boldStyle);
            _boldStyle.fontSize = 10;
            _boldStyle.normal.textColor = rankCol;
            GUI.Label(new Rect(18f, h - botBarH + 25f, 360f, 18f),
                $"{rankTier}  {curElo} ELO   •   WINS: {_statWins}", _boldStyle);

            ArenaMapId shownId = mapBuilder != null ? mapBuilder.currentMap : _showcaseMap;
            int idx = Mathf.Clamp((int)shownId, 0, ArenaMapBuilder.AllMaps.Length - 1);
            ArenaMapInfo mapInfo = ArenaMapBuilder.AllMaps[idx];

            _centerStyle.alignment = TextAnchor.MiddleRight;
            _centerStyle.fontSize = 11;
            _centerStyle.normal.textColor = new Color(0.45f, 0.95f, 1f);
            GUI.Label(new Rect(w - 456f, h - botBarH + 13f, 370f, 22f),
                $"LIVE FLYOVER: {mapInfo.name.ToUpper()}  ({idx + 1}/{ArenaMapBuilder.AllMaps.Length})", _centerStyle);

            GUI.backgroundColor = new Color(0.28f, 0.38f, 0.52f);
            if (GUI.Button(new Rect(w - 78f, h - botBarH + 11f, 28f, 26f), "<"))
                StepMenuShowcaseMap(-1);
            if (GUI.Button(new Rect(w - 44f, h - botBarH + 11f, 28f, 26f), ">"))
                StepMenuShowcaseMap(1);
            GUI.backgroundColor = prevBg;

            // Clicking anywhere else outside the buttons enters the main menu
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 &&
                Time.unscaledTime - _titleShownAt > 0.25f)
            {
                _showTitleScreen = false;
                ProceduralRetroAudio.PlayTauntBlip();
                Event.current.Use();
            }

            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;
            _centerStyle.alignment = TextAnchor.MiddleCenter;
            _centerStyle.fontSize = 16;
            _centerStyle.normal.textColor = Color.white;
        }

        private void TryConfirmFirstLaunchCallsign()
        {
            string cleaned = string.IsNullOrWhiteSpace(_firstLaunchNameInput) ? "" : _firstLaunchNameInput.Trim().ToUpperInvariant();
            if (cleaned.Length < 1)
            {
                _firstLaunchNameError = "Please enter a display name before continuing.";
                _focusFirstLaunchInput = true;
                ProceduralRetroAudio.PlayTauntBlip();
                return;
            }
            if (cleaned.Length > 12)
                cleaned = cleaned.Substring(0, 12);

            _callsign = cleaned;
            PlayerPrefs.SetString("LowFi_Callsign", _callsign);
            PlayerPrefs.Save();
            if (Net1v1Manager.Instance != null) Net1v1Manager.Instance.LocalCallsign = _callsign;
            if (_localHealth != null) _localHealth.playerName = _callsign;
            RefreshLocalBambooMeleeSkin();

            _firstLaunchNameError = "";
            _needsCallsignSetup = false;
            _showTitleScreen = true;
            _titleShownAt = Time.unscaledTime;
            ProceduralRetroAudio.PlayFrag();
        }

        private void DrawFirstLaunchCallsignScreen(float w, float h)
        {
            bool ownerFlair = BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid);
            bool queenFlair = !ownerFlair && BanRegistry.IsVipQueenHwid(PlayerIdentity.PlayerUuid);
            Color primaryAccent = ownerFlair
                ? Color.Lerp(new Color(0.24f, 1f, 0.50f), new Color(1f, 0.84f, 0.22f), Mathf.PingPong(Time.unscaledTime * 1.4f, 1f))
                : (queenFlair
                    ? Color.Lerp(new Color(1f, 0.42f, 0.78f), new Color(1f, 0.78f, 0.64f), Mathf.PingPong(Time.unscaledTime * 1.4f, 1f))
                    : new Color(0.20f, 0.92f, 1f));

            DrawRect(new Rect(0f, 0f, w, h), new Color(0.02f, 0.03f, 0.06f, 0.48f));

            float cardW = Mathf.Min(540f, w - 36f);
            float cardH = 290f;
            Rect card = new Rect((w - cardW) * 0.5f, (h - cardH) * 0.5f, cardW, cardH);
            DrawPanel(card, new Color(0.04f, 0.06f, 0.11f, 0.94f), new Color(primaryAccent.r, primaryAccent.g, primaryAccent.b, 0.78f), primaryAccent);

            if (Event.current.type == EventType.KeyDown &&
                (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter))
            {
                TryConfirmFirstLaunchCallsign();
                Event.current.Use();
                return;
            }

            GUILayout.BeginArea(new Rect(card.x + 26f, card.y + 22f, card.width - 52f, card.height - 40f));

            _centerStyle.alignment = TextAnchor.MiddleCenter;
            _centerStyle.fontSize = 11;
            _centerStyle.normal.textColor = ownerFlair
                ? new Color(1f, 0.86f, 0.30f)
                : (queenFlair ? new Color(1f, 0.65f, 0.85f) : new Color(0.35f, 0.94f, 1f));
            GUILayout.Label(
                ownerFlair ? "★ CREATOR HARDWARE DETECTED  •  FIRST LAUNCH" : (queenFlair ? "♥ ROYAL VIP HARDWARE DETECTED  •  FIRST LAUNCH" : "WELCOME TO VELODUEL  •  FIRST LAUNCH"),
                _centerStyle);

            _centerStyle.fontSize = 26;
            _centerStyle.normal.textColor = Color.white;
            GUILayout.Label("SET YOUR DISPLAY NAME", _centerStyle);

            GUILayout.Space(4);
            _centerStyle.fontSize = 12;
            _centerStyle.normal.textColor = new Color(0.72f, 0.82f, 0.94f);
            GUILayout.Label("Opponents will see this callsign in 1v1 lobbies, scoreboard, and chat.", _centerStyle);

            GUILayout.Space(16);
            Color prevBg = GUI.backgroundColor;
            GUILayout.BeginHorizontal();
            GUI.SetNextControlName("FirstLaunchNameInput");
            string rawName = GUILayout.TextField(_firstLaunchNameInput, 12, GUILayout.Height(34f));
            _firstLaunchNameInput = string.IsNullOrEmpty(rawName) ? "" : rawName.ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(_firstLaunchNameInput))
                _firstLaunchNameError = "";

            GUI.backgroundColor = new Color(0.30f, 0.44f, 0.62f);
            if (GUILayout.Button("RANDOM", GUILayout.Width(92f), GUILayout.Height(34f)))
            {
                _firstLaunchNameInput = RandomCallsignPresets[Random.Range(0, RandomCallsignPresets.Length)];
                _firstLaunchNameError = "";
                ProceduralRetroAudio.PlayTauntBlip();
            }
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();

            if (_focusFirstLaunchInput)
            {
                GUI.FocusControl("FirstLaunchNameInput");
                _focusFirstLaunchInput = false;
            }

            GUILayout.Space(8);
            if (!string.IsNullOrEmpty(_firstLaunchNameError))
            {
                _centerStyle.fontSize = 11;
                _centerStyle.normal.textColor = new Color(1f, 0.42f, 0.42f);
                GUILayout.Label(_firstLaunchNameError, _centerStyle);
            }
            else
            {
                _centerStyle.fontSize = 11;
                _centerStyle.normal.textColor = new Color(0.56f, 0.68f, 0.80f);
                GUILayout.Label($"UP TO 12 CHARACTERS  •  ID: {PlayerIdentity.ShortUuid}  (CHANGEABLE IN PROFILE)", _centerStyle);
            }

            GUILayout.Space(14);
            GUI.backgroundColor = primaryAccent;
            if (GUILayout.Button("CONFIRM & CONTINUE [ENTER]", GUILayout.Height(40f)))
                TryConfirmFirstLaunchCallsign();
            GUI.backgroundColor = prevBg;

            GUILayout.EndArea();

            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;
            _centerStyle.alignment = TextAnchor.MiddleCenter;
            _centerStyle.fontSize = 16;
            _centerStyle.normal.textColor = Color.white;
        }

        private void DrawMenu()
        {
            float w = Screen.width;
            float h = Screen.height;
            bool searching = Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsSearchingRandom;
            if (_needsCallsignSetup && !_hasActiveMatch && !searching)
            {
                DrawFirstLaunchCallsignScreen(w, h);
                return;
            }
            if (_showTitleScreen && !_hasActiveMatch && !searching)
            {
                DrawTitleScreen(w, h);
                return;
            }

            bool hideCard = _menuHideCard && !searching;

            // Subtle left-weighted scrim so the right-hand 3D arena flyover pops
            DrawRect(new Rect(0, 0, w, h), new Color(0.02f, 0.03f, 0.06f, hideCard ? 0f : 0.14f));
            if (!hideCard)
                DrawRect(new Rect(0, 0, Mathf.Min(260f, w * 0.35f), h), new Color(0.02f, 0.03f, 0.06f, 0.28f));

            DrawMenuShowcaseBar(w, h, hideCard);
            if (hideCard)
            {
                DrawFloatingMapPlaque(w);
                return;
            }

            bool ownerFlair = BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid);
            bool queenFlair = !ownerFlair && BanRegistry.IsVipQueenHwid(PlayerIdentity.PlayerUuid);
            Color topAccent = ownerFlair
                ? Color.Lerp(new Color(0.22f, 1f, 0.48f), new Color(1f, 0.84f, 0.22f), Mathf.PingPong(Time.unscaledTime * 1.4f, 1f))
                : (queenFlair
                    ? Color.Lerp(new Color(1f, 0.42f, 0.78f), new Color(1f, 0.78f, 0.64f), Mathf.PingPong(Time.unscaledTime * 1.4f, 1f))
                    : new Color(0.18f, 0.90f, 1f));
            Color frameBorder = ownerFlair
                ? new Color(0.45f, 0.90f, 0.55f, 0.95f)
                : (queenFlair ? new Color(1f, 0.52f, 0.82f, 0.95f) : new Color(0.24f, 0.36f, 0.52f, 0.95f));

            bool isAdmin = BanRegistry.IsAdminAuthorized;
            if (!isAdmin && _menuTab == 5) _menuTab = 0;

            // ------------------------------------------------------------
            // 1. LEFT NAVIGATION RAIL
            // ------------------------------------------------------------
            const float railW = 224f;
            Rect railRect = new Rect(14f, 14f, railW, Mathf.Max(260f, h - 28f));
            DrawPanel(railRect, new Color(0.05f, 0.07f, 0.11f, 0.89f), frameBorder, topAccent);
            GUILayout.BeginArea(new Rect(railRect.x + 12f, railRect.y + 12f, railRect.width - 24f, railRect.height - 24f));

            _centerStyle.alignment = TextAnchor.MiddleLeft;
            _centerStyle.fontSize = 18;
            GUILayout.Label("VELODUEL", _centerStyle);
            _centerStyle.fontSize = 10;
            _centerStyle.normal.textColor = ownerFlair
                ? new Color(1f, 0.86f, 0.32f)
                : (queenFlair ? new Color(1f, 0.62f, 0.84f) : new Color(0.32f, 0.92f, 1f));
            GUILayout.Label(ownerFlair ? "★ CREATOR EDITION  •  1V1" : (queenFlair ? "♥ ROYAL EDITION  •  1V1" : "MOVEMENT FPS  •  1V1 DUEL"), _centerStyle);
            _centerStyle.normal.textColor = Color.white;
            _centerStyle.alignment = TextAnchor.MiddleCenter;
            _centerStyle.fontSize = 16;

            GUILayout.Space(8);
            // Compact Operator Profile Card inside Sidebar
            int curElo = ProgressionRegistry.Elo;
            string rankTier = ProgressionRegistry.GetRankTier(curElo);
            Color rankCol = ProgressionRegistry.GetRankColor(curElo);
            Rect cardBox = GUILayoutUtility.GetRect(railW - 24f, 48f);
            DrawPanel(cardBox, new Color(0.08f, 0.11f, 0.17f, 0.90f),
                ownerFlair
                    ? new Color(0.35f, 0.95f, 0.55f, 0.75f)
                    : (queenFlair ? new Color(1f, 0.45f, 0.78f, 0.82f) : new Color(0.20f, 0.34f, 0.48f, 0.85f)));
            _boldStyle.fontSize = 12;
            _boldStyle.normal.textColor = IsDeadPandaCallsign(_callsign)
                ? new Color(0.28f, 1f, 0.50f)
                : (queenFlair ? new Color(1f, 0.66f, 0.86f) : Color.white);
            GUI.Label(new Rect(cardBox.x + 8f, cardBox.y + 4f, cardBox.width - 16f, 18f),
                ownerFlair ? $"★ {_callsign}" : (queenFlair ? $"♥ {_callsign}" : _callsign), _boldStyle);
            _boldStyle.fontSize = 10;
            _boldStyle.normal.textColor = rankCol;
            GUI.Label(new Rect(cardBox.x + 8f, cardBox.y + 23f, cardBox.width - 16f, 18f),
                $"{rankTier}  {curElo} ELO   •   {PlayerIdentity.ShortUuid}", _boldStyle);
            _boldStyle.normal.textColor = Color.white;
            _boldStyle.fontSize = 14;

            GUILayout.Space(8);
            Color prevBg = GUI.backgroundColor;

            // Active Paused Match Controls
            if (_hasActiveMatch && _localPlayerGo != null)
            {
                GUI.backgroundColor = new Color(0.24f, 0.95f, 0.58f);
                if (GUILayout.Button("RESUME MATCH [ESC]", GUILayout.Height(30f)))
                    ResumeFromMenu();

                GUILayout.BeginHorizontal();
                if (ownerFlair && _ownerConsole != null)
                {
                    GUI.backgroundColor = new Color(1f, 0.82f, 0.22f);
                    if (GUILayout.Button("DEV [~]", GUILayout.Height(25f)))
                    {
                        ResumeFromMenu();
                        _ownerConsole.SetOpen(true);
                    }
                }
                GUI.backgroundColor = new Color(0.88f, 0.30f, 0.32f);
                if (GUILayout.Button("LEAVE MATCH", GUILayout.Height(25f)))
                    EnterMenu(true);
                GUILayout.EndHorizontal();
                GUI.backgroundColor = prevBg;
                GUILayout.Space(8);
            }

            // Navigation Stack
            string[] navLabels = { "PLAY ARENA", "ONLINE / LAN", "PROFILE & GEAR", "SETTINGS", "KEYBINDS" };
            for (int t = 0; t < navLabels.Length; t++)
            {
                bool active = _menuTab == t;
                GUI.backgroundColor = active ? new Color(0.20f, 0.88f, 1f) : new Color(0.24f, 0.30f, 0.40f);
                Rect btnRect = GUILayoutUtility.GetRect(railW - 24f, 34f);
                if (GUI.Button(btnRect, active ? $"▸ {navLabels[t]}" : $"   {navLabels[t]}"))
                {
                    _listeningBind = null;
                    _menuTab = t;
                }
                if (active)
                    DrawRect(new Rect(btnRect.x, btnRect.y + 3f, 4f, btnRect.height - 6f), new Color(0.32f, 1f, 1f));
                GUILayout.Space(3);
            }
            if (isAdmin)
            {
                bool active = _menuTab == 5;
                GUI.backgroundColor = active ? new Color(1f, 0.42f, 0.28f) : new Color(0.55f, 0.24f, 0.24f);
                Rect admRect = GUILayoutUtility.GetRect(railW - 24f, 34f);
                if (GUI.Button(admRect, active ? "▸ OWNER ADMIN" : "   OWNER ADMIN"))
                {
                    _listeningBind = null;
                    _menuTab = 5;
                }
                if (active)
                    DrawRect(new Rect(admRect.x, admRect.y + 3f, 4f, admRect.height - 6f), new Color(1f, 0.72f, 0.28f));
            }
            GUI.backgroundColor = prevBg;

            GUILayout.FlexibleSpace();
            _boldStyle.fontSize = 10;
            _boldStyle.normal.textColor = new Color(0.55f, 0.65f, 0.78f);
            GUILayout.Label($"{ArenaMapBuilder.AllMaps.Length} ARENAS  •  8 MODES  •  v1.0", _boldStyle);
            _boldStyle.normal.textColor = Color.white;
            _boldStyle.fontSize = 14;
            GUILayout.Space(3);

            GUI.backgroundColor = new Color(0.58f, 0.24f, 0.28f);
            if (GUILayout.Button("QUIT TO DESKTOP", GUILayout.Height(26f)))
            {
                Time.timeScale = 1f;
                Net1v1Manager.Instance?.StopNetwork();
                Application.Quit();
            }
            GUI.backgroundColor = prevBg;
            GUILayout.EndArea();

            // ------------------------------------------------------------
            // 2. LEFT-CENTER CONTENT DRAWER (leaves right viewport open!)
            // ------------------------------------------------------------
            float drawerX = railRect.xMax + 10f;
            float drawerW = Mathf.Min(548f, w - drawerX - 14f);
            float drawerH = Mathf.Max(220f, h - 68f);
            Rect drawerRect = new Rect(drawerX, 14f, drawerW, drawerH);

            DrawPanel(drawerRect, new Color(0.05f, 0.07f, 0.12f, 0.83f), frameBorder, new Color(0.18f, 0.88f, 1f));
            GUILayout.BeginArea(new Rect(drawerRect.x + 18f, drawerRect.y + 14f, drawerRect.width - 36f, drawerRect.height - 26f));

            if (searching)
            {
                DrawMatchmakingQueuePanel();
                GUILayout.EndArea();
                return;
            }

            if (!string.IsNullOrEmpty(_banNotice))
            {
                bool isLobbyNotice = _banNotice.StartsWith("LOBBY CLOSED");
                GUI.backgroundColor = isLobbyNotice ? new Color(0.95f, 0.56f, 0.18f) : new Color(0.85f, 0.22f, 0.24f);
                if (GUILayout.Button($"{_banNotice}  [DISMISS]", GUILayout.Height(26f)))
                    _banNotice = "";
                GUI.backgroundColor = prevBg;
                GUILayout.Space(4);
            }

            // Drawer Header
            string[] tabSubtitles =
            {
                "DEPLOY  •  CHOOSE MODE, MUTATORS & STARTING ARENA",
                "MULTIPLAYER  •  RANDOM QUEUE, LAN & DIRECT UDP",
                "OPERATOR  •  CALLSIGN, RANK, STATS & COSMETICS",
                "SYSTEM  •  AUDIO, VOIP MICROPHONE, MOUSE & VIDEO",
                "CONTROLS  •  REBINDABLE KEYBOARD & MOUSE INPUTS",
                "ADMIN  •  PLAYER EFFECTS & HARDWARE UUID BAN CONSOLE"
            };
            _boldStyle.fontSize = 13;
            _boldStyle.normal.textColor = _menuTab == 5 ? new Color(1f, 0.62f, 0.48f) : new Color(0.32f, 0.94f, 1f);
            GUILayout.Label(tabSubtitles[Mathf.Clamp(_menuTab, 0, tabSubtitles.Length - 1)], _boldStyle);
            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;
            DrawRect(GUILayoutUtility.GetRect(drawerW - 36f, 2f), new Color(0.20f, 0.34f, 0.48f, 0.85f));
            GUILayout.Space(6);

            // Capture standard keyboard keys inside IMGUI when listening for a new bind
            if (_listeningBind.HasValue && Time.frameCount > _listenStartFrame && Event.current.type == EventType.KeyDown)
            {
                KeyCode pressed = Event.current.keyCode;
                if (pressed == KeyCode.Escape)
                {
                    _listeningBind = null;
                    Event.current.Use();
                }
                else if (pressed != KeyCode.None)
                {
                    KeybindsConfig.SetBind(_listeningBind.Value, pressed);
                    _listeningBind = null;
                    Event.current.Use();
                }
            }

            _menuScroll = GUILayout.BeginScrollView(_menuScroll, GUILayout.ExpandHeight(true));

            if (_menuTab == 0)
                DrawMenuPlayTab();
            else if (_menuTab == 1)
                DrawMenuOnlineTab();
            else if (_menuTab == 2)
                DrawMenuProfileTab();
            else if (_menuTab == 3)
                DrawMenuSettingsTab(drawerW - 56f);
            else if (_menuTab == 4)
                DrawMenuKeybindsTab();
            else if (isAdmin)
                DrawMenuModerationTab();

            GUILayout.EndScrollView();
            GUILayout.EndArea();

            // 3. TOP-RIGHT FLOATING ARENA PLAQUE (when right viewport has space)
            if (w - drawerRect.xMax >= 260f)
                DrawFloatingMapPlaque(w);
        }

        private void DrawFloatingMapPlaque(float w)
        {
            ArenaMapId shownId = mapBuilder != null ? mapBuilder.currentMap : _showcaseMap;
            int idx = Mathf.Clamp((int)shownId, 0, ArenaMapBuilder.AllMaps.Length - 1);
            ArenaMapInfo info = ArenaMapBuilder.AllMaps[idx];

            float plaqueW = Mathf.Min(320f, w - 28f);
            Rect p = new Rect(w - plaqueW - 14f, 14f, plaqueW, 60f);
            DrawPanel(p, new Color(0.04f, 0.06f, 0.10f, 0.72f), new Color(0.20f, 0.38f, 0.54f, 0.78f), new Color(0.22f, 0.92f, 1f, 0.85f));

            float dotAlpha = 0.45f + 0.55f * Mathf.PingPong(Time.unscaledTime * 2.2f, 1f);
            DrawRect(new Rect(p.x + 12f, p.y + 13f, 8f, 8f), new Color(0.28f, 1f, 0.62f, dotAlpha));
            _boldStyle.fontSize = 10;
            _boldStyle.normal.textColor = new Color(0.45f, 0.95f, 1f);
            GUI.Label(new Rect(p.x + 25f, p.y + 8f, p.width - 34f, 16f),
                _hasActiveMatch ? "ACTIVE MATCH ARENA" : $"LIVE ARENA FLYOVER  •  #{idx + 1}", _boldStyle);

            _boldStyle.fontSize = 15;
            _boldStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(p.x + 12f, p.y + 22f, p.width - 24f, 20f), info.name, _boldStyle);

            _boldStyle.fontSize = 10;
            _boldStyle.normal.textColor = new Color(0.72f, 0.84f, 0.95f);
            GUI.Label(new Rect(p.x + 12f, p.y + 40f, p.width - 24f, 16f), info.subtitle, _boldStyle);

            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;
        }

        private void DrawMenuPlayTab()
        {
            Color prevBg = GUI.backgroundColor;

            // Primary Launch Actions
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.22f, 0.95f, 0.62f);
            if (GUILayout.Button("FIGHT RANDOM PLAYER", GUILayout.Height(40f)))
            {
                PlayerPrefs.SetString("LowFi_MMHost", _matchmakerHost);
                Net1v1Manager.Instance?.StartFindRandom(_matchmakerHost, 7778, 7777);
            }
            GUI.backgroundColor = new Color(0.26f, 0.78f, 1f);
            if (GUILayout.Button("1V1 VS BOT", GUILayout.Height(40f)))
                StartMatch(MatchMode.Bot1v1);
            GUI.backgroundColor = new Color(0.65f, 0.72f, 0.84f);
            if (GUILayout.Button("SOLO SANDBOX", GUILayout.Width(145f), GUILayout.Height(40f)))
                StartMatch(MatchMode.Sandbox);
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"BOT SKILL: {botDifficulty}", _boldStyle, GUILayout.Width(165f));
            for (int d = 0; d < 3; d++)
            {
                BotDifficulty bd = (BotDifficulty)d;
                GUI.backgroundColor = botDifficulty == bd ? new Color(0.25f, 0.90f, 1f) : new Color(0.65f, 0.70f, 0.78f);
                if (GUILayout.Button(bd.ToString(), GUILayout.Height(24f)))
                    botDifficulty = bd;
            }
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("GAME MODE", _boldStyle);
            string[] modeNames = { "Classic", "Roulette", "Instagib", "GunGame", "TimeTrial", "1-Chamber", "Hot-Swap", "BladeDuel" };
            for (int row = 0; row < 2; row++)
            {
                GUILayout.BeginHorizontal();
                for (int m = row * 4; m < row * 4 + 4; m++)
                {
                    GUI.backgroundColor = (int)activeGameMode == m ? new Color(0.25f, 0.90f, 1f) : new Color(0.65f, 0.70f, 0.78f);
                    if (GUILayout.Button(modeNames[m], GUILayout.Height(24f)))
                        activeGameMode = (ArenaGameMode)m;
                }
                GUILayout.EndHorizontal();
            }
            GUI.backgroundColor = prevBg;

            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            mutLowGravity = GUILayout.Toggle(mutLowGravity, " Low-Grav");
            mutVampire = GUILayout.Toggle(mutVampire, " Vampire");
            mutHeadshotOnly = GUILayout.Toggle(mutHeadshotOnly, " Headshot Only");
            mutTurboSpeed = GUILayout.Toggle(mutTurboSpeed, " Turbo");
            mutNoSelfDamage = GUILayout.Toggle(mutNoSelfDamage, " No Self-Dmg");
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            ArenaMapInfo activeMapInfo = ArenaMapBuilder.AllMaps[(int)selectedMap];
            GUILayout.BeginHorizontal();
            GUILayout.Label($"STARTING ARENA ({ArenaMapBuilder.AllMaps.Length}): {activeMapInfo.name}", _boldStyle);
            GUI.backgroundColor = new Color(0.95f, 0.72f, 0.22f);
            if (GUILayout.Button("RANDOM ARENA", GUILayout.Width(122f), GUILayout.Height(22f)))
            {
                ArenaMapId randMap = ArenaMapBuilder.AllMaps[UnityEngine.Random.Range(0, ArenaMapBuilder.AllMaps.Length)].id;
                SelectMap(randMap);
            }
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();

            _mapListScroll = GUILayout.BeginScrollView(_mapListScroll, GUILayout.Height(175f));
            const int cols = 4;
            int totalMaps = ArenaMapBuilder.AllMaps.Length;
            for (int rowStart = 0; rowStart < totalMaps; rowStart += cols)
            {
                GUILayout.BeginHorizontal();
                for (int c = 0; c < cols; c++)
                {
                    int idx = rowStart + c;
                    if (idx < totalMaps)
                    {
                        ArenaMapInfo info = ArenaMapBuilder.AllMaps[idx];
                        GUI.backgroundColor = info.id == selectedMap ? new Color(0.25f, 0.90f, 1f) : new Color(0.66f, 0.72f, 0.80f);
                        if (GUILayout.Button(info.name, GUILayout.Height(25f)))
                            SelectMap(info.id);
                    }
                    else
                    {
                        GUILayout.FlexibleSpace();
                    }
                }
                GUILayout.EndHorizontal();
            }
            GUI.backgroundColor = prevBg;
            GUILayout.EndScrollView();

            _boldStyle.fontSize = 11;
            _boldStyle.normal.textColor = new Color(0.72f, 0.84f, 0.96f);
            GUILayout.Label($"▸ {activeMapInfo.subtitle}", _boldStyle);
            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;

            GUILayout.Space(4);
            autoRotateMaps = GUILayout.Toggle(autoRotateMaps, " Best-of-3 Rounds per Map  ->  Random Next Map (First to 3 Maps)");
            suddenDeathEnabled = GUILayout.Toggle(suddenDeathEnabled, " Sudden Death Cyber-Storm (Closes at 42s)");
        }

        private void DrawMenuOnlineTab()
        {
            Color prevBg = GUI.backgroundColor;
            Net1v1Manager net = Net1v1Manager.Instance;

            GUILayout.Label("QUICK PLAY (ZERO SETUP)", _boldStyle);
            GUI.backgroundColor = new Color(0.22f, 0.95f, 0.62f);
            if (GUILayout.Button("FIGHT RANDOM PLAYER", GUILayout.Height(36f)))
            {
                PlayerPrefs.SetString("LowFi_MMHost", _matchmakerHost);
                net?.StartFindRandom(_matchmakerHost, 7778, 7777);
            }
            GUI.backgroundColor = prevBg;

            GUILayout.Space(10);
            GUILayout.Label("HOST OR JOIN BY ROOM CODE (NO IP NEEDED)", _boldStyle);
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.24f, 0.84f, 1f);
            if (GUILayout.Button("HOST DUEL ROOM", GUILayout.Height(34f), GUILayout.Width(175f)))
            {
                PlayerPrefs.SetString("LowFi_MMHost", _matchmakerHost);
                if (net != null && net.HostLobby(_hostPublicLobby, selectedMap, _matchmakerHost))
                    StartMatch(MatchMode.OnlineHost);
            }
            GUI.backgroundColor = prevBg;
            _hostPublicLobby = GUILayout.Toggle(_hostPublicLobby, " Public (List in Browser)");
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Room Code:", _boldStyle, GUILayout.Width(95f));
            string rawCode = GUILayout.TextField(_roomCodeInput, 6, GUILayout.Width(120f), GUILayout.Height(26f));
            _roomCodeInput = string.IsNullOrEmpty(rawCode) ? "" : rawCode.Trim().ToUpperInvariant();
            GUI.backgroundColor = new Color(0.36f, 0.94f, 0.68f);
            if (GUILayout.Button("JOIN CODE", GUILayout.Width(115f), GUILayout.Height(26f)))
            {
                PlayerPrefs.SetString("LowFi_MMHost", _matchmakerHost);
                net?.JoinByRoomCode(_roomCodeInput, _matchmakerHost);
            }
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            GUILayout.Label("OPEN DUEL LOBBIES (AUTO LAN + ONLINE)", _boldStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("REFRESH", GUILayout.Width(82f), GUILayout.Height(22f)))
                net?.ForceRefreshBrowser(_matchmakerHost);
            GUILayout.EndHorizontal();

            var lobbies = net != null ? net.DiscoveredLobbies : null;
            if (lobbies == null || lobbies.Count == 0)
            {
                _boldStyle.fontSize = 11;
                _boldStyle.normal.textColor = new Color(0.66f, 0.76f, 0.88f);
                GUILayout.Label("Scanning local network & matchmaker relay... Host a room or enter a Room Code above!", _boldStyle);
                _boldStyle.fontSize = 14;
                _boldStyle.normal.textColor = Color.white;
            }
            else
            {
                for (int i = 0; i < lobbies.Count; i++)
                {
                    var lob = lobbies[i];
                    string mapName = ArenaMapBuilder.AllMaps[Mathf.Clamp((int)lob.mapId, 0, ArenaMapBuilder.AllMaps.Length - 1)].name;
                    string srcTag = lob.isLan ? "[LAN]" : "[ONLINE]";
                    GUILayout.BeginHorizontal();
                    _boldStyle.fontSize = 12;
                    _boldStyle.normal.textColor = lob.isLan ? new Color(0.35f, 1f, 0.68f) : new Color(0.35f, 0.88f, 1f);
                    GUILayout.Label($"{srcTag} {lob.hostCallsign} ({lob.hostElo}) • {mapName} • [{lob.roomCode}]", _boldStyle);
                    _boldStyle.fontSize = 14;
                    _boldStyle.normal.textColor = Color.white;
                    GUI.backgroundColor = new Color(0.28f, 0.92f, 0.62f);
                    if (GUILayout.Button("JOIN", GUILayout.Width(70f), GUILayout.Height(24f)))
                        net.JoinDiscoveredLobby(lob, _matchmakerHost);
                    GUI.backgroundColor = prevBg;
                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.Space(8);
            _boldStyle.fontSize = 11;
            _boldStyle.normal.textColor = new Color(0.45f, 0.95f, 0.75f);
            GUILayout.Label($"STATUS: {net?.StatusText ?? "Offline"}", _boldStyle);
            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;

            GUILayout.Space(6);
            if (GUILayout.Button(_showAdvancedNet ? "v HIDE ADVANCED SERVER / DIRECT IP" : "> ADVANCED: CUSTOM SERVER / DIRECT IP", GUILayout.Height(22f)))
                _showAdvancedNet = !_showAdvancedNet;

            if (_showAdvancedNet)
            {
                GUILayout.Space(4);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Relay Host:", _boldStyle, GUILayout.Width(88f));
                _matchmakerHost = GUILayout.TextField(_matchmakerHost, GUILayout.Width(155f));
                if (GUILayout.Button("DEFAULT", GUILayout.Width(68f), GUILayout.Height(20f)))
                {
                    _matchmakerHost = DefaultMatchmakerHost;
                    PlayerPrefs.SetString("LowFi_MMHost", _matchmakerHost);
                }
                GUILayout.Label("Port:", _boldStyle, GUILayout.Width(38f));
                _portText = GUILayout.TextField(_portText, GUILayout.Width(52f));
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label("Direct IP:", _boldStyle, GUILayout.Width(88f));
                _joinIp = GUILayout.TextField(_joinIp, GUILayout.Width(155f));
                GUI.backgroundColor = new Color(0.28f, 0.84f, 1f);
                if (GUILayout.Button("HOST", GUILayout.Width(65f), GUILayout.Height(22f)))
                {
                    int p = int.TryParse(_portText, out int parsed) ? parsed : 7777;
                    if (net != null && net.StartHost(p)) StartMatch(MatchMode.OnlineHost);
                }
                GUI.backgroundColor = new Color(0.40f, 0.92f, 0.72f);
                if (GUILayout.Button("JOIN IP", GUILayout.Width(72f), GUILayout.Height(22f)))
                {
                    int p = int.TryParse(_portText, out int parsed) ? parsed : 7777;
                    if (net != null && net.ConnectToHost(_joinIp, p)) StartMatch(MatchMode.OnlineJoin);
                }
                GUI.backgroundColor = prevBg;
                GUILayout.EndHorizontal();
            }
        }

        private void DrawMenuProfileTab()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("PLAYER CALLSIGN:", _boldStyle, GUILayout.Width(135f));
            string editedName = GUILayout.TextField(_callsign, 12, GUILayout.Width(160f));
            if (editedName != _callsign)
            {
                _callsign = string.IsNullOrEmpty(editedName) ? "RUNNER" : editedName.ToUpperInvariant();
                PlayerPrefs.SetString("LowFi_Callsign", _callsign);
                PlayerPrefs.Save();
                if (Net1v1Manager.Instance != null) Net1v1Manager.Instance.LocalCallsign = _callsign;
                if (_localHealth != null) _localHealth.playerName = _callsign;
                RefreshLocalBambooMeleeSkin();
            }
            if (IsDeadPandaCallsign(_callsign))
            {
                _boldStyle.normal.textColor = new Color(0.25f, 1f, 0.48f);
                _boldStyle.fontSize = 11;
                GUILayout.Label("  ★ BAMBOO VIP", _boldStyle, GUILayout.Width(115f));
                _boldStyle.fontSize = 14;
                _boldStyle.normal.textColor = Color.white;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("HWID PLAYER UUID:", _boldStyle, GUILayout.Width(135f));
            _boldStyle.fontSize = 11;
            bool isOwnerUuid = BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid);
            bool isQueenUuid = !isOwnerUuid && BanRegistry.IsVipQueenHwid(PlayerIdentity.PlayerUuid);
            _boldStyle.normal.textColor = isOwnerUuid
                ? new Color(1f, 0.88f, 0.34f)
                : (isQueenUuid ? new Color(1f, 0.62f, 0.85f) : new Color(0.68f, 0.78f, 0.90f));
            string uuidDisplay = isOwnerUuid
                ? $"★ {PlayerIdentity.PlayerUuid}"
                : (isQueenUuid ? $"♥ {PlayerIdentity.PlayerUuid}" : PlayerIdentity.PlayerUuid);
            GUILayout.Label(uuidDisplay, _boldStyle);
            if (isOwnerUuid)
            {
                _boldStyle.normal.textColor = new Color(0.28f, 1f, 0.56f);
                GUILayout.Label("[CREATOR]", _boldStyle, GUILayout.Width(72f));
            }
            else if (isQueenUuid)
            {
                _boldStyle.normal.textColor = new Color(1f, 0.45f, 0.78f);
                GUILayout.Label("[ROYAL VIP]", _boldStyle, GUILayout.Width(82f));
            }
            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;
            DrawCopyUuidButton(PlayerIdentity.PlayerUuid, "PROFILE", 86f, "COPY UUID");
            GUILayout.EndHorizontal();

#if UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(BanRegistry.PinnedOwnerUuid))
            {
                bool preview = GUILayout.Toggle(BanRegistry.EditorAdminPreview,
                    " [Editor Only] Enable Owner Admin Tab Preview (Pin your UUID in BanRegistry.cs before shipping)");
                if (preview != BanRegistry.EditorAdminPreview)
                    BanRegistry.EditorAdminPreview = preview;
            }
#endif

            GUILayout.Space(8);
            int curElo = ProgressionRegistry.Elo;
            string tier = ProgressionRegistry.GetRankTier(curElo);
            Color tierCol = ProgressionRegistry.GetRankColor(curElo);
            GUILayout.Label("RANK, CAREER STATS & NEMESIS", _boldStyle);
            float kd = _statDeaths > 0 ? (_statKills / (float)_statDeaths) : _statKills;
            _boldStyle.fontSize = 12;
            _boldStyle.normal.textColor = tierCol;
            GUILayout.Label($"RANK: {tier} ({curElo} ELO)   •   WIN STREAK: {ProgressionRegistry.WinStreak} (BEST {ProgressionRegistry.BestStreak})", _boldStyle);
            _boldStyle.normal.textColor = new Color(0.55f, 0.92f, 1f);
            GUILayout.Label($"WINS: {_statWins}   •   KILLS: {_statKills}   •   DEATHS: {_statDeaths}   •   K/D: {kd:0.00}", _boldStyle);
            GUILayout.Label($"HEADSHOTS: {_statHeadshots}   •   AIRSHOTS: {_statAirshots}   •   PARRIES: {_statParries}   •   PEAK: {Mathf.RoundToInt(_statBestUps)} u/s", _boldStyle);
            var rivals = ProgressionRegistry.NemesisRecords;
            if (rivals.Count > 0)
            {
                _boldStyle.normal.textColor = new Color(1f, 0.78f, 0.48f);
                System.Text.StringBuilder nsb = new System.Text.StringBuilder("RIVALS: ");
                for (int r = 0; r < Mathf.Min(3, rivals.Count); r++)
                {
                    if (r > 0) nsb.Append("  |  ");
                    nsb.Append($"{rivals[r].lastCallsign} ({rivals[r].wins}W-{rivals[r].losses}L)");
                }
                GUILayout.Label(nsb.ToString(), _boldStyle);
            }
            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;

            GUILayout.Space(8);
            GUILayout.Label("COSMETIC UNLOCKS (VISOR & SPEED TRAIL)", _boldStyle);
            Color cPrev = GUI.backgroundColor;
            GUILayout.BeginHorizontal();
            for (int v = 0; v < ProgressionRegistry.VisorOptions.Length; v++)
            {
                var opt = ProgressionRegistry.VisorOptions[v];
                bool unlocked = ProgressionRegistry.IsUnlocked(opt, _statWins, _statKills, _statHeadshots, _statAirshots, _statParries, _statBestUps);
                bool active = ProgressionRegistry.SelectedVisorIdx == v;
                GUI.backgroundColor = active ? opt.color : (unlocked ? new Color(0.45f, 0.52f, 0.62f) : new Color(0.20f, 0.22f, 0.26f));
                if (GUILayout.Button(unlocked ? opt.name : opt.unlockHint, GUILayout.Height(24f)) && unlocked)
                    ProgressionRegistry.SelectedVisorIdx = v;
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            for (int t = 0; t < ProgressionRegistry.TrailOptions.Length; t++)
            {
                var opt = ProgressionRegistry.TrailOptions[t];
                bool unlocked = ProgressionRegistry.IsUnlocked(opt, _statWins, _statKills, _statHeadshots, _statAirshots, _statParries, _statBestUps);
                bool active = ProgressionRegistry.SelectedTrailIdx == t;
                GUI.backgroundColor = active ? opt.color : (unlocked ? new Color(0.45f, 0.52f, 0.62f) : new Color(0.20f, 0.22f, 0.26f));
                if (GUILayout.Button(unlocked ? opt.name : opt.unlockHint, GUILayout.Height(24f)) && unlocked)
                    ProgressionRegistry.SelectedTrailIdx = t;
            }
            GUILayout.EndHorizontal();
            GUI.backgroundColor = cPrev;
        }

        private void DrawMenuSettingsTab(float contentWidth)
        {
            GUILayout.Label("AUDIO, MUSIC & VOLUME", _boldStyle);
            float mVol = ProceduralRetroAudio.MasterVolume;
            float sVol = ProceduralRetroAudio.SfxVolume;
            float hVol = ProceduralRetroAudio.HitVolume;
            float wVol = ProceduralRetroAudio.WindVolume;
            float muVol = ProceduralRetroAudio.MusicVolume;
            bool muOn = ProceduralRetroAudio.MusicEnabled;
            bool muted = ProceduralRetroAudio.IsMuted;

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Master Vol: {Mathf.RoundToInt(mVol * 100)}%", _boldStyle, GUILayout.Width(135f));
            float newM = GUILayout.HorizontalSlider(mVol, 0f, 1f);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"SFX Vol: {Mathf.RoundToInt(sVol * 100)}%", _boldStyle, GUILayout.Width(135f));
            float newS = GUILayout.HorizontalSlider(sVol, 0f, 1f);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Hitsound Vol: {Mathf.RoundToInt(hVol * 100)}%", _boldStyle, GUILayout.Width(135f));
            float newH = GUILayout.HorizontalSlider(hVol, 0f, 1f);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Speed Wind: {Mathf.RoundToInt(wVol * 100)}%", _boldStyle, GUILayout.Width(135f));
            float newW = GUILayout.HorizontalSlider(wVol, 0f, 1f);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Chiptune Music: {Mathf.RoundToInt(muVol * 100)}%", _boldStyle, GUILayout.Width(135f));
            float newMu = GUILayout.HorizontalSlider(muVol, 0f, 1f);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            bool newMuted = GUILayout.Toggle(muted, " Mute All");
            bool newMuOn = GUILayout.Toggle(muOn, " Arena Synth Music");
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("TEST HITSOUND", GUILayout.Width(120f), GUILayout.Height(22f)))
                ProceduralRetroAudio.PlayHitScaled(75, true);
            GUILayout.EndHorizontal();

            if (Mathf.Abs(newM - mVol) > 0.005f || Mathf.Abs(newS - sVol) > 0.005f ||
                Mathf.Abs(newH - hVol) > 0.005f || Mathf.Abs(newW - wVol) > 0.005f ||
                Mathf.Abs(newMu - muVol) > 0.005f || newMuOn != muOn || newMuted != muted)
            {
                ProceduralRetroAudio.SetVolumes(newM, newS, newH, newW, newMu, newMuOn, newMuted);
            }

            GUILayout.Space(8);
            GUILayout.Label("VOICE CHAT (UDP VOIP)", _boldStyle);
            VoipManager voipMgr = VoipManager.Instance;
            bool vOn = VoipManager.VoipEnabled;
            bool vPtt = VoipManager.PushToTalk;
            float vGain = VoipManager.MicGain;
            float vVol = VoipManager.VoiceVolume;
            float vThresh = VoipManager.VoiceThreshold;
            int vMicIdx = VoipManager.SelectedMicIdx;

            GUILayout.BeginHorizontal();
            bool newVOn = GUILayout.Toggle(vOn, " Enable VOIP");
            string pttKeyLabel = KeybindsConfig.ShortLabel(GameBindAction.PushToTalkVoip);
            bool newVPtt = GUILayout.Toggle(vPtt, $" Push-To-Talk [{pttKeyLabel}] (Uncheck = Open Mic)");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            string micTitle = "Mic Device: NONE";
            int newVMic = vMicIdx;
#if !UNITY_WEBGL
            string[] devs = Microphone.devices;
            if (devs != null && devs.Length > 0)
            {
                int safeIdx = Mathf.Clamp(vMicIdx, 0, devs.Length - 1);
                string devShort = devs[safeIdx].Length > 26 ? devs[safeIdx].Substring(0, 26) + "..." : devs[safeIdx];
                micTitle = $"Mic ({safeIdx + 1}/{devs.Length}): {devShort}";
            }
#endif
            if (GUILayout.Button(micTitle, GUILayout.Height(24f)))
            {
#if !UNITY_WEBGL
                if (devs != null && devs.Length > 0)
                    newVMic = (vMicIdx + 1) % devs.Length;
#endif
            }
            if (voipMgr != null)
                voipMgr.LoopbackTest = GUILayout.Toggle(voipMgr.LoopbackTest, " Test Mic Loopback", GUILayout.Width(155f));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"VOIP Output: {Mathf.RoundToInt(vVol * 100)}%", _boldStyle, GUILayout.Width(135f));
            float newVVol = GUILayout.HorizontalSlider(vVol, 0f, 1.5f);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Mic Gain: {Mathf.RoundToInt(vGain * 100)}%", _boldStyle, GUILayout.Width(135f));
            float newVGain = GUILayout.HorizontalSlider(vGain, 0.3f, 3.0f);
            GUILayout.EndHorizontal();

            if (!newVPtt)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Open-Mic Gate: {vThresh:0.000}", _boldStyle, GUILayout.Width(135f));
                vThresh = GUILayout.HorizontalSlider(vThresh, 0.002f, 0.06f);
                GUILayout.EndHorizontal();
            }

            if (voipMgr != null && voipMgr.HasMicrophone)
            {
                Rect meter = GUILayoutUtility.GetRect(contentWidth, 10f);
                DrawRect(meter, new Color(0.12f, 0.14f, 0.18f));
                DrawRect(new Rect(meter.x, meter.y, meter.width * voipMgr.LocalMicLevel, meter.height),
                    voipMgr.IsLocalTransmitting ? new Color(0.28f, 1f, 0.56f) : new Color(0.22f, 0.85f, 1f));
            }

            if (newVOn != vOn || newVPtt != vPtt || Mathf.Abs(newVGain - vGain) > 0.01f ||
                Mathf.Abs(newVVol - vVol) > 0.01f || Mathf.Abs(vThresh - VoipManager.VoiceThreshold) > 0.0005f || newVMic != vMicIdx)
            {
                VoipManager.SaveSettings(newVOn, newVPtt, newVGain, newVVol, vThresh, newVMic);
            }

            GUILayout.Space(8);
            GUILayout.Label("CONTROLS & CAMERA", _boldStyle);
            if (_localMove != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Mouse Sens: {_sensSetting:0.0}", _boldStyle, GUILayout.Width(135f));
                float newSens = GUILayout.HorizontalSlider(_sensSetting, 0.3f, 8.0f);
                if (Mathf.Abs(newSens - _sensSetting) > 0.01f)
                {
                    _sensSetting = newSens;
                    _localMove.mouseSensitivity = _sensSetting;
                    PlayerPrefs.SetFloat("LowFi_Sens", _sensSetting);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Field of View: {Mathf.RoundToInt(_fovSetting)}", _boldStyle, GUILayout.Width(135f));
                float newFov = GUILayout.HorizontalSlider(_fovSetting, 80f, 120f);
                if (Mathf.Abs(newFov - _fovSetting) > 0.25f)
                {
                    _fovSetting = newFov;
                    _localMove.baseFov = _fovSetting;
                    PlayerPrefs.SetFloat("LowFi_FOV", _fovSetting);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                bool newBhop = GUILayout.Toggle(_autoBhopSetting, " Auto-Bhop (Hold Space)");
                if (newBhop != _autoBhopSetting)
                {
                    _autoBhopSetting = newBhop;
                    _localMove.autoBhop = newBhop;
                    PlayerPrefs.SetInt("LowFi_Bhop", newBhop ? 1 : 0);
                }
                bool newInv = GUILayout.Toggle(_invertYSetting, " Invert Mouse Y");
                if (newInv != _invertYSetting)
                {
                    _invertYSetting = newInv;
                    _localMove.invertY = newInv;
                    PlayerPrefs.SetInt("LowFi_InvertY", newInv ? 1 : 0);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                bool newTilt = GUILayout.Toggle(_strafeTiltSetting, " Camera Strafe Tilt");
                if (newTilt != _strafeTiltSetting)
                {
                    _strafeTiltSetting = newTilt;
                    _localMove.strafeTiltEnabled = newTilt;
                    PlayerPrefs.SetInt("LowFi_Tilt", newTilt ? 1 : 0);
                }
                if (_localWeapons != null)
                {
                    bool newAds = GUILayout.Toggle(_toggleAdsSetting, " Toggle ADS (RMB)");
                    if (newAds != _toggleAdsSetting)
                    {
                        _toggleAdsSetting = newAds;
                        _localWeapons.toggleAds = newAds;
                        PlayerPrefs.SetInt("LowFi_ToggleAds", newAds ? 1 : 0);
                    }
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            GUILayout.Label("DISPLAY & GRAPHICS", _boldStyle);
            if (_lowFiCam != null)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button($"Low-Fi Res: {_resPresetSetting}", GUILayout.Height(26f)))
                {
                    _resPresetSetting = (LowFiPreset)(((int)_resPresetSetting + 1) % 4);
                    _lowFiCam.preset = _resPresetSetting;
                    SyncMenuCameraSettings();
                    PlayerPrefs.SetInt("LowFi_Res", (int)_resPresetSetting);
                }
                GUILayout.Label($"Dither: {_ditherSetting:0.00}", _boldStyle, GUILayout.Width(105f));
                float newDither = GUILayout.HorizontalSlider(_ditherSetting, 0f, 1f);
                if (Mathf.Abs(newDither - _ditherSetting) > 0.01f)
                {
                    _ditherSetting = newDither;
                    _lowFiCam.ditherStrength = _ditherSetting;
                    SyncMenuCameraSettings();
                    PlayerPrefs.SetFloat("LowFi_Dither", _ditherSetting);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Color Steps: {Mathf.RoundToInt(_colorStepsSetting)}", _boldStyle, GUILayout.Width(135f));
                float newSteps = GUILayout.HorizontalSlider(_colorStepsSetting, 8f, 64f);
                if (Mathf.Abs(newSteps - _colorStepsSetting) > 0.5f)
                {
                    _colorStepsSetting = newSteps;
                    _lowFiCam.colorSteps = _colorStepsSetting;
                    SyncMenuCameraSettings();
                    PlayerPrefs.SetFloat("LowFi_ColorSteps", _colorStepsSetting);
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Screen.fullScreen ? "Window: FULLSCREEN" : "Window: WINDOWED", GUILayout.Height(24f)))
                Screen.fullScreen = !Screen.fullScreen;
            string capTxt = _fpsCap <= 0 ? "FPS Cap: UNLIM" : $"FPS Cap: {_fpsCap}";
            if (GUILayout.Button(capTxt, GUILayout.Width(120f), GUILayout.Height(24f)))
            {
                _fpsCap = _fpsCap == 60 ? 120 : (_fpsCap == 120 ? 144 : (_fpsCap == 144 ? 0 : 60));
                PlayerPrefs.SetInt("LowFi_FpsCap", _fpsCap);
                ApplyGraphicsSettings();
            }
            bool newVsync = GUILayout.Toggle(_vsyncSetting, " VSync", GUILayout.Width(68f));
            if (newVsync != _vsyncSetting)
            {
                _vsyncSetting = newVsync;
                PlayerPrefs.SetInt("LowFi_VSync", _vsyncSetting ? 1 : 0);
                ApplyGraphicsSettings();
            }
            bool newFps = GUILayout.Toggle(_showFpsCounter, " FPS", GUILayout.Width(55f));
            if (newFps != _showFpsCounter)
            {
                _showFpsCounter = newFps;
                PlayerPrefs.SetInt("LowFi_ShowFps", _showFpsCounter ? 1 : 0);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            bool newTrainer = GUILayout.Toggle(_movementTrainerEnabled, " Strafe/UPS Trainer HUD");
            if (newTrainer != _movementTrainerEnabled)
            {
                _movementTrainerEnabled = newTrainer;
                PlayerPrefs.SetInt("LowFi_TrainerHud", _movementTrainerEnabled ? 1 : 0);
            }
            bool newKc = GUILayout.Toggle(_killcamEnabled, " Round-End Killcam Replay");
            if (newKc != _killcamEnabled)
            {
                _killcamEnabled = newKc;
                PlayerPrefs.SetInt("LowFi_Killcam", _killcamEnabled ? 1 : 0);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"Crosshair: {_crosshairStyle}", GUILayout.Height(26f)))
            {
                _crosshairStyle = (CrosshairStyle)(((int)_crosshairStyle + 1) % 4);
                PlayerPrefs.SetInt("LowFi_XStyle", (int)_crosshairStyle);
            }
            if (GUILayout.Button("Cycle Color", GUILayout.Width(105f), GUILayout.Height(26f)))
            {
                _crosshairColorIdx = (_crosshairColorIdx + 1) % CrosshairColors.Length;
                PlayerPrefs.SetInt("LowFi_XCol", _crosshairColorIdx);
            }
            if (GUILayout.Button($"Viewmodel: {_vmHand}", GUILayout.Width(135f), GUILayout.Height(26f)))
            {
                _vmHand = (ViewmodelHand)(((int)_vmHand + 1) % 3);
                PlayerPrefs.SetInt("LowFi_VMHand", (int)_vmHand);
                if (_localWeapons != null && _localWeapons.viewmodel != null)
                    _localWeapons.viewmodel.handPlacement = _vmHand;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Crosshair Size: {Mathf.RoundToInt(_crosshairSize)}", _boldStyle, GUILayout.Width(135f));
            float newSize = GUILayout.HorizontalSlider(_crosshairSize, 2f, 12f);
            if (Mathf.Abs(newSize - _crosshairSize) > 0.1f)
            {
                _crosshairSize = newSize;
                PlayerPrefs.SetFloat("LowFi_XSize", _crosshairSize);
            }
            GUILayout.EndHorizontal();

            // Live miniature crosshair preview strip
            Rect previewBox = GUILayoutUtility.GetRect(contentWidth, 42f);
            DrawPanel(previewBox, new Color(0.03f, 0.04f, 0.06f, 0.9f), new Color(0.20f, 0.28f, 0.38f));
            DrawCrosshairGraphic(previewBox.x + previewBox.width * 0.5f, previewBox.y + previewBox.height * 0.5f, 0f);

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            _boldStyle.fontSize = 11;
            _boldStyle.normal.textColor = new Color(0.72f, 0.80f, 0.90f);
            GUILayout.Label("1/2 Guns | 3/V Melee | Shift Grapple | X Dash | Y/Enter Chat | Z VOIP | F1-F4 Taunt", _boldStyle);
            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;
            if (GUILayout.Button("RESET DEFAULTS", GUILayout.Width(125f), GUILayout.Height(22f)))
                ResetSettingsToDefaults();
            GUILayout.EndHorizontal();
        }

        private void ApplyGraphicsSettings()
        {
            QualitySettings.vSyncCount = _vsyncSetting ? 1 : 0;
            Application.targetFrameRate = _vsyncSetting ? -1 : (_fpsCap > 0 ? _fpsCap : -1);
        }

        private void ResetSettingsToDefaults()
        {
            ProceduralRetroAudio.SetVolumes(0.85f, 0.80f, 0.90f, 0.70f, 0.35f, true, false);
            _movementTrainerEnabled = true;
            _killcamEnabled = true;
            PlayerPrefs.SetInt("LowFi_TrainerHud", 1);
            PlayerPrefs.SetInt("LowFi_Killcam", 1);
            _sensSetting = 2.2f;
            _fovSetting = 98f;
            _autoBhopSetting = true;
            _invertYSetting = false;
            _strafeTiltSetting = true;
            _toggleAdsSetting = false;
            _resPresetSetting = LowFiPreset.Sharp_540p;
            _ditherSetting = 0.18f;
            _colorStepsSetting = 40f;
            _fpsCap = 144;
            _vsyncSetting = false;
            _showFpsCounter = true;
            _crosshairStyle = CrosshairStyle.Cross;
            _crosshairColorIdx = 0;
            _crosshairSize = 5f;
            _vmHand = ViewmodelHand.Right;

            PlayerPrefs.SetFloat("LowFi_Sens", _sensSetting);
            PlayerPrefs.SetFloat("LowFi_FOV", _fovSetting);
            PlayerPrefs.SetInt("LowFi_Bhop", 1);
            PlayerPrefs.SetInt("LowFi_InvertY", 0);
            PlayerPrefs.SetInt("LowFi_Tilt", 1);
            PlayerPrefs.SetInt("LowFi_ToggleAds", 0);
            PlayerPrefs.SetInt("LowFi_Res", (int)_resPresetSetting);
            PlayerPrefs.SetFloat("LowFi_Dither", _ditherSetting);
            PlayerPrefs.SetFloat("LowFi_ColorSteps", _colorStepsSetting);
            PlayerPrefs.SetInt("LowFi_FpsCap", _fpsCap);
            PlayerPrefs.SetInt("LowFi_VSync", 0);
            PlayerPrefs.SetInt("LowFi_ShowFps", 1);
            PlayerPrefs.SetInt("LowFi_XStyle", 0);
            PlayerPrefs.SetInt("LowFi_XCol", 0);
            PlayerPrefs.SetFloat("LowFi_XSize", _crosshairSize);
            PlayerPrefs.SetInt("LowFi_VMHand", 0);

            if (_localMove != null)
            {
                _localMove.mouseSensitivity = _sensSetting;
                _localMove.baseFov = _fovSetting;
                _localMove.autoBhop = _autoBhopSetting;
                _localMove.invertY = _invertYSetting;
                _localMove.strafeTiltEnabled = _strafeTiltSetting;
            }
            if (_localWeapons != null)
            {
                _localWeapons.toggleAds = _toggleAdsSetting;
                if (_localWeapons.viewmodel != null)
                    _localWeapons.viewmodel.handPlacement = _vmHand;
            }
            if (_lowFiCam != null)
            {
                _lowFiCam.preset = _resPresetSetting;
                _lowFiCam.ditherStrength = _ditherSetting;
                _lowFiCam.colorSteps = _colorStepsSetting;
            }
            SyncMenuCameraSettings();
            ApplyGraphicsSettings();
        }

        private void DrawMenuShowcaseBar(float w, float h, bool uiHidden)
        {
            ArenaMapId shownId = mapBuilder != null ? mapBuilder.currentMap : _showcaseMap;
            int idx = Mathf.Clamp((int)shownId, 0, ArenaMapBuilder.AllMaps.Length - 1);
            ArenaMapInfo info = ArenaMapBuilder.AllMaps[idx];

            float barW = Mathf.Min(_hasActiveMatch ? 340f : 520f, uiHidden ? (w - 28f) : Mathf.Max(310f, w - 262f));
            Rect bar = new Rect(w - barW - 14f, h - 46f, barW, 34f);
            DrawPanel(bar, new Color(0.05f, 0.07f, 0.12f, 0.86f), new Color(0.24f, 0.42f, 0.56f), new Color(0.20f, 0.90f, 1f));

            GUILayout.BeginArea(new Rect(bar.x + 8f, bar.y + 4f, bar.width - 16f, bar.height - 6f));
            GUILayout.BeginHorizontal();

            _boldStyle.fontSize = 11;
            _boldStyle.normal.textColor = new Color(0.45f, 0.95f, 1f);
            string tag = _hasActiveMatch ? $"PAUSED: {info.name}" : $"PANNING: {info.name} ({idx + 1}/{ArenaMapBuilder.AllMaps.Length})";
            GUILayout.Label(tag, _boldStyle);
            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;

            GUILayout.FlexibleSpace();
            Color prev = GUI.backgroundColor;

            if (!_hasActiveMatch)
            {
                GUI.backgroundColor = new Color(0.32f, 0.42f, 0.56f);
                if (GUILayout.Button("<", GUILayout.Width(28f), GUILayout.Height(24f)))
                    StepMenuShowcaseMap(-1);
                if (GUILayout.Button(">", GUILayout.Width(28f), GUILayout.Height(24f)))
                    StepMenuShowcaseMap(1);

                GUI.backgroundColor = _menuAutoCycleMaps ? new Color(0.24f, 0.88f, 0.62f) : new Color(0.44f, 0.48f, 0.56f);
                if (GUILayout.Button(_menuAutoCycleMaps ? "TOUR: ON" : "TOUR: OFF", GUILayout.Width(82f), GUILayout.Height(24f)))
                    _menuAutoCycleMaps = !_menuAutoCycleMaps;

                if (shownId != selectedMap)
                {
                    GUI.backgroundColor = new Color(0.95f, 0.72f, 0.22f);
                    if (GUILayout.Button("PLAY THIS", GUILayout.Width(76f), GUILayout.Height(24f)))
                        SelectMap(shownId);
                }
            }

            GUI.backgroundColor = uiHidden ? new Color(0.24f, 0.90f, 1f) : new Color(0.36f, 0.44f, 0.54f);
            if (GUILayout.Button(uiHidden ? "SHOW MENU" : "HIDE UI", GUILayout.Width(84f), GUILayout.Height(24f)))
                _menuHideCard = !_menuHideCard;

            GUI.backgroundColor = prev;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawMenuKeybindsTab()
        {
            Color prev = GUI.backgroundColor;
            GUILayout.BeginHorizontal();
            GUILayout.Label("CUSTOM KEYBINDS (KEYBOARD & MOUSE)", _boldStyle);
            GUILayout.FlexibleSpace();
            GUI.backgroundColor = new Color(0.85f, 0.36f, 0.28f);
            if (GUILayout.Button("RESET DEFAULT BINDS", GUILayout.Width(165f), GUILayout.Height(24f)))
            {
                _listeningBind = null;
                KeybindsConfig.ResetAllDefaults();
            }
            GUI.backgroundColor = prev;
            GUILayout.EndHorizontal();

            _boldStyle.fontSize = 11;
            _boldStyle.normal.textColor = _listeningBind.HasValue
                ? new Color(1f, 0.88f, 0.25f)
                : new Color(0.68f, 0.80f, 0.92f);
            GUILayout.Label(_listeningBind.HasValue
                ? $"▸ PRESS ANY KEY OR MOUSE BUTTON FOR '{_listeningBind.Value}' (PRESS [ESC] TO CANCEL)"
                : "Click any key button to rebind. Hover-less scrollWheel quick-swap remains active.", _boldStyle);
            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;
            GUILayout.Space(4);

            string currentCategory = "";
            for (int i = 0; i < KeybindsConfig.All.Length; i++)
            {
                KeybindInfo info = KeybindsConfig.All[i];
                if (info.category != currentCategory)
                {
                    currentCategory = info.category;
                    GUILayout.Space(6);
                    _boldStyle.fontSize = 12;
                    _boldStyle.normal.textColor = new Color(0.32f, 0.92f, 1f);
                    GUILayout.Label(currentCategory, _boldStyle);
                    _boldStyle.fontSize = 14;
                    _boldStyle.normal.textColor = Color.white;
                }

                bool waiting = _listeningBind.HasValue && _listeningBind.Value == info.action;
                GUILayout.BeginHorizontal();
                _boldStyle.fontSize = 12;
                GUILayout.Label(info.label, _boldStyle, GUILayout.Width(240f));
                _boldStyle.fontSize = 14;

                GUI.backgroundColor = waiting
                    ? new Color(1f, 0.84f, 0.20f)
                    : new Color(0.32f, 0.42f, 0.56f);
                string btnText = waiting ? "PRESS KEY..." : KeybindsConfig.ShortLabel(info.action);
                if (GUILayout.Button(btnText, GUILayout.Width(160f), GUILayout.Height(24f)))
                {
                    _listeningBind = info.action;
                    _listenStartFrame = Time.frameCount;
                }

                GUI.backgroundColor = new Color(0.24f, 0.28f, 0.36f);
                if (GUILayout.Button("DEFAULT", GUILayout.Width(76f), GUILayout.Height(24f)))
                {
                    if (waiting) _listeningBind = null;
                    KeybindsConfig.SetBind(info.action, info.defaultKey);
                }
                GUI.backgroundColor = prev;
                GUILayout.EndHorizontal();
            }
        }

        private void DrawCopyUuidButton(string uuid, string tag, float width, string label)
        {
            if (string.IsNullOrEmpty(uuid)) return;
            Color prevBg = GUI.backgroundColor;
            bool recentlyCopied = Time.unscaledTime < _uuidCopiedUntil && _uuidCopiedTag == tag;
            GUI.backgroundColor = recentlyCopied ? new Color(0.26f, 0.86f, 0.48f) : new Color(0.24f, 0.56f, 0.78f);
            if (GUILayout.Button(recentlyCopied ? "COPIED!" : label, GUILayout.Width(width), GUILayout.Height(22f)))
            {
                GUIUtility.systemCopyBuffer = uuid;
                _uuidCopiedUntil = Time.unscaledTime + 1.6f;
                _uuidCopiedTag = tag;
            }
            GUI.backgroundColor = prevBg;
        }

        private void DrawMenuModerationTab()
        {
            if (!BanRegistry.IsAdminAuthorized)
                return;

            Color prev = GUI.backgroundColor;
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = _adminSubTab == 0 ? new Color(1f, 0.78f, 0.24f) : new Color(0.36f, 0.42f, 0.52f);
            if (GUILayout.Button("★ PLAYER EFFECTS", GUILayout.Height(28f)))
                _adminSubTab = 0;
            GUI.backgroundColor = _adminSubTab == 1 ? new Color(0.95f, 0.35f, 0.35f) : new Color(0.36f, 0.42f, 0.52f);
            if (GUILayout.Button("BAN CONSOLE (HWID)", GUILayout.Height(28f)))
                _adminSubTab = 1;
            GUI.backgroundColor = prev;
            GUILayout.EndHorizontal();
            GUILayout.Space(8);

            if (_adminSubTab == 0)
            {
                PlayerEffectsRegistry.DrawOwnerEffectsPanel(_boldStyle, msg => AddKillfeed($"[FX] {msg}"));
                return;
            }

            GUILayout.Label("OWNER MODERATION (HWID BAN CONSOLE)", _boldStyle);
            GUILayout.BeginHorizontal();
            _boldStyle.fontSize = 11;
            _boldStyle.normal.textColor = new Color(0.75f, 0.85f, 0.96f);
            GUILayout.Label($"AUTHORIZED ADMIN UUID: {PlayerIdentity.PlayerUuid}", _boldStyle);
            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;
            DrawCopyUuidButton(PlayerIdentity.PlayerUuid, "ADMIN", 92f, "COPY UUID");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Server Ban Secret:", _boldStyle, GUILayout.Width(138f));
            string editedSecret = GUILayout.PasswordField(BanRegistry.AdminServerSecret, '*', 64, GUILayout.Width(210f));
            if (editedSecret != BanRegistry.AdminServerSecret)
                BanRegistry.AdminServerSecret = editedSecret;
            _boldStyle.fontSize = 11;
            _boldStyle.normal.textColor = string.IsNullOrEmpty(BanRegistry.AdminServerSecret)
                ? new Color(1f, 0.72f, 0.42f)
                : new Color(0.38f, 0.96f, 0.60f);
            GUILayout.Label(string.IsNullOrEmpty(BanRegistry.AdminServerSecret) ? " (UNSET)" : " (SAVED)", _boldStyle);
            _boldStyle.fontSize = 14;
            _boldStyle.normal.textColor = Color.white;
            GUILayout.EndHorizontal();
            GUILayout.Space(8);

            string liveUuid = Net1v1Manager.Instance != null && !string.IsNullOrEmpty(Net1v1Manager.Instance.RemoteUuid)
                ? Net1v1Manager.Instance.RemoteUuid
                : _lastSeenRemoteUuid;
            string liveName = Net1v1Manager.Instance != null && !string.IsNullOrEmpty(Net1v1Manager.Instance.RemoteUuid)
                ? Net1v1Manager.Instance.RemoteCallsign
                : _lastSeenRemoteCallsign;

            GUILayout.Label("ACTIVE / LAST OPPONENT", _boldStyle);
            if (!string.IsNullOrEmpty(liveUuid))
            {
                GUILayout.BeginHorizontal();
                _boldStyle.fontSize = 12;
                _boldStyle.normal.textColor = new Color(1f, 0.78f, 0.45f);
                GUILayout.Label($"{liveName}  •  UUID: {liveUuid}", _boldStyle);
                _boldStyle.fontSize = 14;
                _boldStyle.normal.textColor = Color.white;
                DrawCopyUuidButton(liveUuid, "OPPONENT", 92f, "COPY UUID");
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label("Reason:", _boldStyle, GUILayout.Width(60f));
                _banReasonInput = GUILayout.TextField(_banReasonInput, 32, GUILayout.Width(180f));
                GUI.backgroundColor = new Color(0.95f, 0.25f, 0.28f);
                if (GUILayout.Button("BAN CHEATER (HWID)", GUILayout.Height(28f)))
                {
                    if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.AdminBanPlayer(liveUuid, liveName, _banReasonInput, _matchmakerHost))
                    {
                        _lastSeenRemoteUuid = "";
                        AddKillfeed($"[ADMIN] BANNED {liveName}");
                    }
                }
                GUI.backgroundColor = prev;
                GUILayout.EndHorizontal();
            }
            else
            {
                _boldStyle.fontSize = 12;
                _boldStyle.normal.textColor = new Color(0.60f, 0.66f, 0.76f);
                GUILayout.Label("No remote opponent UUID recorded yet in this session.", _boldStyle);
                _boldStyle.fontSize = 14;
                _boldStyle.normal.textColor = Color.white;
            }

            GUILayout.Space(10);
            GUILayout.Label("MANUAL UUID BAN", _boldStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Target UUID:", _boldStyle, GUILayout.Width(95f));
            _manualBanUuid = GUILayout.TextField(_manualBanUuid, 40, GUILayout.Width(240f));
            GUI.backgroundColor = new Color(0.95f, 0.28f, 0.30f);
            if (GUILayout.Button("BAN UUID", GUILayout.Height(24f)))
            {
                if (!string.IsNullOrWhiteSpace(_manualBanUuid))
                {
                    Net1v1Manager.Instance?.AdminBanPlayer(_manualBanUuid, "MANUAL", _banReasonInput, _matchmakerHost);
                    _manualBanUuid = "";
                }
            }
            GUI.backgroundColor = prev;
            GUILayout.EndHorizontal();

            GUILayout.Space(12);
            var bans = BanRegistry.Entries;
            GUILayout.Label($"BANNED HARDWARE UUIDS ({bans.Count})", _boldStyle);
            if (bans.Count == 0)
            {
                _boldStyle.fontSize = 12;
                _boldStyle.normal.textColor = new Color(0.60f, 0.66f, 0.76f);
                GUILayout.Label("Ban list is empty.", _boldStyle);
                _boldStyle.fontSize = 14;
                _boldStyle.normal.textColor = Color.white;
            }
            else
            {
                for (int i = 0; i < bans.Count; i++)
                {
                    BannedPlayerEntry entry = bans[i];
                    GUILayout.BeginHorizontal();
                    _boldStyle.fontSize = 11;
                    _boldStyle.normal.textColor = new Color(1f, 0.62f, 0.62f);
                    GUILayout.Label($"{entry.callsign} [{entry.uuid}] • {entry.reason}", _boldStyle);
                    _boldStyle.fontSize = 14;
                    _boldStyle.normal.textColor = Color.white;
                    GUI.backgroundColor = new Color(0.32f, 0.78f, 0.55f);
                    if (GUILayout.Button("UNBAN", GUILayout.Width(72f), GUILayout.Height(22f)))
                        Net1v1Manager.Instance?.AdminUnbanPlayer(entry.uuid, _matchmakerHost);
                    DrawCopyUuidButton(entry.uuid, $"BAN_{i}", 66f, "COPY");
                    GUI.backgroundColor = prev;
                    GUILayout.EndHorizontal();
                }
            }
        }

        private void DrawCrosshairGraphic(float cx, float cy, float adsFactor)
        {
            Color xColor = CrosshairColors[Mathf.Clamp(_crosshairColorIdx, 0, CrosshairColors.Length - 1)];
            float gap = Mathf.Lerp(_crosshairSize * 0.7f, 1.5f, adsFactor);
            float arm = Mathf.Max(3f, _crosshairSize);

            if (_crosshairStyle == CrosshairStyle.Cross)
            {
                DrawRect(new Rect(cx - gap - arm, cy - 1f, arm, 2f), xColor);
                DrawRect(new Rect(cx + gap, cy - 1f, arm, 2f), xColor);
                DrawRect(new Rect(cx - 1f, cy - gap - arm, 2f, arm), xColor);
                DrawRect(new Rect(cx - 1f, cy + gap, 2f, arm), xColor);
                DrawRect(new Rect(cx - 1f, cy - 1f, 2f, 2f), Color.white);
            }
            else if (_crosshairStyle == CrosshairStyle.Dot)
            {
                float d = Mathf.Max(3f, _crosshairSize * 0.8f);
                DrawRect(new Rect(cx - d * 0.5f, cy - d * 0.5f, d, d), xColor);
            }
            else if (_crosshairStyle == CrosshairStyle.Circle)
            {
                float r = _crosshairSize + 2f;
                DrawRect(new Rect(cx - r, cy - r, r * 2f, 1.5f), xColor);
                DrawRect(new Rect(cx - r, cy + r, r * 2f, 1.5f), xColor);
                DrawRect(new Rect(cx - r, cy - r, 1.5f, r * 2f), xColor);
                DrawRect(new Rect(cx + r, cy - r, 1.5f, r * 2f), xColor);
                DrawRect(new Rect(cx - 1f, cy - 1f, 2f, 2f), Color.white);
            }
            else
            {
                DrawRect(new Rect(cx - gap - arm, cy + 2f, arm, 2f), xColor);
                DrawRect(new Rect(cx + gap, cy + 2f, arm, 2f), xColor);
                DrawRect(new Rect(cx - 1f, cy - 1f, 2f, 2f), Color.white);
            }
        }

        private void DrawMatchmakingQueuePanel()
        {
            Net1v1Manager net = Net1v1Manager.Instance;
            int dots = Mathf.FloorToInt(Time.realtimeSinceStartup * 2.5f) % 4;
            string dotStr = new string('.', dots);

            GUILayout.Space(50);
            _centerStyle.fontSize = 20;
            _centerStyle.normal.textColor = new Color(0.35f, 1f, 0.72f);
            GUILayout.Label($"SEARCHING FOR RANDOM PLAYER{dotStr}", _centerStyle);
            GUILayout.Space(12);

            float elapsed = net != null ? net.SearchElapsed : 0f;
            int mins = Mathf.FloorToInt(elapsed / 60f);
            int secs = Mathf.FloorToInt(elapsed % 60f);
            _centerStyle.fontSize = 28;
            _centerStyle.normal.textColor = Color.white;
            GUILayout.Label($"{mins:0}:{secs:00}", _centerStyle);

            GUILayout.Space(12);
            _centerStyle.fontSize = 12;
            _centerStyle.normal.textColor = new Color(0.75f, 0.84f, 0.94f);
            GUILayout.Label($"Scanning LAN/Localhost & Matchmaker ({_matchmakerHost}:7778)", _centerStyle);
            GUILayout.Label("Waiting for another player clicking FIGHT RANDOM...", _centerStyle);
            _centerStyle.fontSize = 16;
            _centerStyle.normal.textColor = Color.white;

            GUILayout.Space(30);
            if (GUILayout.Button("DUEL BOT INSTEAD", GUILayout.Height(36)))
            {
                net?.StopNetwork();
                StartMatch(MatchMode.Bot1v1);
            }
            GUILayout.Space(8);
            if (GUILayout.Button("CANCEL SEARCH", GUILayout.Height(32)))
            {
                net?.StopNetwork();
            }
        }

        private void DrawRailgunScope(float cx, float cy, float w, float h)
        {
            float scopeSize = Mathf.Min(w, h) * 0.90f;
            float left = cx - scopeSize * 0.5f;
            float right = cx + scopeSize * 0.5f;
            float top = cy - scopeSize * 0.5f;
            float bottom = cy + scopeSize * 0.5f;

            Color frameCol = new Color(4f / 255f, 6f / 255f, 10f / 255f, 250f / 255f);
            if (left > 0f) DrawRect(new Rect(0f, 0f, left, h), frameCol);
            if (right < w) DrawRect(new Rect(right, 0f, w - right, h), frameCol);
            if (top > 0f) DrawRect(new Rect(left, 0f, scopeSize, top), frameCol);
            if (bottom < h) DrawRect(new Rect(left, bottom, scopeSize, h - bottom), frameCol);

            if (_scopeMaskTex != null)
                GUI.DrawTexture(new Rect(left, top, scopeSize, scopeSize), _scopeMaskTex);

            Color lineCol = new Color(0.15f, 0.92f, 1f, 0.78f);
            float halfSpan = scopeSize * 0.42f;
            float centerGap = 7f;

            // Precision hairlines
            DrawRect(new Rect(cx - halfSpan, cy - 0.5f, halfSpan - centerGap, 1f), lineCol);
            DrawRect(new Rect(cx + centerGap, cy - 0.5f, halfSpan - centerGap, 1f), lineCol);
            DrawRect(new Rect(cx - 0.5f, cy - halfSpan, 1f, halfSpan - centerGap), lineCol);
            DrawRect(new Rect(cx - 0.5f, cy + centerGap, 1f, halfSpan - centerGap), lineCol);

            // Rangefinder mil-dots
            for (int step = 1; step <= 3; step++)
            {
                float offset = step * 34f;
                float tickLen = step == 2 ? 7f : 4f;
                DrawRect(new Rect(cx - offset, cy - tickLen * 0.5f, 1f, tickLen), lineCol);
                DrawRect(new Rect(cx + offset, cy - tickLen * 0.5f, 1f, tickLen), lineCol);
                DrawRect(new Rect(cx - tickLen * 0.5f, cy + offset, tickLen, 1f), lineCol);
            }

            // Sharp center dot
            DrawRect(new Rect(cx - 1f, cy - 1f, 2f, 2f), Color.white);

            // Rail charge bar & zoom readout inside lower scope
            float charge = _localWeapons != null ? _localWeapons.CooldownNormalized : 1f;
            bool ready = charge >= 0.99f;
            float barW = 120f;
            Rect barBg = new Rect(cx - barW * 0.5f, cy + scopeSize * 0.28f, barW, 6f);
            DrawRect(barBg, new Color(0.06f, 0.10f, 0.14f, 0.85f));
            DrawRect(new Rect(barBg.x, barBg.y, barW * charge, barBg.height),
                ready ? new Color(0.2f, 0.95f, 1f, 0.95f) : new Color(1f, 0.55f, 0.15f, 0.9f));

            _centerStyle.fontSize = 11;
            _centerStyle.normal.textColor = ready ? new Color(0.35f, 1f, 1f) : new Color(1f, 0.72f, 0.35f);
            GUI.Label(new Rect(cx - 90f, barBg.y + 8f, 180f, 18f),
                ready ? "2.9x SCOPE  •  RAIL READY" : "2.9x SCOPE  •  CHARGING", _centerStyle);
            _centerStyle.fontSize = 16;
            _centerStyle.normal.textColor = Color.white;
        }

        private void DrawScoreboard()
        {
            float w = Screen.width;
            float h = Screen.height;
            Rect sbRect = new Rect(w * 0.5f - 240f, h * 0.5f - 105f, 480f, 210f);
            DrawPanel(sbRect, new Color(0.05f, 0.06f, 0.10f, 0.93f), new Color(0.24f, 0.36f, 0.52f), new Color(0.18f, 0.88f, 1f));
            GUI.Label(new Rect(sbRect.x, sbRect.y + 12f, sbRect.width, 28f), $"SCOREBOARD  •  {activeGameMode.ToString().ToUpper()}", _centerStyle);

            bool localOwner = BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid);
            bool localQueen = !localOwner && BanRegistry.IsVipQueenHwid(PlayerIdentity.PlayerUuid);
            bool localVipFx = !localOwner && !localQueen && (LocalEffectiveEffectsMask & PlayerEffectFlags.VipTag) != 0;
            string localRank = ProgressionRegistry.GetRankTier(ProgressionRegistry.Elo);
            string localLabel = localOwner
                ? $"★ [DEV] {_callsign} [{localRank} {ProgressionRegistry.Elo}] [{PlayerIdentity.ShortUuid}]"
                : (localQueen
                    ? $"♥ [VIP] {_callsign} [{localRank} {ProgressionRegistry.Elo}] [{PlayerIdentity.ShortUuid}]"
                    : (localVipFx
                        ? $"✦ [VIP] {_callsign} [{localRank} {ProgressionRegistry.Elo}] [{PlayerIdentity.ShortUuid}]"
                        : $"{_callsign} [{localRank} {ProgressionRegistry.Elo}] [{PlayerIdentity.ShortUuid}]"));
            Rect row1 = new Rect(sbRect.x + 20f, sbRect.y + 54f, sbRect.width - 40f, 44f);
            DrawPanel(row1,
                localOwner
                    ? new Color(0.10f, 0.16f, 0.12f, 0.90f)
                    : (localQueen ? new Color(0.18f, 0.08f, 0.14f, 0.90f) : new Color(0.08f, 0.14f, 0.16f, 0.85f)),
                localOwner
                    ? new Color(1f, 0.85f, 0.25f)
                    : (localQueen ? new Color(1f, 0.45f, 0.78f) : (localVipFx ? new Color(0.32f, 0.94f, 1f) : new Color(0.22f, 0.72f, 0.85f))));
            _boldStyle.normal.textColor = localOwner
                ? new Color(1f, 0.90f, 0.42f)
                : (localQueen ? new Color(1f, 0.68f, 0.88f) : (localVipFx ? new Color(0.45f, 0.96f, 1f) : Color.white));
            GUI.Label(new Rect(row1.x + 12f, row1.y + 10f, row1.width - 24f, 26f),
                autoRotateMaps && activeGameMode != ArenaGameMode.Instagib && activeGameMode != ArenaGameMode.GunGame
                    ? $"{localLabel}:  {_localScore} Rounds   |   {_localMapWins} Map Wins"
                    : $"{localLabel}:  {_localScore} Score", _boldStyle);

            string oppName = _opponentHealth?.playerName ?? "OPP";
            bool remoteOwner = (mode == MatchMode.OnlineHost || mode == MatchMode.OnlineJoin) &&
                               Net1v1Manager.Instance != null &&
                               BanRegistry.IsOwnerHwid(Net1v1Manager.Instance.RemoteUuid);
            bool remoteQueen = !remoteOwner &&
                               (mode == MatchMode.OnlineHost || mode == MatchMode.OnlineJoin) &&
                               Net1v1Manager.Instance != null &&
                               BanRegistry.IsVipQueenHwid(Net1v1Manager.Instance.RemoteUuid);
            bool remoteVipFx = !remoteOwner && !remoteQueen && (GetCurrentOpponentGrantedEffects() & PlayerEffectFlags.VipTag) != 0;
            string oppIdTag = (mode == MatchMode.OnlineHost || mode == MatchMode.OnlineJoin) && Net1v1Manager.Instance != null
                ? (remoteOwner
                    ? $" [★ DEV {Net1v1Manager.Instance.RemoteElo}] [{Net1v1Manager.Instance.RemoteShortUuid}]"
                    : (remoteQueen
                        ? $" [♥ VIP {Net1v1Manager.Instance.RemoteElo}] [{Net1v1Manager.Instance.RemoteShortUuid}]"
                        : (remoteVipFx
                            ? $" [✦ VIP {Net1v1Manager.Instance.RemoteElo}] [{Net1v1Manager.Instance.RemoteShortUuid}]"
                            : $" [{ProgressionRegistry.GetRankTier(Net1v1Manager.Instance.RemoteElo)} {Net1v1Manager.Instance.RemoteElo}] [{Net1v1Manager.Instance.RemoteShortUuid}]")))
                : (remoteVipFx ? " [✦ VIP BOT]" : " [AI-BOT]");
            Rect row2 = new Rect(sbRect.x + 20f, sbRect.y + 108f, sbRect.width - 40f, 44f);
            DrawPanel(row2,
                remoteOwner
                    ? new Color(0.12f, 0.15f, 0.10f, 0.90f)
                    : (remoteQueen ? new Color(0.18f, 0.08f, 0.14f, 0.90f) : new Color(0.14f, 0.08f, 0.09f, 0.85f)),
                remoteOwner
                    ? new Color(1f, 0.85f, 0.25f)
                    : (remoteQueen ? new Color(1f, 0.45f, 0.78f) : new Color(0.75f, 0.25f, 0.28f)));
            _boldStyle.normal.textColor = remoteOwner
                ? new Color(1f, 0.90f, 0.42f)
                : (remoteQueen ? new Color(1f, 0.68f, 0.88f) : Color.white);
            GUI.Label(new Rect(row2.x + 12f, row2.y + 10f, row2.width - 24f, 26f),
                autoRotateMaps && activeGameMode != ArenaGameMode.Instagib && activeGameMode != ArenaGameMode.GunGame
                    ? $"{oppName}{oppIdTag}:  {_opponentScore} Rounds   |   {_oppMapWins} Map Wins"
                    : $"{oppName}{oppIdTag}:  {_opponentScore} Score", _boldStyle);
            _boldStyle.normal.textColor = Color.white;

            _centerStyle.fontSize = 11;
            _centerStyle.normal.textColor = new Color(0.62f, 0.72f, 0.84f);
            string sbFooter = string.IsNullOrEmpty(_nemesisBannerText)
                ? "PRESS [ESC] FOR PAUSE MENU   •   [F1-F4] QUICK TAUNT"
                : $"{_nemesisBannerText}   •   [F1-F4] QUICK TAUNT";
            GUI.Label(new Rect(sbRect.x, sbRect.yMax - 30f, sbRect.width, 20f), sbFooter, _centerStyle);
            _centerStyle.fontSize = 16;
            _centerStyle.normal.textColor = Color.white;
        }

        private void DrawMatchOverOverlay()
        {
            float w = Screen.width;
            float h = Screen.height;
            DrawPanel(new Rect(w * 0.5f - 270f, h * 0.5f - 155f, 540f, 310f),
                new Color(0.06f, 0.08f, 0.12f, 0.96f),
                new Color(0.24f, 0.36f, 0.52f),
                new Color(0.22f, 0.95f, 0.62f));
            GUILayout.BeginArea(new Rect(w * 0.5f - 250f, h * 0.5f - 138f, 500f, 276f));
            _centerStyle.fontSize = 22;
            GUILayout.Label(_winnerText, _centerStyle);
            _centerStyle.fontSize = 15;
            string scoreLine = autoRotateMaps && activeGameMode != ArenaGameMode.Instagib && activeGameMode != ArenaGameMode.GunGame
                ? $"Maps Won: {_localMapWins} - {_oppMapWins}  (Last Map: {_localScore}-{_opponentScore})"
                : $"Final Score: {_localScore} - {_opponentScore}";
            if (_hasMatchEloDelta)
            {
                string sign = _lastMatchEloDelta >= 0 ? "+" : "";
                scoreLine += $"   •   ELO {ProgressionRegistry.Elo} ({sign}{_lastMatchEloDelta}) [{ProgressionRegistry.GetRankTier(ProgressionRegistry.Elo)}]";
            }
            GUILayout.Label(scoreLine, _centerStyle);

            GUILayout.Space(12);
            _centerStyle.fontSize = 12;
            _centerStyle.normal.textColor = new Color(0.45f, 0.95f, 1f);
            GUILayout.Label($"VOTE NEXT ARENA  •  NEXT MATCH IN {Mathf.Max(0f, _voteCountdown):0.0}s", _centerStyle);
            _centerStyle.fontSize = 16;
            _centerStyle.normal.textColor = Color.white;
            GUILayout.Space(4);

            Color prevBg = GUI.backgroundColor;
            GUILayout.BeginHorizontal();
            for (int v = 0; v < 3; v++)
            {
                ArenaMapId candidate = _voteChoices[v];
                string mName = ArenaMapBuilder.AllMaps[(int)candidate].name;
                bool picked = _localVoteIdx == v;
                bool oppPicked = _remoteVoteMap.HasValue && _remoteVoteMap.Value == candidate;
                GUI.backgroundColor = picked ? new Color(0.25f, 0.95f, 0.65f) : (oppPicked ? new Color(0.95f, 0.65f, 0.25f) : new Color(0.68f, 0.74f, 0.82f));
                if (GUILayout.Button(picked ? $"★ {mName}" : mName, GUILayout.Height(46)))
                {
                    _localVoteIdx = v;
                    Net1v1Manager.Instance?.SendMapVote(candidate);
                    if (mode != MatchMode.OnlineHost && mode != MatchMode.OnlineJoin)
                        _voteCountdown = Mathf.Min(_voteCountdown, 1.2f);
                }
            }
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();

            GUILayout.Space(18);
            GUILayout.BeginHorizontal();
            if (mode == MatchMode.OnlineJoin)
            {
                GUI.backgroundColor = new Color(0.28f, 0.42f, 0.56f);
                GUILayout.Button("WAITING FOR HOST REMATCH...", GUILayout.Height(38));
            }
            else
            {
                GUI.backgroundColor = new Color(0.24f, 0.90f, 1f);
                if (GUILayout.Button("REMATCH NOW", GUILayout.Height(38)))
                {
                    if (mode == MatchMode.OnlineHost)
                    {
                        ArenaMapId chosen = _localVoteIdx >= 0 ? _voteChoices[_localVoteIdx] : (_remoteVoteMap ?? selectedMap);
                        SelectMap(chosen);
                        StartMatch(mode);
                        Net1v1Manager.Instance?.SendMapSync(chosen);
                    }
                    else
                    {
                        StartMatch(mode);
                    }
                }
            }
            GUI.backgroundColor = new Color(0.68f, 0.72f, 0.80f);
            if (GUILayout.Button("MAIN MENU", GUILayout.Height(38)))
                EnterMenu(true);
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawPanel(Rect r, Color fill, Color border, Color? topAccent = null)
        {
            DrawRect(r, fill);
            DrawRect(new Rect(r.x, r.y, r.width, 1f), border);
            DrawRect(new Rect(r.x, r.yMax - 1f, r.width, 1f), border);
            DrawRect(new Rect(r.x, r.y, 1f, r.height), border);
            DrawRect(new Rect(r.xMax - 1f, r.y, 1f, r.height), border);
            if (topAccent.HasValue)
                DrawRect(new Rect(r.x, r.y, r.width, 3f), topAccent.Value);
        }

        private void DrawRect(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = prev;
        }
    }
}
