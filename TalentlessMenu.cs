using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using HawkNetworking;
using ModWobblyLife;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

[assembly: AssemblyTitle("Talentless Menu")]
[assembly: AssemblyProduct("Talentless Menu")]
[assembly: AssemblyCompany("Talentless Wobbly")]
[assembly: AssemblyVersion("1.0.2.0")]
[assembly: AssemblyFileVersion("1.0.2.0")]

namespace TalentlessMenu
{
    [BepInPlugin("custom.wobblylife.talentlessmenu", "Talentless Menu", "1.0.2")]
    [BepInDependency("traubedev.toolz", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("traubedev.wobblylobby", BepInDependency.DependencyFlags.SoftDependency)]
    public class TalentlessMenuPlugin : BaseUnityPlugin
    {
        public const string PluginVersion = "1.0.2";
        public const string CreatorName = "Talentless Wobbly";
        public const string GitHubRepoSlug = "TalentlessWobbly/TalentlessMenu";
        public const string ReleasesApiUrl = "https://api.github.com/repos/" + GitHubRepoSlug + "/releases/latest";
        public const string ReleasesPageUrl = "https://github.com/" + GitHubRepoSlug + "/releases/latest";

        public static TalentlessMenuPlugin Instance;

        // Menu State
        private bool _menuVisible;
        private Rect _windowRect = new Rect(30f, 30f, 1280f, 780f);
        private bool _isResizingWindow;
        private Vector2 _resizeStartMouse;
        private Vector2 _resizeStartSize;
        private int _currentTab;
        private static readonly string[] TabNames = new string[]
        {
            "01  Self & Auto",
            "02  Spieler & Troll",
            "03  Orte & Geschenke",
            "04  Welt & Unlocks",
            "05  Geld & Kanone",
            "06  Artefakte (69)",
            "07  Chat & Kopf",
            "08  Lobby (100+)",
            "09  Fahrzeuge",
            "10  Minispiele & Secrets",
            "11  Loadouts & ESP",
            "12  Einstellungen"
        };

        private string _statusMessage = "";
        private float _statusTimer;

        // Self & Vehicle Cheats
        private static bool _godmode;
        private bool _noRagdoll;
        private bool _antiGrab;
        private bool _appliedAntiGrabState;
        private bool _flyMode;
        private bool _noClip;
        private bool _infiniteJump;
        private float _flySpeed = 28f;
        private bool _freecamMode;
        private float _freecamSpeed = 32f;
        private float _freecamMouseSens = 2.2f;
        private bool _freecamTpOnExit = true;
        private bool _freecamSpawnAtCam = true;
        private Vector3 _freecamPos;
        private float _freecamYaw;
        private float _freecamPitch;
        private GameplayCamera _freecamGameplayCam;
        private PlayerControllerInputManager _freecamLockedIm;
        private readonly object _freecamInputHandle = new object();
        private PlayerController _puppetTarget;
        private uint _puppetTargetNetId;
        private string _puppetTargetName = "";
        private PlayerCharacterMovement _puppetTargetPcm;
        private int _puppetVictimCamMode;
        private bool _puppetReleaseResetCam = true;
        private float _puppetYaw;
        private float _puppetPitch = 14f;
        private float _puppetMouseSens = 2.2f;
        private float _puppetDist = 4.6f;
        private bool _puppetRagdollEdge;
        private PlayerInput _puppetInput;
        private bool _hasPuppetInput;
        private GameplayCamera _puppetGameplayCam;
        private PlayerControllerInputManager _puppetLockedIm;
        private readonly object _puppetInputHandle = new object();
        private float _suppressPauseUntilTime = -10f;
        private float _speedMultiplier = 1f;
        private float _jumpMultiplier = 1f;
        private float _playerScale = 1f;
        private bool _bigHead;
        private bool _rainbowSkin;
        private float _rainbowSkinHue;
        private float _lastRainbowSkinTime;
        private float _lastAutoFlipTime;
        private bool _hasSavedPos;
        private Vector3 _savedPos;
        private Quaternion _savedRot = Quaternion.identity;
        private bool _vehicleGodmode;
        private bool _vehicleBoost;
        private bool _vehicleAutoFlip;
        private float _vehicleBoostPower = 26f;
        private PlayerVehicle _lastIndestructableVehicle;
        private bool _vehiclesLocked;
        private Vector2 _selfScroll;

        // Chaos & World Cheats
        private bool _crosshairExplosionMode;
        private bool _crosshairLightningMode;
        private bool _lightningStorm;
        private float _lastLightningStormTime;
        private bool _explosiveTouch;
        private float _lastExplosiveTouchTime;
        private float _explosionForce = 1200f;
        private float _explosionRadius = 12f;
        private bool _gravityGunMode;
        private Rigidbody _heldGravBody;
        private float _heldGravDist = 8f;
        private bool _discoWorldMode;
        private bool _discoOverrideActive;
        private float _discoHue;
        private float _timeSliderValue = 90f;
        private float _timeSpeed = 1f;
        private float _gravityY = -9.81f;
        private bool _showPresentsOnMap;
        private bool _isUnlockingBulk;
        private bool _playerOrbitMode;
        private float _orbitAngle;
        private float _orbitRadius = 6f;
        private float _lastOrbitUpdateTime;
        private bool _autoCollectNearby;
        private float _lastAutoCollectTime;
        private bool _isAutoFarmingPresents;
        private Vector2 _worldScroll;
        private readonly HashSet<uint> _frozenPlayerNetIds = new HashSet<uint>();

        // Players Tab & Remote Player Mods
        private class RemotePlayerModState
        {
            public bool Fly;
            public bool NoClip;
            public bool Godmode;
            public bool NoRagdoll;
            public bool AntiGrab;
            public bool InfiniteJump;
            public bool LowGravity;
            public bool RainbowSkin;
            public bool DiscoOutfit;
            public bool Spin;
            public bool Bounce;
            public bool ExplosiveAura;
            public bool MoneyRain;
            public bool MagnetToMe;
            public bool Sleeping;
            public bool BigHead;
            public float SpeedMult = 1f;
            public float JumpMult = 1f;
            public float Scale = 1f;
            public string SavedOrigName = "";
            public float RainbowHue;
            public float NextSkinTime;
            public float NextOutfitTime;
            public float NextMoneyTime;
            public float NextBoomTime;
            public bool PrevJumpInput;
            public bool Caged;
            public Vector3 CageCenter;
            public float CageRadius = 1.7f;
            public GameObject CageBoundsGo;
            public readonly List<GameObject> CageObjects = new List<GameObject>();
            public bool Abducted;
            public Coroutine AbductionRoutine;
            public GameObject AbductionUfoGo;
            public int HuckepackMode; // 0 = Aus, 1 = Ruecken, 2 = Auto-Kuehlerfigur
            public float NextHuckepackCollisionSync;
            public string CameraLockedLabel = "";
            public GameObject HuckepackLastVehGo;
            public readonly List<Collider> HuckepackLocalCols = new List<Collider>();
            public readonly List<Collider> HuckepackTargetCols = new List<Collider>();
        }
        private readonly List<GameObject> _allSpawnedCageObjects = new List<GameObject>();
        private readonly List<GameObject> _allSpawnedAbductionUfos = new List<GameObject>();
        private readonly List<GameObject> _localCageColliderBoxes = new List<GameObject>();
        private string _cachedCageWallKey = null;
        private AssetReference _cachedCageWallRef = null;
        private Vector3 _cachedCageWallSize = Vector3.zero;
        private AssetReference _cachedCageRoofRef = null;
        private Vector2 _playerScroll;
        private string _playerSearch = "";
        private float _remoteFlySpeed = 28f;
        private float _massSpeedSlider = 3f;
        private float _massJumpSlider = 3f;
        private int _playersSubTab = 0; // 0 = Einzel-Spieler, 1 = Massen-Steuerung, 2 = Orbit & Spectate
        private string _remoteCustomName = "[VIP]";
        private readonly Dictionary<uint, RemotePlayerModState> _remoteMods = new Dictionary<uint, RemotePlayerModState>();
        private readonly HashSet<uint> _expandedPlayerNetIds = new HashSet<uint>();

        // Locations & Custom Waypoints Tab
        private class LocationEntry
        {
            public string Title;
            public string Category;
            public Vector3 Position;
        }
        private readonly List<LocationEntry> _locations = new List<LocationEntry>();
        private readonly List<LocationEntry> _customWaypoints = new List<LocationEntry>();
        private string _customWpName = "Mein Spot";
        private string _locSearch = "";
        private Vector2 _locScroll;

        // Money & Cannon Tab
        private string _bagAmountInput = "10000";
        private string _directMoneyInput = "10000";
        private bool _moneyRainMode;
        private float _lastMoneyRainTime;
        private bool _moneyCannonHotkey;
        private float _moneyCannonForce = 36f;

        // Artifacts Tab
        private string _artSearch = "";
        private string _artCategory = "Alle";
        private Vector2 _artCatScroll;
        private Vector2 _artListScroll;
        private bool _isBatchSpawning;
        private bool _artSpawnAtCrosshair;
        private bool _artCircleBatch;
        private readonly List<GameObject> _spawnedArtifacts = new List<GameObject>();

        // Chat / Broadcast / Auto-Welcome Tab
        private string _broadcastInput = "";
        private bool _broadcastWithSender = true;
        private static bool _mirrorToolzChat = true;
        private bool _autoWelcomePlayers;
        private string _autoWelcomeTemplate = "<color=#32ADE6>Willkommen {player}!</color> Viel Spass in der Lobby!";
        private string _overheadNameInput = "";
        private string _savedOriginalName = "";
        private bool _rainbowOverheadLoop;
        private float _lastRainbowNameTime;
        private int _rainbowNameOffset;
        private Vector2 _chatScroll;
        private Vector2 _chatHistoryScroll;
        private static readonly List<string> _sentChatHistory = new List<string>();

        // Lobby Tab
        private ConfigEntry<string> _cfgLobbyName;
        private ConfigEntry<int> _cfgLobbySize;
        private ConfigEntry<string> _cfgFavoriteVehicles;
        private string _lobbyNameInput = "Talentless Lobby";
        private string _lobbySizeInput = "100";
        private static string _activeLobbyName = "";
        private static int _activeLobbySize = 4;
        private bool _hasWobblyLobby;
        private MethodInfo _wlSetLobbySize;
        private MethodInfo _wlGetLobbySize;
        private MethodInfo _wlSetLobbyName;
        private MethodInfo _wlGetLobbyNameTemplate;

        // Cached UI Styles & Zero-Alloc Textures
        private bool _stylesReady;
        private readonly List<Texture2D> _uiTextures = new List<Texture2D>();
        private GUIStyle _winStyle;
        private GUIStyle _titleBrandStyle;
        private GUIStyle _titleBadgeStyle;
        private GUIStyle _sidebarPanelStyle;
        private GUIStyle _navBtnStyle;
        private GUIStyle _navActiveStyle;
        private GUIStyle _cardStyle;
        private GUIStyle _subCardStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _mutedLabelStyle;
        private GUIStyle _richPreviewStyle;
        private GUIStyle _statusStyle;
        private GUIStyle _statusBarStyle;
        private GUIStyle _inputStyle;
        private GUIStyle _btnStyle;
        private GUIStyle _accentBtnStyle;
        private GUIStyle _successBtnStyle;
        private GUIStyle _dangerBtnStyle;
        private GUIStyle _goldBtnStyle;
        private GUIStyle _toggleOnBtnStyle;
        private GUIStyle _toggleOffBtnStyle;
        private GUIStyle _minigameActiveCardStyle;
        private GUIStyle _minigameActiveTitleStyle;

        // Reflection helpers
        private MethodInfo _chatSystemMessageMethod;
        private Harmony _harmony;

        // Themes, UI Scaling, Hotkeys, Persistent Config, Global Search/Pins, Mini-HUD, ESP, Crosshair-Troll & Loadouts
        private class FeatureAction
        {
            public string Id;
            public string Label;
            public string Keywords;
            public int TabIndex;
            public Action Execute;
            public Func<bool> IsActive;
        }

        private class LoadoutSlot
        {
            public string Name;
            public bool HasData;
            public string HatGuid = "";
            public string HatColorHex = "FFFFFF";
            public string TopGuid = "";
            public string TopColorHex = "FFFFFF";
            public string BotGuid = "";
            public string BotColorHex = "FFFFFF";
            public string OutfitGuid = "";
            public string OutfitColorHex = "FFFFFF";
            public string SkinColorHex = "FFD23F";
            public float Scale = 1f;
            public float FlySpeed = 28f;
            public float SpeedMult = 1f;
            public float JumpMult = 1f;
            public int Flags;
            public string VehicleGuid = "";
            public string VehicleColorHex = "FFFFFF";
        }

        private class EspArtifactCacheEntry
        {
            public MuseumArtifact Art;
            public Guid GuidVal;
            public string DisplayName;
        }

        private class ToastEntry
        {
            public string Text;
            public string Kind; // "info", "success", "warn", "error"
            public float CreatedAt;
            public float Duration;
        }

        private class UiControlAnimState
        {
            public float Hover;
            public float Value;
            public float LastTime;
        }

        private struct SnowflakeParticle
        {
            public float XNorm;
            public float YOffset;
            public float Speed;
            public float Size;
            public float DriftAmp;
            public float DriftSpeed;
            public float Phase;
            public float Alpha;
        }

        private static readonly string[] UiThemeNames = new string[]
        {
            "Frost-Grau (Weihnacht)",
            "Neon Synth",
            "Royal Gold",
            "Midnight Matrix",
            "Crimson Evil",
            "Clean Light / Frost",
            "Cyber Slate (Dark)",
            "Deep Ocean"
        };
        private static readonly string[] TabShortNames = new string[]
        {
            "01 SLF",
            "02 TRL",
            "03 ORT",
            "04 WLT",
            "05 GLD",
            "06 ART",
            "07 CHT",
            "08 LOB",
            "09 FZG",
            "10 MIN",
            "11 LDT",
            "12 EIN"
        };
        private static readonly Color[] TabCategoryColors = new Color[]
        {
            new Color(0.20f, 0.80f, 1.00f), // Self
            new Color(0.98f, 0.32f, 0.38f), // Spieler & Troll
            new Color(0.24f, 0.90f, 0.56f), // Orte & Geschenke
            new Color(0.32f, 0.62f, 1.00f), // Welt & Unlocks
            new Color(1.00f, 0.82f, 0.22f), // Geld
            new Color(0.98f, 0.62f, 0.18f), // Artefakte
            new Color(0.76f, 0.44f, 1.00f), // Chat
            new Color(0.18f, 0.88f, 0.82f), // Lobby
            new Color(1.00f, 0.50f, 0.22f), // Fahrzeuge
            new Color(0.28f, 0.96f, 0.48f), // Minispiele
            new Color(0.68f, 0.82f, 0.96f), // Loadouts & ESP
            new Color(0.36f, 0.88f, 0.98f)  // Einstellungen
        };
        private static readonly Color[] WinterTabColors = new Color[]
        {
            new Color(0.78f, 0.82f, 0.88f), // Frost-Silber
            new Color(0.76f, 0.28f, 0.31f), // Cranberry-Rot
            new Color(0.30f, 0.62f, 0.45f), // Tannen-Graugruen
            new Color(0.78f, 0.82f, 0.88f),
            new Color(0.84f, 0.72f, 0.44f), // Champagner-Gold
            new Color(0.76f, 0.28f, 0.31f),
            new Color(0.30f, 0.62f, 0.45f),
            new Color(0.78f, 0.82f, 0.88f),
            new Color(0.84f, 0.72f, 0.44f),
            new Color(0.30f, 0.62f, 0.45f),
            new Color(0.78f, 0.82f, 0.88f),
            new Color(0.84f, 0.72f, 0.44f)
        };
        private static readonly string[] CrosshairTrollActionNames = new string[]
        {
            "Kaefig (An/Aus)",
            "UFO-Entfuehrung",
            "Schrott-Auto",
            "3-Wheeler",
            "Ruecken (Huckepack)",
            "Kuehlerfigur",
            "Explosion",
            "Blitzschlag",
            "Einfrieren (An/Aus)",
            "Aus Auto werfen"
        };
        private static readonly string[] HotkeyLabels = new string[]
        {
            "Menu oeffnen / schliessen",
            "Position speichern",
            "Position laden",
            "Geldsack-Kanone",
            "Crosshair-Explosion",
            "Crosshair-Blitz",
            "Gravity Gun Greifen",
            "Fadenkreuz-Quick-Troll",
            "Freecam AN / AUS",
            "Freecam Spawner (NPCs/Props)"
        };

        private float _uiScale = 1.0f;
        private int _uiThemeIdx = 6;
        private bool _chromaMode = false;
        private bool _useCustomAccent = false;
        private float _customAccentR = 0.16f;
        private float _customAccentG = 0.82f;
        private float _customAccentB = 0.98f;
        private bool _useCustomBg = false;
        private float _customBgR = 0.08f;
        private float _customBgG = 0.10f;
        private float _customBgB = 0.14f;
        private float _windowAlpha = 0.96f;
        private bool _sidebarCollapsed = false;
        private bool _showToasts = true;
        private bool _uiAnimations = true;
        private bool _holidaySnow = false;
        private bool _holidayLights = false;
        private bool _autoUpdateCheck = true;
        private volatile bool _updateCheckRunning;
        private volatile bool _updateCheckDone;
        private volatile bool _updateAvailable;
        private string _updateLatestTag = "";
        private string _updateDownloadUrl = ReleasesPageUrl;
        private string _updateStatusText = "Noch nicht geprueft";
        private float _lastUpdateCheckTime = -99f;
        private float _menuAnim = 0f;
        private float _tabSwitchAnim = 1f;
        private int _cardDrawCounter = 0;
        private bool _focusMenuNextGui = false;
        private int _lastMenuToggleFrame = -1;
        private float _lastMenuToggleTime = -10f;
        private bool _loggedFirstUpdate = false;
        private bool _loggedFirstOnGui = false;
        private bool _introLoadingStarted = false;
        private bool _introLoadingDone = false;
        private float _introLoadingProgress = 0f;
        private SnowflakeParticle[] _snowflakes;
        private bool _pendingStyleRebuild;
        private readonly Dictionary<string, UiControlAnimState> _uiControlAnims = new Dictionary<string, UiControlAnimState>();
        private bool _showMiniHud = true;
        private bool _crosshairTargetHud = true;
        private int _crosshairTrollAction = 0;
        private int _listeningHotkeyIndex = -1;
        private float _lastHotkeyCaptureTime;
        private readonly List<ToastEntry> _toasts = new List<ToastEntry>();

        private KeyCode _hkMenu = KeyCode.F2;
        private KeyCode _hkSavePos = KeyCode.F6;
        private KeyCode _hkLoadPos = KeyCode.F5;
        private KeyCode _hkMoneyCannon = KeyCode.F7;
        private KeyCode _hkExplosion = KeyCode.F8;
        private KeyCode _hkLightning = KeyCode.F9;
        private KeyCode _hkGravGun = KeyCode.G;
        private KeyCode _hkCrosshairTroll = KeyCode.Mouse2;
        private KeyCode _hkFreecam = KeyCode.V;
        private KeyCode _hkFreecamSpawner = KeyCode.E;
        private bool _freecamSpawnerOpen;
        private bool _freecamSpawnerCloseOnSpawn;
        private int _freecamSpawnerCount = 1;
        private string _freecamSpawnerSearch = "";
        private string _freecamSpawnerCategory = "Alle";
        private Vector2 _freecamSpawnerCatScroll;
        private Vector2 _freecamSpawnerGridScroll;
        private int _lastFreecamSpawnerToggleFrame = -1;
        private float _lastFreecamSpawnerToggleTime = -10f;
        private bool _showSpawnPreview = true;
        private bool _vehCamAimNoFreecam = false;
        private bool _vehAlwaysPreview = false;

        // ESP / 3D Marker State & Cache
        private bool _espPlayers;
        private bool _espPresents;
        private bool _espArtifacts;
        private bool _espSecrets;
        private float _espMaxRange = 240f;
        private float _nextEspRefreshTime;
        private readonly List<Present> _espCachedPresents = new List<Present>();
        private readonly List<EspArtifactCacheEntry> _espCachedArtifacts = new List<EspArtifactCacheEntry>();

        // Global Search & Pinned Favorites Bar + Sub-Tabs for clean UI separation
        private string _globalSearch = "";
        private bool _editingPins;
        private bool _showFavoritesBar = false;
        private int _selfSubTab = 0;   // 0 = Schutz & Bewegung, 1 = Groesse & Outfits, 2 = Mein Auto
        private int _massSubTab = 0;   // 0 = Mods & Chaos, 1 = Trolling & Modded Items
        private int _worldSubTab = 0;  // 0 = Zeit/Wetter/Chaos, 1 = Unlocks & Deep-Scan
        private int _setupSubTab = 0;  // 0 = Loadouts, 1 = ESP & Fadenkreuz
        private int _settingsSubTab = 0; // 0 = Alles, 1 = Themen & Farben, 2 = Hotkeys
        private Vector2 _globalSearchScroll;
        private Vector2 _setupScroll;
        private Vector2 _settingsScroll;
        private readonly List<FeatureAction> _featureRegistry = new List<FeatureAction>();
        private readonly List<string> _pinnedActionIds = new List<string>();

        // Loadout Slots (5 Persistent Loadouts)
        private readonly LoadoutSlot[] _loadoutSlots = new LoadoutSlot[5];
        private readonly string[] _loadoutNameInputs = new string[] { "Admin VIP", "Troll-Meister", "Speed-Freak", "Space-Set", "Custom 5" };
        private bool _loadoutSpawnVehicle = true;

        // Self-Startup Persistence Toggle
        private bool _autoApplySavedSelfOnStart;
        private bool _configSaveDirty;
        private float _configSaveDueTime;
        private float _lastSavedWinX = 30f;
        private float _lastSavedWinY = 30f;

        // Extra Cached HUD / ESP / Toast / Switch Textures & Styles
        private GUIStyle _hudBoxStyle;
        private GUIStyle _hudChipStyle;
        private GUIStyle _espTagStyle;
        private GUIStyle _toastBoxStyle;
        private GUIStyle _chromaBorderStyle;
        private Texture2D _whiteTex;
        private Texture2D _pillTrackOnTex;
        private Texture2D _pillTrackOffTex;
        private Texture2D _pillKnobTex;
        private Texture2D _shimmerTex;
        private Texture2D _snowDotTex;
        private GUIStyle _introTitleStyle;
        private Color _themeAccentColor = new Color(0.76f, 0.80f, 0.86f, 1f);

        // Persistent ConfigEntries
        private ConfigEntry<float> _cfgWinX;
        private ConfigEntry<float> _cfgWinY;
        private ConfigEntry<float> _cfgWinW;
        private ConfigEntry<float> _cfgWinH;
        private ConfigEntry<float> _cfgUiScale;
        private ConfigEntry<int> _cfgUiTheme;
        private ConfigEntry<bool> _cfgChromaMode;
        private ConfigEntry<bool> _cfgUseCustomAccent;
        private ConfigEntry<float> _cfgCustomAccentR;
        private ConfigEntry<float> _cfgCustomAccentG;
        private ConfigEntry<float> _cfgCustomAccentB;
        private ConfigEntry<bool> _cfgUseCustomBg;
        private ConfigEntry<float> _cfgCustomBgR;
        private ConfigEntry<float> _cfgCustomBgG;
        private ConfigEntry<float> _cfgCustomBgB;
        private ConfigEntry<float> _cfgWindowAlpha;
        private ConfigEntry<bool> _cfgSidebarCollapsed;
        private ConfigEntry<bool> _cfgShowToasts;
        private ConfigEntry<bool> _cfgUiAnimations;
        private ConfigEntry<bool> _cfgHolidaySnow;
        private ConfigEntry<bool> _cfgHolidayLights;
        private ConfigEntry<bool> _cfgAutoUpdateCheck;
        private ConfigEntry<bool> _cfgShowMiniHud;
        private ConfigEntry<bool> _cfgCrosshairTargetHud;
        private ConfigEntry<int> _cfgCrosshairTrollMode;
        private ConfigEntry<string> _cfgPinnedActions;
        private ConfigEntry<string> _cfgHkMenu;
        private ConfigEntry<string> _cfgHkSavePos;
        private ConfigEntry<string> _cfgHkLoadPos;
        private ConfigEntry<string> _cfgHkMoneyCannon;
        private ConfigEntry<string> _cfgHkExplosion;
        private ConfigEntry<string> _cfgHkLightning;
        private ConfigEntry<string> _cfgHkGravGun;
        private ConfigEntry<string> _cfgHkCrosshairTroll;
        private ConfigEntry<string> _cfgHkFreecam;
        private ConfigEntry<string> _cfgHkFreecamSpawner;
        private ConfigEntry<bool> _cfgShowSpawnPreview;
        private ConfigEntry<bool> _cfgVehCamAimNoFreecam;
        private ConfigEntry<bool> _cfgEspPlayers;
        private ConfigEntry<bool> _cfgEspPresents;
        private ConfigEntry<bool> _cfgEspArtifacts;
        private ConfigEntry<bool> _cfgEspSecrets;
        private ConfigEntry<float> _cfgEspMaxRange;
        private ConfigEntry<bool> _cfgAutoApplySelfOnStart;
        private ConfigEntry<bool> _cfgSavedGodmode;
        private ConfigEntry<bool> _cfgSavedNoRagdoll;
        private ConfigEntry<bool> _cfgSavedAntiGrab;
        private ConfigEntry<bool> _cfgSavedFlyMode;
        private ConfigEntry<float> _cfgFlySpeed;
        private ConfigEntry<float> _cfgFreecamSpeed;
        private ConfigEntry<float> _cfgFreecamMouseSens;
        private ConfigEntry<bool> _cfgFreecamTpOnExit;
        private ConfigEntry<bool> _cfgFreecamSpawnAtCam;
        private ConfigEntry<float> _cfgSpeedMult;
        private ConfigEntry<float> _cfgJumpMult;
        private ConfigEntry<float> _cfgPlayerScale;
        private ConfigEntry<bool> _cfgMoneyCannonHotkey;
        private ConfigEntry<string> _cfgBagAmount;
        private ConfigEntry<float> _cfgExploForce;
        private ConfigEntry<bool> _cfgBroadcastWithSender;
        private ConfigEntry<bool> _cfgMirrorToolz;
        private ConfigEntry<bool> _cfgAutoWelcome;
        private ConfigEntry<string> _cfgAutoWelcomeTemplate;
        private ConfigEntry<string> _cfgOverheadName;
        private ConfigEntry<string> _cfgCustomWaypoints;
        private readonly ConfigEntry<string>[] _cfgLoadoutSlots = new ConfigEntry<string>[5];

        // Minispiele & Secrets Tab State
        private class MinigameEntry
        {
            public string Id;
            public string Title;
            public string Subtitle;
            public bool IsActivePlaying;
            public bool IsNearby;
            public bool HasSceneInstance;
            public Vector3 NearestPos;
            public float NearestDistance;
            public string LiveStatus;
            public UnityEngine.Object ActiveTarget;
            public UnityEngine.Object ActiveUi;
        }

        private string _miniSecretSearch = "";
        private int _miniSecretSubFilter = 0; // 0 = Beide, 1 = Nur Minispiele, 2 = Nur Secrets
        private Vector2 _miniScroll;
        private Vector2 _secretScroll;
        private readonly List<LocationEntry> _secretsList = new List<LocationEntry>();
        private readonly List<MinigameEntry> _minigameEntries = new List<MinigameEntry>();
        private float _lastMinigameScanTime = -10f;
        private string _detectedActiveMinigameId = "";
        private string _runningBotId = "";
        private bool _botWasSeatedInActiveGame;
        private float _lastSpeedwayMoveTime;
        private float _lastBotActionTime;
        private int _lastSimonStepIdx = -1;
        private bool _rewiredBotHooked;
        private static string _botRewiredActionName = "";
        private static int _botRewiredFrame = -1;

        // Reflection cache for optional DLC/Sub-Assemblies (Space.dll / ArcadeMachine*.dll)
        private int _lastScannedAssemblyCount = -1;
        private Type _typeSpeedwayArcadeGame;
        private Type _typeSpeedwayInput;
        private FieldInfo _fiSpeedwayOccupied;
        private FieldInfo _fiSpeedwayCurrentController;
        private FieldInfo _fiSpeedwayBikePos;
        private FieldInfo _fiSpeedwayBikePositions;
        private FieldInfo _fiSpeedwayBikeRb;
        private FieldInfo _fiSpeedwayBulletLines;
        private FieldInfo _fiSpeedwayCurrentSpeed;
        private FieldInfo _fiSpeedwayPlayerHitTransform;
        private FieldInfo _fiSpeedwayPlayerHitRadius;
        private FieldInfo _fiSpeedwaySpawnedBullets;
        private FieldInfo _fiSpeedwayRpcInput;
        private FieldInfo _fiSpeedwayScoreText;
        private FieldInfo _fiSpeedwayInputLeft;
        private FieldInfo _fiSpeedwayInputRight;
        private FieldInfo _fiBulletLineStart;
        private FieldInfo _fiBulletLineEnd;
        private MethodInfo _miSpeedwayServerMoveBike;

        private Type _typeGForceArcadeGame;
        private Type _typeUIGForceArcadeGame;
        private FieldInfo _fiGForceOccupied;
        private FieldInfo _fiGForceController;
        private FieldInfo _fiUIGForceGame;
        private FieldInfo _fiUIGForceGameValue;
        private FieldInfo _fiUIGForceGameStarted;
        private FieldInfo _fiUIGForcePlayerHit;
        private FieldInfo _fiUIGForceScore;

        private Type _typeWormBoppersArcade;
        private FieldInfo _fiWormActionEnter;
        private FieldInfo _fiWormWorms;
        private FieldInfo _fiWormScore;
        private MethodInfo _miWormIsUp;
        private MethodInfo _miWormIsAWorm;
        private MethodInfo _miWormOwnerWacked;
        private FieldInfo _fiWormIsWacking;

        private Type _typeMoonComputerMinigame;
        private Type _typeUIMoonComputer;
        private FieldInfo _fiMoonGlyphs;
        private FieldInfo _fiMoonStop;
        private FieldInfo _fiMoonTimer;
        private FieldInfo _fiMoonGlyphImage;
        private FieldInfo _fiMoonGlyphActionName;
        private FieldInfo _fiMoonGlyphOnComplete;
        private MethodInfo _miMoonOnQuickTimeClicked;

        private Type _typeArcadeMachine;
        private FieldInfo _fiArcadeActionInteract;
        private FieldInfo _fiArcadeUiInstances;

        private Type[] _spaceSecretTypes;
        private string[] _spaceSecretLabels;
        private string[] _spaceSecretCats;

        // Vehicle Spawner Tab
        private class VehicleEntry
        {
            public string Name;
            public string Category;
            public string GuidKey;
            public string RawPath;
            public AssetReference PrefabRef;
            public Sprite SpriteIcon;
            public Texture2D ThumbTex;
            public bool ThumbQueued;
            public bool ThumbFailed;
        }
        private static readonly string[] VehicleCategories = new string[]
        {
            "Alle", "* Favoriten", "Autos & Bikes", "Flug & UFO", "Boote & Wasser", "Spezial & Jobs", "Space"
        };
        private readonly List<VehicleEntry> _vehicleCatalog = new List<VehicleEntry>();
        private readonly HashSet<string> _favoriteVehicleGuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _vehicleCatalogBuilt;
        private string _vehSearch = "";
        private string _vehCategory = "Alle";
        private int _vehSpawnCount = 1;
        private Vector2 _vehCatScroll;
        private Vector2 _vehGridScroll;
        private readonly Queue<VehicleEntry> _vehThumbQueue = new Queue<VehicleEntry>();
        private readonly Dictionary<string, Texture2D> _vehThumbCache = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        private bool _isPumpingThumbs;
        private readonly List<GameObject> _spawnedVehicles = new List<GameObject>();
        private readonly List<GameObject> _spawnedProps = new List<GameObject>();

        private class FreecamSpawnItem
        {
            public string Id;
            public string Name;
            public string Category;
            public string SubTag;
            public string AddressKey;
            public AssetReference PrefabRef;
            public AssetReference TexRef;
            public Sprite SpriteIcon;
            public Texture2D ThumbTex;
            public bool ThumbQueued;
            public bool ThumbFailed;
            public bool RandomizeNpcOutfit;
            public bool IsPet;
            public int MoneyAmount;
            public VehicleEntry VehicleRef;
            public ArtifactEntry ArtifactRef;
        }
        private static readonly string[] FreecamSpawnerCategories = new string[]
        {
            "Alle", "NPCs & Pets", "Explosives & Fun", "Moebel & Deko", "Essen & Fische", "Bauen & Tools", "Fahrzeuge", "Artefakte", "Geld"
        };
        private readonly List<FreecamSpawnItem> _freecamCatalog = new List<FreecamSpawnItem>();
        private readonly Queue<FreecamSpawnItem> _freecamThumbQueue = new Queue<FreecamSpawnItem>();
        private bool _freecamCatalogBuilt;
        private bool _freecamSandboxLoading;
        private bool _freecamSandboxLoaded;
        private bool _isPumpingFreecamThumbs;

        // Deep Catalog Scanner, Modded Vehicles, 2-Vehicle Hybrids & Dev Outfits
        private class CatalogClothingEntry
        {
            public string Name;
            public string Key;
            public string GuidStr;
            public string Category;
            public bool IsDevOrHidden;
            public ClothingPiece CachedPrefab;
        }
        private class HybridVehiclePair
        {
            public PlayerVehicle BaseVeh;
            public PlayerVehicle AddonVeh;
        }
        private class RainbowVehicleState
        {
            public PlayerVehicle Vehicle;
            public PlayerVehicleCustomizeColour ColourComp;
            public float HueOffset;
        }

        private bool _catalogScanDone;
        private readonly List<CatalogClothingEntry> _catalogClothing = new List<CatalogClothingEntry>();
        private readonly List<string> _catalogVehicleKeys = new List<string>();
        private readonly List<string> _catalogRewardKeys = new List<string>();
        private readonly Dictionary<Guid, VehicleAssetReference> _extraGarageVehicleRefs = new Dictionary<Guid, VehicleAssetReference>();
        private readonly Dictionary<string, string> _keyToAssetGuid = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ClothingPiece> _cachedClothingPieces = new Dictionary<string, ClothingPiece>(StringComparer.OrdinalIgnoreCase);
        private AllVehiclesAssetReferences _runtimeExtraVehiclesSO;
        private readonly List<AsyncOperationHandle> _retainedAssetHandles = new List<AsyncOperationHandle>();

        private int _vehSubMode; // 0 = Spawner & Garage, 1 = 2-Auto-Mischung (Hybrid)
        private int _modPaintIdx = 1; // Default Gold HDR
        private static readonly string[] ModPaintNames = new string[]
        {
            "Original", "Gold HDR", "Neon-Cyan", "Cyber-Pink", "Giftgruen", "Blutrot", "Schwarz", "Chrom HDR", "Regenbogen LIVE"
        };
        private bool _modVehGodmode = true;
        private bool _modVehAssignPersonal = true;
        private int _modTargetPlayerIdx;
        private string _hybridBaseFilter = "";
        private string _hybridAddonFilter = "";
        private int _hybridBaseIndex;
        private int _hybridAddonIndex = 1;
        private Vector2 _hybridBaseScroll;
        private Vector2 _hybridAddonScroll;
        private int _hybridMountMode; // 0 = Auf Dach, 1 = Vorne, 2 = Hinten
        private bool _hybridLockAddonSeats;
        private readonly List<HybridVehiclePair> _hybridPairs = new List<HybridVehiclePair>();
        private readonly List<RainbowVehicleState> _rainbowVehicles = new List<RainbowVehicleState>();
        private float _lastRainbowVehicleTime;
        private float _rainbowVehicleHue;

        private int _modClothColorIdx;
        private int _modOutfitTargetIdx;
        private bool _showClothingBrowser;
        private string _clothSearch = "";
        private string _clothCategory = "Dev & Geheim";
        private Vector2 _clothListScroll;
        private static readonly string[] ClothingCategories = new string[]
        {
            "Dev & Geheim", "Alle", "Huete", "Tops", "Hosen", "Outfits", "Space"
        };

        private class ArtifactEntry
        {
            public string Name;
            public string Category;
            public string Address;
            public bool IsSpace;

            public ArtifactEntry(string name, string category, string address, bool isSpace)
            {
                Name = name;
                Category = category;
                Address = address;
                IsSpace = isSpace;
            }
        }

        private static readonly ArtifactEntry[] AllArtifacts = new ArtifactEntry[]
        {
            new ArtifactEntry("Amethyst", "Cave", "Artifact Cave Amethyst", false),
            new ArtifactEntry("Jade", "Cave", "Artifact Cave Jade", false),
            new ArtifactEntry("Ruby", "Cave", "Artifact Cave Ruby", false),
            new ArtifactEntry("Sapphire", "Cave", "Artifact Cave Saphire", false),

            new ArtifactEntry("Ammonite", "Ancient Fossils", "Artifact_AncientFossils_Ammonite", false),
            new ArtifactEntry("Fossilised Plant", "Ancient Fossils", "Artifact_AncientFossils_Fossilised_Plant", false),
            new ArtifactEntry("Giant Shell", "Ancient Fossils", "Artifact_AncientFossils_Giant_Shell", false),
            new ArtifactEntry("Shark Tooth", "Ancient Fossils", "Artifact_AncientFossils_Shark Tooth", false),
            new ArtifactEntry("Trilobite", "Ancient Fossils", "Artifact_AncientFossils_Trilobite", false),

            new ArtifactEntry("Dino Egg", "Dino Fossils", "Artifact_Dino Egg", false),
            new ArtifactEntry("Dino Footprint", "Dino Fossils", "Artifact_Dino Footprint", false),
            new ArtifactEntry("Dino Claw", "Dino Fossils", "Artifact_Dino_Claw", false),
            new ArtifactEntry("Dino Dropping", "Dino Fossils", "Artifact_Dino_Dropping", false),
            new ArtifactEntry("Mosquito in Amber", "Dino Fossils", "Artifact_Dino_Mosquito_in_Amber_resin", false),

            new ArtifactEntry("Early Wobbly Spear", "Early Wobbly", "Artifact_EarlyWobbly_EarlyWobblySpear", false),
            new ArtifactEntry("First Pizza", "Early Wobbly", "Artifact_EarlyWobbly_First_Pizza", false),
            new ArtifactEntry("First Wheel", "Early Wobbly", "Artifact_EarlyWobbly_FirstWheel", false),
            new ArtifactEntry("Fossilised Present", "Early Wobbly", "Artifact_EarlyWobbly_Fossilised_Present", false),
            new ArtifactEntry("Wobbly Club", "Early Wobbly", "Artifact_EarlyWobbly_Wobbly_Club", false),

            new ArtifactEntry("Gold Pants", "Gold", "Artifact_Gold_Gold_Pants", false),
            new ArtifactEntry("Gold Ring", "Gold", "Artifact_Gold_Gold_Ring", false),
            new ArtifactEntry("Wobbly Amulet", "Gold", "Artifact_Gold_Wobbly_Amulet", false),
            new ArtifactEntry("Wobbly Sceptre", "Gold", "Artifact_Gold_Wobbly_Sceptre", false),

            new ArtifactEntry("Mammoth Tusk", "Ice Cave", "Artifact_IceCave_Mamoth Tusk", false),
            new ArtifactEntry("Penguin Hockey Stick", "Ice Cave", "Artifact_IceCave_Penguin Hockey Stick", false),
            new ArtifactEntry("Penguin Ice Sculpture", "Ice Cave", "Artifact_IceCave_Penguin Ice Sculpture", false),
            new ArtifactEntry("Yeti Fur", "Ice Cave", "Artifact_IceCave_Yeti Fur", false),

            new ArtifactEntry("Ancient Wobbly Bomb", "Jungle", "Artifact_Jungle_Ancient_Wobbly_Bomb", false),
            new ArtifactEntry("Ancient Wobbly Mask", "Jungle", "Artifact_Jungle_Ancient_Wobbly_Mask", false),
            new ArtifactEntry("Venus FlyTrap", "Jungle", "Artifact_Jungle_Venus_FlyTrap", false),
            new ArtifactEntry("Wobbly Stone", "Jungle", "Artifact_Jungle_Wobbly_Stone", false),

            new ArtifactEntry("Clam Shell", "Ocean", "Artifact_Ocean_ClamShell", false),
            new ArtifactEntry("Coral", "Ocean", "Artifact_Ocean_Coral", false),
            new ArtifactEntry("Pearl", "Ocean", "Artifact_Ocean_Pearl", false),
            new ArtifactEntry("Turtle Shell", "Ocean", "Artifact_Ocean_Turtle Shell", false),

            new ArtifactEntry("Cocktail", "Paradise Island", "Artifact_ParadiseIsland_Cocktail", false),
            new ArtifactEntry("Flower", "Paradise Island", "Artifact_ParadiseIsland_Flower", false),
            new ArtifactEntry("Emerald Golf Ball", "Paradise Island", "Artifact_ParadiseIsland_Golf_Ball_Emerald", false),
            new ArtifactEntry("Gold Golf Club", "Paradise Island", "Artifact_ParadiseIsland_GolfClub_Gold", false),

            new ArtifactEntry("Ancient Jelly", "Random", "Artifact_Random_Ancient_Jelly", false),
            new ArtifactEntry("Ghost Anchor", "Random", "Artifact_Random_Ghost_Anchor", false),

            new ArtifactEntry("Baby Tooth", "Sewer", "Artifact_Sewer_Baby Tooth", false),
            new ArtifactEntry("Sewer Blueprints", "Sewer", "Artifact_Sewer_Blueprints", false),
            new ArtifactEntry("Golden Toilet", "Sewer", "Artifact_Sewer_Goldern Toilet", false),
            new ArtifactEntry("Massive Lipstick", "Sewer", "Artifact_Sewer_Lipstick", false),

            new ArtifactEntry("Ancient Crown", "Treasure", "Artifact_Treasure_Ancient_Crown", false),
            new ArtifactEntry("Ancient Scroll", "Treasure", "Artifact_Treasure_Ancient_Scroll", false),
            new ArtifactEntry("Goblet", "Treasure", "Artifact_Treasure_Goblet", false),
            new ArtifactEntry("Uranium Gems", "Treasure", "Artifact_Treasure_UraniumGems", false),

            new ArtifactEntry("T-Rex Arm", "T-Rex", "Artifact_Trex_ArmPart", false),
            new ArtifactEntry("T-Rex Jaw / Skull", "T-Rex", "Artifact_Trex_JawPart", false),
            new ArtifactEntry("T-Rex Leg", "T-Rex", "Artifact_Trex_LegPart", false),
            new ArtifactEntry("T-Rex Tail", "T-Rex", "Artifact_Trex_TailPart", false),

            new ArtifactEntry("Wizard Hat", "Wizard", "Artifact_Wizard_Hat", false),
            new ArtifactEntry("Magic Book", "Wizard", "Artifact_Wizard_Magic Book", false),
            new ArtifactEntry("Wizard Robe", "Wizard", "Artifact_Wizard_Robe", false),
            new ArtifactEntry("Wizard Staff", "Wizard", "Artifact_Wizard_Staff", false),

            new ArtifactEntry("Asteroid Fish Skeleton", "Space: Living", "Asteroid Fish Skeleton Artefact", true),
            new ArtifactEntry("Space Bugs Egg", "Space: Living", "Space Bugs Egg Artefact", true),
            new ArtifactEntry("Space Seed", "Space: Living", "Space Seed Artefact", true),
            new ArtifactEntry("Void Plant", "Space: Living", "Void Plant Artefact", true),

            new ArtifactEntry("MultiDimensional Crystal", "Space: Mystery", "MultiDimensional Crystal Artefact", true),
            new ArtifactEntry("Resonating BubbleStone", "Space: Mystery", "Resonating BubbleStone Artefact", true),
            new ArtifactEntry("Mini WormHole", "Space: Mystery", "Mini WormHole Artefact", true),
            new ArtifactEntry("Zero Gravity Spoon", "Space: Mystery", "Zero Gravity Spoon Artefact", true),

            new ArtifactEntry("First Footprint", "Space: Explorer", "Space Artefact_First Footprint", true),
            new ArtifactEntry("Space Mission Flag", "Space: Explorer", "Space Mission Flag Artefact", true),
            new ArtifactEntry("Wobbly Island Photo", "Space: Explorer", "Wobbly Island photo Artefact", true),
            new ArtifactEntry("Station Plans", "Space: Explorer", "Station Plans Artefact", true)
        };

        private static readonly string[] CategoryFilters = new string[]
        {
            "Alle", "Wobbly Island", "Space",
            "Cave", "Ancient Fossils", "Dino Fossils", "Early Wobbly", "Gold",
            "Ice Cave", "Jungle", "Ocean", "Paradise Island", "Random",
            "Sewer", "Treasure", "T-Rex", "Wizard",
            "Space: Living", "Space: Mystery", "Space: Explorer"
        };

        private void Awake()
        {
            Instance = this;
            _cfgLobbyName = Config.Bind("Lobby", "LobbyName", "", "Eigener Lobby-Name (Rich-Text Farben moeglich)");
            _cfgLobbySize = Config.Bind("Lobby", "MaxPlayers", 4, "Maximale Spieleranzahl fuer gehostete Lobbys");
            _cfgFavoriteVehicles = Config.Bind("Vehicles", "Favorites", "", "Favoriten-GUIDs fuer den Fahrzeug-Spawner");

            InitPersistentConfigs();
            LoadFavoriteVehicles();
            LoadPersistentSettings();
            _activeLobbyName = _cfgLobbyName.Value ?? "";
            _activeLobbySize = Math.Max(1, _cfgLobbySize.Value);
            if (!string.IsNullOrEmpty(_activeLobbyName)) _lobbyNameInput = _activeLobbyName;
            _lobbySizeInput = _activeLobbySize.ToString();

            ApplyGodmodePatches();
            ApplyLobbyPatches();
            GameInstance.onAssignedPlayerController += OnGamePlayerControllerAssigned;
            Logger.LogInfo("Talentless Menu v" + PluginVersion + " by " + CreatorName + " (" + FormatKeyLabel(_hkMenu) + ") geladen!");
        }

        private void Start()
        {
            InitWobblyLobbyBridge();
            ApplyLobbyPatches();
            if (_autoUpdateCheck && !_updateCheckDone)
            {
                StartUpdateCheck(false);
            }
            TryRegisterToolzCommands();
        }

        private void OnApplicationQuit()
        {
            FlushPersistentSettings(true);
        }

        private void OnDestroy()
        {
            if (_puppetTarget != null) StopPuppetMode("Shutdown");
            if (_freecamMode) SetFreecamMode(false);
            FlushPersistentSettings(true);
            CleanupAllTrollingObjects();
            GameInstance.onAssignedPlayerController -= OnGamePlayerControllerAssigned;
            ResetDiscoWorldOverride();
            ReleaseUITextures();
            for (int i = 0; i < _retainedAssetHandles.Count; i++)
            {
                try { if (_retainedAssetHandles[i].IsValid()) Addressables.Release(_retainedAssetHandles[i]); } catch { }
            }
            _retainedAssetHandles.Clear();
            _cachedClothingPieces.Clear();
            _keyToAssetGuid.Clear();
            if (_runtimeExtraVehiclesSO != null)
            {
                try { UnityEngine.Object.Destroy(_runtimeExtraVehiclesSO); } catch { }
                _runtimeExtraVehiclesSO = null;
            }
            if (_harmony != null)
            {
                try { _harmony.UnpatchSelf(); } catch { }
            }
        }

        private void ApplyGodmodePatches()
        {
            try
            {
                _harmony = new Harmony("custom.wobblylife.talentlessmenu");

                MethodInfo killMethod = typeof(PlayerCharacter).GetMethod("Kill", BindingFlags.Public | BindingFlags.Instance);
                if (killMethod != null) _harmony.Patch(killMethod, prefix: new HarmonyMethod(typeof(TalentlessMenuPlugin), "Prefix_Kill"));

                MethodInfo koMethod = typeof(RagdollController).GetMethod("Knockout", BindingFlags.Public | BindingFlags.Instance);
                if (koMethod != null) _harmony.Patch(koMethod, prefix: new HarmonyMethod(typeof(TalentlessMenuPlugin), "Prefix_Knockout"));

                MethodInfo onKoMethod = typeof(PlayerCharacterMovement).GetMethod("OnKnockout", BindingFlags.NonPublic | BindingFlags.Instance);
                if (onKoMethod != null) _harmony.Patch(onKoMethod, prefix: new HarmonyMethod(typeof(TalentlessMenuPlugin), "Prefix_MoveKnockout"));

                MethodInfo drownMethod = typeof(PlayerCharacterMovement).GetMethod("SimulateDrowning", BindingFlags.NonPublic | BindingFlags.Instance);
                if (drownMethod != null) _harmony.Patch(drownMethod, prefix: new HarmonyMethod(typeof(TalentlessMenuPlugin), "Prefix_SimulateDrowning"));

                MethodInfo telUnlockedMethod = typeof(TelephoneBox).GetMethod("GetUnlockedVehicles", BindingFlags.Public | BindingFlags.Instance);
                if (telUnlockedMethod != null) _harmony.Patch(telUnlockedMethod, postfix: new HarmonyMethod(typeof(TalentlessMenuPlugin), "Postfix_TelephoneBox_GetUnlockedVehicles"));

                MethodInfo gcUpdateMethod = typeof(GameplayCamera).GetMethod("UpdateCamera", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (gcUpdateMethod != null) _harmony.Patch(gcUpdateMethod, prefix: new HarmonyMethod(typeof(TalentlessMenuPlugin), "Prefix_GameplayCamera_UpdateCamera"));

                MethodInfo pcmSimMethod = typeof(PlayerCharacterMovement).GetMethod("SimulateInput", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                if (pcmSimMethod != null) _harmony.Patch(pcmSimMethod, prefix: new HarmonyMethod(typeof(TalentlessMenuPlugin), "Prefix_PCM_SimulateInput"));

                MethodInfo pauseMethod = typeof(UIPauseMenuCanvas).GetMethod("TogglePauseMenu", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (pauseMethod != null) _harmony.Patch(pauseMethod, prefix: new HarmonyMethod(typeof(TalentlessMenuPlugin), "Prefix_UIPauseMenu_TogglePauseMenu"));
            }
            catch (Exception ex)
            {
                Logger.LogError("Harmony Godmode Patch Fehler: " + ex);
            }
        }

        private bool _coreLobbyPatchesApplied;
        private bool _eosLobbyPatchesApplied;

        private void TryPatchLobbyMethod(MethodBase target, string prefixMethod, int priority)
        {
            if (target == null || target.IsAbstract || _harmony == null) return;
            try
            {
                MethodInfo pm = typeof(TalentlessMenuPlugin).GetMethod(prefixMethod, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (pm == null) return;
                HarmonyMethod hm = new HarmonyMethod(pm);
                if (priority != Priority.Normal) hm.priority = priority;
                _harmony.Patch(target, prefix: hm);
            }
            catch (Exception ex)
            {
                string typeName = target.DeclaringType != null ? target.DeclaringType.Name : "?";
                Logger.LogWarning("Lobby-Patch (" + typeName + "." + target.Name + ") uebersprungen: " + ex.Message);
            }
        }

        private void ApplyLobbyPatches()
        {
            if (_harmony == null) return;
            try
            {
                if (!_coreLobbyPatchesApplied)
                {
                    _coreLobbyPatchesApplied = true;

                    MethodInfo maxPlayersMethod = typeof(GameInstance).GetMethod("GetMaxAllowedPlayers", BindingFlags.Public | BindingFlags.Instance, null, new Type[] { typeof(WobblyNetworkFilter) }, null);
                    TryPatchLobbyMethod(maxPlayersMethod, "Prefix_GetMaxAllowedPlayers", Priority.Last);

                    MethodInfo maxGameMethod = typeof(GameInstance).GetMethod("GetMaxAllowedPlayers_Game", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    TryPatchLobbyMethod(maxGameMethod, "Prefix_GetMaxAllowedPlayers", Priority.Last);

                    MethodInfo maxArcadeMethod = typeof(GameInstance).GetMethod("GetMaxAllowedPlayers_Arcade", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    TryPatchLobbyMethod(maxArcadeMethod, "Prefix_GetMaxAllowedPlayers", Priority.Last);

                    MethodInfo wnmHostMethod = typeof(WobblyNetworkManager).GetMethod("HostServer", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new Type[] { typeof(LoadScene?), typeof(int) }, null);
                    TryPatchLobbyMethod(wnmHostMethod, "Prefix_WnmHostServer", Priority.Last);

                    MethodInfo hnmHostMethod = typeof(HawkNetworkManager).GetMethod("HostServer", BindingFlags.Public | BindingFlags.Instance, null, new Type[] { typeof(int) }, null);
                    TryPatchLobbyMethod(hnmHostMethod, "Prefix_NetworkHostServer", Priority.Last);

                    MethodInfo setServerNameMethod = typeof(HawkNetworkManager).GetMethod("SetServerName", BindingFlags.Public | BindingFlags.Instance, null, new Type[] { typeof(string) }, null);
                    TryPatchLobbyMethod(setServerNameMethod, "Prefix_SetServerName", Priority.Last);

                    Type steamNetType = null;
                    foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        if (steamNetType == null) steamNetType = asm.GetType("SteamP2PNetworkManager");
                    }
                    if (steamNetType != null)
                    {
                        MethodInfo sh = steamNetType.GetMethod("HostServer", BindingFlags.Public | BindingFlags.Instance, null, new Type[] { typeof(int) }, null);
                        TryPatchLobbyMethod(sh, "Prefix_NetworkHostServer", Priority.Normal);
                    }
                }

                if (!_eosLobbyPatchesApplied)
                {
                    Type eosNetType = null;
                    Type eosSessionType = null;
                    foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        if (eosNetType == null) eosNetType = asm.GetType("HawkNetworking.EOSNetworkManager");
                        if (eosSessionType == null) eosSessionType = asm.GetType("EOSSessionManager");
                    }
                    if (eosNetType != null || eosSessionType != null)
                    {
                        _eosLobbyPatchesApplied = true;
                        if (eosNetType != null)
                        {
                            MethodInfo eh = eosNetType.GetMethod("HostServer", BindingFlags.Public | BindingFlags.Instance, null, new Type[] { typeof(int) }, null);
                            TryPatchLobbyMethod(eh, "Prefix_EOSHostServer", Priority.Normal);
                        }
                        if (eosSessionType != null)
                        {
                            foreach (MethodInfo m in eosSessionType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
                            {
                                if (m.Name == "AddAttribute" && m.GetParameters().Length == 3)
                                {
                                    TryPatchLobbyMethod(m, "Prefix_EOSAddAttribute", Priority.Last);
                                }
                                else if (m.Name == "CreateSession")
                                {
                                    TryPatchLobbyMethod(m, "Prefix_EOSCreateSession", Priority.Last);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogWarning("Lobby-Patches Fehler: " + ex.Message);
            }
        }

        private void InitWobblyLobbyBridge()
        {
            try
            {
                Assembly wlAsm = null;
                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (string.Equals(asm.GetName().Name, "WobblyLobby", StringComparison.OrdinalIgnoreCase))
                    {
                        wlAsm = asm;
                        break;
                    }
                }

                if (wlAsm != null)
                {
                    Type lobbySettings = wlAsm.GetType("LobbySettings");
                    if (lobbySettings != null)
                    {
                        _wlSetLobbySize = lobbySettings.GetMethod("SetLobbySize", BindingFlags.Public | BindingFlags.Static);
                        _wlGetLobbySize = lobbySettings.GetMethod("GetLobbySize", BindingFlags.Public | BindingFlags.Static);
                        _wlSetLobbyName = lobbySettings.GetMethod("SetLobbyName", BindingFlags.Public | BindingFlags.Static);
                        _wlGetLobbyNameTemplate = lobbySettings.GetMethod("GetLobbyNameTemplate", BindingFlags.Public | BindingFlags.Static);

                        if (_wlSetLobbySize != null && _wlGetLobbySize != null && _wlSetLobbyName != null)
                        {
                            _hasWobblyLobby = true;

                            int wlSize = (int)_wlGetLobbySize.Invoke(null, null);
                            if (_cfgLobbySize.Value == 4 && wlSize > 4)
                            {
                                _activeLobbySize = wlSize;
                                _cfgLobbySize.Value = wlSize;
                            }
                            else
                            {
                                _wlSetLobbySize.Invoke(null, new object[] { _activeLobbySize });
                            }

                            if (!string.IsNullOrEmpty(_activeLobbyName))
                            {
                                _wlSetLobbyName.Invoke(null, new object[] { _activeLobbyName });
                            }
                            else if (_wlGetLobbyNameTemplate != null)
                            {
                                string tpl = _wlGetLobbyNameTemplate.Invoke(null, null) as string;
                                if (!string.IsNullOrEmpty(tpl)) _activeLobbyName = tpl;
                            }

                            _lobbyNameInput = string.IsNullOrEmpty(_activeLobbyName) ? "%{Player.Name}" : _activeLobbyName;
                            _lobbySizeInput = _activeLobbySize.ToString();
                            return;
                        }
                    }
                }
            }
            catch { }

            _hasWobblyLobby = false;
            _lobbyNameInput = string.IsNullOrEmpty(_activeLobbyName) ? "Talentless Lobby" : _activeLobbyName;
            _lobbySizeInput = _activeLobbySize.ToString();
        }

        public static void Postfix_TelephoneBox_GetUnlockedVehicles(TelephoneBox __instance, PlayerController playerController, ref List<VehicleAssetReference> __result)
        {
            if (Instance == null || __instance == null || playerController == null) return;
            if (Instance._extraGarageVehicleRefs.Count == 0) return;

            PlayerControllerUnlocker unlocker = playerController.GetPlayerControllerUnlocker();
            if (unlocker == null) return;
            if (__result == null) __result = new List<VehicleAssetReference>();

            HashSet<Guid> present = new HashSet<Guid>();
            for (int i = 0; i < __result.Count; i++)
            {
                if (__result[i] != null) present.Add(__result[i].vehicleGuid);
            }

            List<AssetReference> injectIntoShop = new List<AssetReference>();
            foreach (KeyValuePair<Guid, VehicleAssetReference> kv in Instance._extraGarageVehicleRefs)
            {
                VehicleAssetReference vr = kv.Value;
                if (vr == null || vr.prefab == null) continue;
                if (!unlocker.IsVehicleUnlocked(vr.vehicleGuid)) continue;
                if (!present.Contains(vr.vehicleGuid))
                {
                    present.Add(vr.vehicleGuid);
                    __result.Add(vr);
                }
                injectIntoShop.Add(vr.prefab);
            }

            if (injectIntoShop.Count > 0)
            {
                try
                {
                    FieldInfo fData = typeof(TelephoneBox).GetField("avaliableVehiclesData", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    VehiclesScriptableObject vso = fData != null ? fData.GetValue(__instance) as VehiclesScriptableObject : null;
                    if (vso != null)
                    {
                        FieldInfo fArr = typeof(VehiclesScriptableObject).GetField("vehiclePrefabReferences", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                        AssetReference[] existing = fArr != null ? fArr.GetValue(vso) as AssetReference[] : null;
                        HashSet<string> existingGuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        List<AssetReference> merged = new List<AssetReference>();
                        if (existing != null)
                        {
                            for (int i = 0; i < existing.Length; i++)
                            {
                                if (existing[i] == null) continue;
                                merged.Add(existing[i]);
                                if (!string.IsNullOrEmpty(existing[i].AssetGUID)) existingGuids.Add(existing[i].AssetGUID);
                            }
                        }
                        bool changed = false;
                        for (int i = 0; i < injectIntoShop.Count; i++)
                        {
                            AssetReference ar = injectIntoShop[i];
                            if (ar != null && !string.IsNullOrEmpty(ar.AssetGUID) && existingGuids.Add(ar.AssetGUID))
                            {
                                merged.Add(ar);
                                changed = true;
                            }
                        }
                        if (changed && fArr != null) fArr.SetValue(vso, merged.ToArray());
                    }
                }
                catch { }
            }
        }

        public static bool Prefix_GameplayCamera_UpdateCamera(GameplayCamera __instance)
        {
            if (Instance != null && (Instance._freecamMode || Instance._puppetTarget != null) && Instance.IsLocalGameplayCamera(__instance))
            {
                return false;
            }
            return true;
        }

        public static bool Prefix_PCM_SimulateInput(PlayerCharacterMovement __instance, ref PlayerInput __0, ref bool __1)
        {
            TalentlessMenuPlugin inst = Instance;
            if (inst == null || inst._puppetTarget == null || !inst._hasPuppetInput) return true;
            if (inst._puppetTargetPcm != __instance || !IsServerOrSingleplayer()) return true;

            __0 = inst._puppetInput;
            __0.bRagdoll = inst._puppetRagdollEdge;
            inst._puppetRagdollEdge = false;
            __1 = true;
            return true;
        }

        public static bool Prefix_UIPauseMenu_TogglePauseMenu()
        {
            TalentlessMenuPlugin inst = Instance;
            if (inst == null) return true;
            if (inst._freecamSpawnerOpen)
            {
                inst._suppressPauseUntilTime = Time.unscaledTime + 0.35f;
                inst.ToggleFreecamSpawner(false, "ESC-PauseHook");
                return false;
            }
            if (inst._puppetTarget != null)
            {
                inst._suppressPauseUntilTime = Time.unscaledTime + 0.35f;
                inst.StopPuppetMode("ESC");
                return false;
            }
            if (Time.unscaledTime <= inst._suppressPauseUntilTime) return false;
            return true;
        }

        private bool IsLocalGameplayCamera(GameplayCamera gc)
        {
            if (gc == null) return false;
            if (_freecamGameplayCam == gc || _puppetGameplayCam == gc) return true;
            PlayerController lpc = GetLocalPlayerController();
            return lpc != null && lpc.GetGameplayCamera() == gc;
        }

        private static void ApplyCameraInputLock(PlayerController pc, object handle, ref PlayerControllerInputManager trackedIm, bool lockInput)
        {
            PlayerControllerInputManager pcim = pc != null ? pc.GetPlayerControllerInputManager() : null;
            if (!lockInput)
            {
                if (trackedIm != null)
                {
                    try { trackedIm.EnableGameplayInput(handle); } catch { }
                    trackedIm = null;
                }
                return;
            }

            if (pcim == null) return;
            if (trackedIm != null && trackedIm != pcim)
            {
                try { trackedIm.EnableGameplayInput(handle); } catch { }
                trackedIm = null;
            }
            if (trackedIm == null)
            {
                try
                {
                    pcim.DisableGameplayInput(handle, true);
                    trackedIm = pcim;
                }
                catch { }
            }
        }

        private void ApplyFreecamInputLock(PlayerController pc, bool lockInput)
        {
            ApplyCameraInputLock(pc, _freecamInputHandle, ref _freecamLockedIm, lockInput);
        }

        private bool IsPuppeting()
        {
            return _puppetTarget != null;
        }

        private void StartPuppetMode(PlayerController target, int victimCamMode)
        {
            if (!GameInstance.InstanceExists) { SetStatus("Bitte erst eine Welt / Lobby laden!"); return; }
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerController localPc = GetLocalPlayerController();
            if (localPc == null || target == null || target == localPc) { SetStatus("Kein gueltiges Ziel gewaehlt!"); return; }

            if (_freecamMode)
            {
                bool prevTp = _freecamTpOnExit;
                _freecamTpOnExit = false;
                SetFreecamMode(false);
                _freecamTpOnExit = prevTp;
            }

            GameplayCamera gc = localPc.GetGameplayCamera();
            if (gc == null && GameplayCameraManager.InstanceExists) gc = GameplayCameraManager.Instance.GetFirstCamera();
            if (gc == null) { SetStatus("Keine lokale GameplayCamera gefunden!"); return; }

            if (_puppetTarget != null && _puppetTarget != target)
            {
                StopPuppetMode("Wechsel");
            }

            PlayerCharacter targetChar = target.GetPlayerCharacter();
            _puppetTarget = target;
            _puppetTargetNetId = target.networkObject != null ? target.networkObject.GetNetworkID() : 0;
            _puppetTargetName = StripColorTags(SafeGetPlayerName(target));
            _puppetTargetPcm = targetChar != null ? targetChar.GetPlayerCharacterMovement() : null;
            _puppetGameplayCam = gc;
            _puppetVictimCamMode = victimCamMode;
            _puppetRagdollEdge = false;

            if (targetChar != null)
            {
                Vector3 fwd = targetChar.transform.forward;
                _puppetYaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
                _puppetPitch = 14f;
            }
            else
            {
                Camera c = gc.GetCamera();
                if (c != null)
                {
                    Vector3 eu = c.transform.rotation.eulerAngles;
                    _puppetYaw = eu.y;
                    _puppetPitch = Mathf.Clamp(eu.x > 180f ? eu.x - 360f : eu.x, -75f, 75f);
                }
            }

            ApplyFreezeToPlayer(target, false);
            ApplyCameraInputLock(localPc, _puppetInputHandle, ref _puppetLockedIm, true);
            PlayerCharacter localChar = localPc.GetPlayerCharacter();
            if (localChar != null && GetCurrentDrivenVehicle(localPc) == null)
            {
                FreezeCharacterBodyForFreecam(localChar, true, true);
            }

            ApplyPuppetVictimCameraMode(target, victimCamMode, true);
            if (_menuVisible) ToggleMenu("StartPuppet");
            ApplyPuppetPoseToCamera();
            SetStatus("Puppenspieler AN: " + _puppetTargetName + " | [ESC]: Freigeben");
        }

        private void ApplyPuppetVictimCameraMode(PlayerController target, int camMode, bool silent)
        {
            _puppetVictimCamMode = camMode;
            if (target == null) return;
            if (camMode == 1)
            {
                PlayerController localPc = GetLocalPlayerController();
                ForcePlayerCameraFocus(target, localPc, "DU", silent);
            }
            else
            {
                ForcePlayerCameraFocus(target, null, "", silent);
            }
        }

        private void StopPuppetMode(string reason)
        {
            PlayerController prevTarget = _puppetTarget;
            string prevName = _puppetTargetName;
            int prevCamMode = _puppetVictimCamMode;

            _puppetTarget = null;
            _puppetTargetNetId = 0;
            _puppetTargetName = "";
            _puppetTargetPcm = null;
            _hasPuppetInput = false;
            _puppetRagdollEdge = false;
            _puppetGameplayCam = null;

            PlayerController localPc = GetLocalPlayerController();
            ApplyCameraInputLock(localPc, _puppetInputHandle, ref _puppetLockedIm, false);
            if (localPc != null)
            {
                PlayerCharacter localChar = localPc.GetPlayerCharacter();
                if (localChar != null) FreezeCharacterBodyForFreecam(localChar, false, _flyMode);
                PlayerControllerInputManager pcim = localPc.GetPlayerControllerInputManager();
                if (!_menuVisible && !_freecamMode && (pcim == null || !pcim.IsCursorShowEnabled()))
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }

            if (_puppetReleaseResetCam && prevCamMode != 0 && prevTarget != null && prevTarget.networkObject != null && IsServerOrSingleplayer())
            {
                ForcePlayerCameraFocus(prevTarget, null, "", true);
            }

            if (!string.IsNullOrEmpty(prevName))
            {
                SetStatus("Steuerung beendet (" + reason + "): " + prevName);
            }
        }

        private static bool IsControllerInSession(PlayerController target)
        {
            if (target == null || !GameInstance.InstanceExists) return false;
            List<PlayerController> list = GameInstance.Instance.GetPlayerControllers();
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == target) return true;
            }
            return false;
        }

        private void ApplyPuppetPoseToCamera()
        {
            if (_puppetTarget == null || _puppetGameplayCam == null) return;
            PlayerCharacter targetChar = _puppetTarget.GetPlayerCharacter();
            if (targetChar == null) return;

            PlayerVehicle veh = GetCurrentDrivenVehicle(_puppetTarget);
            float baseDist = veh != null ? Mathf.Max(_puppetDist, 6.2f) : _puppetDist;
            float heightOff = veh != null ? 1.85f : 1.38f;
            Vector3 pivot = targetChar.GetPlayerPosition() + Vector3.up * heightOff;

            Quaternion rot = Quaternion.Euler(_puppetPitch, _puppetYaw, 0f);
            Vector3 backDir = -(rot * Vector3.forward);
            float actualDist = baseDist;
            RaycastHit hit;
            if (TryRaycastIgnoringTransforms(new Ray(pivot, backDir), baseDist + 0.35f, targetChar.transform, veh != null ? veh.transform : null, out hit))
            {
                actualDist = Mathf.Clamp(hit.distance - 0.35f, 1.1f, baseDist);
            }

            Vector3 camPos = pivot + backDir * actualDist;
            _puppetGameplayCam.transform.position = camPos;
            _puppetGameplayCam.transform.rotation = rot;
            Camera cam = _puppetGameplayCam.GetCamera();
            if (cam != null && cam.transform != _puppetGameplayCam.transform)
            {
                cam.transform.position = camPos;
                cam.transform.rotation = rot;
            }
        }

        private void UpdatePuppetMode()
        {
            if (_puppetTarget == null) return;
            PlayerController localPc = GetLocalPlayerController();
            if (!GameInstance.InstanceExists || !IsServerOrSingleplayer() || localPc == null || _puppetGameplayCam == null || _puppetTarget.networkObject == null || !IsControllerInSession(_puppetTarget))
            {
                StopPuppetMode("Verbindung/Lobby weg");
                return;
            }

            if (GetKeyOrMouseDown(KeyCode.Escape))
            {
                _suppressPauseUntilTime = Time.unscaledTime + 0.35f;
                StopPuppetMode("ESC");
                return;
            }

            ApplyCameraInputLock(localPc, _puppetInputHandle, ref _puppetLockedIm, true);
            PlayerCharacter localChar = localPc.GetPlayerCharacter();
            if (localChar != null && GetCurrentDrivenVehicle(localPc) == null)
            {
                PlayerCharacterMovement localPcm = localChar.GetPlayerCharacterMovement();
                Rigidbody localHip = localPcm != null ? localPcm.GetHipRigidbody() : null;
                if (localHip != null)
                {
                    if (localHip.useGravity) localHip.useGravity = false;
                    localHip.velocity = Vector3.zero;
                }
            }

            PlayerCharacter targetChar = _puppetTarget.GetPlayerCharacter();
            _puppetTargetPcm = targetChar != null ? targetChar.GetPlayerCharacterMovement() : null;

            PlayerInput pin = default(PlayerInput);
            pin.bGameplayCameraExists = true;
            pin.bCameraInit = false;

            if (!_menuVisible)
            {
                PlayerControllerInputManager pcim = localPc.GetPlayerControllerInputManager();
                bool uiOpen = pcim != null && pcim.IsCursorShowEnabled();
                if (!uiOpen)
                {
                    if (Cursor.lockState != CursorLockMode.Locked || Cursor.visible)
                    {
                        Cursor.lockState = CursorLockMode.Locked;
                        Cursor.visible = false;
                    }

                    float mx = Input.GetAxisRaw("Mouse X");
                    float my = Input.GetAxisRaw("Mouse Y");
                    _puppetYaw += mx * _puppetMouseSens;
                    _puppetPitch = Mathf.Clamp(_puppetPitch - my * _puppetMouseSens, -78f, 78f);

                    float wheel = Input.GetAxis("Mouse ScrollWheel");
                    if (Mathf.Abs(wheel) > 0.001f)
                    {
                        _puppetDist = Mathf.Clamp(_puppetDist - wheel * 3.0f, 2.2f, 12.0f);
                    }

                    pin.horizontal = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
                    pin.vertical = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
                    pin.bJump = Input.GetKey(KeyCode.Space);
                    pin.bSprint = Input.GetKey(KeyCode.LeftShift);
                    pin.bLeftArmGrab = Input.GetMouseButton(0);
                    pin.bRightArmGrab = Input.GetMouseButton(1);
                    if (Input.GetKeyDown(KeyCode.R)) _puppetRagdollEdge = true;
                }
            }

            pin.xRotationAngle = _puppetPitch;
            pin.yRotationAngle = _puppetYaw;
            _puppetInput = pin;
            _hasPuppetInput = true;

            ApplyPuppetPoseToCamera();
        }

        private void ForcePlayerCameraFocus(PlayerController victim, PlayerController focusOwner, string ownerLabel, bool silent)
        {
            if (!GameInstance.InstanceExists || !IsServerOrSingleplayer() || victim == null)
            {
                if (!silent) SetStatus("Nur als Host moeglich!");
                return;
            }
            uint nid = victim.networkObject != null ? victim.networkObject.GetNetworkID() : 0;
            RemotePlayerModState st = nid != 0 ? GetRemoteMods(nid, focusOwner != null) : null;
            string vName = StripColorTags(SafeGetPlayerName(victim));

            if (focusOwner == null)
            {
                try { victim.SetOwnerCameraFocusPlayer(); } catch { }
                if (st != null) st.CameraLockedLabel = "";
                if (!silent) SetStatus("Kamera von " + vName + " wieder normal!");
                return;
            }

            PlayerCharacter fChar = focusOwner.GetPlayerCharacter();
            CameraFocus cf = fChar != null ? fChar.GetCameraFocus() : null;
            if (cf == null)
            {
                if (!silent) SetStatus("Ziel-Kamera (" + ownerLabel + ") gerade nicht bereit!");
                return;
            }
            try
            {
                victim.SetOwnerCameraFocus(cf, true);
                if (st != null) st.CameraLockedLabel = ownerLabel;
                if (!silent) SetStatus("Kamera von " + vName + " -> " + ownerLabel + "!");
            }
            catch (Exception ex)
            {
                Logger.LogError("ForcePlayerCameraFocus Fehler: " + ex);
            }
        }

        private void CycleCameraFocusTargetForVictim(PlayerController victim, string victimName)
        {
            if (!GameInstance.InstanceExists || !IsServerOrSingleplayer() || victim == null) { SetStatus("Nur als Host moeglich!"); return; }
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            if (players == null || players.Count == 0) return;

            List<PlayerController> candidates = new List<PlayerController>();
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController pc = players[i];
                if (pc != null && pc != victim && pc.GetPlayerCharacter() != null) candidates.Add(pc);
            }
            if (candidates.Count == 0)
            {
                ForcePlayerCameraFocus(victim, null, "", false);
                return;
            }

            uint nid = victim.networkObject != null ? victim.networkObject.GetNetworkID() : 0;
            RemotePlayerModState st = nid != 0 ? GetRemoteMods(nid, false) : null;
            string cur = st != null ? (st.CameraLockedLabel ?? "") : "";
            int nextIdx = 0;
            if (!string.IsNullOrEmpty(cur))
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    string lbl = StripColorTags(SafeGetPlayerName(candidates[i]));
                    if (lbl == cur)
                    {
                        nextIdx = i + 1;
                        break;
                    }
                }
            }
            if (nextIdx >= candidates.Count)
            {
                ForcePlayerCameraFocus(victim, null, "", false);
                return;
            }
            PlayerController chosen = candidates[nextIdx];
            string chosenLabel = StripColorTags(SafeGetPlayerName(chosen));
            ForcePlayerCameraFocus(victim, chosen, chosenLabel, false);
        }

        private static string GetSceneDisplayName(LoadScene scene)
        {
            switch (scene)
            {
                case LoadScene.WobblyIsland: return "Wobbly Island";
                case LoadScene.Space: return "Space (Weltraum)";
                case LoadScene.Arcade_Lobby: return "Arcade Lobby";
                case LoadScene.MainMenu: return "Hauptmenue";
                default: return scene.ToString();
            }
        }

        private void SwitchLobbyMap(LoadScene targetScene, string label)
        {
            if (!GameInstance.InstanceExists) { SetStatus("GameInstance noch nicht bereit!"); return; }
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            LoadScene current = GameInstance.Instance.GetActiveLoadScene();
            if (current == targetScene)
            {
                SetStatus("Lobby ist bereits auf " + label + "!");
                return;
            }

            if (_puppetTarget != null) StopPuppetMode("Map-Wechsel");
            if (_freecamMode)
            {
                bool prevTp = _freecamTpOnExit;
                _freecamTpOnExit = false;
                SetFreecamMode(false);
                _freecamTpOnExit = prevTp;
            }

            _isAutoFarmingPresents = false;
            _runningBotId = "";
            CleanupAllTrollingObjects();
            if (SaveGameManager.InstanceExists)
            {
                try { SaveGameManager.Instance.ForceSaveNextFrame(); } catch { }
            }
            SetStatus("Lobby wechselt sofort zu " + label + "...");
            try
            {
                GameInstance.Instance.Load(targetScene, null);
            }
            catch (Exception ex)
            {
                Logger.LogError("SwitchLobbyMap Fehler: " + ex);
                SetStatus("Map-Wechsel fehlgeschlagen: " + ex.Message);
            }
        }

        private void DrawLobbyMapSwitcherCard(bool includeSectionWrapper)
        {
            LoadScene active = GameInstance.InstanceExists ? GameInstance.Instance.GetActiveLoadScene() : LoadScene.Invaild;
            string activeLabel = GameInstance.InstanceExists ? GetSceneDisplayName(active) : "Keine Welt";
            if (includeSectionWrapper) DrawSectionStart("Sofort-Map-Wechsel (Ganze Lobby)", "Aktiv: " + activeLabel);
            else GUILayout.Label("Sofort-Map-Wechsel (Ganze Lobby)  |  Aktiv: " + activeLabel, _mutedLabelStyle);

            GUILayout.BeginHorizontal();
            GUIStyle islandSt = active == LoadScene.WobblyIsland ? _successBtnStyle : _accentBtnStyle;
            GUIStyle spaceSt = active == LoadScene.Space ? _successBtnStyle : _goldBtnStyle;
            GUIStyle arcadeSt = active == LoadScene.Arcade_Lobby ? _successBtnStyle : _btnStyle;
            if (GUILayout.Button(active == LoadScene.WobblyIsland ? "Wobbly Island [AKTIV]" : "-> Wobbly Island", islandSt, GUILayout.Height(28f)))
            {
                SwitchLobbyMap(LoadScene.WobblyIsland, "Wobbly Island");
            }
            if (GUILayout.Button(active == LoadScene.Space ? "Space [AKTIV]" : "-> Space (Weltraum)", spaceSt, GUILayout.Height(28f)))
            {
                SwitchLobbyMap(LoadScene.Space, "Space");
            }
            if (GUILayout.Button(active == LoadScene.Arcade_Lobby ? "Arcade Lobby [AKTIV]" : "-> Arcade Lobby", arcadeSt, GUILayout.Height(28f)))
            {
                SwitchLobbyMap(LoadScene.Arcade_Lobby, "Arcade Lobby");
            }
            GUILayout.EndHorizontal();
            if (includeSectionWrapper) DrawSectionEnd();
        }

        private static void FreezeCharacterBodyForFreecam(PlayerCharacter ch, bool freeze, bool keepNoGravity)
        {
            if (ch == null) return;
            try
            {
                Rigidbody[] bodies = ch.GetComponentsInChildren<Rigidbody>(true);
                for (int i = 0; i < bodies.Length; i++)
                {
                    Rigidbody rb = bodies[i];
                    if (rb == null) continue;
                    if (freeze)
                    {
                        rb.useGravity = false;
                        rb.velocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }
                    else
                    {
                        if (!keepNoGravity) rb.useGravity = true;
                        rb.velocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }
                }
            }
            catch { }
        }

        private void SetFreecamMode(bool enabled)
        {
            if (enabled == _freecamMode) return;

            PlayerController localPc = GetLocalPlayerController();
            PlayerCharacter ch = localPc != null ? localPc.GetPlayerCharacter() : null;

            if (enabled)
            {
                if (_puppetTarget != null) StopPuppetMode("Freecam");
                if (!GameInstance.InstanceExists || localPc == null)
                {
                    _freecamMode = false;
                    SetStatus("Bitte erst eine Welt / Lobby laden!");
                    return;
                }
                GameplayCamera gc = localPc.GetGameplayCamera();
                if (gc == null && GameplayCameraManager.InstanceExists) gc = GameplayCameraManager.Instance.GetFirstCamera();
                Camera cam = gc != null ? gc.GetCamera() : GetActiveCamera();
                if (gc == null || cam == null)
                {
                    _freecamMode = false;
                    SetStatus("Keine aktive Kamera gefunden!");
                    return;
                }

                _freecamGameplayCam = gc;
                _freecamPos = cam.transform.position;
                Vector3 euler = cam.transform.rotation.eulerAngles;
                _freecamYaw = euler.y;
                _freecamPitch = euler.x > 180f ? euler.x - 360f : euler.x;
                _freecamPitch = Mathf.Clamp(_freecamPitch, -89f, 89f);
                _freecamMode = true;

                ApplyFreecamInputLock(localPc, true);
                if (ch != null && GetCurrentDrivenVehicle(localPc) == null)
                {
                    FreezeCharacterBodyForFreecam(ch, true, true);
                }
                if (!_freecamCatalogBuilt) BuildFreecamSpawnCatalog();
                SetStatus("Freecam AN! [" + FormatKeyLabel(_hkFreecamSpawner) + "]: Spawner-Menue fuer NPCs & Props.");
            }
            else
            {
                _freecamMode = false;
                _freecamSpawnerOpen = false;
                ApplyFreecamInputLock(localPc, false);
                if (ch != null)
                {
                    FreezeCharacterBodyForFreecam(ch, false, _flyMode);
                    if (_freecamTpOnExit)
                    {
                        Quaternion exitRot = Quaternion.Euler(0f, _freecamYaw, 0f);
                        TeleportCharacterSafe(localPc, ch, _freecamPos, exitRot);
                        FreezeCharacterBodyForFreecam(ch, false, _flyMode);
                        SetStatus("Freecam AUS! Spieler an Kamera-Position gespawnt.");
                    }
                    else
                    {
                        SetStatus("Freecam AUS!");
                    }
                }
                else
                {
                    SetStatus("Freecam AUS!");
                }
                _freecamGameplayCam = null;
            }
        }

        private void ApplyFreecamPoseToCamera()
        {
            if (!_freecamMode || _freecamGameplayCam == null) return;
            Quaternion rot = Quaternion.Euler(_freecamPitch, _freecamYaw, 0f);
            _freecamGameplayCam.transform.position = _freecamPos;
            _freecamGameplayCam.transform.rotation = rot;
            Camera cam = _freecamGameplayCam.GetCamera();
            if (cam != null && cam.transform != _freecamGameplayCam.transform)
            {
                cam.transform.position = _freecamPos;
                cam.transform.rotation = rot;
            }
        }

        private void UpdateFreecamMovement()
        {
            if (!_freecamMode) return;
            PlayerController localPc = GetLocalPlayerController();
            if (!GameInstance.InstanceExists || localPc == null || _freecamGameplayCam == null)
            {
                SetFreecamMode(false);
                return;
            }

            ApplyFreecamInputLock(localPc, true);

            PlayerCharacter ch = localPc.GetPlayerCharacter();
            if (ch != null && GetCurrentDrivenVehicle(localPc) == null)
            {
                PlayerCharacterMovement pcm = ch.GetPlayerCharacterMovement();
                Rigidbody hip = pcm != null ? pcm.GetHipRigidbody() : null;
                if (hip != null)
                {
                    if (hip.useGravity) hip.useGravity = false;
                    hip.velocity = Vector3.zero;
                }
            }

            if (!_menuVisible && !_freecamSpawnerOpen)
            {
                PlayerControllerInputManager pcim = localPc.GetPlayerControllerInputManager();
                bool uiOpen = pcim != null && pcim.IsCursorShowEnabled();
                if (!uiOpen)
                {
                    if (Cursor.lockState != CursorLockMode.Locked || Cursor.visible)
                    {
                        Cursor.lockState = CursorLockMode.Locked;
                        Cursor.visible = false;
                    }

                    float mx = Input.GetAxisRaw("Mouse X");
                    float my = Input.GetAxisRaw("Mouse Y");
                    _freecamYaw += mx * _freecamMouseSens;
                    _freecamPitch = Mathf.Clamp(_freecamPitch - my * _freecamMouseSens, -89f, 89f);

                    float wheel = Input.GetAxis("Mouse ScrollWheel");
                    if (Mathf.Abs(wheel) > 0.001f)
                    {
                        _freecamSpeed = Mathf.Clamp(_freecamSpeed + wheel * 22f, 5f, 160f);
                    }

                    Quaternion rot = Quaternion.Euler(_freecamPitch, _freecamYaw, 0f);
                    Vector3 fwd = rot * Vector3.forward;
                    Vector3 right = rot * Vector3.right;
                    Vector3 move = Vector3.zero;
                    if (Input.GetKey(KeyCode.W)) move += fwd;
                    if (Input.GetKey(KeyCode.S)) move -= fwd;
                    if (Input.GetKey(KeyCode.D)) move += right;
                    if (Input.GetKey(KeyCode.A)) move -= right;
                    if (Input.GetKey(KeyCode.Space)) move += Vector3.up;
                    if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.Q)) move -= Vector3.up;
                    if (move.sqrMagnitude > 0.001f) move.Normalize();

                    float mult = Input.GetKey(KeyCode.LeftShift) ? 2.5f : 1f;
                    _freecamPos += move * (_freecamSpeed * mult * Time.unscaledDeltaTime);
                }
            }
            else if (_freecamSpawnerOpen && !_menuVisible)
            {
                if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }

            ApplyFreecamPoseToCamera();
        }

        private static bool TryRaycastIgnoringTransforms(Ray ray, float maxDist, Transform ignoreA, Transform ignoreB, out RaycastHit bestHit)
        {
            bestHit = default(RaycastHit);
            RaycastHit[] hits = Physics.RaycastAll(ray, maxDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (hits == null || hits.Length == 0) return false;

            bool found = false;
            float bestDist = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit h = hits[i];
                if (h.collider == null || h.distance < 0.05f) continue;
                Transform tr = h.collider.transform;
                if (ignoreA != null && (tr == ignoreA || tr.IsChildOf(ignoreA))) continue;
                if (ignoreB != null && (tr == ignoreB || tr.IsChildOf(ignoreB))) continue;
                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    bestHit = h;
                    found = true;
                }
            }
            return found;
        }

        private static bool TryRaycastIgnoringLocal(Ray ray, float maxDist, out RaycastHit bestHit)
        {
            PlayerController localPc = GetLocalPlayerController();
            PlayerCharacter localCh = localPc != null ? localPc.GetPlayerCharacter() : null;
            Transform localTr = localCh != null ? localCh.transform : null;
            PlayerVehicle drv = localPc != null ? GetCurrentDrivenVehicle(localPc) : null;
            Transform vehTr = drv != null ? drv.transform : null;
            return TryRaycastIgnoringTransforms(ray, maxDist, localTr, vehTr, out bestHit);
        }

        private static bool EvaluateSpawnPose(PlayerController pc, float forwardDist, float upOffset, bool snapToGround, bool allowNormalCamAim, out Vector3 spawnPos, out Vector3 groundPos, out bool hasSolidGround, out bool blockedWall, out Vector3 flatFwd, out Vector3 right, out Quaternion yawRot)
        {
            spawnPos = Vector3.zero;
            groundPos = Vector3.zero;
            hasSolidGround = false;
            blockedWall = false;
            flatFwd = Vector3.forward;
            right = Vector3.right;
            yawRot = Quaternion.identity;

            bool isLocal = (pc == null || pc.IsLocal());
            if (Instance != null && Instance._freecamMode && Instance._freecamSpawnAtCam && isLocal)
            {
                Quaternion camRot = Quaternion.Euler(Instance._freecamPitch, Instance._freecamYaw, 0f);
                Vector3 camFwd = camRot * Vector3.forward;
                flatFwd = new Vector3(camFwd.x, 0f, camFwd.z);
                if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;
                flatFwd.Normalize();
                right = Vector3.Cross(Vector3.up, flatFwd).normalized;
                yawRot = Quaternion.LookRotation(right, Vector3.up);

                RaycastHit hit;
                float rayLen = Mathf.Max(14f, forwardDist + 8f);
                Ray fwdRay = new Ray(Instance._freecamPos + camFwd * 1.1f, camFwd);
                if (TryRaycastIgnoringLocal(fwdRay, rayLen, out hit))
                {
                    float pullBack = forwardDist >= 4.0f ? 1.5f : 0.45f;
                    spawnPos = hit.point - camFwd * pullBack + Vector3.up * upOffset;
                    blockedWall = hit.distance < 2.2f && Vector3.Dot(hit.normal, Vector3.up) < 0.45f;
                    RaycastHit downHit;
                    if (TryRaycastIgnoringLocal(new Ray(spawnPos + Vector3.up * 1.5f, Vector3.down), 7.0f, out downHit))
                    {
                        groundPos = downHit.point;
                        hasSolidGround = true;
                    }
                    else
                    {
                        groundPos = hit.point;
                        hasSolidGround = Vector3.Dot(hit.normal, Vector3.up) >= 0.45f;
                    }
                }
                else
                {
                    Vector3 cand = Instance._freecamPos + camFwd * forwardDist + Vector3.up * (upOffset * 0.35f);
                    RaycastHit downHit;
                    if (TryRaycastIgnoringLocal(new Ray(cand + Vector3.up * 1.5f, Vector3.down), 8.5f, out downHit))
                    {
                        groundPos = downHit.point;
                        hasSolidGround = true;
                        spawnPos = snapToGround ? (downHit.point + Vector3.up * upOffset) : cand;
                    }
                    else
                    {
                        spawnPos = cand;
                        groundPos = cand - Vector3.up * upOffset;
                        hasSolidGround = false;
                    }
                }
                return true;
            }

            if (allowNormalCamAim && isLocal && Instance != null && Instance._vehCamAimNoFreecam)
            {
                Camera cam = GetActiveCamera();
                if (cam != null)
                {
                    Vector3 camFwd = cam.transform.forward;
                    flatFwd = new Vector3(camFwd.x, 0f, camFwd.z);
                    if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;
                    flatFwd.Normalize();
                    right = Vector3.Cross(Vector3.up, flatFwd).normalized;
                    yawRot = Quaternion.LookRotation(right, Vector3.up);

                    Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                    RaycastHit camHit;
                    if (TryRaycastIgnoringLocal(ray, 26f, out camHit))
                    {
                        float pullBack = Vector3.Dot(camHit.normal, Vector3.up) < 0.45f ? 1.6f : 0.25f;
                        spawnPos = camHit.point - camFwd * pullBack + Vector3.up * upOffset;
                        blockedWall = camHit.distance < 3.0f && Vector3.Dot(camHit.normal, Vector3.up) < 0.45f;
                        RaycastHit gHit;
                        if (TryRaycastIgnoringLocal(new Ray(spawnPos + Vector3.up * 1.5f, Vector3.down), 7.5f, out gHit))
                        {
                            groundPos = gHit.point;
                            hasSolidGround = true;
                        }
                        else
                        {
                            groundPos = camHit.point;
                            hasSolidGround = Vector3.Dot(camHit.normal, Vector3.up) >= 0.45f;
                        }
                        return true;
                    }
                }
            }

            PlayerCharacter ch = pc != null ? pc.GetPlayerCharacter() : null;
            if (ch == null) return false;

            flatFwd = ch.GetPlayerForward();
            flatFwd.y = 0f;
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;
            flatFwd.Normalize();
            right = Vector3.Cross(Vector3.up, flatFwd).normalized;
            yawRot = Quaternion.LookRotation(right, Vector3.up);
            Vector3 playerPos = ch.GetPlayerPosition();

            RaycastHit wallHit;
            if (TryRaycastIgnoringLocal(new Ray(playerPos + Vector3.up * 1.0f, flatFwd), forwardDist, out wallHit))
            {
                blockedWall = wallHit.distance < (forwardDist - 0.5f) && Vector3.Dot(wallHit.normal, Vector3.up) < 0.45f;
            }

            spawnPos = playerPos + flatFwd * forwardDist + Vector3.up * upOffset;
            RaycastHit floorHit;
            if (TryRaycastIgnoringLocal(new Ray(spawnPos + Vector3.up * 1.5f, Vector3.down), 7.5f, out floorHit))
            {
                groundPos = floorHit.point;
                hasSolidGround = true;
            }
            else
            {
                groundPos = spawnPos - Vector3.up * upOffset;
                hasSolidGround = false;
            }
            return true;
        }

        private static bool ResolveLocalOrFreecamSpawnPose(PlayerController pc, float forwardDist, float upOffset, bool snapToGround, out Vector3 spawnPos, out Vector3 flatFwd, out Vector3 right, out Quaternion yawRot, bool allowNormalCamAim = false)
        {
            Vector3 groundPos;
            bool hasGround, blockedWall;
            return EvaluateSpawnPose(pc, forwardDist, upOffset, snapToGround, allowNormalCamAim, out spawnPos, out groundPos, out hasGround, out blockedWall, out flatFwd, out right, out yawRot);
        }

        private static bool IsLocalCharacter(PlayerCharacter ch)
        {
            if (ch == null) return false;
            PlayerController pc = ch.GetPlayerController();
            return pc != null && pc.IsLocal();
        }

        private static bool IsLocalRagdoll(RagdollController rc)
        {
            if (rc == null || !GameInstance.InstanceExists) return false;
            List<PlayerController> locals = GameInstance.Instance.GetLocalPlayerControllers();
            if (locals == null) return false;
            for (int i = 0; i < locals.Count; i++)
            {
                PlayerCharacter ch = locals[i] != null ? locals[i].GetPlayerCharacter() : null;
                if (ch != null && ch.GetRagdollController() == rc) return true;
            }
            return false;
        }

        private static bool IsLocalMovement(PlayerCharacterMovement pcm)
        {
            if (pcm == null || !GameInstance.InstanceExists) return false;
            List<PlayerController> locals = GameInstance.Instance.GetLocalPlayerControllers();
            if (locals == null) return false;
            for (int i = 0; i < locals.Count; i++)
            {
                PlayerCharacter ch = locals[i] != null ? locals[i].GetPlayerCharacter() : null;
                if (ch != null && ch.GetPlayerCharacterMovement() == pcm) return true;
            }
            return false;
        }

        private static RemotePlayerModState FindRemoteStateByChar(PlayerCharacter ch)
        {
            if (Instance == null || ch == null || Instance._remoteMods.Count == 0) return null;
            PlayerController pc = ch.GetPlayerController();
            if (pc == null || pc.networkObject == null) return null;
            RemotePlayerModState st;
            return Instance._remoteMods.TryGetValue(pc.networkObject.GetNetworkID(), out st) ? st : null;
        }

        private static bool HasCharacterGodmode(PlayerCharacter ch)
        {
            if (ch == null) return false;
            if (_godmode && IsLocalCharacter(ch)) return true;
            RemotePlayerModState st = FindRemoteStateByChar(ch);
            return st != null && st.Godmode;
        }

        private static bool HasRagdollProtection(RagdollController rc)
        {
            if (rc == null || !GameInstance.InstanceExists) return false;
            if ((_godmode || (Instance != null && Instance._noRagdoll)) && IsLocalRagdoll(rc)) return true;
            if (Instance == null || Instance._remoteMods.Count == 0) return false;
            List<PlayerController> all = GameInstance.Instance.GetPlayerControllers();
            if (all == null) return false;
            for (int i = 0; i < all.Count; i++)
            {
                PlayerCharacter ch = all[i] != null ? all[i].GetPlayerCharacter() : null;
                if (ch != null && ch.GetRagdollController() == rc)
                {
                    RemotePlayerModState st = FindRemoteStateByChar(ch);
                    return st != null && (st.Godmode || st.NoRagdoll);
                }
            }
            return false;
        }

        private static bool HasMovementProtection(PlayerCharacterMovement pcm, bool requireGodmodeOnly)
        {
            if (pcm == null || !GameInstance.InstanceExists) return false;
            bool localFlag = requireGodmodeOnly ? _godmode : (_godmode || (Instance != null && Instance._noRagdoll));
            if (localFlag && IsLocalMovement(pcm)) return true;
            if (Instance == null || Instance._remoteMods.Count == 0) return false;
            List<PlayerController> all = GameInstance.Instance.GetPlayerControllers();
            if (all == null) return false;
            for (int i = 0; i < all.Count; i++)
            {
                PlayerCharacter ch = all[i] != null ? all[i].GetPlayerCharacter() : null;
                if (ch != null && ch.GetPlayerCharacterMovement() == pcm)
                {
                    RemotePlayerModState st = FindRemoteStateByChar(ch);
                    if (st == null) return false;
                    return requireGodmodeOnly ? st.Godmode : (st.Godmode || st.NoRagdoll);
                }
            }
            return false;
        }

        public static bool Prefix_Kill(PlayerCharacter __instance)
        {
            if (HasCharacterGodmode(__instance)) return false;
            return true;
        }

        public static bool Prefix_Knockout(RagdollController __instance)
        {
            if (HasRagdollProtection(__instance)) return false;
            return true;
        }

        public static bool Prefix_MoveKnockout(PlayerCharacterMovement __instance)
        {
            if (HasMovementProtection(__instance, false)) return false;
            return true;
        }

        private static IEnumerator EmptyCoroutine()
        {
            yield break;
        }

        public static bool Prefix_SimulateDrowning(PlayerCharacterMovement __instance, ref IEnumerator __result)
        {
            if (HasMovementProtection(__instance, true))
            {
                __result = EmptyCoroutine();
                return false;
            }
            return true;
        }

        public static bool Prefix_GetMaxAllowedPlayers(ref int __result)
        {
            if (_activeLobbySize > 0)
            {
                __result = _activeLobbySize;
                return false;
            }
            return true;
        }

        public static void Prefix_WnmHostServer(ref int __1)
        {
            if (_activeLobbySize > 0) __1 = _activeLobbySize;
        }

        public static void Prefix_NetworkHostServer(ref int __0)
        {
            if (_activeLobbySize > 0) __0 = _activeLobbySize;
        }

        public static void Prefix_EOSHostServer(ref int __0)
        {
            if (_activeLobbySize > 0) __0 = Math.Max(1, Math.Min(_activeLobbySize, 64));
        }

        public static void Prefix_EOSCreateSession(ref uint __1)
        {
            if (_activeLobbySize > 0) __1 = (uint)Math.Max(1, Math.Min(_activeLobbySize, 64));
        }

        public static void Prefix_SetServerName(ref string __0)
        {
            if (!string.IsNullOrEmpty(_activeLobbyName))
            {
                __0 = ResolveLobbyName(_activeLobbyName);
            }
        }

        public static void Prefix_EOSAddAttribute(string __1, ref Epic.OnlineServices.Sessions.AttributeDataValue __2)
        {
            if (__1 == "SERVER_NAME" && !string.IsNullOrEmpty(_activeLobbyName))
            {
                __2 = ResolveLobbyName(_activeLobbyName);
            }
        }

        private static string ResolveLobbyName(string template)
        {
            if (string.IsNullOrEmpty(template)) return "Talentless Lobby";
            string playerName = "";
            try
            {
                PlayerController lpc = GetLocalPlayerController();
                if (lpc != null)
                {
                    string pn = lpc.GetPlayerName();
                    if (!string.IsNullOrEmpty(pn)) playerName = pn;
                }
            }
            catch { }
            if (string.IsNullOrEmpty(playerName))
            {
                try
                {
                    if (HawkNetworkManager.InstanceExists)
                    {
                        string n = HawkNetworkManager.DefaultInstance.GetMyPlayerName();
                        if (!string.IsNullOrEmpty(n)) playerName = n;
                    }
                }
                catch { }
            }
            if (string.IsNullOrEmpty(playerName))
            {
                try
                {
                    foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        Type st = asm.GetType("SteamP2PNetworkManager");
                        if (st != null)
                        {
                            PropertyInfo pi = st.GetProperty("SteamInstance", BindingFlags.Public | BindingFlags.Static);
                            object inst = pi != null ? pi.GetValue(null, null) : null;
                            if (inst != null)
                            {
                                MethodInfo mi = st.GetMethod("GetMyPlayerName", BindingFlags.Public | BindingFlags.Instance);
                                string sn = mi != null ? (mi.Invoke(inst, null) as string) : null;
                                if (!string.IsNullOrEmpty(sn)) { playerName = sn; break; }
                            }
                        }
                        Type eu = asm.GetType("EOSUserInterface");
                        if (eu != null)
                        {
                            PropertyInfo lpi = eu.GetProperty("LocalUser", BindingFlags.Public | BindingFlags.Static);
                            object lu = lpi != null ? lpi.GetValue(null, null) : null;
                            if (lu != null)
                            {
                                PropertyInfo dpi = lu.GetType().GetProperty("DisplayName", BindingFlags.Public | BindingFlags.Instance);
                                string dn = dpi != null ? (dpi.GetValue(lu, null) as string) : null;
                                if (!string.IsNullOrEmpty(dn)) { playerName = dn; break; }
                            }
                        }
                    }
                }
                catch { }
            }
            if (string.IsNullOrEmpty(playerName)) playerName = "Host";
            return template.Replace("%{Player.Name}", playerName);
        }

        private void TryRegisterToolzCommands()
        {
            try
            {
                Assembly toolzAsm = null;
                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (string.Equals(asm.GetName().Name, "tdToolz", StringComparison.OrdinalIgnoreCase))
                    {
                        toolzAsm = asm;
                        break;
                    }
                }
                if (toolzAsm == null) return;

                Type tzCommandsType = toolzAsm.GetType("traubedev.Toolz.Tz_Core.TZCommands");
                Type tzChatType = toolzAsm.GetType("traubedev.Toolz.Tz_Chat.TZChat");
                if (tzChatType != null)
                {
                    _chatSystemMessageMethod = tzChatType.GetMethod("SystemMessage", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(string) }, null);
                    MethodInfo sendMethod = tzChatType.GetMethod("Send", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(string) }, null);
                    if (sendMethod != null && _harmony != null)
                    {
                        _harmony.Patch(sendMethod, postfix: new HarmonyMethod(typeof(TalentlessMenuPlugin), "Postfix_TZChatSend"));
                    }
                }
                if (tzCommandsType == null) return;

                MethodInfo regMethod = tzCommandsType.GetMethod(
                    "RegisterChatCommand",
                    BindingFlags.Public | BindingFlags.Static,
                    null,
                    new Type[] { typeof(string), typeof(Action<string[]>), typeof(string), typeof(string[]) },
                    null
                );
                if (regMethod == null) return;

                regMethod.Invoke(null, new object[]
                {
                    "cash",
                    new Action<string[]>(OnCashChatCommand),
                    "Spawnt einen Geldsack mit Wunschwert: /cash <Betrag>",
                    new string[] { "moneybag", "geld" }
                });

                regMethod.Invoke(null, new object[]
                {
                    "artefakte",
                    new Action<string[]>(delegate(string[] args)
                    {
                        _currentTab = 5;
                        if (!_menuVisible) ToggleMenu("ChatCmd:/artefakte");
                    }),
                    "Oeffnet den Artefakt Spawner im Talentless Menu.",
                    new string[] { "artifacts", "artifact", "artefakt" }
                });

                regMethod.Invoke(null, new object[]
                {
                    "talentless",
                    new Action<string[]>(delegate(string[] args) { ToggleMenu("ChatCmd:/talentless"); }),
                    "Oeffnet/schliesst das Talentless Menu (F2).",
                    new string[] { "tm" }
                });
            }
            catch { }
        }

        private void ReplyChat(string text)
        {
            try
            {
                if (_chatSystemMessageMethod != null) _chatSystemMessageMethod.Invoke(null, new object[] { text });
            }
            catch { }
        }

        private void OnCashChatCommand(string[] args)
        {
            if (!IsServerOrSingleplayer())
            {
                ReplyChat("Nur der Host kann Geldsaecke spawnen!");
                return;
            }
            int amount;
            if (args == null || args.Length == 0 || !TryParseAmount(args[0], out amount))
            {
                ReplyChat("Nutzung: /cash <Betrag> (z.B. /cash 50000)");
                return;
            }
            string msg;
            SpawnMoneyBag(GetLocalPlayerController(), amount, out msg);
            ReplyChat(msg);
        }

        private void ToggleMenu(string source = "Unknown")
        {
            if (_lastMenuToggleFrame == Time.frameCount || Time.unscaledTime - _lastMenuToggleTime < 0.08f) return;
            _lastMenuToggleFrame = Time.frameCount;
            _lastMenuToggleTime = Time.unscaledTime;

            _menuVisible = !_menuVisible;
            if (_menuVisible)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                _menuAnim = _uiAnimations ? Mathf.Max(_menuAnim, 0.28f) : 1f;
                _focusMenuNextGui = true;
            }
            else
            {
                if (GameInstance.InstanceExists)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                else
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }

            if (_menuVisible && !_introLoadingDone && !_introLoadingStarted)
            {
                _introLoadingStarted = true;
                _introLoadingProgress = 0f;
            }
            if (_menuVisible && _locations.Count == 0)
            {
                ScanLocations();
            }
            if (_menuVisible && _currentTab == 9 && _secretsList.Count == 0)
            {
                ScanSecrets(false);
            }
            if (_menuVisible)
            {
                RefreshMinigameCatalog(true);
            }
            Logger.LogInfo("Menu " + (_menuVisible ? "geoeffnet" : "geschlossen") + " (" + source + ")");
        }

        private void Update()
        {
            if (!_loggedFirstUpdate)
            {
                _loggedFirstUpdate = true;
                Logger.LogInfo("Talentless Menu Update() aktiv! (Hotkey: " + FormatKeyLabel(_hkMenu) + " / Einfg)");
            }

            if (_menuVisible && _introLoadingStarted && !_introLoadingDone)
            {
                float dtLoad = Mathf.Max(Time.unscaledDeltaTime, 0.01f);
                _introLoadingProgress = Mathf.MoveTowards(_introLoadingProgress, 1f, dtLoad * 0.46f);
                if (_introLoadingProgress >= 1f)
                {
                    _introLoadingDone = true;
                    _introLoadingStarted = false;
                    _tabSwitchAnim = 0f;
                }
            }

            if (_uiAnimations)
            {
                float dtAnim = Mathf.Max(Time.unscaledDeltaTime, 0.012f);
                float targetMenu = _menuVisible ? 1f : 0f;
                if (Mathf.Abs(_menuAnim - targetMenu) > 0.001f)
                {
                    _menuAnim = Mathf.MoveTowards(_menuAnim, targetMenu, dtAnim * 7.2f);
                }
                if (_tabSwitchAnim < 1f)
                {
                    _tabSwitchAnim = Mathf.MoveTowards(_tabSwitchAnim, 1f, dtAnim * 6.8f);
                }
            }
            else
            {
                _menuAnim = _menuVisible ? 1f : 0f;
                _tabSwitchAnim = 1f;
            }

            if (_configSaveDirty && Time.unscaledTime >= _configSaveDueTime)
            {
                FlushPersistentSettings(true);
            }

            if (_listeningHotkeyIndex < 0)
            {
                if (_puppetTarget != null && GetKeyOrMouseDown(KeyCode.Escape))
                {
                    _suppressPauseUntilTime = Time.unscaledTime + 0.35f;
                    StopPuppetMode("ESC");
                }
                if (_freecamMode && !_menuVisible)
                {
                    if (_freecamSpawnerOpen && GetKeyOrMouseDown(KeyCode.Escape))
                    {
                        _suppressPauseUntilTime = Time.unscaledTime + 0.35f;
                        ToggleFreecamSpawner(false, "Update:ESC");
                    }
                    else if (GetKeyOrMouseDown(_hkFreecamSpawner) && !(_freecamSpawnerOpen && IsFreecamSpawnerSearchFocused()))
                    {
                        ToggleFreecamSpawner(!_freecamSpawnerOpen, "Update:" + _hkFreecamSpawner);
                    }
                }
                if (GetKeyOrMouseDown(_hkMenu)) ToggleMenu("Update:" + _hkMenu);
                else if (_hkMenu == KeyCode.F2 && GetKeyOrMouseDown(KeyCode.Insert)) ToggleMenu("Update:Insert");
                bool allowFreecamWhileOpen = (_hkFreecam >= KeyCode.F1 && _hkFreecam <= KeyCode.F15) || (_hkFreecam == KeyCode.Insert);
                if ((!_menuVisible || allowFreecamWhileOpen) && GetKeyOrMouseDown(_hkFreecam)) SetFreecamMode(!_freecamMode);
                if (GetKeyOrMouseDown(_hkSavePos)) SaveWaypoint();
                if (GetKeyOrMouseDown(_hkLoadPos)) LoadWaypoint();
                if (GetKeyOrMouseDown(_hkMoneyCannon) && _moneyCannonHotkey) FireMoneyCannon(1);
                if (GetKeyOrMouseDown(_hkExplosion)) TriggerCrosshairExplosion();
                if (GetKeyOrMouseDown(_hkLightning)) TriggerCrosshairLightning();
                if (!_menuVisible && !_freecamSpawnerOpen && GetKeyOrMouseDown(_hkCrosshairTroll)) TriggerCrosshairTroll();
            }

            if (!_menuVisible && !_freecamSpawnerOpen && _puppetTarget == null && _crosshairExplosionMode && Input.GetMouseButtonDown(0))
            {
                TriggerCrosshairExplosion();
            }
            if (!_menuVisible && !_freecamSpawnerOpen && _puppetTarget == null && _crosshairLightningMode && Input.GetMouseButtonDown(1))
            {
                TriggerCrosshairLightning();
            }

            if (_gravityGunMode) UpdateGravityGun();
            if (_freecamMode) UpdateFreecamMovement();
            if (_puppetTarget != null) UpdatePuppetMode();

            if (_espPlayers || _espPresents || _espArtifacts || _espSecrets)
            {
                if (Time.unscaledTime >= _nextEspRefreshTime)
                {
                    _nextEspRefreshTime = Time.unscaledTime + 1.2f;
                    RefreshEspCache();
                }
            }

            if (_statusTimer > 0f)
            {
                _statusTimer -= Time.unscaledDeltaTime;
                if (_statusTimer <= 0f) _statusMessage = "";
            }

            ApplyContinuousSelfCheats();
            ApplyContinuousChaosCheats();
            ApplyContinuousRemoteMods(false);
            UpdateRainbowVehicles();
            UpdateMinigameDetectionAndBots(false);
        }

        private void FixedUpdate()
        {
            ApplyContinuousRemoteMods(true);
            UpdateMinigameDetectionAndBots(true);
        }

        private void LateUpdate()
        {
            if (_freecamMode) ApplyFreecamPoseToCamera();
            else if (_puppetTarget != null) ApplyPuppetPoseToCamera();
        }

        private void ApplyContinuousSelfCheats()
        {
            PlayerController localPc = GetLocalPlayerController();
            if (localPc == null) return;
            PlayerCharacter ch = localPc.GetPlayerCharacter();
            if (ch == null) return;
            PlayerCharacterMovement pcm = ch.GetPlayerCharacterMovement();
            RagdollController rc = ch.GetRagdollController();

            if (pcm != null)
            {
                if (Math.Abs(pcm.GetSpeedMultiplier() - _speedMultiplier) > 0.01f) pcm.SetSpeedMultiplier(_speedMultiplier);
                if (Math.Abs(pcm.GetJumpMultiplier() - _jumpMultiplier) > 0.01f) pcm.SetJumpMultiplier(_jumpMultiplier);
            }

            // Player scale & Big Head
            Vector3 targetScale = Vector3.one * _playerScale;
            if (ch.transform.localScale != targetScale)
            {
                ch.transform.localScale = targetScale;
            }
            PlayerBody body = ch.GetPlayerBody();
            if (body != null && body.GetHead() != null)
            {
                Vector3 headTarget = _bigHead ? Vector3.one * 2.5f : Vector3.one;
                Transform headTr = body.GetHead().transform;
                if (headTr.localScale != headTarget) headTr.localScale = headTarget;
            }

            // Anti-Grab protection
            if (body != null)
            {
                if (_antiGrab)
                {
                    body.SetGrabable(false);
                    if (body.IsBeingGrabbed()) body.ForceUngrab();
                    _appliedAntiGrabState = true;
                }
                else if (_appliedAntiGrabState)
                {
                    body.SetGrabable(true);
                    _appliedAntiGrabState = false;
                }
            }

            // Rainbow Skin Loop
            if (_rainbowSkin && Time.time - _lastRainbowSkinTime > 0.14f)
            {
                _lastRainbowSkinTime = Time.time;
                _rainbowSkinHue = (_rainbowSkinHue + 0.03f) % 1f;
                CharacterCustomize cc = ch.GetPlayerCharacterCustomize();
                if (cc != null) cc.SetCharacterColor(Color.HSVToRGB(_rainbowSkinHue, 0.9f, 1f), false, 999f);
            }

            if (rc != null)
            {
                if (_noRagdoll)
                {
                    if (!rc.IsRagdollStateLocked()) rc.LockRagdollState(this);
                }
                else
                {
                    if (rc.IsRagdollStateLocked()) rc.UnlockRagdollState(this);
                }
                if (_godmode) rc.ResetKnockoutTime();
            }

            if (_infiniteJump && !_flyMode && !_freecamMode && !_noClip && pcm != null && Input.GetKeyDown(KeyCode.Space))
            {
                Rigidbody hip = pcm.GetHipRigidbody();
                if (hip != null && !pcm.IsGrounded())
                {
                    Vector3 v = hip.velocity;
                    v.y = 11f * _jumpMultiplier;
                    hip.velocity = v;
                }
            }

            if (_flyMode && !_freecamMode && pcm != null)
            {
                Rigidbody hip = pcm.GetHipRigidbody();
                if (hip != null)
                {
                    Rigidbody[] bodies = ch.GetComponentsInChildren<Rigidbody>();
                    for (int i = 0; i < bodies.Length; i++)
                    {
                        if (bodies[i] != null && bodies[i].useGravity) bodies[i].useGravity = false;
                    }

                    Camera cam = Camera.main;
                    Transform camTr = cam != null ? cam.transform : ch.transform;
                    Vector3 dir = Vector3.zero;
                    if (Input.GetKey(KeyCode.W)) dir += camTr.forward;
                    if (Input.GetKey(KeyCode.S)) dir -= camTr.forward;
                    if (Input.GetKey(KeyCode.D)) dir += camTr.right;
                    if (Input.GetKey(KeyCode.A)) dir -= camTr.right;
                    if (Input.GetKey(KeyCode.Space)) dir += Vector3.up;
                    if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C)) dir -= Vector3.up;

                    float mult = Input.GetKey(KeyCode.LeftShift) ? 2.2f : 1f;
                    if (dir.sqrMagnitude > 0.001f) dir.Normalize();

                    hip.velocity = dir * (_flySpeed * mult);
                }
            }

            if (_noClip && pcm != null && pcm.IsNoClipEnabled())
            {
                if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C))
                {
                    ch.transform.position -= Vector3.up * (_flySpeed * 0.5f * Time.deltaTime);
                }
            }

            // Vehicle Godmode, Auto-Flip & Boost
            PlayerVehicle drv = GetCurrentDrivenVehicle(localPc);
            if (_lastIndestructableVehicle != null && (_lastIndestructableVehicle != drv || !_vehicleGodmode))
            {
                try { _lastIndestructableVehicle.SetIndestructable(this, false); } catch { }
                _lastIndestructableVehicle = null;
            }
            if (_vehicleGodmode && drv != null)
            {
                try
                {
                    if (!drv.IsIndestructable()) drv.SetIndestructable(this, true);
                    _lastIndestructableVehicle = drv;
                }
                catch { }
            }
            if (_vehicleAutoFlip && drv != null && Time.time - _lastAutoFlipTime > 1.2f)
            {
                if (Vector3.Dot(drv.transform.up, Vector3.up) < 0.25f)
                {
                    _lastAutoFlipTime = Time.time;
                    FlipVehicleUpright(drv);
                }
            }
            if (!_menuVisible && _vehicleBoost && drv != null)
            {
                PlayerVehicleMovement pvm = drv.GetVehicleMovementBase();
                Rigidbody vrb = pvm != null ? pvm.GetRigidbody() : null;
                if (vrb != null)
                {
                    if (Input.GetKey(KeyCode.LeftShift))
                    {
                        vrb.AddForce(drv.transform.forward * _vehicleBoostPower, ForceMode.Acceleration);
                    }
                    if (Input.GetKeyDown(KeyCode.F))
                    {
                        vrb.AddForce(Vector3.up * 16f, ForceMode.VelocityChange);
                    }
                }
            }
        }

        private void ApplyContinuousChaosCheats()
        {
            if (!GameInstance.InstanceExists) return;

            // Disco World Fog & Lighting
            if (_discoWorldMode)
            {
                DayNightCycle dnc = DayNightCycle.InstanceExists ? DayNightCycle.Instance : null;
                PlayerController localPc = GetLocalPlayerController();
                if (dnc != null && localPc != null)
                {
                    _discoHue = (_discoHue + Time.deltaTime * 0.45f) % 1f;
                    Color neon = Color.HSVToRGB(_discoHue, 0.92f, 0.95f);
                    dnc.SetUseOverrideFogColor(localPc, true);
                    dnc.SetOverrideFogColor(localPc, neon);
                    dnc.SetUseOverrideLightColor(localPc, true, neon);
                    _discoOverrideActive = true;
                }
            }
            else if (_discoOverrideActive)
            {
                ResetDiscoWorldOverride();
            }

            // Lightning Storm
            if (_lightningStorm && IsServerOrSingleplayer() && WeatherSystem.InstanceExists && Time.time - _lastLightningStormTime > 0.35f)
            {
                _lastLightningStormTime = Time.time;
                PlayerController localPc = GetLocalPlayerController();
                PlayerCharacter myChar = localPc != null ? localPc.GetPlayerCharacter() : null;
                if (myChar != null)
                {
                    Vector3 center = myChar.GetPlayerPosition();
                    Vector3 strikePos = center + new Vector3(UnityEngine.Random.Range(-42f, 42f), 0f, UnityEngine.Random.Range(-42f, 42f));
                    StrikeLightningAt(strikePos);
                }
            }

            // Explosive Touch
            if (_explosiveTouch && Time.time - _lastExplosiveTouchTime > 0.35f)
            {
                PlayerController localPc = GetLocalPlayerController();
                PlayerCharacter myChar = localPc != null ? localPc.GetPlayerCharacter() : null;
                if (myChar != null)
                {
                    Vector3 myPos = myChar.GetPlayerPosition();
                    List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
                    for (int i = 0; i < players.Count; i++)
                    {
                        PlayerController p = players[i];
                        if (p == null || p.IsLocal()) continue;
                        PlayerCharacter ch = p.GetPlayerCharacter();
                        if (ch != null && Vector3.Distance(myPos, ch.GetPlayerPosition()) < 2.2f)
                        {
                            _lastExplosiveTouchTime = Time.time;
                            TriggerExplosionAt(ch.GetPlayerPosition(), _explosionForce, _explosionRadius);
                            break;
                        }
                    }
                }
            }

            // Keep frozen players frozen
            if (_frozenPlayerNetIds.Count > 0 && IsServerOrSingleplayer())
            {
                List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
                for (int i = 0; i < players.Count; i++)
                {
                    PlayerController p = players[i];
                    if (p == null || p.IsLocal() || p.networkObject == null) continue;
                    if (_frozenPlayerNetIds.Contains(p.networkObject.GetNetworkID()))
                    {
                        PlayerCharacter ch = p.GetPlayerCharacter();
                        PlayerCharacterMovement pcm = ch != null ? ch.GetPlayerCharacterMovement() : null;
                        if (pcm != null && pcm.GetHipRigidbody() != null)
                        {
                            Rigidbody rb = pcm.GetHipRigidbody();
                            rb.velocity = Vector3.zero;
                            rb.angularVelocity = Vector3.zero;
                        }
                    }
                }
            }

            // Player Orbit / Magnet
            if (_playerOrbitMode && IsServerOrSingleplayer() && Time.time - _lastOrbitUpdateTime > 0.08f)
            {
                _lastOrbitUpdateTime = Time.time;
                _orbitAngle += 0.14f;
                PlayerController localPc = GetLocalPlayerController();
                PlayerCharacter myChar = localPc != null ? localPc.GetPlayerCharacter() : null;
                List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
                if (myChar != null && players != null)
                {
                    Vector3 center = myChar.GetPlayerPosition();
                    List<PlayerController> remotes = new List<PlayerController>();
                    for (int i = 0; i < players.Count; i++)
                    {
                        if (players[i] != null && !players[i].IsLocal() && players[i].GetPlayerCharacter() != null) remotes.Add(players[i]);
                    }
                    for (int i = 0; i < remotes.Count; i++)
                    {
                        float ang = _orbitAngle + (i * (Mathf.PI * 2f) / Math.Max(1, remotes.Count));
                        Vector3 dest = center + new Vector3(Mathf.Cos(ang) * _orbitRadius, 0.9f, Mathf.Sin(ang) * _orbitRadius);
                        TeleportCharacterSafe(remotes[i], remotes[i].GetPlayerCharacter(), dest, myChar.GetPlayerRotation());
                    }
                }
            }

            // Money Rain over all players
            if (_moneyRainMode && IsServerOrSingleplayer() && Time.time - _lastMoneyRainTime > 0.45f)
            {
                _lastMoneyRainTime = Time.time;
                int bagVal;
                if (!TryParseAmount(_bagAmountInput, out bagVal)) bagVal = 10000;
                List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
                if (players != null)
                {
                    int spawned = 0;
                    for (int i = 0; i < players.Count; i++)
                    {
                        PlayerController p = players[i];
                        PlayerCharacter ch = p != null ? p.GetPlayerCharacter() : null;
                        if (ch == null) continue;
                        Vector3 randOffset = new Vector3(UnityEngine.Random.Range(-1.8f, 1.8f), UnityEngine.Random.Range(4.5f, 7.0f), UnityEngine.Random.Range(-1.8f, 1.8f));
                        SpawnMoneyBagAt(ch.GetPlayerPosition() + randOffset, bagVal);
                        spawned++;
                        if (spawned >= 8) break;
                    }
                }
            }

            // Auto-collect nearby presents
            if (_autoCollectNearby && Time.time - _lastAutoCollectTime > 0.55f)
            {
                _lastAutoCollectTime = Time.time;
                CollectNearbyLoadedPresentsInternal(false);
            }

            // Live animated Rainbow overhead name
            if (_rainbowOverheadLoop && IsServerOrSingleplayer() && Time.time - _lastRainbowNameTime > 0.4f)
            {
                _lastRainbowNameTime = Time.time;
                PlayerController localPc = GetLocalPlayerController();
                if (localPc != null)
                {
                    if (string.IsNullOrEmpty(_savedOriginalName)) _savedOriginalName = SafeGetPlayerName(localPc);
                    string baseText = !string.IsNullOrWhiteSpace(_overheadNameInput) ? StripColorTags(_overheadNameInput) : _savedOriginalName;
                    if (!string.IsNullOrWhiteSpace(baseText))
                    {
                        _rainbowNameOffset++;
                        localPc.SetServerPlayerName(MakeRainbowString(baseText, _rainbowNameOffset));
                    }
                }
            }
        }

        private void ResetDiscoWorldOverride()
        {
            _discoOverrideActive = false;
            try
            {
                if (DayNightCycle.InstanceExists && GameInstance.InstanceExists)
                {
                    PlayerController lpc = GetLocalPlayerController();
                    if (lpc != null)
                    {
                        DayNightCycle.Instance.SetUseOverrideFogColor(lpc, false);
                        DayNightCycle.Instance.SetUseOverrideLightColor(lpc, false, Color.white);
                    }
                }
            }
            catch { }
        }

        private void SetGravityGunMode(bool enabled)
        {
            _gravityGunMode = enabled;
            if (!enabled) _heldGravBody = null;
            SetStatus(_gravityGunMode ? "Gravity Gun AN! (Taste G = Greifen/Werfen, Mausrad = Distanz)" : "Gravity Gun AUS!");
        }

        private void UpdateGravityGun()
        {
            Camera cam = GetActiveCamera();
            if (cam == null) return;

            if (!_menuVisible && _listeningHotkeyIndex < 0 && GetKeyOrMouseDown(_hkGravGun))
            {
                if (_heldGravBody != null)
                {
                    _heldGravBody.velocity = cam.transform.forward * 40f;
                    _heldGravBody = null;
                    SetStatus("Objekt weggeschleudert!");
                }
                else
                {
                    Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                    RaycastHit hit;
                    if (Physics.Raycast(ray, out hit, 80f) && hit.rigidbody != null && !hit.rigidbody.isKinematic)
                    {
                        PlayerController lpc = GetLocalPlayerController();
                        PlayerCharacter lch = lpc != null ? lpc.GetPlayerCharacter() : null;
                        if (lch == null || !hit.rigidbody.transform.IsChildOf(lch.transform))
                        {
                            _heldGravBody = hit.rigidbody;
                            _heldGravDist = Mathf.Clamp(hit.distance, 4f, 28f);
                        }
                    }
                }
            }

            if (_heldGravBody != null)
            {
                float wheel = Input.GetAxis("Mouse ScrollWheel");
                if (Math.Abs(wheel) > 0.001f)
                {
                    _heldGravDist = Mathf.Clamp(_heldGravDist + wheel * 16f, 3f, 40f);
                }

                if (!_menuVisible && Input.GetMouseButtonDown(0))
                {
                    _heldGravBody.velocity = cam.transform.forward * 46f;
                    _heldGravBody = null;
                    SetStatus("Gravity Gun Abschuss!");
                    return;
                }

                Vector3 target = cam.transform.position + cam.transform.forward * _heldGravDist;
                Vector3 delta = target - _heldGravBody.position;
                _heldGravBody.velocity = delta * 14f;
                _heldGravBody.angularVelocity *= 0.85f;
            }
        }

        private void SetFlyMode(bool enabled)
        {
            _flyMode = enabled;
            if (!enabled)
            {
                PlayerController localPc = GetLocalPlayerController();
                PlayerCharacter ch = localPc != null ? localPc.GetPlayerCharacter() : null;
                if (ch != null)
                {
                    Rigidbody[] bodies = ch.GetComponentsInChildren<Rigidbody>();
                    for (int i = 0; i < bodies.Length; i++)
                    {
                        if (bodies[i] != null) bodies[i].useGravity = true;
                    }
                }
            }
        }

        private void SetNoClip(bool enabled)
        {
            _noClip = enabled;
            PlayerController localPc = GetLocalPlayerController();
            PlayerCharacter ch = localPc != null ? localPc.GetPlayerCharacter() : null;
            PlayerCharacterMovement pcm = ch != null ? ch.GetPlayerCharacterMovement() : null;
            if (pcm != null) pcm.SetNoClipEnabled(enabled);
        }

        private Texture2D MakeSolidTex(Color col)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.SetPixel(0, 0, col);
            tex.Apply();
            _uiTextures.Add(tex);
            return tex;
        }

        private Texture2D MakeBorderedTex(int w, int h, Color fill, Color border)
        {
            return MakeRoundedTex(Math.Max(24, w), 6, 1.35f, fill, border, false);
        }

        private Texture2D MakeRoundedTex(int size, int cornerRadius, float borderPx, Color fill, Color border, bool softShadow, float gradStrength = 0.08f)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] cols = new Color[size * size];

            float half = (size - 1) * 0.5f;
            float pad = softShadow ? 2.2f : 0.6f;
            float r = Mathf.Clamp(cornerRadius, 1f, half - pad - 1f);
            float boxHalf = half - r - pad;

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / Mathf.Max(1, size - 1);
                float shade = (ny - 0.5f) * gradStrength;
                Color shadedFill = new Color(
                    Mathf.Clamp01(fill.r + shade),
                    Mathf.Clamp01(fill.g + shade),
                    Mathf.Clamp01(fill.b + shade),
                    fill.a
                );
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Abs(x - half) - boxHalf;
                    float qy = Mathf.Abs(y - half) - boxHalf;
                    float ox = Mathf.Max(qx, 0f);
                    float oy = Mathf.Max(qy, 0f);
                    float sdf = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;

                    Color px;
                    if (sdf > 0.7f)
                    {
                        if (softShadow && sdf < 2.8f)
                        {
                            float sa = Mathf.Clamp01(1f - (sdf - 0.7f) / 2.1f) * 0.34f;
                            px = new Color(0f, 0f, 0f, sa);
                        }
                        else
                        {
                            px = new Color(0f, 0f, 0f, 0f);
                        }
                    }
                    else if (sdf > -0.7f)
                    {
                        float alphaFactor = Mathf.Clamp01(0.5f - sdf / 1.4f);
                        px = new Color(border.r, border.g, border.b, border.a * alphaFactor);
                    }
                    else if (sdf > -borderPx - 0.5f)
                    {
                        float t = Mathf.Clamp01((-sdf - borderPx + 0.5f));
                        px = Color.Lerp(border, shadedFill, t * 0.35f);
                    }
                    else
                    {
                        px = shadedFill;
                    }
                    cols[y * size + x] = px;
                }
            }

            tex.SetPixels(cols);
            tex.Apply();
            _uiTextures.Add(tex);
            return tex;
        }

        private Texture2D MakeShimmerGradientTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] cols = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / Mathf.Max(1, w - 1);
                    float center = Mathf.Sin(u * Mathf.PI);
                    float alpha = center * center * 0.55f;
                    cols[y * w + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            _uiTextures.Add(tex);
            return tex;
        }

        private void ReleaseUITextures()
        {
            for (int i = 0; i < _uiTextures.Count; i++)
            {
                if (_uiTextures[i] != null) UnityEngine.Object.Destroy(_uiTextures[i]);
            }
            _uiTextures.Clear();
            _stylesReady = false;
        }

        private GUIStyle BuildButtonStyle(Color normalFill, Color hoverFill, Color activeFill, Color border, Color textCol, TextAnchor align, int fontSize, FontStyle fontStyle)
        {
            GUIStyle s = new GUIStyle(GUI.skin.button);
            Color hoverBorder = new Color(Mathf.Min(1f, border.r + 0.24f), Mathf.Min(1f, border.g + 0.24f), Mathf.Min(1f, border.b + 0.24f), 1f);
            Color activeFillSoft = new Color(Mathf.Max(0f, activeFill.r * 0.90f), Mathf.Max(0f, activeFill.g * 0.90f), Mathf.Max(0f, activeFill.b * 0.90f), activeFill.a);
            s.normal.background = MakeRoundedTex(28, 6, 1.3f, normalFill, border, false, 0.08f);
            s.hover.background = MakeRoundedTex(28, 6, 1.6f, hoverFill, hoverBorder, false, 0.14f);
            s.active.background = MakeRoundedTex(28, 6, 1.4f, activeFillSoft, border, false, -0.04f);
            s.focused.background = s.hover.background;
            s.normal.textColor = textCol;
            s.hover.textColor = textCol;
            s.active.textColor = textCol;
            s.focused.textColor = textCol;
            s.alignment = align;
            s.fontSize = fontSize;
            s.fontStyle = fontStyle;
            s.border = new RectOffset(8, 8, 8, 8);
            s.padding = new RectOffset(12, 12, 6, 6);
            s.margin = new RectOffset(5, 5, 4, 4);
            s.wordWrap = false;
            return s;
        }

        private void InitStyles()
        {
            if (_stylesReady) return;
            _stylesReady = true;

            bool isLight = (_uiThemeIdx == 5);
            bool isWinterGrey = (_uiThemeIdx == 0);

            // Default Theme 0: Unified Frost-Grey Christmas Edition
            Color bgDeep = new Color(0.11f, 0.12f, 0.14f, 0.97f);
            Color bgSidebar = new Color(0.14f, 0.15f, 0.18f, 0.96f);
            Color bgCard = new Color(0.17f, 0.18f, 0.21f, 0.95f);
            Color bgSubCard = new Color(0.21f, 0.22f, 0.26f, 0.94f);
            Color borderSoft = new Color(0.42f, 0.45f, 0.50f, 0.92f);
            Color cyanAccent = new Color(0.76f, 0.80f, 0.86f, 1f);
            Color cyanFill = new Color(0.32f, 0.35f, 0.40f, 0.98f);
            Color textLight = new Color(0.94f, 0.95f, 0.97f, 1f);
            Color textMuted = new Color(0.70f, 0.73f, 0.78f, 1f);

            if (_uiThemeIdx == 1)
            {
                // Neon Synth
                bgDeep = new Color(0.06f, 0.04f, 0.11f, 0.96f);
                bgSidebar = new Color(0.09f, 0.05f, 0.16f, 0.95f);
                bgCard = new Color(0.12f, 0.07f, 0.21f, 0.93f);
                bgSubCard = new Color(0.16f, 0.10f, 0.27f, 0.92f);
                borderSoft = new Color(0.42f, 0.18f, 0.58f, 0.95f);
                cyanAccent = new Color(0.96f, 0.28f, 0.88f, 1f);
                cyanFill = new Color(0.48f, 0.12f, 0.52f, 0.96f);
                textLight = new Color(0.97f, 0.92f, 1f, 1f);
            }
            else if (_uiThemeIdx == 2)
            {
                // Royal Gold
                bgDeep = new Color(0.07f, 0.06f, 0.05f, 0.96f);
                bgSidebar = new Color(0.10f, 0.08f, 0.06f, 0.95f);
                bgCard = new Color(0.13f, 0.11f, 0.08f, 0.93f);
                bgSubCard = new Color(0.17f, 0.14f, 0.10f, 0.92f);
                borderSoft = new Color(0.44f, 0.34f, 0.16f, 0.95f);
                cyanAccent = new Color(0.98f, 0.78f, 0.20f, 1f);
                cyanFill = new Color(0.50f, 0.36f, 0.08f, 0.96f);
                textLight = new Color(1f, 0.96f, 0.86f, 1f);
            }
            else if (_uiThemeIdx == 3)
            {
                // Midnight Matrix
                bgDeep = new Color(0.03f, 0.05f, 0.04f, 0.97f);
                bgSidebar = new Color(0.04f, 0.07f, 0.05f, 0.96f);
                bgCard = new Color(0.06f, 0.10f, 0.07f, 0.94f);
                bgSubCard = new Color(0.08f, 0.13f, 0.09f, 0.93f);
                borderSoft = new Color(0.14f, 0.42f, 0.22f, 0.95f);
                cyanAccent = new Color(0.18f, 0.94f, 0.40f, 1f);
                cyanFill = new Color(0.08f, 0.38f, 0.16f, 0.96f);
                textLight = new Color(0.86f, 1f, 0.90f, 1f);
                textMuted = new Color(0.48f, 0.78f, 0.56f, 1f);
            }
            else if (_uiThemeIdx == 4)
            {
                // Crimson Evil
                bgDeep = new Color(0.08f, 0.04f, 0.05f, 0.97f);
                bgSidebar = new Color(0.11f, 0.05f, 0.06f, 0.96f);
                bgCard = new Color(0.14f, 0.07f, 0.08f, 0.94f);
                bgSubCard = new Color(0.19f, 0.09f, 0.10f, 0.93f);
                borderSoft = new Color(0.46f, 0.14f, 0.18f, 0.95f);
                cyanAccent = new Color(0.98f, 0.20f, 0.28f, 1f);
                cyanFill = new Color(0.56f, 0.10f, 0.14f, 0.96f);
                textLight = new Color(1f, 0.92f, 0.93f, 1f);
                textMuted = new Color(0.84f, 0.60f, 0.64f, 1f);
            }
            else if (isLight)
            {
                // Clean Light / Frost
                bgDeep = new Color(0.90f, 0.93f, 0.97f, 0.95f);
                bgSidebar = new Color(0.84f, 0.89f, 0.95f, 0.95f);
                bgCard = new Color(0.95f, 0.97f, 1.00f, 0.95f);
                bgSubCard = new Color(0.88f, 0.92f, 0.97f, 0.96f);
                borderSoft = new Color(0.68f, 0.76f, 0.86f, 0.95f);
                cyanAccent = new Color(0.08f, 0.48f, 0.88f, 1f);
                cyanFill = new Color(0.12f, 0.50f, 0.88f, 0.96f);
                textLight = new Color(0.09f, 0.12f, 0.18f, 1f);
                textMuted = new Color(0.32f, 0.39f, 0.50f, 1f);
            }
            else if (_uiThemeIdx == 6)
            {
                // Cyber Slate (Neutral Dark)
                bgDeep = new Color(0.07f, 0.09f, 0.12f, 0.97f);
                bgSidebar = new Color(0.09f, 0.12f, 0.16f, 0.96f);
                bgCard = new Color(0.12f, 0.15f, 0.21f, 0.95f);
                bgSubCard = new Color(0.15f, 0.19f, 0.26f, 0.94f);
                borderSoft = new Color(0.24f, 0.34f, 0.48f, 0.95f);
                cyanAccent = new Color(0.22f, 0.82f, 0.98f, 1f);
                cyanFill = new Color(0.12f, 0.44f, 0.62f, 0.96f);
                textLight = new Color(0.93f, 0.96f, 1.00f, 1f);
                textMuted = new Color(0.62f, 0.72f, 0.84f, 1f);
            }
            else if (_uiThemeIdx == 7)
            {
                // Deep Ocean
                bgDeep = new Color(0.04f, 0.09f, 0.14f, 0.97f);
                bgSidebar = new Color(0.05f, 0.12f, 0.18f, 0.96f);
                bgCard = new Color(0.07f, 0.15f, 0.23f, 0.95f);
                bgSubCard = new Color(0.09f, 0.20f, 0.29f, 0.94f);
                borderSoft = new Color(0.14f, 0.44f, 0.56f, 0.95f);
                cyanAccent = new Color(0.14f, 0.92f, 0.84f, 1f);
                cyanFill = new Color(0.08f, 0.46f, 0.44f, 0.96f);
                textLight = new Color(0.90f, 0.98f, 1.00f, 1f);
                textMuted = new Color(0.54f, 0.80f, 0.84f, 1f);
            }

            if (_useCustomBg)
            {
                Color cBg = new Color(_customBgR, _customBgG, _customBgB, 1f);
                float lum = cBg.r * 0.299f + cBg.g * 0.587f + cBg.b * 0.114f;
                bool brightCustom = (lum > 0.58f);
                float d = brightCustom ? -0.05f : 0.035f;
                bgDeep = cBg;
                bgSidebar = new Color(Mathf.Clamp01(cBg.r + d), Mathf.Clamp01(cBg.g + d), Mathf.Clamp01(cBg.b + d), 1f);
                bgCard = new Color(Mathf.Clamp01(cBg.r + d * 1.8f), Mathf.Clamp01(cBg.g + d * 1.8f), Mathf.Clamp01(cBg.b + d * 1.8f), 1f);
                bgSubCard = new Color(Mathf.Clamp01(cBg.r + d * 2.7f), Mathf.Clamp01(cBg.g + d * 2.7f), Mathf.Clamp01(cBg.b + d * 2.7f), 1f);
                borderSoft = brightCustom
                    ? new Color(Mathf.Clamp01(cBg.r - 0.24f), Mathf.Clamp01(cBg.g - 0.24f), Mathf.Clamp01(cBg.b - 0.24f), 0.95f)
                    : new Color(Mathf.Clamp01(cBg.r + 0.22f), Mathf.Clamp01(cBg.g + 0.22f), Mathf.Clamp01(cBg.b + 0.22f), 0.95f);
                if (!brightCustom)
                {
                    textLight = new Color(0.95f, 0.97f, 1.00f, 1f);
                    textMuted = new Color(0.70f, 0.76f, 0.84f, 1f);
                }
            }

            float winAlpha = Mathf.Clamp(_windowAlpha, 0.70f, 1.0f);
            bgDeep.a *= winAlpha;
            bgSidebar.a *= winAlpha;
            bgCard.a *= winAlpha;
            bgSubCard.a *= winAlpha;

            if (_useCustomAccent)
            {
                cyanAccent = new Color(_customAccentR, _customAccentG, _customAccentB, 1f);
                float fillMult = isLight ? 0.76f : 0.50f;
                cyanFill = new Color(Mathf.Clamp01(cyanAccent.r * fillMult), Mathf.Clamp01(cyanAccent.g * fillMult), Mathf.Clamp01(cyanAccent.b * fillMult), 0.96f);
                if (!isLight)
                {
                    borderSoft = Color.Lerp(borderSoft, cyanAccent, 0.30f);
                }
            }

            _whiteTex = MakeSolidTex(Color.white);
            _shimmerTex = MakeShimmerGradientTex(64, 4);
            _snowDotTex = MakeRoundedTex(16, 7, 0f, Color.white, Color.white, false, 0f);
            _themeAccentColor = cyanAccent;
            _pillTrackOnTex = MakeRoundedTex(
                24, 11, 1.2f,
                isWinterGrey ? new Color(0.20f, 0.44f, 0.31f, 1f) : new Color(0.16f, 0.76f, 0.44f, 1f),
                isWinterGrey ? new Color(0.42f, 0.72f, 0.54f, 1f) : new Color(0.36f, 0.98f, 0.62f, 1f),
                false
            );
            _pillTrackOffTex = MakeRoundedTex(24, 11, 1.2f, isLight ? new Color(0.68f, 0.73f, 0.80f, 1f) : new Color(0.24f, 0.26f, 0.30f, 1f), borderSoft, false);
            _pillKnobTex = MakeRoundedTex(16, 7, 1f, new Color(0.96f, 0.97f, 0.99f, 1f), new Color(0.86f, 0.90f, 0.95f, 1f), false);

            _introTitleStyle = new GUIStyle(GUI.skin.label);
            _introTitleStyle.fontStyle = FontStyle.Bold;
            _introTitleStyle.fontSize = 26;
            _introTitleStyle.alignment = TextAnchor.MiddleCenter;
            _introTitleStyle.normal.textColor = textLight;

            _winStyle = new GUIStyle(GUI.skin.window);
            _winStyle.normal.background = MakeRoundedTex(40, 10, 1.6f, bgDeep, new Color(cyanAccent.r, cyanAccent.g, cyanAccent.b, 0.92f), true);
            _winStyle.onNormal.background = _winStyle.normal.background;
            _winStyle.border = new RectOffset(12, 12, 12, 12);
            _winStyle.padding = new RectOffset(12, 12, 10, 12);

            _chromaBorderStyle = new GUIStyle(GUI.skin.box);
            _chromaBorderStyle.normal.background = MakeRoundedTex(40, 10, 2.2f, new Color(0f, 0f, 0f, 0f), Color.white, false);
            _chromaBorderStyle.border = new RectOffset(12, 12, 12, 12);

            _titleBrandStyle = new GUIStyle(GUI.skin.label);
            _titleBrandStyle.fontStyle = FontStyle.Bold;
            _titleBrandStyle.fontSize = 15;
            _titleBrandStyle.normal.textColor = isLight ? cyanAccent : new Color(Mathf.Min(1f, cyanAccent.r + 0.16f), Mathf.Min(1f, cyanAccent.g + 0.16f), Mathf.Min(1f, cyanAccent.b + 0.16f));
            _titleBrandStyle.alignment = TextAnchor.MiddleLeft;

            _titleBadgeStyle = new GUIStyle(GUI.skin.box);
            _titleBadgeStyle.normal.background = MakeRoundedTex(24, 6, 1.2f, bgSubCard, cyanAccent, false);
            _titleBadgeStyle.normal.textColor = textLight;
            _titleBadgeStyle.border = new RectOffset(8, 8, 8, 8);
            _titleBadgeStyle.fontStyle = FontStyle.Bold;
            _titleBadgeStyle.fontSize = 11;
            _titleBadgeStyle.alignment = TextAnchor.MiddleCenter;
            _titleBadgeStyle.padding = new RectOffset(8, 8, 3, 3);

            _sidebarPanelStyle = new GUIStyle(GUI.skin.box);
            _sidebarPanelStyle.normal.background = MakeRoundedTex(32, 8, 1.3f, bgSidebar, borderSoft, false);
            _sidebarPanelStyle.border = new RectOffset(10, 10, 10, 10);
            _sidebarPanelStyle.padding = new RectOffset(9, 9, 10, 10);
            _sidebarPanelStyle.margin = new RectOffset(0, 10, 0, 0);

            _navBtnStyle = BuildButtonStyle(
                isLight ? new Color(0.80f, 0.85f, 0.92f, 0.92f) : (isWinterGrey ? new Color(0.18f, 0.19f, 0.22f, 0.94f) : new Color(0.11f, 0.14f, 0.20f, 0.90f)),
                isLight ? new Color(0.74f, 0.81f, 0.90f, 0.98f) : (isWinterGrey ? new Color(0.24f, 0.26f, 0.30f, 0.98f) : new Color(0.16f, 0.22f, 0.32f, 0.96f)),
                cyanFill,
                borderSoft,
                textLight,
                TextAnchor.MiddleLeft,
                12,
                FontStyle.Normal
            );
            _navBtnStyle.padding = new RectOffset(14, 8, 5, 5);
            _navBtnStyle.margin = new RectOffset(2, 2, 3, 3);

            Color navActFill = (isWinterGrey && !_useCustomAccent) ? new Color(0.46f, 0.19f, 0.22f, 0.98f) : cyanFill;
            Color navActBorder = (isWinterGrey && !_useCustomAccent) ? new Color(0.82f, 0.36f, 0.39f, 1f) : cyanAccent;
            _navActiveStyle = BuildButtonStyle(
                navActFill,
                new Color(Mathf.Min(1f, navActFill.r + 0.10f), Mathf.Min(1f, navActFill.g + 0.10f), Mathf.Min(1f, navActFill.b + 0.10f), 1f),
                navActFill,
                navActBorder,
                Color.white,
                TextAnchor.MiddleLeft,
                12,
                FontStyle.Bold
            );
            _navActiveStyle.padding = new RectOffset(14, 8, 5, 5);
            _navActiveStyle.margin = new RectOffset(2, 2, 3, 3);

            _cardStyle = new GUIStyle(GUI.skin.box);
            _cardStyle.normal.background = MakeRoundedTex(32, 8, 1.3f, bgCard, borderSoft, true);
            _cardStyle.border = new RectOffset(10, 10, 10, 10);
            _cardStyle.padding = new RectOffset(14, 14, 12, 12);
            _cardStyle.margin = new RectOffset(4, 4, 6, 12);

            _subCardStyle = new GUIStyle(GUI.skin.box);
            _subCardStyle.normal.background = MakeRoundedTex(28, 6, 1.2f, bgSubCard, borderSoft, false);
            _subCardStyle.border = new RectOffset(8, 8, 8, 8);
            _subCardStyle.padding = new RectOffset(10, 10, 8, 8);
            _subCardStyle.margin = new RectOffset(3, 3, 5, 6);

            _minigameActiveCardStyle = new GUIStyle(GUI.skin.box);
            _minigameActiveCardStyle.normal.background = MakeRoundedTex(32, 8, 1.6f, isLight ? new Color(0.76f, 0.96f, 0.84f, 0.98f) : (isWinterGrey ? new Color(0.16f, 0.28f, 0.21f, 0.98f) : new Color(0.07f, 0.30f, 0.16f, 0.98f)), isWinterGrey ? new Color(0.42f, 0.76f, 0.54f, 1f) : new Color(0.24f, 0.92f, 0.48f, 1f), true);
            _minigameActiveCardStyle.border = new RectOffset(10, 10, 10, 10);
            _minigameActiveCardStyle.padding = new RectOffset(10, 10, 7, 7);
            _minigameActiveCardStyle.margin = new RectOffset(2, 2, 4, 5);

            _minigameActiveTitleStyle = new GUIStyle(GUI.skin.label);
            _minigameActiveTitleStyle.fontStyle = FontStyle.Bold;
            _minigameActiveTitleStyle.fontSize = 13;
            _minigameActiveTitleStyle.normal.textColor = isLight ? new Color(0.05f, 0.42f, 0.18f) : (isWinterGrey ? new Color(0.72f, 0.94f, 0.80f) : new Color(0.56f, 1f, 0.74f));

            _headerStyle = new GUIStyle(GUI.skin.label);
            _headerStyle.fontStyle = FontStyle.Bold;
            _headerStyle.fontSize = 13;
            _headerStyle.normal.textColor = isLight ? cyanAccent : new Color(Mathf.Min(1f, cyanAccent.r + 0.14f), Mathf.Min(1f, cyanAccent.g + 0.14f), Mathf.Min(1f, cyanAccent.b + 0.14f));
            _headerStyle.margin = new RectOffset(2, 2, 2, 2);

            _mutedLabelStyle = new GUIStyle(GUI.skin.label);
            _mutedLabelStyle.fontSize = 11;
            _mutedLabelStyle.normal.textColor = textMuted;

            _richPreviewStyle = new GUIStyle(GUI.skin.box);
            _richPreviewStyle.normal.background = MakeRoundedTex(28, 6, 1.2f, isLight ? new Color(0.20f, 0.24f, 0.32f, 1f) : new Color(0.09f, 0.10f, 0.12f, 1f), borderSoft, false);
            _richPreviewStyle.border = new RectOffset(8, 8, 8, 8);
            _richPreviewStyle.richText = true;
            _richPreviewStyle.fontSize = 15;
            _richPreviewStyle.fontStyle = FontStyle.Bold;
            _richPreviewStyle.alignment = TextAnchor.MiddleCenter;

            _statusStyle = new GUIStyle(GUI.skin.label);
            _statusStyle.normal.textColor = isLight ? new Color(0.06f, 0.50f, 0.24f) : (isWinterGrey ? new Color(0.76f, 0.92f, 0.82f) : new Color(0.42f, 1f, 0.68f));
            _statusStyle.fontStyle = FontStyle.Bold;
            _statusStyle.fontSize = 12;

            _statusBarStyle = new GUIStyle(GUI.skin.box);
            _statusBarStyle.normal.background = MakeRoundedTex(28, 6, 1.2f, bgSubCard, borderSoft, false);
            _statusBarStyle.border = new RectOffset(8, 8, 8, 8);
            _statusBarStyle.padding = new RectOffset(10, 10, 5, 5);

            _inputStyle = new GUIStyle(GUI.skin.textField);
            _inputStyle.normal.background = MakeRoundedTex(24, 6, 1.2f, isLight ? Color.white : new Color(0.10f, 0.11f, 0.13f, 1f), borderSoft, false);
            _inputStyle.focused.background = MakeRoundedTex(24, 6, 1.4f, isLight ? Color.white : new Color(0.13f, 0.14f, 0.17f, 1f), cyanAccent, false);
            _inputStyle.normal.textColor = textLight;
            _inputStyle.focused.textColor = textLight;
            _inputStyle.border = new RectOffset(8, 8, 8, 8);
            _inputStyle.padding = new RectOffset(7, 7, 4, 4);

            _btnStyle = BuildButtonStyle(
                isLight ? new Color(0.84f, 0.88f, 0.94f, 0.98f) : (isWinterGrey ? new Color(0.22f, 0.24f, 0.28f, 0.96f) : new Color(0.16f, 0.21f, 0.30f, 0.96f)),
                isLight ? new Color(0.76f, 0.82f, 0.90f, 1f) : (isWinterGrey ? new Color(0.29f, 0.31f, 0.36f, 1f) : new Color(0.22f, 0.29f, 0.40f, 1f)),
                isLight ? new Color(0.68f, 0.76f, 0.86f, 1f) : (isWinterGrey ? new Color(0.19f, 0.21f, 0.25f, 1f) : new Color(0.14f, 0.24f, 0.36f, 1f)),
                borderSoft,
                textLight,
                TextAnchor.MiddleCenter,
                12,
                FontStyle.Normal
            );

            _accentBtnStyle = BuildButtonStyle(
                isWinterGrey ? new Color(0.30f, 0.33f, 0.38f, 0.98f) : cyanFill,
                isWinterGrey ? new Color(0.38f, 0.42f, 0.48f, 1f) : new Color(Mathf.Min(1f, cyanFill.r + 0.12f), Mathf.Min(1f, cyanFill.g + 0.12f), Mathf.Min(1f, cyanFill.b + 0.12f), 1f),
                isWinterGrey ? new Color(0.25f, 0.28f, 0.33f, 1f) : cyanFill,
                cyanAccent,
                Color.white,
                TextAnchor.MiddleCenter,
                12,
                FontStyle.Bold
            );

            _successBtnStyle = BuildButtonStyle(
                isWinterGrey ? new Color(0.18f, 0.34f, 0.26f, 0.96f) : new Color(0.10f, 0.46f, 0.28f, 0.96f),
                isWinterGrey ? new Color(0.24f, 0.44f, 0.34f, 1f) : new Color(0.14f, 0.58f, 0.36f, 1f),
                isWinterGrey ? new Color(0.15f, 0.28f, 0.21f, 1f) : new Color(0.08f, 0.36f, 0.22f, 1f),
                isWinterGrey ? new Color(0.42f, 0.70f, 0.54f, 1f) : new Color(0.26f, 0.86f, 0.54f, 1f),
                Color.white,
                TextAnchor.MiddleCenter,
                12,
                FontStyle.Bold
            );

            _dangerBtnStyle = BuildButtonStyle(
                isWinterGrey ? new Color(0.44f, 0.18f, 0.20f, 0.96f) : new Color(0.54f, 0.15f, 0.19f, 0.96f),
                isWinterGrey ? new Color(0.56f, 0.23f, 0.26f, 1f) : new Color(0.70f, 0.20f, 0.24f, 1f),
                isWinterGrey ? new Color(0.36f, 0.14f, 0.16f, 1f) : new Color(0.42f, 0.10f, 0.14f, 1f),
                isWinterGrey ? new Color(0.78f, 0.34f, 0.37f, 1f) : new Color(0.96f, 0.34f, 0.40f, 1f),
                Color.white,
                TextAnchor.MiddleCenter,
                12,
                FontStyle.Bold
            );

            _goldBtnStyle = BuildButtonStyle(
                isWinterGrey ? new Color(0.36f, 0.31f, 0.20f, 0.96f) : new Color(0.56f, 0.40f, 0.10f, 0.96f),
                isWinterGrey ? new Color(0.46f, 0.40f, 0.26f, 1f) : new Color(0.72f, 0.52f, 0.14f, 1f),
                isWinterGrey ? new Color(0.30f, 0.26f, 0.17f, 1f) : new Color(0.46f, 0.32f, 0.08f, 1f),
                isWinterGrey ? new Color(0.84f, 0.72f, 0.46f, 1f) : new Color(1f, 0.82f, 0.24f, 1f),
                Color.white,
                TextAnchor.MiddleCenter,
                12,
                FontStyle.Bold
            );

            _toggleOnBtnStyle = BuildButtonStyle(
                isLight ? new Color(0.80f, 0.96f, 0.88f, 0.98f) : (isWinterGrey ? new Color(0.19f, 0.29f, 0.24f, 0.96f) : new Color(0.10f, 0.34f, 0.28f, 0.96f)),
                isLight ? new Color(0.72f, 0.92f, 0.82f, 1f) : (isWinterGrey ? new Color(0.24f, 0.37f, 0.30f, 1f) : new Color(0.14f, 0.44f, 0.35f, 1f)),
                isLight ? new Color(0.65f, 0.88f, 0.78f, 1f) : (isWinterGrey ? new Color(0.16f, 0.25f, 0.20f, 1f) : new Color(0.08f, 0.28f, 0.22f, 1f)),
                isWinterGrey ? new Color(0.42f, 0.70f, 0.54f, 1f) : new Color(0.22f, 0.86f, 0.56f, 1f),
                isLight ? new Color(0.06f, 0.34f, 0.18f) : new Color(0.92f, 0.97f, 0.94f),
                TextAnchor.MiddleLeft,
                12,
                FontStyle.Bold
            );
            _toggleOnBtnStyle.padding = new RectOffset(44, 10, 5, 5);

            _toggleOffBtnStyle = BuildButtonStyle(
                isLight ? new Color(0.86f, 0.90f, 0.95f, 0.96f) : (isWinterGrey ? new Color(0.19f, 0.21f, 0.24f, 0.95f) : new Color(0.12f, 0.15f, 0.22f, 0.94f)),
                isLight ? new Color(0.79f, 0.84f, 0.92f, 1f) : (isWinterGrey ? new Color(0.25f, 0.27f, 0.31f, 0.98f) : new Color(0.17f, 0.22f, 0.31f, 0.98f)),
                isLight ? new Color(0.74f, 0.80f, 0.88f, 1f) : (isWinterGrey ? new Color(0.16f, 0.18f, 0.21f, 1f) : new Color(0.10f, 0.13f, 0.18f, 1f)),
                borderSoft,
                textMuted,
                TextAnchor.MiddleLeft,
                12,
                FontStyle.Normal
            );
            _toggleOffBtnStyle.padding = new RectOffset(44, 10, 5, 5);

            _hudBoxStyle = new GUIStyle(GUI.skin.box);
            _hudBoxStyle.normal.background = MakeRoundedTex(24, 7, 1.3f, new Color(bgDeep.r, bgDeep.g, bgDeep.b, 0.88f), cyanAccent, true);
            _hudBoxStyle.hover.background = MakeRoundedTex(24, 7, 1.5f, new Color(bgCard.r, bgCard.g, bgCard.b, 0.96f), cyanAccent, true);
            _hudBoxStyle.active.background = _hudBoxStyle.hover.background;
            _hudBoxStyle.border = new RectOffset(8, 8, 8, 8);
            _hudBoxStyle.padding = new RectOffset(10, 10, 5, 5);
            _hudBoxStyle.normal.textColor = textLight;
            _hudBoxStyle.hover.textColor = Color.white;
            _hudBoxStyle.active.textColor = Color.white;
            _hudBoxStyle.alignment = TextAnchor.MiddleCenter;
            _hudBoxStyle.richText = true;
            _hudBoxStyle.fontSize = 12;
            _hudBoxStyle.fontStyle = FontStyle.Bold;

            _hudChipStyle = new GUIStyle(GUI.skin.label);
            _hudChipStyle.normal.textColor = textLight;
            _hudChipStyle.richText = true;
            _hudChipStyle.fontSize = 11;
            _hudChipStyle.fontStyle = FontStyle.Bold;

            _espTagStyle = new GUIStyle(GUI.skin.box);
            _espTagStyle.normal.background = MakeRoundedTex(20, 6, 1.1f, new Color(0.04f, 0.05f, 0.08f, 0.84f), borderSoft, true);
            _espTagStyle.border = new RectOffset(7, 7, 7, 7);
            _espTagStyle.padding = new RectOffset(7, 7, 3, 3);
            _espTagStyle.richText = true;
            _espTagStyle.fontSize = 11;
            _espTagStyle.fontStyle = FontStyle.Bold;
            _espTagStyle.alignment = TextAnchor.MiddleCenter;

            _toastBoxStyle = new GUIStyle(GUI.skin.box);
            _toastBoxStyle.normal.background = MakeRoundedTex(28, 7, 1.3f, new Color(bgDeep.r, bgDeep.g, bgDeep.b, 0.94f), borderSoft, true);
            _toastBoxStyle.border = new RectOffset(8, 8, 8, 8);
            _toastBoxStyle.padding = new RectOffset(14, 10, 6, 6);
            _toastBoxStyle.normal.textColor = textLight;
            _toastBoxStyle.richText = true;
            _toastBoxStyle.fontSize = 12;
            _toastBoxStyle.fontStyle = FontStyle.Bold;
            _toastBoxStyle.alignment = TextAnchor.MiddleLeft;
        }

        private Color GetLiveChromaColor()
        {
            return Color.HSVToRGB((Time.unscaledTime * 0.22f) % 1f, 0.84f, 1f);
        }

        private void OnGUI()
        {
            if (!_loggedFirstOnGui)
            {
                _loggedFirstOnGui = true;
                Logger.LogInfo("Talentless Menu OnGUI() aktiv!");
            }

            if (_listeningHotkeyIndex < 0 && Event.current != null && Event.current.type == EventType.KeyDown && Event.current.keyCode != KeyCode.None)
            {
                KeyCode ek = Event.current.keyCode;
                if (_puppetTarget != null && ek == KeyCode.Escape)
                {
                    _suppressPauseUntilTime = Time.unscaledTime + 0.35f;
                    StopPuppetMode("ESC");
                    Event.current.Use();
                }
                else if (_freecamMode && !_menuVisible && _freecamSpawnerOpen && ek == KeyCode.Escape)
                {
                    _suppressPauseUntilTime = Time.unscaledTime + 0.35f;
                    ToggleFreecamSpawner(false, "OnGUI:ESC");
                    Event.current.Use();
                }
                else if (_freecamMode && !_menuVisible && ek == _hkFreecamSpawner && !(_freecamSpawnerOpen && IsFreecamSpawnerSearchFocused()))
                {
                    ToggleFreecamSpawner(!_freecamSpawnerOpen, "OnGUI:" + ek);
                    Event.current.Use();
                }
                else if (ek == _hkMenu || (_hkMenu == KeyCode.F2 && ek == KeyCode.Insert))
                {
                    if (_freecamSpawnerOpen) _freecamSpawnerOpen = false;
                    ToggleMenu("OnGUI:" + ek);
                    Event.current.Use();
                }
            }

            if (_pendingStyleRebuild)
            {
                _pendingStyleRebuild = false;
                ReleaseUITextures();
            }
            InitStyles();

            int prevDepth = GUI.depth;
            GUI.depth = -100;

            float scale = Mathf.Clamp(_uiScale, 0.80f, 1.40f);
            float virtW = Screen.width / scale;
            float virtH = Screen.height / scale;
            Matrix4x4 prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            Color prevLabelCol = GUI.skin.label.normal.textColor;
            Color prevGuiColor = GUI.color;
            bool prevGuiEnabled = GUI.enabled;
            bool isLight = (_uiThemeIdx == 5);
            GUI.skin.label.normal.textColor = isLight ? new Color(0.09f, 0.12f, 0.18f, 1f) : new Color(0.92f, 0.95f, 0.99f, 1f);

            if (_chromaMode)
            {
                Color cCol = GetLiveChromaColor();
                _headerStyle.normal.textColor = cCol;
                _titleBrandStyle.normal.textColor = cCol;
            }

            try
            {
                if (Event.current.type == EventType.Repaint)
                {
                    if (_espPlayers || _espPresents || _espArtifacts || _espSecrets)
                    {
                        DrawEspOverlay(scale, virtW, virtH);
                    }
                    DrawSpawnPreviewOverlay(scale, virtW, virtH);
                }

                if (_showToasts && _toasts.Count > 0)
                {
                    DrawToasts(virtW);
                }

                float menuEase = _uiAnimations ? Mathf.SmoothStep(0f, 1f, _menuAnim) : (_menuVisible ? 1f : 0f);
                if (_menuVisible && menuEase < 0.25f) menuEase = 0.25f;
                if (!_menuVisible && (_showMiniHud || _crosshairTargetHud || _freecamMode || _puppetTarget != null))
                {
                    DrawMiniHudAndCrosshairTarget(virtW, virtH);
                }

                if (_freecamMode && _freecamSpawnerOpen && !_menuVisible)
                {
                    DrawFreecamSpawnerOverlay(virtW, virtH);
                }

                if (!_menuVisible && menuEase <= 0.01f)
                {
                    return;
                }

                if (float.IsNaN(_windowRect.x) || float.IsInfinity(_windowRect.x)) _windowRect.x = 30f;
                if (float.IsNaN(_windowRect.y) || float.IsInfinity(_windowRect.y)) _windowRect.y = 30f;
                if (float.IsNaN(_windowRect.width) || float.IsInfinity(_windowRect.width) || _windowRect.width < 920f) _windowRect.width = 1280f;
                if (float.IsNaN(_windowRect.height) || float.IsInfinity(_windowRect.height) || _windowRect.height < 560f) _windowRect.height = 780f;

                _windowRect.width = Mathf.Clamp(_windowRect.width, 920f, Math.Max(920f, virtW - 20f));
                _windowRect.height = Mathf.Clamp(_windowRect.height, 560f, Math.Max(560f, virtH - 20f));
                _windowRect.x = Mathf.Clamp(_windowRect.x, 0f, Math.Max(0f, virtW - 120f));
                _windowRect.y = Mathf.Clamp(_windowRect.y, 0f, Math.Max(0f, virtH - 80f));

                HandleWindowResizeOnGUI(scale, virtW, virtH);

                if (_uiAnimations && menuEase < 0.999f)
                {
                    float zoom = 0.94f + 0.06f * menuEase;
                    Vector2 pivot = new Vector2(_windowRect.x + _windowRect.width * 0.5f, _windowRect.y + _windowRect.height * 0.5f);
                    Vector3 tPos = new Vector3(pivot.x * (1f - zoom), pivot.y * (1f - zoom) + (1f - menuEase) * 14f, 0f);
                    GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f)) * Matrix4x4.TRS(tPos, Quaternion.identity, new Vector3(zoom, zoom, 1f));
                    GUI.color = new Color(1f, 1f, 1f, menuEase);
                    if (!_menuVisible) GUI.enabled = false;
                }

                Rect prevRect = _windowRect;
                _windowRect = GUI.Window(849200, _windowRect, DrawWindow, "", _winStyle);
                if (_focusMenuNextGui)
                {
                    GUI.BringWindowToFront(849200);
                    GUI.FocusWindow(849200);
                    _focusMenuNextGui = false;
                }
                if (_menuVisible && (Mathf.Abs(_windowRect.x - _lastSavedWinX) > 2f || Mathf.Abs(_windowRect.y - _lastSavedWinY) > 2f))
                {
                    if (Mathf.Abs(_windowRect.x - prevRect.x) > 0.1f || Mathf.Abs(_windowRect.y - prevRect.y) > 0.1f)
                    {
                        MarkConfigDirty();
                    }
                }
                if (_menuVisible) HandleHotkeyCaptureOnGUI();
            }
            finally
            {
                GUI.depth = prevDepth;
                GUI.enabled = prevGuiEnabled;
                GUI.color = prevGuiColor;
                GUI.skin.label.normal.textColor = prevLabelCol;
                GUI.matrix = prevMatrix;
            }
        }

        private void StepAnimPair(string key, bool hovered, bool activeVal, float hoverSpeed, float valSpeed, out float hoverT, out float valT)
        {
            if (!_uiAnimations || string.IsNullOrEmpty(key))
            {
                hoverT = hovered ? 1f : 0f;
                valT = activeVal ? 1f : 0f;
                return;
            }
            UiControlAnimState st;
            if (!_uiControlAnims.TryGetValue(key, out st))
            {
                st = new UiControlAnimState { Hover = hovered ? 1f : 0f, Value = activeVal ? 1f : 0f, LastTime = Time.unscaledTime };
                _uiControlAnims[key] = st;
            }
            float now = Time.unscaledTime;
            float dt = Mathf.Clamp(now - st.LastTime, 0f, 0.05f);
            st.LastTime = now;
            st.Hover = Mathf.MoveTowards(st.Hover, hovered ? 1f : 0f, dt * hoverSpeed);
            st.Value = Mathf.MoveTowards(st.Value, activeVal ? 1f : 0f, dt * valSpeed);
            hoverT = st.Hover;
            valT = st.Value;
        }

        private void DrawHoverEffectsForRect(Rect r, string animKey, Color glowCol, bool bottomGlowBar)
        {
            if (!_uiAnimations || Event.current.type != EventType.Repaint) return;
            float h, dummy;
            bool isHover = r.Contains(Event.current.mousePosition);
            StepAnimPair(animKey, isHover, false, 8.5f, 8.5f, out h, out dummy);
            if (h <= 0.01f) return;

            Color prevC = GUI.color;
            if (_whiteTex != null)
            {
                GUI.color = new Color(glowCol.r, glowCol.g, glowCol.b, 0.11f * h);
                GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, Mathf.Max(0f, r.width - 4f), Mathf.Max(0f, r.height - 4f)), _whiteTex);

                if (bottomGlowBar && r.width > 16f)
                {
                    float barW = (r.width - 12f) * Mathf.SmoothStep(0f, 1f, h);
                    GUI.color = new Color(glowCol.r, glowCol.g, glowCol.b, 0.90f * h);
                    GUI.DrawTexture(new Rect(r.x + (r.width - barW) * 0.5f, r.yMax - 2.5f, barW, 2f), _whiteTex);
                }
            }
            if (_shimmerTex != null && h > 0.15f && r.width > 24f)
            {
                float sweep = ((Time.unscaledTime * 1.15f) % 1.6f) - 0.3f;
                float sw = Mathf.Clamp(r.width * 0.38f, 18f, 70f);
                float sx = Mathf.Lerp(-sw, r.width, sweep);
                GUI.BeginGroup(r);
                GUI.color = new Color(1f, 1f, 1f, 0.32f * h);
                GUI.DrawTexture(new Rect(sx, 0f, sw, r.height), _shimmerTex, ScaleMode.StretchToFill);
                GUI.EndGroup();
            }
            GUI.color = prevC;
        }

        private void DrawSectionStart(string title, string subtitle = null)
        {
            GUILayout.BeginVertical(_cardStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label(title, _headerStyle, GUILayout.ExpandWidth(true));
            if (!string.IsNullOrEmpty(subtitle)) GUILayout.Label(subtitle, _mutedLabelStyle);
            GUILayout.EndHorizontal();
            if (Event.current.type == EventType.Repaint && _whiteTex != null)
            {
                Rect hr = GUILayoutUtility.GetLastRect();
                Color prevC = GUI.color;
                GUI.color = new Color(_themeAccentColor.r, _themeAccentColor.g, _themeAccentColor.b, 0.24f);
                GUI.DrawTexture(new Rect(hr.x, hr.yMax + 3f, hr.width, 1f), _whiteTex);
                GUI.color = prevC;
            }
            GUILayout.Space(8f);
        }

        private void DrawSectionEnd()
        {
            GUILayout.EndVertical();
            if (_uiAnimations && Event.current.type == EventType.Repaint && _whiteTex != null)
            {
                Rect r = GUILayoutUtility.GetLastRect();
                int idx = _cardDrawCounter++;
                float h, dummy;
                StepAnimPair("sec_" + _currentTab + "_" + idx, r.Contains(Event.current.mousePosition), false, 8f, 8f, out h, out dummy);
                if (h > 0.01f)
                {
                    Color prevC = GUI.color;
                    Color acc = _chromaMode ? GetLiveChromaColor() : (_uiThemeIdx == 0 ? new Color(0.76f, 0.28f, 0.31f) : _themeAccentColor);
                    GUI.color = new Color(acc.r, acc.g, acc.b, 0.82f * h);
                    GUI.DrawTexture(new Rect(r.x + 2f, r.y + 6f, 3f, Mathf.Max(8f, r.height - 12f)), _whiteTex);
                    GUI.color = prevC;
                }
            }
        }

        private bool DrawSwitchButton(bool current, string label)
        {
            GUIStyle st = current ? _toggleOnBtnStyle : _toggleOffBtnStyle;
            bool clicked = GUILayout.Button(label, st, GUILayout.Height(28f));
            if (Event.current.type == EventType.Repaint)
            {
                Rect r = GUILayoutUtility.GetLastRect();
                bool hovered = r.Contains(Event.current.mousePosition);
                float hT, knobT;
                StepAnimPair("sw_" + label, hovered, current, 9f, 9f, out hT, out knobT);

                if (hT > 0.01f && _whiteTex != null)
                {
                    Color prevC = GUI.color;
                    Color acc = _chromaMode ? GetLiveChromaColor() : _themeAccentColor;
                    GUI.color = new Color(acc.r, acc.g, acc.b, 0.10f * hT);
                    GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, Mathf.Max(0f, r.width - 4f), Mathf.Max(0f, r.height - 4f)), _whiteTex);
                    GUI.color = prevC;
                }

                if (_pillTrackOnTex != null && _pillTrackOffTex != null && _pillKnobTex != null)
                {
                    Rect trackRect = new Rect(r.x + 8f, r.y + (r.height - 14f) * 0.5f, 28f, 14f);
                    float smoothK = Mathf.SmoothStep(0f, 1f, knobT);
                    Color prevC = GUI.color;
                    if (smoothK < 0.99f)
                    {
                        GUI.color = new Color(1f, 1f, 1f, 1f);
                        GUI.DrawTexture(trackRect, _pillTrackOffTex, ScaleMode.StretchToFill);
                    }
                    if (smoothK > 0.01f)
                    {
                        GUI.color = new Color(1f, 1f, 1f, smoothK);
                        GUI.DrawTexture(trackRect, _pillTrackOnTex, ScaleMode.StretchToFill);
                    }
                    GUI.color = new Color(1f, 1f, 1f, 0.92f + 0.08f * hT);
                    float knobX = Mathf.Lerp(trackRect.x + 2f, trackRect.x + 15f, smoothK);
                    Rect knobRect = new Rect(knobX, trackRect.y + 2f, 10f, 10f);
                    GUI.DrawTexture(knobRect, _pillKnobTex, ScaleMode.StretchToFill);
                    GUI.color = prevC;
                }
            }
            return clicked ? !current : current;
        }

        private void EnsureSnowflakesInitialized()
        {
            if (_snowflakes != null) return;
            _snowflakes = new SnowflakeParticle[36];
            for (int i = 0; i < _snowflakes.Length; i++)
            {
                _snowflakes[i] = new SnowflakeParticle
                {
                    XNorm = UnityEngine.Random.Range(0.02f, 0.98f),
                    YOffset = UnityEngine.Random.Range(0f, 1f),
                    Speed = UnityEngine.Random.Range(0.045f, 0.115f),
                    Size = UnityEngine.Random.Range(2.4f, 5.2f),
                    DriftAmp = UnityEngine.Random.Range(6f, 18f),
                    DriftSpeed = UnityEngine.Random.Range(0.9f, 2.0f),
                    Phase = UnityEngine.Random.Range(0f, 6.28f),
                    Alpha = UnityEngine.Random.Range(0.14f, 0.34f)
                };
            }
        }

        private void DrawMenuSnowflakes(float winW, float winH)
        {
            if (!_holidaySnow || Event.current.type != EventType.Repaint || _snowDotTex == null) return;
            EnsureSnowflakesInitialized();
            float t = Time.unscaledTime;
            Color prevC = GUI.color;
            GUI.BeginGroup(new Rect(4f, 4f, Mathf.Max(10f, winW - 8f), Mathf.Max(10f, winH - 8f)));
            for (int i = 0; i < _snowflakes.Length; i++)
            {
                SnowflakeParticle sf = _snowflakes[i];
                float yFrac = (sf.YOffset + t * sf.Speed) % 1f;
                float x = sf.XNorm * (winW - 12f) + Mathf.Sin(t * sf.DriftSpeed + sf.Phase) * sf.DriftAmp;
                float y = yFrac * (winH - 12f);
                GUI.color = new Color(0.92f, 0.94f, 0.97f, sf.Alpha);
                GUI.DrawTexture(new Rect(x, y, sf.Size, sf.Size), _snowDotTex);
            }
            GUI.EndGroup();
            GUI.color = prevC;
        }

        private void DrawHolidayLightsHeader(float winW)
        {
            if (!_holidayLights || Event.current.type != EventType.Repaint || _snowDotTex == null) return;
            Color prevC = GUI.color;
            float t = Time.unscaledTime;
            Color[] bulbPalette = new Color[]
            {
                new Color(0.84f, 0.28f, 0.30f), // Cranberry Red
                new Color(0.32f, 0.68f, 0.48f), // Pine Green
                new Color(0.88f, 0.76f, 0.44f), // Warm Champagne Gold
                new Color(0.86f, 0.90f, 0.95f)  // Frost White
            };
            int count = Mathf.FloorToInt((winW - 44f) / 42f);
            for (int i = 0; i < count; i++)
            {
                float x = 22f + i * 42f;
                float glow = 0.28f + 0.72f * Mathf.Abs(Mathf.Sin(t * 2.1f + i * 0.65f));
                Color c = bulbPalette[i % bulbPalette.Length];
                GUI.color = new Color(c.r, c.g, c.b, 0.22f * glow);
                GUI.DrawTexture(new Rect(x - 3f, 2f, 11f, 11f), _snowDotTex);
                GUI.color = new Color(c.r, c.g, c.b, 0.45f + 0.55f * glow);
                GUI.DrawTexture(new Rect(x, 5f, 5f, 5f), _snowDotTex);
            }
            GUI.color = prevC;
        }

        private void DrawRotatingSnowflakeEmblem(float cx, float cy, float armLen, float angleDeg, Color col)
        {
            if (Event.current.type != EventType.Repaint || _whiteTex == null) return;
            Color prevC = GUI.color;
            Matrix4x4 prevM = GUI.matrix;
            GUI.color = col;
            Vector2 center = new Vector2(cx, cy);
            for (int a = 0; a < 4; a++)
            {
                GUI.matrix = prevM;
                GUIUtility.RotateAroundPivot(angleDeg + a * 45f, center);
                GUI.DrawTexture(new Rect(cx - 2f, cy - armLen, 4f, armLen * 2f), _whiteTex);
                if (_snowDotTex != null)
                {
                    GUI.DrawTexture(new Rect(cx - 3.5f, cy - armLen - 3f, 7f, 7f), _snowDotTex);
                    GUI.DrawTexture(new Rect(cx - 3.5f, cy + armLen - 4f, 7f, 7f), _snowDotTex);
                }
            }
            GUI.matrix = prevM;
            if (_snowDotTex != null)
            {
                GUI.DrawTexture(new Rect(cx - 6f, cy - 6f, 12f, 12f), _snowDotTex);
            }
            GUI.color = prevC;
        }

        private void DrawIntroLoadingScreen()
        {
            float w = _windowRect.width;
            float h = _windowRect.height;
            float p = Mathf.Clamp01(_introLoadingProgress);

            if (Event.current.type == EventType.Repaint)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 3.5f);
                Color snowCol = _chromaMode ? GetLiveChromaColor() : new Color(0.84f, 0.87f, 0.92f, pulse);
                DrawRotatingSnowflakeEmblem(w * 0.5f, h * 0.34f, 34f, Time.unscaledTime * 52f, snowCol);
            }

            GUILayout.BeginVertical();
            GUILayout.Space(h * 0.44f);
            GUILayout.Label("TALENTLESS MENU v" + PluginVersion, _introTitleStyle);

            GUIStyle subCenter = new GUIStyle(_mutedLabelStyle);
            subCenter.alignment = TextAnchor.MiddleCenter;
            subCenter.fontSize = 13;
            string introSub = _uiThemeIdx == 0
                ? ("Winter Frost Edition  •  by " + CreatorName)
                : ("Mod Menu v" + PluginVersion + "  •  by " + CreatorName);
            GUILayout.Label(introSub, subCenter);

            GUILayout.Space(22f);

            string stageMsg = "Bereit!";
            if (p < 0.28f) stageMsg = "Lade Design & Einstellungen...";
            else if (p < 0.58f) stageMsg = "Verbinde Netzwerk-Bruecke (Steam / EOS / PS5)...";
            else if (p < 0.88f) stageMsg = "Initialisiere Spieler-, Fahrzeug- & ESP-Module...";

            GUIStyle stageLbl = new GUIStyle(_statusStyle);
            stageLbl.alignment = TextAnchor.MiddleCenter;
            GUILayout.Label(stageMsg + "  (" + Mathf.RoundToInt(p * 100f) + "%)", stageLbl);

            GUILayout.Space(12f);

            // Progress bar drawn via centered layout box + Repaint fill
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            GUILayout.Box("", _subCardStyle, GUILayout.Width(460f), GUILayout.Height(22f));
            Rect barRect = GUILayoutUtility.GetLastRect();
            if (Event.current.type == EventType.Repaint && _whiteTex != null)
            {
                Color prevC = GUI.color;
                float innerW = Mathf.Max(0f, (barRect.width - 8f) * Mathf.SmoothStep(0f, 1f, p));
                Rect fillRect = new Rect(barRect.x + 4f, barRect.y + 4f, innerW, Mathf.Max(6f, barRect.height - 8f));
                Color barCol = _chromaMode ? GetLiveChromaColor() : new Color(0.68f, 0.26f, 0.29f, 1f);
                GUI.color = barCol;
                GUI.DrawTexture(fillRect, _whiteTex);
                if (_shimmerTex != null && innerW > 20f)
                {
                    float sw = Mathf.Min(90f, innerW * 0.6f);
                    float sx = Mathf.Lerp(fillRect.x, fillRect.xMax - sw, (Time.unscaledTime * 1.4f) % 1f);
                    GUI.color = new Color(1f, 1f, 1f, 0.55f);
                    GUI.DrawTexture(new Rect(sx, fillRect.y, sw, fillRect.height), _shimmerTex, ScaleMode.StretchToFill);
                }
                GUI.color = prevC;
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Space(22f);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Ueberspringen", _btnStyle, GUILayout.Width(130f), GUILayout.Height(24f)))
            {
                _introLoadingProgress = 1f;
                _introLoadingDone = true;
                _introLoadingStarted = false;
                _tabSwitchAnim = 0f;
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        private void DrawWindow(int id)
        {
            _cardDrawCounter = 0;

            if (Event.current.type == EventType.Repaint)
            {
                Color prevC = GUI.color;
                Color topAccent = _chromaMode ? GetLiveChromaColor() : _themeAccentColor;
                if (_chromaMode && _chromaBorderStyle != null)
                {
                    GUI.color = topAccent;
                    GUI.Box(new Rect(0f, 0f, _windowRect.width, _windowRect.height), "", _chromaBorderStyle);
                }
                if (_whiteTex != null)
                {
                    GUI.color = topAccent;
                    GUI.DrawTexture(new Rect(14f, 1f, _windowRect.width - 28f, 2f), _whiteTex);
                }
                // Ambient shimmer sweep across the top bar
                if (_uiAnimations && _shimmerTex != null && _windowRect.width > 80f)
                {
                    float cycle = (Time.unscaledTime * 0.42f) % 2.4f;
                    if (cycle < 1.0f)
                    {
                        float sx = Mathf.Lerp(14f, _windowRect.width - 140f, cycle);
                        GUI.color = new Color(1f, 1f, 1f, 0.72f);
                        GUI.DrawTexture(new Rect(sx, 1f, 120f, 3f), _shimmerTex, ScaleMode.StretchToFill);
                    }
                }
                GUI.color = prevC;
            }

            DrawMenuSnowflakes(_windowRect.width, _windowRect.height);
            DrawHolidayLightsHeader(_windowRect.width);

            if (_introLoadingStarted && !_introLoadingDone)
            {
                DrawIntroLoadingScreen();
                GUI.DragWindow(new Rect(0f, 0f, _windowRect.width, 40f));
                return;
            }

            // Top Brand Bar
            GUILayout.BeginHorizontal();
            GUILayout.Label(_uiThemeIdx == 0 ? (">> TALENTLESS v" + PluginVersion + "  •  WINTER") : (">> TALENTLESS MENU v" + PluginVersion), _titleBrandStyle, GUILayout.Width(250f));

            bool isHost = IsServerOrSingleplayer();
            int curPlayers = HawkNetworkManager.InstanceExists ? HawkNetworkManager.DefaultInstance.GetCurrentPlayerCount() : 0;
            int maxPlayers = HawkNetworkManager.InstanceExists ? HawkNetworkManager.DefaultInstance.GetMaxPlayerCount() : _activeLobbySize;
            GUILayout.Label(isHost ? "HOST / SP" : "GAST (CLIENT)", _titleBadgeStyle, GUILayout.Width(100f));
            GUILayout.Label("Spieler: " + curPlayers + " / " + maxPlayers, _titleBadgeStyle, GUILayout.Width(112f));
            if (_updateAvailable && !string.IsNullOrEmpty(_updateLatestTag))
            {
                if (GUILayout.Button("Update " + _updateLatestTag, _goldBtnStyle, GUILayout.Width(108f), GUILayout.Height(24f)))
                {
                    _currentTab = 11;
                    _tabSwitchAnim = 0f;
                }
            }
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Loadouts", _currentTab == 10 ? _accentBtnStyle : _btnStyle, GUILayout.Width(76f), GUILayout.Height(24f)))
            {
                _currentTab = 10;
                _tabSwitchAnim = 0f;
            }
            DrawHoverEffectsForRect(GUILayoutUtility.GetLastRect(), "hdr_setup", _themeAccentColor, true);

            if (GUILayout.Button("Einst.", _currentTab == 11 ? _accentBtnStyle : _btnStyle, GUILayout.Width(58f), GUILayout.Height(24f)))
            {
                _currentTab = 11;
                _tabSwitchAnim = 0f;
            }
            DrawHoverEffectsForRect(GUILayoutUtility.GetLastRect(), "hdr_settings", _themeAccentColor, true);

            if (GUILayout.Button("Reset", _btnStyle, GUILayout.Width(58f), GUILayout.Height(24f)))
            {
                _uiScale = 1.0f;
                float defW = Mathf.Clamp(Screen.width - 40f, 960f, 1280f);
                float defH = Mathf.Clamp(Screen.height - 40f, 600f, 780f);
                _windowRect = new Rect(30f, 30f, defW, defH);
                MarkConfigDirty();
            }
            DrawHoverEffectsForRect(GUILayoutUtility.GetLastRect(), "hdr_reset", _themeAccentColor, true);

            if (GUILayout.Button("X [" + FormatKeyLabel(_hkMenu) + "]", _dangerBtnStyle, GUILayout.Width(76f), GUILayout.Height(24f)))
            {
                ToggleMenu("CloseBtn");
            }
            DrawHoverEffectsForRect(GUILayoutUtility.GetLastRect(), "hdr_close", new Color(0.98f, 0.34f, 0.38f), true);
            GUILayout.EndHorizontal();

            GUILayout.Space(9f);

            // Split Dashboard Body: Left Sidebar + Right Viewport
            GUILayout.BeginHorizontal();

            // Sidebar (Collapsible [<] / [>])
            float sbWidth = _sidebarCollapsed ? 86f : 198f;
            GUILayout.BeginVertical(_sidebarPanelStyle, GUILayout.Width(sbWidth), GUILayout.ExpandHeight(true));
            if (GUILayout.Button(_sidebarCollapsed ? "[>]" : "[<]  Sidebar", _btnStyle, GUILayout.Height(22f)))
            {
                _sidebarCollapsed = !_sidebarCollapsed;
                MarkConfigDirty();
            }
            GUILayout.Space(2f);
            for (int i = 0; i < TabNames.Length; i++) DrawTabButton(i);

            GUILayout.FlexibleSpace();
            if (_sidebarCollapsed)
            {
                if (GUILayout.Button(_godmode ? "GOD*" : "GOD", _godmode ? _successBtnStyle : _btnStyle, GUILayout.Height(22f))) { _godmode = !_godmode; SetStatus(_godmode ? "Godmode AN!" : "Godmode AUS!"); }
                if (GUILayout.Button(_flyMode ? "FLY*" : "FLY", _flyMode ? _successBtnStyle : _btnStyle, GUILayout.Height(22f))) { SetFlyMode(!_flyMode); SetStatus(_flyMode ? "Fly Mode AN!" : "Fly Mode AUS!"); }
                if (GUILayout.Button(_freecamMode ? "FC*" : "FC", _freecamMode ? _successBtnStyle : _btnStyle, GUILayout.Height(22f))) { SetFreecamMode(!_freecamMode); }
                if (GUILayout.Button(_noClip ? "NC*" : "NC", _noClip ? _successBtnStyle : _btnStyle, GUILayout.Height(22f))) { SetNoClip(!_noClip); SetStatus(_noClip ? "NoClip AN!" : "NoClip AUS!"); }
                if (GUILayout.Button(_gravityGunMode ? "GG*" : "GG", _gravityGunMode ? _successBtnStyle : _btnStyle, GUILayout.Height(22f))) { SetGravityGunMode(!_gravityGunMode); }
            }
            else
            {
                GUILayout.Label("SCHNELL-MODS", _mutedLabelStyle);
                bool qGod = DrawSwitchButton(_godmode, "Godmode");
                if (qGod != _godmode) { _godmode = qGod; SetStatus(_godmode ? "Godmode AN!" : "Godmode AUS!"); }

                bool qFly = DrawSwitchButton(_flyMode, "Fly Mode");
                if (qFly != _flyMode) { SetFlyMode(qFly); SetStatus(_flyMode ? "Fly Mode AN!" : "Fly Mode AUS!"); }

                bool qFc = DrawSwitchButton(_freecamMode, "Freecam");
                if (qFc != _freecamMode) { SetFreecamMode(qFc); }

                bool qNoClip = DrawSwitchButton(_noClip, "NoClip");
                if (qNoClip != _noClip) { SetNoClip(qNoClip); SetStatus(_noClip ? "NoClip AN!" : "NoClip AUS!"); }

                bool qGrav = DrawSwitchButton(_gravityGunMode, "Grav-Gun [" + FormatKeyLabel(_hkGravGun) + "]");
                if (qGrav != _gravityGunMode) { SetGravityGunMode(qGrav); }
            }
            GUILayout.EndVertical();

            // Main Right Content Viewport (with subtle Tab-Switch fade-slide animation)
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            DrawGlobalSearchAndFavoritesBar();
            Color prevTabC = GUI.color;
            if (_uiAnimations && _tabSwitchAnim < 0.999f)
            {
                float tEase = Mathf.SmoothStep(0f, 1f, _tabSwitchAnim);
                GUILayout.Space((1f - tEase) * 8f);
                GUI.color = new Color(prevTabC.r, prevTabC.g, prevTabC.b, prevTabC.a * (0.35f + 0.65f * tEase));
            }
            switch (_currentTab)
            {
                case 0: DrawSelfTab(); break;
                case 1: DrawPlayersTab(); break;
                case 2: DrawLocationsTab(); break;
                case 3: DrawWorldAndUnlocksTab(); break;
                case 4: DrawMoneyTab(); break;
                case 5: DrawArtifactsTab(); break;
                case 6: DrawChatTab(); break;
                case 7: DrawLobbyTab(); break;
                case 8: DrawVehicleSpawnerTab(); break;
                case 9: DrawMinigamesAndSecretsTab(); break;
                case 10: DrawSetupAndLoadoutsTab(); break;
                case 11: DrawSettingsTab(); break;
            }
            GUI.color = prevTabC;
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();

            GUILayout.Space(5f);

            // Bottom Telemetry & Status Bar
            GUILayout.BeginHorizontal(_statusBarStyle);
            if (!string.IsNullOrEmpty(_statusMessage))
            {
                GUILayout.Label("» " + _statusMessage, _statusStyle, GUILayout.ExpandWidth(true));
            }
            else
            {
                PlayerController lpc = GetLocalPlayerController();
                PlayerCharacter lch = lpc != null ? lpc.GetPlayerCharacter() : null;
                string posTxt = lch != null
                    ? string.Format("Pos: {0:F0}, {1:F0}, {2:F0}", lch.GetPlayerPosition().x, lch.GetPlayerPosition().y, lch.GetPlayerPosition().z)
                    : "Lobby / Lade Welt";
                GUILayout.Label(
                    posTxt + "  |  " + FormatKeyLabel(_hkMenu) + ": Menu  " +
                    FormatKeyLabel(_hkLoadPos) + "/" + FormatKeyLabel(_hkSavePos) + ": TP  " +
                    FormatKeyLabel(_hkExplosion) + ": Boom  " +
                    FormatKeyLabel(_hkGravGun) + ": Grav  " +
                    FormatKeyLabel(_hkCrosshairTroll) + ": Quick-Troll",
                    _mutedLabelStyle,
                    GUILayout.ExpandWidth(true)
                );
            }
            GUILayout.EndHorizontal();

            GUI.DragWindow(new Rect(0f, 0f, _windowRect.width - 210f, 34f));

            // Visual resize grip in bottom-right corner
            if (Event.current.type == EventType.Repaint && _whiteTex != null)
            {
                Color prevGC = GUI.color;
                Color gCol = _chromaMode ? GetLiveChromaColor() : _themeAccentColor;
                GUI.color = new Color(gCol.r, gCol.g, gCol.b, 0.75f);
                float rx = _windowRect.width - 14f;
                float ry = _windowRect.height - 14f;
                GUI.DrawTexture(new Rect(rx + 6f, ry + 8f, 6f, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(rx + 2f, ry + 11f, 10f, 2f), _whiteTex);
                GUI.color = prevGC;
            }
            if (GUI.changed) MarkConfigDirty();
        }

        private void HandleWindowResizeOnGUI(float scale, float virtW, float virtH)
        {
            if (!_menuVisible || Event.current == null) return;
            Event ev = Event.current;
            Vector2 mPos = new Vector2(Input.mousePosition.x / scale, (Screen.height - Input.mousePosition.y) / scale);
            Rect gripRect = new Rect(_windowRect.xMax - 22f, _windowRect.yMax - 22f, 24f, 24f);

            if (ev.type == EventType.MouseDown && ev.button == 0 && gripRect.Contains(mPos))
            {
                _isResizingWindow = true;
                _resizeStartMouse = mPos;
                _resizeStartSize = new Vector2(_windowRect.width, _windowRect.height);
                ev.Use();
            }
            else if (_isResizingWindow && (ev.type == EventType.MouseDrag || Input.GetMouseButton(0)))
            {
                Vector2 delta = mPos - _resizeStartMouse;
                _windowRect.width = Mathf.Clamp(_resizeStartSize.x + delta.x, 920f, Math.Max(920f, virtW - _windowRect.x - 10f));
                _windowRect.height = Mathf.Clamp(_resizeStartSize.y + delta.y, 560f, Math.Max(560f, virtH - _windowRect.y - 10f));
                MarkConfigDirty();
                if (ev.type == EventType.MouseDrag) ev.Use();
            }
            else if (_isResizingWindow && (ev.type == EventType.MouseUp || !Input.GetMouseButton(0)))
            {
                _isResizingWindow = false;
                MarkConfigDirty();
            }
        }

        private void DrawTabButton(int index)
        {
            bool isActive = (_currentTab == index);
            GUIStyle style = isActive ? _navActiveStyle : _navBtnStyle;
            string caption = _sidebarCollapsed ? TabShortNames[index] : TabNames[index];
            bool clicked = GUILayout.Button(caption, style, GUILayout.Height(26f));
            if (Event.current.type == EventType.Repaint && _whiteTex != null)
            {
                Rect r = GUILayoutUtility.GetLastRect();
                bool hovered = r.Contains(Event.current.mousePosition);
                float hT, actT;
                StepAnimPair("tab_" + index, hovered, isActive, 9f, 9f, out hT, out actT);

                Color prevC = GUI.color;
                Color baseTabCol = (_uiThemeIdx == 0) ? WinterTabColors[index] : TabCategoryColors[index];
                Color stripe = (_chromaMode && isActive) ? GetLiveChromaColor() : baseTabCol;

                // Growing hover glow + shimmer sweep across hovered tab
                if (hT > 0.01f)
                {
                    GUI.color = new Color(stripe.r, stripe.g, stripe.b, 0.14f * hT);
                    GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, Mathf.Max(0f, r.width - 4f), Mathf.Max(0f, r.height - 4f)), _whiteTex);
                    if (_shimmerTex != null && hT > 0.15f && r.width > 24f)
                    {
                        float sweep = ((Time.unscaledTime * 1.15f) % 1.6f) - 0.3f;
                        float sw = Mathf.Clamp(r.width * 0.40f, 18f, 64f);
                        float sx = Mathf.Lerp(-sw, r.width, sweep);
                        GUI.BeginGroup(r);
                        GUI.color = new Color(1f, 1f, 1f, 0.25f * hT);
                        GUI.DrawTexture(new Rect(sx, 0f, sw, r.height), _shimmerTex, ScaleMode.StretchToFill);
                        GUI.EndGroup();
                    }
                }

                // Animated left category color stripe (grows from 3.5px to 7px on hover/active)
                float stripeW = Mathf.Lerp(3.5f, 7.0f, Mathf.Max(actT, hT * 0.85f));
                float stripePadY = Mathf.Lerp(5f, 3f, Mathf.Max(actT, hT));
                GUI.color = stripe;
                GUI.DrawTexture(new Rect(r.x + 3f, r.y + stripePadY, stripeW, Mathf.Max(4f, r.height - stripePadY * 2f)), _whiteTex);
                GUI.color = prevC;
            }
            if (clicked)
            {
                if (_currentTab != index) _tabSwitchAnim = 0f;
                _currentTab = index;
                if (_currentTab == 2 && _locations.Count == 0) ScanLocations();
                if (_currentTab == 8 && !_vehicleCatalogBuilt) BuildVehicleCatalog();
                if (_currentTab == 9)
                {
                    if (_secretsList.Count == 0) ScanSecrets(false);
                    RefreshMinigameCatalog(true);
                }
            }
        }

        // ======================== TAB 0: SELF ========================

        private void DrawSelfTab()
        {
            GUILayout.BeginHorizontal(_cardStyle);
            if (GUILayout.Button("Schutz & Bewegung", _selfSubTab == 0 ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f))) _selfSubTab = 0;
            if (GUILayout.Button("Groesse, Haut & Outfits", _selfSubTab == 1 ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f))) _selfSubTab = 1;
            if (GUILayout.Button("Mein Fahrzeug", _selfSubTab == 2 ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f))) _selfSubTab = 2;
            GUILayout.EndHorizontal();

            _selfScroll = GUILayout.BeginScrollView(_selfScroll, GUILayout.ExpandHeight(true));

            if (_selfSubTab == 0)
            {
                // 2-Column split so Protection and Movement sit cleanly side-by-side without stacking!
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                DrawSectionStart("Schutz & Abwehr", "Lokal & Server");
                bool newGod = DrawSwitchButton(_godmode, "Godmode (Unsterblich)");
                if (newGod != _godmode) { _godmode = newGod; SetStatus(_godmode ? "Godmode AN!" : "Godmode AUS!"); }
                bool newNoRag = DrawSwitchButton(_noRagdoll, "No Ragdoll (Standfest)");
                if (newNoRag != _noRagdoll) { _noRagdoll = newNoRag; SetStatus(_noRagdoll ? "No Ragdoll AN!" : "No Ragdoll AUS!"); }
                bool newAntiGrab = DrawSwitchButton(_antiGrab, "Anti-Grab (Nicht greifbar)");
                if (newAntiGrab != _antiGrab) { _antiGrab = newAntiGrab; SetStatus(_antiGrab ? "Anti-Grab AN!" : "Anti-Grab AUS!"); }
                _infiniteJump = DrawSwitchButton(_infiniteJump, "Air Jump (Unendlich)");
                DrawSectionEnd();

                DrawSectionStart("Freecam (Kamera-Flug)", "Taste: " + FormatKeyLabel(_hkFreecam) + " | Spawns an Cam");
                bool newFc = DrawSwitchButton(_freecamMode, "Freecam (Fliegen & Spawnen) [" + FormatKeyLabel(_hkFreecam) + "]");
                if (newFc != _freecamMode) { SetFreecamMode(newFc); }
                GUILayout.Space(4f);
                GUILayout.Label("Kamera-Tempo: " + _freecamSpeed.ToString("F0") + "  (Mausrad / Shift = 2.5x)");
                float newFcSpd = GUILayout.HorizontalSlider(_freecamSpeed, 5f, 160f);
                if (Mathf.Abs(newFcSpd - _freecamSpeed) > 0.2f) { _freecamSpeed = newFcSpd; MarkConfigDirty(); }
                GUILayout.Label("Maus-Empfindlichkeit: " + _freecamMouseSens.ToString("F1"));
                float newFcSens = GUILayout.HorizontalSlider(_freecamMouseSens, 0.5f, 6.0f);
                if (Mathf.Abs(newFcSens - _freecamMouseSens) > 0.05f) { _freecamMouseSens = newFcSens; MarkConfigDirty(); }
                bool newFcTp = DrawSwitchButton(_freecamTpOnExit, "Beim Beenden an Kamera-Pos spawnen");
                if (newFcTp != _freecamTpOnExit) { _freecamTpOnExit = newFcTp; MarkConfigDirty(); }
                bool newFcSp = DrawSwitchButton(_freecamSpawnAtCam, "Geld/Autos/Objekte bei Kamera spawnen");
                if (newFcSp != _freecamSpawnAtCam) { _freecamSpawnAtCam = newFcSp; MarkConfigDirty(); }
                bool newPrev = DrawSwitchButton(_showSpawnPreview, "Spawn-Vorschau (Boden-Kreis)");
                if (newPrev != _showSpawnPreview) { _showSpawnPreview = newPrev; MarkConfigDirty(); }
                GUILayout.Space(4f);
                if (GUILayout.Button("Freecam Spawner oeffnen [" + FormatKeyLabel(_hkFreecamSpawner) + "] (NPCs & Props)", _accentBtnStyle, GUILayout.Height(28f)))
                {
                    if (!_freecamMode) SetFreecamMode(true);
                    if (_freecamMode)
                    {
                        if (_menuVisible) ToggleMenu("OpenFcSpawner");
                        ToggleFreecamSpawner(true, "SelfBtn");
                    }
                }
                DrawSectionEnd();
                GUILayout.EndVertical();

                GUILayout.Space(8f);

                GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                DrawSectionStart("Fliegen & Tempo", "WASD + Space + Strg + Shift");
                bool newFly = DrawSwitchButton(_flyMode, "Fly Mode");
                if (newFly != _flyMode) { SetFlyMode(newFly); SetStatus(_flyMode ? "Fly Mode AN!" : "Fly Mode AUS!"); }
                bool newNoClip = DrawSwitchButton(_noClip, "NoClip (Host)");
                if (newNoClip != _noClip) { SetNoClip(newNoClip); SetStatus(_noClip ? "NoClip AN!" : "NoClip AUS!"); }
                GUILayout.Space(4f);
                GUILayout.Label("Flug-Tempo: " + _flySpeed.ToString("F0"));
                _flySpeed = GUILayout.HorizontalSlider(_flySpeed, 10f, 120f);
                GUILayout.Space(4f);
                GUILayout.Label("Lauf-Tempo: " + _speedMultiplier.ToString("F1") + "x");
                _speedMultiplier = GUILayout.HorizontalSlider(_speedMultiplier, 1f, 10f);
                GUILayout.Space(4f);
                GUILayout.Label("Sprungkraft: " + _jumpMultiplier.ToString("F1") + "x");
                _jumpMultiplier = GUILayout.HorizontalSlider(_jumpMultiplier, 1f, 10f);
                DrawSectionEnd();
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();

                DrawSectionStart("Schnell-Teleport & Haende", "Hotkeys in Setup anpassbar");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Pos speichern [" + FormatKeyLabel(_hkSavePos) + "]", _accentBtnStyle, GUILayout.Height(28f))) SaveWaypoint();
                if (GUILayout.Button("Pos laden [" + FormatKeyLabel(_hkLoadPos) + "]", _accentBtnStyle, GUILayout.Height(28f))) LoadWaypoint();
                if (GUILayout.Button("Zielpunkt-TP", _btnStyle, GUILayout.Height(28f))) TeleportToCrosshair();
                if (GUILayout.Button("Haende loesen", _btnStyle, GUILayout.Height(28f)))
                {
                    PlayerController pc = GetLocalPlayerController();
                    PlayerCharacter ch = pc != null ? pc.GetPlayerCharacter() : null;
                    if (ch != null && ch.GetPlayerBody() != null) ch.GetPlayerBody().ForceLetGoEverything();
                    SetStatus("Haende geloest.");
                }
                GUILayout.EndHorizontal();
                DrawSectionEnd();
            }
            else if (_selfSubTab == 1)
            {
                DrawSectionStart("Groesse & Hautfarbe", "Fuer alle sichtbar");
                GUILayout.BeginHorizontal();
                GUILayout.Label("Groesse: " + _playerScale.ToString("F2") + "x", GUILayout.Width(135f));
                _playerScale = GUILayout.HorizontalSlider(_playerScale, 0.25f, 5.0f);
                GUILayout.EndHorizontal();
                GUILayout.Space(4f);

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Winzig 0.4x", _btnStyle)) _playerScale = 0.4f;
                if (GUILayout.Button("Normal 1.0x", _btnStyle)) { _playerScale = 1.0f; _bigHead = false; }
                if (GUILayout.Button("Riese 2.5x", _btnStyle)) _playerScale = 2.5f;
                if (GUILayout.Button("Mega 4.0x", _btnStyle)) _playerScale = 4.0f;
                _bigHead = DrawSwitchButton(_bigHead, "Grosser Kopf");
                GUILayout.EndHorizontal();

                GUILayout.Space(8f);
                GUILayout.BeginHorizontal();
                _rainbowSkin = DrawSwitchButton(_rainbowSkin, "Rainbow-Skin");
                if (GUILayout.Button("Gold", _goldBtnStyle, GUILayout.Width(64f), GUILayout.Height(28f))) SetLocalSkinColor(new Color(1f, 0.82f, 0.1f));
                if (GUILayout.Button("Cyan", _accentBtnStyle, GUILayout.Width(64f), GUILayout.Height(28f))) SetLocalSkinColor(new Color(0.15f, 0.88f, 1f));
                if (GUILayout.Button("Gruen", _successBtnStyle, GUILayout.Width(64f), GUILayout.Height(28f))) SetLocalSkinColor(new Color(0.25f, 0.92f, 0.42f));
                if (GUILayout.Button("Rot", _dangerBtnStyle, GUILayout.Width(60f), GUILayout.Height(28f))) SetLocalSkinColor(new Color(0.95f, 0.22f, 0.26f));
                if (GUILayout.Button("Weiss", _btnStyle, GUILayout.Width(64f), GUILayout.Height(28f))) SetLocalSkinColor(Color.white);
                GUILayout.EndHorizontal();
                DrawSectionEnd();

                DrawSectionStart("Outfits & Modded Kleidung", "Normale + Dev-/Mod-Stuecke");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Zufalls-Outfit", _accentBtnStyle, GUILayout.Height(28f))) ApplyOutfitAction(GetLocalPlayerController(), "outfit");
                if (GUILayout.Button("Outfit-Mix (Hut+Top+Hose)", _btnStyle, GUILayout.Height(28f))) ApplyOutfitAction(GetLocalPlayerController(), "mix");
                if (GUILayout.Button("Alle Kleidung ausziehen", _dangerBtnStyle, GUILayout.Height(28f))) ApplyOutfitAction(GetLocalPlayerController(), "naked");
                GUILayout.EndHorizontal();

                GUILayout.Space(8f);
                DrawModdedOutfitsSelfBlock();
                DrawSectionEnd();
            }
            else
            {
                DrawSectionStart("Fahrzeug-Mods (aktuelles Auto)", "Shift = Boost | F = Sprung");
                GUILayout.BeginHorizontal();
                _vehicleGodmode = DrawSwitchButton(_vehicleGodmode, "Auto-Godmode");
                _vehicleBoost = DrawSwitchButton(_vehicleBoost, "Auto-Turbo [Shift+F]");
                _vehicleAutoFlip = DrawSwitchButton(_vehicleAutoFlip, "Auto-Flip");
                GUILayout.EndHorizontal();
                GUILayout.Space(6f);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Turbo-Staerke: " + _vehicleBoostPower.ToString("F0"), GUILayout.Width(135f));
                _vehicleBoostPower = GUILayout.HorizontalSlider(_vehicleBoostPower, 8f, 80f);
                if (GUILayout.Button("Auto umdrehen", _accentBtnStyle, GUILayout.Width(140f), GUILayout.Height(26f))) FlipCurrentVehicle();
                GUILayout.EndHorizontal();
                DrawSectionEnd();
            }

            GUILayout.EndScrollView();
        }

        // ======================== TAB 1: PLAYERS & TELEPORT ========================

        private void DrawPlayersTab()
        {
            if (!GameInstance.InstanceExists)
            {
                DrawSectionStart("Spieler-Verwaltung");
                GUILayout.Label("Bitte erst eine Welt / Lobby starten.");
                DrawSectionEnd();
                return;
            }

            PlayerController localPc = GetLocalPlayerController();
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            int remoteCount = 0;
            if (players != null)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    if (players[i] != null && players[i] != localPc) remoteCount++;
                }
            }

            // Clean Top Navigation Bar for Tab 02
            GUILayout.BeginHorizontal(_cardStyle);
            if (GUILayout.Button("Einzel (" + (players != null ? players.Count : 0) + ")", _playersSubTab == 0 ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f))) _playersSubTab = 0;
            if (GUILayout.Button("Massen (" + remoteCount + ")", _playersSubTab == 1 ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f))) _playersSubTab = 1;
            if (GUILayout.Button("Orbit & Spec", _playersSubTab == 2 ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f))) _playersSubTab = 2;
            if (GUILayout.Button("Fadenkreuz: " + CrosshairTrollActionNames[_crosshairTrollAction], _goldBtnStyle, GUILayout.Height(28f)))
            {
                _crosshairTrollAction = (_crosshairTrollAction + 1) % CrosshairTrollActionNames.Length;
                MarkConfigDirty();
                SetStatus("Fadenkreuz-Troll [" + FormatKeyLabel(_hkCrosshairTroll) + "]: " + CrosshairTrollActionNames[_crosshairTrollAction]);
            }
            if (GUILayout.Button("ALLE RESET", _dangerBtnStyle, GUILayout.Width(108f), GUILayout.Height(28f))) ResetAllRemoteMods();
            GUILayout.EndHorizontal();

            if (_puppetTarget != null)
            {
                DrawSectionStart("Puppenspieler AKTIV: " + _puppetTargetName, "WASD, Space, Shift, LMB/RMB, R=Ragdoll | [ESC]: Freigeben");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(_puppetVictimCamMode == 0 ? "Opfer-Cam: Normal [AN]" : "Opfer-Cam: Normal", _puppetVictimCamMode == 0 ? _successBtnStyle : _btnStyle, GUILayout.Height(26f)))
                {
                    ApplyPuppetVictimCameraMode(_puppetTarget, 0, false);
                }
                if (GUILayout.Button(_puppetVictimCamMode == 1 ? "Opfer-Cam: Mein Koerper [AN]" : "Opfer-Cam: Mein Koerper", _puppetVictimCamMode == 1 ? _goldBtnStyle : _btnStyle, GUILayout.Height(26f)))
                {
                    ApplyPuppetVictimCameraMode(_puppetTarget, 1, false);
                }
                _puppetReleaseResetCam = DrawSwitchButton(_puppetReleaseResetCam, "Cam-Reset bei ESC");
                if (GUILayout.Button("Freigeben [ESC]", _dangerBtnStyle, GUILayout.Width(124f), GUILayout.Height(26f)))
                {
                    StopPuppetMode("Button");
                }
                GUILayout.EndHorizontal();
                DrawSectionEnd();
            }

            if (_playersSubTab == 1)
            {
                DrawPlayersMassSubTab(remoteCount);
                return;
            }
            if (_playersSubTab == 2)
            {
                DrawPlayersOrbitAndSpectateSubTab(localPc);
                return;
            }

            // SubTab 0: Clean Individual Player List
            DrawSectionStart("Spieler in der Sitzung", "Klicke auf 'Mehr [v]' pro Spieler fuer alle Extras");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Suche:", GUILayout.Width(48f));
            _playerSearch = GUILayout.TextField(_playerSearch, 40, _inputStyle);
            if (GUILayout.Button("X", _btnStyle, GUILayout.Width(28f))) _playerSearch = "";
            if (GUILayout.Button("Alle zu mir", _accentBtnStyle, GUILayout.Width(100f), GUILayout.Height(24f))) TeleportAllToMe();
            GUILayout.EndHorizontal();

            Vector3 myPos = (localPc != null && localPc.GetPlayerCharacter() != null) ? localPc.GetPlayerCharacter().GetPlayerPosition() : Vector3.zero;
            string pq = _playerSearch != null ? _playerSearch.Trim().ToLowerInvariant() : "";

            _playerScroll = GUILayout.BeginScrollView(_playerScroll, GUILayout.ExpandHeight(true));
            if (players != null)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    PlayerController target = players[i];
                    if (target == null) continue;

                    bool isMainLocal = (target == localPc);
                    string pName = SafeGetPlayerName(target);
                    if (pq.Length > 0 && !pName.ToLowerInvariant().Contains(pq)) continue;

                    PlayerCharacter targetChar = target.GetPlayerCharacter();
                    string distStr = targetChar != null ? string.Format("{0:F0}m", Vector3.Distance(myPos, targetChar.GetPlayerPosition())) : "kein Char";
                    uint netId = target.networkObject != null ? target.networkObject.GetNetworkID() : 0;
                    bool isFrozen = netId != 0 && _frozenPlayerNetIds.Contains(netId);
                    RemotePlayerModState st = netId != 0 ? GetRemoteMods(netId, false) : null;
                    string badges = BuildRemoteBadges(st, isFrozen);

                    GUILayout.BeginVertical((st != null && (st.Fly || st.NoClip || st.Godmode)) ? _minigameActiveCardStyle : _subCardStyle);
                    GUILayout.Label((isMainLocal ? "[DU] " : "") + pName + "  (" + distStr + ")" + badges, _headerStyle);

                    GUILayout.BeginHorizontal();
                    if (isMainLocal)
                    {
                        if (GUILayout.Button("+$10k", _successBtnStyle, GUILayout.Width(68f), GUILayout.Height(24f))) GiveMoneyToLocal(10000);
                        if (GUILayout.Button("Outfit", _btnStyle, GUILayout.Width(64f), GUILayout.Height(24f))) ApplyOutfitAction(target, "mix");
                        GUI.enabled = !_isUnlockingBulk;
                        if (GUILayout.Button("Unlock All", _goldBtnStyle, GUILayout.Width(94f), GUILayout.Height(24f))) StartMassUnlockAllForTargets(new List<PlayerController> { target }, pName);
                        GUI.enabled = true;
                        if (GUILayout.Button("Geschenke (Nah)", _successBtnStyle, GUILayout.Width(124f), GUILayout.Height(24f))) UnlockLoadedPresentsForTargets(new List<PlayerController> { target }, pName, true);
                        if (!_isAutoFarmingPresents)
                        {
                            if (GUILayout.Button("Geschenke (Tour)", _accentBtnStyle, GUILayout.Width(130f), GUILayout.Height(24f))) StartAutoFarmWizardPresentsForTargets(new List<PlayerController> { target }, pName);
                        }
                        else
                        {
                            if (GUILayout.Button("Tour STOP", _dangerBtnStyle, GUILayout.Width(96f), GUILayout.Height(24f))) _isAutoFarmingPresents = false;
                        }
                        GUILayout.FlexibleSpace();
                    }
                    else
                    {
                        if (GUILayout.Button("Zu mir", _accentBtnStyle, GUILayout.Width(68f), GUILayout.Height(24f))) BringPlayer(target);
                        if (GUILayout.Button("Vor mich", _accentBtnStyle, GUILayout.Width(76f), GUILayout.Height(24f))) BringPlayerInFront(target);
                        if (GUILayout.Button("Zu ihm", _btnStyle, GUILayout.Width(64f), GUILayout.Height(24f))) GotoPlayer(target);
                        if (GUILayout.Button("Tausch", _btnStyle, GUILayout.Width(66f), GUILayout.Height(24f))) SwapWithPlayer(target);
                        if (GUILayout.Button("+$10k", _successBtnStyle, GUILayout.Width(64f), GUILayout.Height(24f))) GiveMoneyToPlayer(target, pName, 10000);
                        bool isThisPuppet = (_puppetTarget == target);
                        if (GUILayout.Button(isThisPuppet ? "Freigeben" : "Steuern", isThisPuppet ? _dangerBtnStyle : _goldBtnStyle, GUILayout.Width(78f), GUILayout.Height(24f)))
                        {
                            if (isThisPuppet) StopPuppetMode("Button");
                            else StartPuppetMode(target, _puppetVictimCamMode);
                        }
                        if (GUILayout.Button("Kick", _dangerBtnStyle, GUILayout.Width(58f), GUILayout.Height(24f))) KickPlayer(target, pName);
                        GUILayout.FlexibleSpace();
                    }
                    GUILayout.EndHorizontal();

                    if (!isMainLocal && netId != 0)
                    {
                        GUILayout.Space(3f);
                        bool bFly = st != null && st.Fly;
                        bool bNc = st != null && st.NoClip;
                        bool bGod = st != null && st.Godmode;
                        bool bNoRag = st != null && st.NoRagdoll;
                        bool bAir = st != null && st.InfiniteJump;
                        bool bMoon = st != null && st.LowGravity;
                        bool isExpanded = _expandedPlayerNetIds.Contains(netId);

                        GUILayout.BeginHorizontal();
                        if (DrawMiniToggleBtn(bFly, "Fly", 62f)) ToggleRemoteMod(target, pName, "fly");
                        if (DrawMiniToggleBtn(bNc, "NoClip", 72f)) ToggleRemoteMod(target, pName, "noclip");
                        if (DrawMiniToggleBtn(bGod, "God", 60f)) ToggleRemoteMod(target, pName, "godmode");
                        if (DrawMiniToggleBtn(bNoRag, "NoRag", 72f)) ToggleRemoteMod(target, pName, "noragdoll");
                        if (DrawMiniToggleBtn(bAir, "AirJump", 78f)) ToggleRemoteMod(target, pName, "airjump");
                        if (DrawMiniToggleBtn(bMoon, "MoonGrav", 84f)) ToggleRemoteMod(target, pName, "lowgrav");
                        GUI.enabled = !_isUnlockingBulk;
                        if (GUILayout.Button("Unlock All", _goldBtnStyle, GUILayout.Width(80f), GUILayout.Height(22f))) StartMassUnlockAllForTargets(new List<PlayerController> { target }, pName);
                        GUI.enabled = true;
                        if (GUILayout.Button("Gesch.", _successBtnStyle, GUILayout.Width(58f), GUILayout.Height(22f))) UnlockLoadedPresentsForTargets(new List<PlayerController> { target }, pName, true);
                        GUILayout.FlexibleSpace();
                        if (GUILayout.Button(isFrozen ? "Auftauen" : "Eis", isFrozen ? _dangerBtnStyle : _btnStyle, GUILayout.Width(64f), GUILayout.Height(22f))) ToggleFreezePlayer(target, pName);
                        if (GUILayout.Button(isExpanded ? "Weniger [^]" : "Mehr [v]", isExpanded ? _accentBtnStyle : _goldBtnStyle, GUILayout.Width(90f), GUILayout.Height(22f)))
                        {
                            if (isExpanded) _expandedPlayerNetIds.Remove(netId);
                            else _expandedPlayerNetIds.Add(netId);
                        }
                        GUILayout.EndHorizontal();

                        if (isExpanded)
                        {
                            DrawExpandedRemotePlayerControls(target, targetChar, netId, pName, st ?? GetRemoteMods(netId, true));
                        }
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndScrollView();
            DrawSectionEnd();
        }

        private void DrawPlayersMassSubTab(int remoteCount)
        {
            GUILayout.BeginHorizontal(_subCardStyle);
            if (GUILayout.Button("Bewegung, Fun & Aktionen", _massSubTab == 0 ? _accentBtnStyle : _btnStyle, GUILayout.Height(26f))) _massSubTab = 0;
            if (GUILayout.Button("Spezial-Trolling & Modded Items", _massSubTab == 1 ? _accentBtnStyle : _btnStyle, GUILayout.Height(26f))) _massSubTab = 1;
            GUILayout.EndHorizontal();

            _playerScroll = GUILayout.BeginScrollView(_playerScroll, GUILayout.ExpandHeight(true));

            if (_massSubTab == 0)
            {
                DrawSectionStart("Fliegen, Bewegung & Schutz (Alle " + remoteCount + " anderen Spieler)");
                GUILayout.BeginHorizontal();
                if (DrawMassToggleBtn(AreAllRemoteFlag("fly"), "Alle Fly")) ToggleMassRemoteFlag("fly", "Alle Fly");
                if (DrawMassToggleBtn(AreAllRemoteFlag("noclip"), "Alle NoClip")) ToggleMassRemoteFlag("noclip", "Alle NoClip");
                if (DrawMassToggleBtn(AreAllRemoteFlag("godmode"), "Alle Godmode")) ToggleMassRemoteFlag("godmode", "Alle Godmode");
                if (DrawMassToggleBtn(AreAllRemoteFlag("noragdoll"), "Alle No-Ragdoll")) ToggleMassRemoteFlag("noragdoll", "Alle No-Ragdoll");
                if (DrawMassToggleBtn(AreAllRemoteFlag("airjump"), "Alle Air-Jump")) ToggleMassRemoteFlag("airjump", "Alle Air-Jump");
                if (DrawMassToggleBtn(AreAllRemoteFlag("lowgrav"), "Alle Moon-Grav")) ToggleMassRemoteFlag("lowgrav", "Alle Moon-Gravity");
                GUILayout.EndHorizontal();

                GUILayout.Space(6f);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Flug-Tempo (" + _remoteFlySpeed.ToString("F0") + "):", _mutedLabelStyle, GUILayout.Width(118f));
                _remoteFlySpeed = GUILayout.HorizontalSlider(_remoteFlySpeed, 10f, 120f, GUILayout.Width(130f));
                GUILayout.Space(12f);
                if (GUILayout.Button("Speed " + _massSpeedSlider.ToString("F1") + "x setzen", _accentBtnStyle, GUILayout.Width(124f), GUILayout.Height(24f))) SetMassSpeedOrJump(true, _massSpeedSlider);
                _massSpeedSlider = GUILayout.HorizontalSlider(_massSpeedSlider, 1f, 10f, GUILayout.Width(100f));
                GUILayout.Space(12f);
                if (GUILayout.Button("Sprung " + _massJumpSlider.ToString("F1") + "x setzen", _accentBtnStyle, GUILayout.Width(124f), GUILayout.Height(24f))) SetMassSpeedOrJump(false, _massJumpSlider);
                _massJumpSlider = GUILayout.HorizontalSlider(_massJumpSlider, 1f, 10f, GUILayout.Width(100f));
                GUILayout.EndHorizontal();
                DrawSectionEnd();

                DrawSectionStart("Fun- & Trolling-Modi (Fuer alle anderen)");
                GUILayout.BeginHorizontal();
                if (DrawMassToggleBtn(AreAllRemoteFlag("rainbow"), "Alle Rainbow")) ToggleMassRemoteFlag("rainbow", "Alle Rainbow-Skin");
                if (DrawMassToggleBtn(AreAllRemoteFlag("disco"), "Alle Disco-Outfit")) ToggleMassRemoteFlag("disco", "Alle Disco-Outfit");
                if (DrawMassToggleBtn(AreAllRemoteFlag("spin"), "Alle Tornado-Spin")) ToggleMassRemoteFlag("spin", "Alle Tornado-Spin");
                if (DrawMassToggleBtn(AreAllRemoteFlag("bounce"), "Alle Trampolin")) ToggleMassRemoteFlag("bounce", "Alle Bounce");
                if (DrawMassToggleBtn(AreAllRemoteFlag("aura"), "Alle Boom-Aura")) ToggleMassRemoteFlag("aura", "Alle Boom-Aura");
                if (DrawMassToggleBtn(AreAllRemoteFlag("moneyrain"), "Alle Geldregen")) ToggleMassRemoteFlag("moneyrain", "Alle Geldregen");
                GUILayout.EndHorizontal();
                DrawSectionEnd();

                DrawSectionStart("Sofort-Aktionen, Chaos & Spawner (Alle)");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Alle zu mir", _accentBtnStyle, GUILayout.Height(26f))) TeleportAllToMe();
                if (GUILayout.Button("Alle Einfrieren", _btnStyle, GUILayout.Height(26f))) SetFreezeAll(true);
                if (GUILayout.Button("Alle Auftauen", _btnStyle, GUILayout.Height(26f))) SetFreezeAll(false);
                if (GUILayout.Button("Alle Blitz", _goldBtnStyle, GUILayout.Height(26f))) StrikeAllPlayersWithLightning();
                if (GUILayout.Button("Alle Boom", _dangerBtnStyle, GUILayout.Height(26f))) LaunchAllPlayers();
                if (GUILayout.Button("Alle Rag", _dangerBtnStyle, GUILayout.Height(26f))) ActionOnAllRemotePlayers("ragdoll");
                if (GUILayout.Button("Alle Kill", _dangerBtnStyle, GUILayout.Height(26f))) ActionOnAllRemotePlayers("kill");
                if (GUILayout.Button("Alle Respawn", _btnStyle, GUILayout.Height(26f))) ActionOnAllRemotePlayers("respawn");
                GUILayout.EndHorizontal();

                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Alle +$50k", _successBtnStyle, GUILayout.Height(26f))) GiveMoneyToAll(50000);
                if (GUILayout.Button("Alle Outfit", _btnStyle, GUILayout.Height(26f))) RandomizeAllPlayersOutfit();
                if (GUILayout.Button("Alle aus Auto", _btnStyle, GUILayout.Height(26f))) EvacuateAllVehicles();
                if (GUILayout.Button("Alle Heli spawnen", _btnStyle, GUILayout.Height(26f))) SpawnVehicleForAllRemote("heli");
                if (GUILayout.Button("Alle UFO spawnen", _btnStyle, GUILayout.Height(26f))) SpawnVehicleForAllRemote("ufo");
                GUI.enabled = !_isUnlockingBulk;
                if (GUILayout.Button("Alle Unlock All", _goldBtnStyle, GUILayout.Height(26f))) StartMassUnlockAllForTargets(GameInstance.Instance.GetPlayerControllers(), "alle Spieler");
                GUI.enabled = true;
                if (!_isAutoFarmingPresents)
                {
                    if (GUILayout.Button("Alle Geschenke (Tour)", _successBtnStyle, GUILayout.Height(26f))) StartAutoFarmWizardPresentsForTargets(GameInstance.Instance.GetPlayerControllers(), "alle Spieler");
                }
                else
                {
                    if (GUILayout.Button("Tour STOP", _dangerBtnStyle, GUILayout.Height(26f))) _isAutoFarmingPresents = false;
                }
                GUILayout.EndHorizontal();
                DrawSectionEnd();
            }
            else
            {
                DrawSectionStart("Spezial-Trolling (Kaefig, UFO-Entfuehrung & Schrott-Tausch)", "Repliziert sauber an PC, EOS & PS5");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Alle in Kaefig (" + _allSpawnedCageObjects.Count + ")", _dangerBtnStyle, GUILayout.Height(28f))) SpawnJailCageForAllRemote();
                if (GUILayout.Button("Alle Kaefige weg", _successBtnStyle, GUILayout.Height(28f))) RemoveAllJailCages();
                if (GUILayout.Button("Alle UFO-Entfuehrung", _accentBtnStyle, GUILayout.Height(28f))) StartFakeUfoAbductionForAllRemote();
                if (GUILayout.Button("UFO-Entf. STOP", _dangerBtnStyle, GUILayout.Height(28f))) StopAllAbductions();
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Alle -> Schrott-Auto", _goldBtnStyle, GUILayout.Height(28f))) SwapAllRemoteVehiclesToScrap(false);
                if (GUILayout.Button("Alle -> 3-Wheeler", _btnStyle, GUILayout.Height(28f))) SwapAllRemoteVehiclesToScrap(true);
                GUILayout.EndHorizontal();
                DrawSectionEnd();

                DrawSectionStart("Modded Gegenstaende an ALLE Spieler geben", "Dev-Huete, Mod-Outfits & 2-Auto-Hybride");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Allen Dev: Alex", _goldBtnStyle, GUILayout.Height(26f))) EquipOrGiveClothingKey(GetRemoteTargetsList(), "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatAlex.prefab", _modClothColorIdx, "Dev Hat Alex");
                if (GUILayout.Button("Allen Dev: Mark", _goldBtnStyle, GUILayout.Height(26f))) EquipOrGiveClothingKey(GetRemoteTargetsList(), "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatMark.prefab", _modClothColorIdx, "Dev Hat Mark");
                if (GUILayout.Button("Allen Dev: Tom", _goldBtnStyle, GUILayout.Height(26f))) EquipOrGiveClothingKey(GetRemoteTargetsList(), "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatTom.prefab", _modClothColorIdx, "Dev Hat Tom");
                if (GUILayout.Button("Allen Dev: Will", _goldBtnStyle, GUILayout.Height(26f))) EquipOrGiveClothingKey(GetRemoteTargetsList(), "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatWill.prefab", _modClothColorIdx, "Dev Hat Will");
                if (GUILayout.Button("Allen Test-Outfit", _accentBtnStyle, GUILayout.Height(26f))) EquipModdedOutfitPreset(GetRemoteTargetsList(), "testoutfit", _modClothColorIdx);
                GUILayout.EndHorizontal();
                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Allen Mod-VIP Outfit", _accentBtnStyle, GUILayout.Height(26f))) EquipModdedOutfitPreset(GetRemoteTargetsList(), "alex", _modClothColorIdx > 0 ? _modClothColorIdx : 1);
                if (GUILayout.Button("Allen BlackHole-Suit", _accentBtnStyle, GUILayout.Height(26f))) EquipModdedOutfitPreset(GetRemoteTargetsList(), "blackhole", _modClothColorIdx > 0 ? _modClothColorIdx : 3);
                if (GUILayout.Button("Allen Neon-UFO", _successBtnStyle, GUILayout.Height(26f))) GiveModdedVehicleToAllRemote("ufo", _modPaintIdx);
                if (GUILayout.Button("Allen Monster+UFO Hybrid", _goldBtnStyle, GUILayout.Height(26f))) SpawnHybridPresetForAllRemote("monster", "ufo");
                if (GUILayout.Button("Allen Zufall-Hybrid", _btnStyle, GUILayout.Height(26f))) SpawnHybridPresetForAllRemote("random", "random");
                GUILayout.EndHorizontal();
                DrawSectionEnd();
            }

            GUILayout.EndScrollView();
        }

        private void DrawPlayersOrbitAndSpectateSubTab(PlayerController localPc)
        {
            DrawSectionStart("Spieler-Orbit / Magnet um dich");
            GUILayout.BeginHorizontal();
            bool newOrbit = DrawSwitchButton(_playerOrbitMode, "Orbit / Magnet AN/AUS");
            if (newOrbit != _playerOrbitMode) { _playerOrbitMode = newOrbit; SetStatus(_playerOrbitMode ? "Spieler-Orbit AN!" : "Spieler-Orbit AUS!"); }
            GUILayout.Label("Radius: " + _orbitRadius.ToString("F0") + "m", GUILayout.Width(84f));
            _orbitRadius = GUILayout.HorizontalSlider(_orbitRadius, 3f, 22f);
            GUILayout.EndHorizontal();
            DrawSectionEnd();

            DrawSectionStart("Spieler beobachten (Spectate)");
            PlayerControllerSpectate spec = localPc != null ? localPc.GetPlayerControllerSpectate() : null;
            bool isSpec = spec != null && spec.IsSpectating();
            PlayerController specTarget = isSpec ? spec.GetSpectatingPlayer() : null;
            GUILayout.Label(isSpec ? ("Aktuell beobachtet: " + (specTarget != null ? SafeGetPlayerName(specTarget) : "Aktiv")) : "Status: Ausgeschaltet", _headerStyle);
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("< Vorheriger Spieler", _btnStyle, GUILayout.Height(30f))) StepSpectate(false);
            if (GUILayout.Button(isSpec ? "Spectate BEENDEN" : "Spectate STARTEN", isSpec ? _dangerBtnStyle : _accentBtnStyle, GUILayout.Height(30f))) ToggleSpectateMode();
            if (GUILayout.Button("Naechster Spieler >", _btnStyle, GUILayout.Height(30f))) StepSpectate(true);
            GUILayout.EndHorizontal();
            DrawSectionEnd();
        }

        // ======================== TAB 2: LOCATIONS & PRESENTS TP ========================

        private void DrawLocationsTab()
        {
            if (!GameInstance.InstanceExists)
            {
                DrawSectionStart("Orte & Geschenke");
                GUILayout.Label("Bitte erst eine Welt laden.");
                DrawSectionEnd();
                return;
            }

            PlayerController lpc = GetLocalPlayerController();
            PlayerControllerUnlocker unlocker = lpc != null ? lpc.GetPlayerControllerUnlocker() : null;
            string presentProgress = "Map-Fortschritt: --";
            if (unlocker != null)
            {
                int curP, totalP;
                unlocker.HasUnlockedAllPresentsInActiveScene(out curP, out totalP);
                presentProgress = string.Format("Geschenke: {0} / {1}", curP, totalP);
            }

            DrawSectionStart("Geschenke & Karten-Waypoint", presentProgress);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Naechstes Geschenk (DU)", _accentBtnStyle, GUILayout.Height(28f))) TeleportToNextPresent(false);
            if (GUILayout.Button("Naechstes Geschenk (ALLE)", _accentBtnStyle, GUILayout.Height(28f))) TeleportToNextPresent(true);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Nahe einsammeln", _successBtnStyle, GUILayout.Height(26f))) CollectNearbyLoadedPresentsInternal(true);
            if (!_isAutoFarmingPresents)
            {
                if (GUILayout.Button("Alle Map-Geschenke abfarmen (alle fuer ALLE!)", _goldBtnStyle, GUILayout.Height(26f))) StartAutoFarmWizardPresents();
            }
            else
            {
                if (GUILayout.Button("Auto-Farm STOPPEN", _dangerBtnStyle, GUILayout.Height(26f))) _isAutoFarmingPresents = false;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Zum Karten-Marker TP (DU)", _btnStyle, GUILayout.Height(26f))) TeleportToMapWaypoint(false);
            if (GUILayout.Button("ALLE zum Karten-Marker TP", _btnStyle, GUILayout.Height(26f))) TeleportToMapWaypoint(true);
            _autoCollectNearby = DrawSwitchButton(_autoCollectNearby, "Auto-Collect nah");
            GUILayout.EndHorizontal();
            DrawSectionEnd();

            DrawSectionStart("Eigene Wegpunkte (Session)", _customWaypoints.Count + " gespeichert");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Name:", GUILayout.Width(45f));
            _customWpName = GUILayout.TextField(_customWpName, 32, _inputStyle, GUILayout.Width(170f));
            if (GUILayout.Button("Hier speichern", _successBtnStyle, GUILayout.Width(115f), GUILayout.Height(24f))) SaveCustomWaypoint();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            if (_customWaypoints.Count > 0)
            {
                for (int w = 0; w < _customWaypoints.Count; w++)
                {
                    LocationEntry cw = _customWaypoints[w];
                    GUILayout.BeginHorizontal(_subCardStyle);
                    GUILayout.Label(cw.Title + string.Format(" ({0:F0},{1:F0},{2:F0})", cw.Position.x, cw.Position.y, cw.Position.z), GUILayout.ExpandWidth(true));
                    if (GUILayout.Button("Hin", _accentBtnStyle, GUILayout.Width(52f), GUILayout.Height(22f))) TeleportLocalTo(cw.Position, cw.Title);
                    if (GUILayout.Button("Alle hin", _btnStyle, GUILayout.Width(68f), GUILayout.Height(22f))) TeleportAllToPosition(cw.Position, cw.Title);
                    if (GUILayout.Button("X", _dangerBtnStyle, GUILayout.Width(28f), GUILayout.Height(22f))) { _customWaypoints.RemoveAt(w); MarkConfigDirty(); break; }
                    GUILayout.EndHorizontal();
                }
            }
            DrawSectionEnd();

            DrawSectionStart("Welt-Orte (Schnellreise)", _locations.Count + " Orte gescannt");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Suche:", GUILayout.Width(48f));
            _locSearch = GUILayout.TextField(_locSearch, 40, _inputStyle);
            if (GUILayout.Button("X", _btnStyle, GUILayout.Width(28f))) _locSearch = "";
            if (GUILayout.Button("Neu scannen", _accentBtnStyle, GUILayout.Width(105f))) ScanLocations();
            GUILayout.EndHorizontal();

            string query = _locSearch != null ? _locSearch.Trim().ToLowerInvariant() : "";
            List<LocationEntry> shown = new List<LocationEntry>();
            for (int i = 0; i < _locations.Count; i++)
            {
                LocationEntry e = _locations[i];
                if (query.Length > 0 && !e.Title.ToLowerInvariant().Contains(query) && !e.Category.ToLowerInvariant().Contains(query))
                    continue;
                shown.Add(e);
            }

            _locScroll = GUILayout.BeginScrollView(_locScroll, GUILayout.ExpandHeight(true));
            for (int i = 0; i < shown.Count; i++)
            {
                LocationEntry loc = shown[i];
                GUILayout.BeginHorizontal(_subCardStyle);
                GUILayout.Label(loc.Title + "  [" + loc.Category + "]", GUILayout.ExpandWidth(true));
                if (GUILayout.Button("Hin", _accentBtnStyle, GUILayout.Width(58f), GUILayout.Height(24f)))
                {
                    TeleportLocalTo(loc.Position + Vector3.up * 1.5f, loc.Title);
                }
                if (GUILayout.Button("Alle hin", _btnStyle, GUILayout.Width(76f), GUILayout.Height(24f)))
                {
                    TeleportAllToPosition(loc.Position + Vector3.up * 1.5f, loc.Title);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            DrawSectionEnd();
        }

        // ======================== TAB 3: WORLD, TIME, CHAOS & UNLOCKS ========================

        private void DrawWorldAndUnlocksTab()
        {
            GUILayout.BeginHorizontal(_cardStyle);
            if (GUILayout.Button("Zeit, Wetter & Chaos", _worldSubTab == 0 ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f))) _worldSubTab = 0;
            if (GUILayout.Button("Unlocks, Minimap & Deep-Scan", _worldSubTab == 1 ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f))) _worldSubTab = 1;
            GUILayout.EndHorizontal();

            _worldScroll = GUILayout.BeginScrollView(_worldScroll, GUILayout.ExpandHeight(true));

            if (_worldSubTab == 0)
            {
                DayNightCycle dnc = DayNightCycle.InstanceExists ? DayNightCycle.Instance : null;
                string timeText = dnc != null ? ("Uhrzeit: " + dnc.GetTimeString() + " (Tag " + dnc.GetDayNum() + ")") : "Tageszeit nicht aktiv";
                DrawSectionStart("Tageszeit, Wetter, Disco & Schwerkraft", timeText);

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Morgen", _btnStyle)) SetWorldTimePreset("morning");
                if (GUILayout.Button("Mittag", _btnStyle)) SetWorldTimePreset("midday");
                if (GUILayout.Button("Abend", _btnStyle)) SetWorldTimePreset("evening");
                if (GUILayout.Button("Mitternacht", _btnStyle)) SetWorldTimePreset("midnight");
                if (GUILayout.Button("Zeit 0x", _btnStyle)) SetWorldTimeSpeed(0f);
                if (GUILayout.Button("Zeit 1x", _btnStyle)) SetWorldTimeSpeed(1f);
                GUILayout.EndHorizontal();

                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Zeit: " + _timeSliderValue.ToString("F0") + "/360", GUILayout.Width(95f));
                float newTime = GUILayout.HorizontalSlider(_timeSliderValue, 0f, 359f);
                if (Math.Abs(newTime - _timeSliderValue) > 1f)
                {
                    _timeSliderValue = newTime;
                    if (dnc != null && IsServerOrSingleplayer()) dnc.SetTimeOfDay(_timeSliderValue);
                }
                GUILayout.Label("Tempo: " + _timeSpeed.ToString("F1") + "x", GUILayout.Width(82f));
                float newSpd = GUILayout.HorizontalSlider(_timeSpeed, 0f, 20f, GUILayout.Width(120f));
                if (Math.Abs(newSpd - _timeSpeed) > 0.1f) SetWorldTimeSpeed(newSpd);
                GUILayout.EndHorizontal();

                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Wetter:", GUILayout.Width(52f));
                WeatherSystem ws = WeatherSystem.InstanceExists ? WeatherSystem.Instance : null;
                if (ws != null)
                {
                    WeatherData[] weathers = ws.GetAllWeatherData();
                    if (weathers != null)
                    {
                        int shownW = Math.Min(weathers.Length, 5);
                        for (int i = 0; i < shownW; i++)
                        {
                            string wTitle = (weathers[i] != null && weathers[i].data != null && !string.IsNullOrEmpty(weathers[i].data.title))
                                ? weathers[i].data.title
                                : ("Wetter " + (i + 1));
                            if (GUILayout.Button(wTitle, _btnStyle)) SetWeatherIndex(i, wTitle);
                        }
                    }
                    if (GUILayout.Button("Naechstes", _accentBtnStyle)) NextWeather();
                    if (GUILayout.Button("Reset", _btnStyle)) ResetWeather();
                }
                else
                {
                    GUILayout.Label("(WeatherSystem noch nicht geladen)", _mutedLabelStyle);
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Schwerkraft: " + _gravityY.ToString("F2"), GUILayout.Width(120f));
                if (GUILayout.Button("Normal (-9.81)", _btnStyle)) SetWorldGravity(-9.81f);
                if (GUILayout.Button("Mond (-2.5)", _btnStyle)) SetWorldGravity(-2.5f);
                if (GUILayout.Button("Zero-G (0)", _accentBtnStyle)) SetWorldGravity(0f);
                if (GUILayout.Button("Super (-25)", _dangerBtnStyle)) SetWorldGravity(-25f);
                GUILayout.EndHorizontal();

                GUILayout.Space(4f);
                bool newDisco = DrawSwitchButton(_discoWorldMode, "Disco-Welt (Zyklischer Neon-Nebel & Sonnenlicht)");
                if (newDisco != _discoWorldMode)
                {
                    _discoWorldMode = newDisco;
                    if (!_discoWorldMode) ResetDiscoWorldOverride();
                    SetStatus(_discoWorldMode ? "Disco-Welt AN!" : "Disco-Welt AUS!");
                }
                DrawSectionEnd();

                DrawSectionStart("Chaos, Gravity Gun, Jobs & Fahrzeuge", FormatKeyLabel(_hkGravGun) + " = Objekt greifen | Mausrad = Distanz");
                GUILayout.BeginHorizontal();
                bool newGrav = DrawSwitchButton(_gravityGunMode, "Gravity Gun [" + FormatKeyLabel(_hkGravGun) + "]");
                if (newGrav != _gravityGunMode) SetGravityGunMode(newGrav);
                bool newStorm = DrawSwitchButton(_lightningStorm, "Blitzsturm (Host)");
                if (newStorm != _lightningStorm) { _lightningStorm = newStorm; SetStatus(_lightningStorm ? "Blitzsturm AN!" : "Blitzsturm AUS!"); }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                _crosshairExplosionMode = DrawSwitchButton(_crosshairExplosionMode, "Klick-Boom [Linksklick]");
                _crosshairLightningMode = DrawSwitchButton(_crosshairLightningMode, "Klick-Blitz [Rechtsklick]");
                _explosiveTouch = DrawSwitchButton(_explosiveTouch, "Explosiver Touch");
                GUILayout.EndHorizontal();

                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Sprengkraft: " + _explosionForce.ToString("F0"), GUILayout.Width(125f));
                _explosionForce = GUILayout.HorizontalSlider(_explosionForce, 300f, 4000f);
                if (GUILayout.Button("Boom [" + FormatKeyLabel(_hkExplosion) + "]", _dangerBtnStyle, GUILayout.Width(115f))) TriggerCrosshairExplosion();
                if (GUILayout.Button("Blitz [" + FormatKeyLabel(_hkLightning) + "]", _goldBtnStyle, GUILayout.Width(105f))) TriggerCrosshairLightning();
                GUILayout.EndHorizontal();

                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Alle Autos her", _accentBtnStyle)) BringAllVehiclesToMe();
                if (GUILayout.Button(_vehiclesLocked ? "Autos entsperren" : "Autos sperren", _btnStyle)) ToggleLockAllVehicles();
                if (GUILayout.Button("Autos sprengen", _dangerBtnStyle)) ExplodeNearbyVehicles();
                if (GUILayout.Button("Alle aus Autos", _btnStyle)) EvacuateAllVehicles();
                if (GUILayout.Button("Aktiven Job fertig!", _successBtnStyle)) CompleteCurrentJob();
                GUILayout.EndHorizontal();
                DrawSectionEnd();

                DrawLobbyMapSwitcherCard(true);
            }
            else
            {
                DrawSectionStart("Freischaltungen (DU)", "Ohne Mods bei Mitspielern");
                bool showPresents = PresentManager.InstanceExists && PresentManager.Instance.IsShowingAllPresentsOnMinimap();
                bool newShowPresents = DrawSwitchButton(showPresents, "Alle Geschenke auf der Minimap anzeigen");
                if (newShowPresents != showPresents)
                {
                    if (PresentManager.InstanceExists)
                    {
                        PresentManager.Instance.SetShowAllPresentsOnMinimap(newShowPresents);
                        _showPresentsOnMap = newShowPresents;
                        SetStatus(newShowPresents ? "Alle Geschenke auf Minimap sichtbar!" : "Geschenke-Minimap auf Standard.");
                    }
                    else SetStatus("PresentManager noch nicht geladen!");
                }

                GUILayout.Space(6f);
                GUILayout.BeginHorizontal();
                GUI.enabled = !_isUnlockingBulk;
                if (GUILayout.Button("Erfolge (DU)", _btnStyle, GUILayout.Height(28f))) UnlockAllAchievements();
                if (GUILayout.Button("Kleidung (DU)", _btnStyle, GUILayout.Height(28f))) StartUnlockAllClothing();
                if (GUILayout.Button("Autos (DU)", _btnStyle, GUILayout.Height(28f))) StartUnlockAllVehicles();
                if (GUILayout.Button("Haustiere (DU)", _btnStyle, GUILayout.Height(28f))) UnlockAllPetsLocal(true);
                if (GUILayout.Button("Geschenke (DU)", _btnStyle, GUILayout.Height(28f))) UnlockAllPresentsLocal(true);
                if (GUILayout.Button("Haeuser (DU)", _btnStyle, GUILayout.Height(28f)))
                {
                    PlayerController lpc = GetLocalPlayerController();
                    if (lpc != null) UnlockAllHousesForTargets(new List<PlayerController> { lpc }, "dich");
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();

                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                GUI.enabled = !_isUnlockingBulk;
                if (GUILayout.Button("Space freischalten (ohne Ausbildung)", _accentBtnStyle, GUILayout.Height(30f))) UnlockSpaceWithoutTraining(true);
                if (GUILayout.Button("UNLOCK ALL (Alles + Space + Pets + Spieldatei-Scan)", _goldBtnStyle, GUILayout.Height(30f))) StartUnlockAllEverythingLocal();
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                DrawSectionEnd();

                DrawSectionStart("Freischaltungen fuer ALLE Spieler (als Host)", "Direkt auf Mitspieler anwenden");
                GUILayout.BeginHorizontal();
                GUI.enabled = !_isUnlockingBulk;
                if (GUILayout.Button("Allen Rewards (Kleidung/Autos/Pets)", _successBtnStyle, GUILayout.Height(28f)))
                {
                    if (GameInstance.InstanceExists) StartUnlockRewardsForTargets(GameInstance.Instance.GetPlayerControllers(), "alle Spieler");
                }
                if (GUILayout.Button("Allen geladene Geschenke", _successBtnStyle, GUILayout.Height(28f))) UnlockLoadedPresentsForAll();
                if (GUILayout.Button("Allen Haeuser", _successBtnStyle, GUILayout.Height(28f)))
                {
                    if (GameInstance.InstanceExists) UnlockAllHousesForTargets(GameInstance.Instance.GetPlayerControllers(), "alle Spieler");
                }
                if (GUILayout.Button("ALLE Unlock All", _goldBtnStyle, GUILayout.Height(28f)))
                {
                    if (GameInstance.InstanceExists) StartMassUnlockAllForTargets(GameInstance.Instance.GetPlayerControllers(), "alle Spieler");
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                DrawSectionEnd();
            }

            GUILayout.EndScrollView();
        }

        // ======================== TAB 4: MONEY ========================

        private void DrawMoneyTab()
        {
            DrawSectionStart("Geldsack Spawner, Geld-Kanone & Cleanup", "Host / Einzelspieler");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Wert ($):", GUILayout.Width(65f));
            _bagAmountInput = GUILayout.TextField(_bagAmountInput, 12, _inputStyle, GUILayout.Width(160f));
            if (GUILayout.Button("1k", _btnStyle)) _bagAmountInput = "1000";
            if (GUILayout.Button("10k", _btnStyle)) _bagAmountInput = "10000";
            if (GUILayout.Button("100k", _btnStyle)) _bagAmountInput = "100000";
            if (GUILayout.Button("1M", _btnStyle)) _bagAmountInput = "1000000";
            if (GUILayout.Button("10M", _btnStyle)) _bagAmountInput = "10000000";
            if (GUILayout.Button("100M", _goldBtnStyle)) _bagAmountInput = "100000000";
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("1x Sack spawnen", _successBtnStyle, GUILayout.Height(30f))) SpawnBagsFromInput(1);
            if (GUILayout.Button("5x Saecke spawnen", _successBtnStyle, GUILayout.Height(30f))) SpawnBagsFromInput(5);
            if (GUILayout.Button("10x Saecke", _accentBtnStyle, GUILayout.Height(30f))) SpawnBagsFromInput(10);
            if (GUILayout.Button("Kanone 1x", _goldBtnStyle, GUILayout.Height(30f))) FireMoneyCannon(1);
            if (GUILayout.Button("Kanone Salve 5x", _goldBtnStyle, GUILayout.Height(30f))) FireMoneyCannon(5);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            _moneyRainMode = DrawSwitchButton(_moneyRainMode, "Geld-Regen ueber ALLEN");
            _moneyCannonHotkey = DrawSwitchButton(_moneyCannonHotkey, "Geld-Kanone Taste [F7]");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Kanonen-Druck: " + _moneyCannonForce.ToString("F0"), GUILayout.Width(135f));
            _moneyCannonForce = GUILayout.HorizontalSlider(_moneyCannonForce, 15f, 80f);
            if (GUILayout.Button("Alle Saecke einsammeln", _accentBtnStyle, GUILayout.Width(160f), GUILayout.Height(25f))) CashInAllGroundMoneyBags();
            if (GUILayout.Button("Saecke loeschen", _dangerBtnStyle, GUILayout.Width(120f), GUILayout.Height(25f))) ClearGroundMoneyBags();
            GUILayout.EndHorizontal();
            DrawSectionEnd();

            PlayerController localPc = GetLocalPlayerController();
            int currentMoney = (localPc != null && localPc.GetPlayerControllerEmployment() != null)
                ? localPc.GetPlayerControllerEmployment().GetLocalMoney()
                : 0;
            DrawSectionStart("Geld direkt aufs Bankkonto", "Aktuelles Konto: $" + currentMoney.ToString("N0"));
            GUILayout.BeginHorizontal();
            GUILayout.Label("Betrag ($):", GUILayout.Width(75f));
            _directMoneyInput = GUILayout.TextField(_directMoneyInput, 12, _inputStyle, GUILayout.Width(180f));
            if (GUILayout.Button("+1k", _btnStyle)) GiveMoneyToLocal(1000);
            if (GUILayout.Button("+10k", _btnStyle)) GiveMoneyToLocal(10000);
            if (GUILayout.Button("+100k", _btnStyle)) GiveMoneyToLocal(100000);
            if (GUILayout.Button("+1 Mio", _goldBtnStyle)) GiveMoneyToLocal(1000000);
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Wunschbetrag MIR geben", _successBtnStyle, GUILayout.Height(30f)))
            {
                int val;
                if (TryParseAmount(_directMoneyInput, out val)) GiveMoneyToLocal(val);
                else SetStatus("Ungueltige Zahl!");
            }
            if (GUILayout.Button("Wunschbetrag ALLEN Spielern geben", _accentBtnStyle, GUILayout.Height(30f)))
            {
                int val;
                if (TryParseAmount(_directMoneyInput, out val)) GiveMoneyToAll(val);
                else SetStatus("Ungueltige Zahl!");
            }
            GUILayout.EndHorizontal();
            DrawSectionEnd();
        }

        // ======================== TAB 5: ARTIFACTS ========================

        private void DrawArtifactsTab()
        {
            DrawSectionStart("Artefakt Spawner (" + AllArtifacts.Length + " Stueck)", "Wobbly Island & Space");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Suche:", GUILayout.Width(48f));
            _artSearch = GUILayout.TextField(_artSearch, 40, _inputStyle);
            if (GUILayout.Button("X", _btnStyle, GUILayout.Width(28f))) _artSearch = "";
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            _artSpawnAtCrosshair = DrawSwitchButton(_artSpawnAtCrosshair, "Beim Fadenkreuz spawnen");
            _artCircleBatch = DrawSwitchButton(_artCircleBatch, "Kreis-Muster beim Alle-Spawn");
            GUILayout.EndHorizontal();

            GUILayout.Space(2f);
            _artCatScroll = GUILayout.BeginScrollView(_artCatScroll, false, false, GUILayout.Height(42f));
            GUILayout.BeginHorizontal();
            for (int i = 0; i < CategoryFilters.Length; i++)
            {
                string cat = CategoryFilters[i];
                if (GUILayout.Button(cat, _artCategory == cat ? _accentBtnStyle : _btnStyle, GUILayout.Height(25f))) _artCategory = cat;
            }
            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();

            List<ArtifactEntry> filtered = GetFilteredArtifacts();
            GUILayout.Label("Angezeigt: " + filtered.Count + " von " + AllArtifacts.Length + " Artefakten:", _mutedLabelStyle);

            _artListScroll = GUILayout.BeginScrollView(_artListScroll, GUILayout.ExpandHeight(true));
            for (int i = 0; i < filtered.Count; i++)
            {
                ArtifactEntry item = filtered[i];
                GUILayout.BeginHorizontal(_subCardStyle);
                GUILayout.Label(item.Name + "   [" + item.Category + "]", GUILayout.ExpandWidth(true));
                if (GUILayout.Button("Spawnen", _accentBtnStyle, GUILayout.Width(96f), GUILayout.Height(24f)))
                {
                    SpawnSingleArtifact(item);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUI.enabled = !_isBatchSpawning && filtered.Count > 0;
            if (GUILayout.Button("Alle angezeigten spawnen (" + filtered.Count + ")", _goldBtnStyle, GUILayout.Height(30f)))
            {
                StartBatchSpawn(filtered);
            }
            GUI.enabled = true;
            if (GUILayout.Button("Museum freischalten", _successBtnStyle, GUILayout.Width(160f), GUILayout.Height(30f)))
            {
                UnlockCurrentMuseum();
            }
            if (GUILayout.Button("Gespawnte loeschen (" + _spawnedArtifacts.Count + ")", _dangerBtnStyle, GUILayout.Width(185f), GUILayout.Height(30f)))
            {
                ClearSpawnedArtifacts();
            }
            GUILayout.EndHorizontal();
            DrawSectionEnd();
        }

        // ======================== TAB 6: CHAT (VANILLA BROADCAST) ========================

        private void DrawChatTab()
        {
            _chatScroll = GUILayout.BeginScrollView(_chatScroll, GUILayout.ExpandHeight(true));

            DrawSectionStart("Nachricht an ALLE Spieler (auch OHNE Mods!)", "Wobbly-Life Einblendung");
            GUI.SetNextControlName("TM_BroadcastField");
            _broadcastInput = GUILayout.TextField(_broadcastInput, 240, _inputStyle);

            if (Event.current.type == EventType.KeyDown &&
                (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter) &&
                GUI.GetNameOfFocusedControl() == "TM_BroadcastField")
            {
                if (!string.IsNullOrWhiteSpace(_broadcastInput))
                {
                    SendVanillaBroadcast(_broadcastInput, _broadcastWithSender, true);
                    _broadcastInput = "";
                }
                Event.current.Use();
            }

            GUILayout.Space(3f);
            GUILayout.Box(FormatBroadcastText(_broadcastInput, _broadcastWithSender), _richPreviewStyle, GUILayout.Height(30f));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Weiss", _btnStyle)) _broadcastInput = StripColorTags(_broadcastInput);
            if (GUILayout.Button("Gold", _goldBtnStyle)) _broadcastInput = WrapColorString(_broadcastInput, "#FFD60A");
            if (GUILayout.Button("Rot", _dangerBtnStyle)) _broadcastInput = WrapColorString(_broadcastInput, "#FF3B30");
            if (GUILayout.Button("Gruen", _successBtnStyle)) _broadcastInput = WrapColorString(_broadcastInput, "#34C759");
            if (GUILayout.Button("Cyan", _accentBtnStyle)) _broadcastInput = WrapColorString(_broadcastInput, "#32ADE6");
            if (GUILayout.Button("Regenbogen", _goldBtnStyle)) _broadcastInput = MakeRainbowString(_broadcastInput);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Vorlage: Party", _btnStyle)) _broadcastInput = WrapColorString("PARTY STARTET JETZT BEI MIR!", "#FFD60A");
            if (GUILayout.Button("Vorlage: Geld-Regen", _btnStyle)) _broadcastInput = WrapColorString("GELD-REGEN STARTET IN 3 SEKUNDEN!", "#34C759");
            if (GUILayout.Button("Vorlage: TP alle", _btnStyle)) _broadcastInput = WrapColorString("ACHTUNG: TELEPORT ZU MIR!", "#32ADE6");
            if (GUILayout.Button("Vorlage: Regeln", _btnStyle)) _broadcastInput = WrapColorString("Bitte freundlich spielen & Spass haben!", "#FFFFFF");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            _broadcastWithSender = DrawSwitchButton(_broadcastWithSender, "Namen voranstellen");
            _mirrorToolzChat = DrawSwitchButton(_mirrorToolzChat, "tdToolz-Chat spiegeln");
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Nachricht an ALLE senden", _accentBtnStyle, GUILayout.Height(30f)))
            {
                if (!string.IsNullOrWhiteSpace(_broadcastInput))
                {
                    SendVanillaBroadcast(_broadcastInput, _broadcastWithSender, true);
                    _broadcastInput = "";
                }
                else SetStatus("Bitte erst eine Nachricht eingeben!");
            }
            DrawSectionEnd();

            DrawSectionStart("Auto-Willkommen (Spieler-Beitritt)", "Platzhalter: {player}");
            _autoWelcomePlayers = DrawSwitchButton(_autoWelcomePlayers, "Neue Spieler automatisch begruessen");
            _autoWelcomeTemplate = GUILayout.TextField(_autoWelcomeTemplate, 180, _inputStyle);
            DrawSectionEnd();

            DrawSectionStart("Name ueber deinem Kopf", "Fuer alle Spieler sichtbar");
            GUILayout.BeginHorizontal();
            _overheadNameInput = GUILayout.TextField(_overheadNameInput, 180, _inputStyle, GUILayout.ExpandWidth(true));
            if (GUILayout.Button("Gold", _goldBtnStyle, GUILayout.Width(52f))) _overheadNameInput = WrapColorString(_overheadNameInput, "#FFD60A");
            if (GUILayout.Button("Rot", _dangerBtnStyle, GUILayout.Width(48f))) _overheadNameInput = WrapColorString(_overheadNameInput, "#FF3B30");
            if (GUILayout.Button("Bunt", _accentBtnStyle, GUILayout.Width(54f))) _overheadNameInput = MakeRainbowString(_overheadNameInput);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ueber Kopf setzen", _accentBtnStyle, GUILayout.Height(26f))) SetOverheadName(_overheadNameInput);
            if (GUILayout.Button("Original wiederherstellen", _btnStyle, GUILayout.Width(190f), GUILayout.Height(26f))) RestoreOverheadName();
            bool newRainbowLoop = DrawSwitchButton(_rainbowOverheadLoop, "Live Regenbogen");
            if (newRainbowLoop != _rainbowOverheadLoop)
            {
                _rainbowOverheadLoop = newRainbowLoop;
                if (!_rainbowOverheadLoop) RestoreOverheadName();
                else SetStatus("Live Regenbogen-Name AN!");
            }
            GUILayout.EndHorizontal();
            DrawSectionEnd();

            DrawSectionStart("Gesendete Historie", _sentChatHistory.Count + " Eintraege");
            _chatHistoryScroll = GUILayout.BeginScrollView(_chatHistoryScroll, GUILayout.Height(75f));
            for (int i = _sentChatHistory.Count - 1; i >= 0; i--) GUILayout.Label(_sentChatHistory[i], _mutedLabelStyle);
            GUILayout.EndScrollView();
            DrawSectionEnd();

            GUILayout.EndScrollView();
        }

        // ======================== TAB 7: LOBBY (100+) ========================

        private void DrawLobbyTab()
        {
            DrawSectionStart("Live Lobby-Monitor & Sichtbarkeit", "Echtzeit-Steuerung");
            string invite = GetLiveInviteCode();
            string pubMode = GetLivePublicTypeLabel();
            int curP = HawkNetworkManager.InstanceExists ? HawkNetworkManager.DefaultInstance.GetCurrentPlayerCount() : 0;
            int maxP = HawkNetworkManager.InstanceExists ? HawkNetworkManager.DefaultInstance.GetMaxPlayerCount() : _activeLobbySize;
            string liveLobbyName = ResolveLobbyName(_activeLobbyName);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Spieler: " + curP + " / " + maxP, _headerStyle, GUILayout.Width(145f));
            GUILayout.Label("Status: " + pubMode, _mutedLabelStyle, GUILayout.Width(135f));
            GUILayout.Label("Invite-Code: " + (string.IsNullOrEmpty(invite) ? "-" : invite), _headerStyle, GUILayout.ExpandWidth(true));
            if (GUILayout.Button("Code kopieren", _accentBtnStyle, GUILayout.Width(118f), GUILayout.Height(24f))) CopyInviteCode(invite);
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(liveLobbyName))
            {
                GUILayout.Label("Aktiver Server-Name: " + StripColorTags(liveLobbyName), _mutedLabelStyle);
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Oeffentlich (Public)", _successBtnStyle, GUILayout.Height(26f))) SetLivePublicType(HawkPublicType.Public, "Oeffentlich");
            if (GUILayout.Button("Nur Freunde", _accentBtnStyle, GUILayout.Height(26f))) SetLivePublicType(HawkPublicType.FriendsOnly, "Nur Freunde");
            if (GUILayout.Button("Privat", _dangerBtnStyle, GUILayout.Height(26f))) SetLivePublicType(HawkPublicType.Private, "Privat");
            GUILayout.EndHorizontal();
            DrawSectionEnd();

            DrawSectionStart("Lobby-Name (Farben) & Spieler-Limit", "Talentless Patch + Live-Update aktiv");
            GUILayout.Label("%{Player.Name} = dein Name | <color=#HEX>...</color> fuer Farben:", _mutedLabelStyle);
            _lobbyNameInput = GUILayout.TextField(_lobbyNameInput, 400, _inputStyle);

            GUILayout.Space(4f);
            GUILayout.Box(ResolveLobbyName(_lobbyNameInput), _richPreviewStyle, GUILayout.Height(34f));

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Rot", _dangerBtnStyle)) WrapLobbyColor("#FF3B30");
            if (GUILayout.Button("Gold", _goldBtnStyle)) WrapLobbyColor("#FFD60A");
            if (GUILayout.Button("Gruen", _successBtnStyle)) WrapLobbyColor("#34C759");
            if (GUILayout.Button("Cyan", _accentBtnStyle)) WrapLobbyColor("#32ADE6");
            if (GUILayout.Button("Blau", _btnStyle)) WrapLobbyColor("#007AFF");
            if (GUILayout.Button("Lila", _btnStyle)) WrapLobbyColor("#AF52DE");
            if (GUILayout.Button("Pink", _btnStyle)) WrapLobbyColor("#FF2D55");
            if (GUILayout.Button("Regenbogen", _goldBtnStyle)) MakeRainbowLobbyName();
            if (GUILayout.Button("Klar", _btnStyle)) _lobbyNameInput = StripColorTags(_lobbyNameInput);
            GUILayout.EndHorizontal();

            GUILayout.Space(8f);
            GUILayout.Label("Maximale Spielerzahl (Steam bis 250 | EOS Crossplay automatisch bis 64):", _mutedLabelStyle);
            GUILayout.BeginHorizontal();
            _lobbySizeInput = GUILayout.TextField(_lobbySizeInput, 5, _inputStyle, GUILayout.Width(85f));
            if (GUILayout.Button("4 (Std)", _btnStyle)) _lobbySizeInput = "4";
            if (GUILayout.Button("16", _btnStyle)) _lobbySizeInput = "16";
            if (GUILayout.Button("32", _btnStyle)) _lobbySizeInput = "32";
            if (GUILayout.Button("64 (Crossplay)", _accentBtnStyle)) _lobbySizeInput = "64";
            if (GUILayout.Button("100 (Steam)", _goldBtnStyle)) _lobbySizeInput = "100";
            if (GUILayout.Button("150", _dangerBtnStyle)) _lobbySizeInput = "150";
            GUILayout.EndHorizontal();

            GUILayout.Space(10f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Lobby speichern & sofort live anwenden", _successBtnStyle, GUILayout.Height(34f))) ApplyLobbySettings();
            if (GUILayout.Button("Standard zuruecksetzen (Name + 4)", _btnStyle, GUILayout.Height(34f), GUILayout.Width(250f))) ResetLobbySettings();
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label("Hinweis: Aktualisiert Name & Max-Spieler sowohl beim Erstellen als auch live fuer laufende Steam- & EOS-Lobbys!", _mutedLabelStyle);
            GUILayout.Space(6f);
            DrawLobbyMapSwitcherCard(false);
            DrawSectionEnd();
        }

        // ======================== TAB 8: VEHICLE SPAWNER WITH IMAGES ========================

        private void DrawVehicleSpawnerTab()
        {
            if (!_vehicleCatalogBuilt) BuildVehicleCatalog();

            // Top Sub-Mode Switcher
            GUILayout.BeginHorizontal(_cardStyle);
            if (GUILayout.Button("Spawner & Garage (Mod-Lack) (" + _vehicleCatalog.Count + ")", _vehSubMode == 0 ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f))) _vehSubMode = 0;
            if (GUILayout.Button("2-Fahrzeug-Mischung (Hybrid Builder) (" + _hybridPairs.Count + ")", _vehSubMode == 1 ? _goldBtnStyle : _btnStyle, GUILayout.Height(28f))) _vehSubMode = 1;
            if (GUILayout.Button("Loeschen (" + _spawnedVehicles.Count + ")", _dangerBtnStyle, GUILayout.Width(112f), GUILayout.Height(28f))) ClearSpawnedVehicles();
            GUILayout.EndHorizontal();

            // Shared Target Player & Mod Paint Bar
            string[] targetLabels;
            List<PlayerController> targetPlayers = GetAllSessionPlayersOrdered(out targetLabels);
            if (_modTargetPlayerIdx >= targetPlayers.Count) _modTargetPlayerIdx = 0;
            PlayerController selectedTarget = targetPlayers.Count > 0 ? targetPlayers[_modTargetPlayerIdx] : null;
            string selectedTargetLabel = targetLabels.Length > 0 ? targetLabels[_modTargetPlayerIdx] : "DU";

            GUILayout.BeginVertical(_subCardStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Ziel:", _mutedLabelStyle, GUILayout.Width(32f));
            if (GUILayout.Button(selectedTargetLabel, _accentBtnStyle, GUILayout.Width(155f), GUILayout.Height(24f)))
            {
                if (targetPlayers.Count > 1) _modTargetPlayerIdx = (_modTargetPlayerIdx + 1) % targetPlayers.Count;
            }
            GUILayout.Label(" Lack:", _mutedLabelStyle, GUILayout.Width(42f));
            if (GUILayout.Button(ModPaintNames[_modPaintIdx], _goldBtnStyle, GUILayout.Width(120f), GUILayout.Height(24f)))
            {
                _modPaintIdx = (_modPaintIdx + 1) % ModPaintNames.Length;
            }
            _modVehGodmode = DrawMiniToggleBtn(_modVehGodmode, "Auto-God", 82f);
            _modVehAssignPersonal = DrawMiniToggleBtn(_modVehAssignPersonal, "Personal", 78f);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Neu laden", _btnStyle, GUILayout.Width(82f), GUILayout.Height(24f)))
            {
                _catalogScanDone = false;
                _vehicleCatalogBuilt = false;
                BuildVehicleCatalog();
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(3f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Boden-Vorschau:", _mutedLabelStyle, GUILayout.Width(104f));
            bool nextPrev = DrawMiniToggleBtn(_showSpawnPreview, "Vorschau-Ring", 112f);
            if (nextPrev != _showSpawnPreview) { _showSpawnPreview = nextPrev; MarkConfigDirty(); }
            bool nextAim = DrawMiniToggleBtn(_vehCamAimNoFreecam, "Kamera-Ziel (ohne Freecam)", 196f);
            if (nextAim != _vehCamAimNoFreecam) { _vehCamAimNoFreecam = nextAim; MarkConfigDirty(); }
            _vehAlwaysPreview = DrawMiniToggleBtn(_vehAlwaysPreview, "Vorschau immer zeigen", 160f);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            if (_vehSubMode == 1)
            {
                DrawHybridVehicleBuilderSubTab(selectedTarget, selectedTargetLabel);
                return;
            }

            int readyThumbs = 0;
            for (int t = 0; t < _vehicleCatalog.Count; t++)
            {
                if (_vehicleCatalog[t].ThumbTex != null || _vehicleCatalog[t].SpriteIcon != null) readyThumbs++;
            }

            DrawSectionStart("Fahrzeug-Spawner & Modded Garage", "Bilder: " + readyThumbs + " / " + _vehicleCatalog.Count + "  |  'Garage+' speichert inkl. Mod-Lack!");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Suche:", GUILayout.Width(48f));
            _vehSearch = GUILayout.TextField(_vehSearch, 40, _inputStyle, GUILayout.ExpandWidth(true));
            if (GUILayout.Button("X", _btnStyle, GUILayout.Width(28f))) _vehSearch = "";
            if (GUILayout.Button("Bilder vorladen", _accentBtnStyle, GUILayout.Width(114f))) QueueAllVehicleThumbnails();
            if (GUILayout.Button("Menge: " + _vehSpawnCount + "x", _goldBtnStyle, GUILayout.Width(82f)))
            {
                _vehSpawnCount = (_vehSpawnCount == 1) ? 3 : 1;
            }
            GUILayout.EndHorizontal();

            // Quick Buttons for Unobtainable / Hidden Game-File Vehicles
            GUILayout.BeginHorizontal();
            GUILayout.Label("Geheim:", _mutedLabelStyle, GUILayout.Width(52f));
            if (GUILayout.Button("TrainingShip -> Garage", _goldBtnStyle, GUILayout.Height(22f))) SaveModdedVehicleToLocalGarage(FindVehicleEntryByKeyword("SpaceCenterTrainingShip"), _modPaintIdx);
            if (GUILayout.Button("3-Wheel -> Garage", _goldBtnStyle, GUILayout.Height(22f))) SaveModdedVehicleToLocalGarage(FindVehicleEntryByKeyword("Arcade_Vehicle_ThreeWheelCar"), _modPaintIdx);
            if (GUILayout.Button("UFO -> Garage", _goldBtnStyle, GUILayout.Height(22f))) SaveModdedVehicleToLocalGarage(FindVehicleEntryByKeyword("Vehicle_UFO"), _modPaintIdx);
            if (GUILayout.Button("Panzer -> Garage", _goldBtnStyle, GUILayout.Height(22f))) SaveModdedVehicleToLocalGarage(FindVehicleEntryByKeyword("WaterBalloonTank"), _modPaintIdx);
            if (GUILayout.Button("Schrott-Auto -> Garage", _btnStyle, GUILayout.Height(22f))) SaveModdedVehicleToLocalGarage(FindVehicleEntryByKeyword("Destroyed Car"), _modPaintIdx);
            GUILayout.EndHorizontal();

            GUILayout.Space(2f);
            _vehCatScroll = GUILayout.BeginScrollView(_vehCatScroll, false, false, GUILayout.Height(42f));
            GUILayout.BeginHorizontal();
            for (int i = 0; i < VehicleCategories.Length; i++)
            {
                string cat = VehicleCategories[i];
                if (GUILayout.Button(cat, _vehCategory == cat ? _accentBtnStyle : _btnStyle, GUILayout.Height(25f))) _vehCategory = cat;
            }
            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();

            List<VehicleEntry> filtered = GetFilteredVehicles();
            GUILayout.Label("Angezeigt: " + filtered.Count + " Fahrzeuge  |  Favoriten: " + _favoriteVehicleGuids.Count + "  |  Garage-Extras: " + _extraGarageVehicleRefs.Count, _mutedLabelStyle);

            _vehGridScroll = GUILayout.BeginScrollView(_vehGridScroll, GUILayout.ExpandHeight(true));
            if (filtered.Count == 0)
            {
                GUILayout.Label(_vehicleCatalog.Count == 0
                    ? "Noch keine Fahrzeuge geladen (erst Welt laden und auf 'Neu laden' klicken)."
                    : "Keine Fahrzeuge passend zur Suche / Kategorie.");
            }
            else
            {
                const int cols = 3;
                for (int i = 0; i < filtered.Count; i += cols)
                {
                    GUILayout.BeginHorizontal();
                    for (int c = 0; c < cols; c++)
                    {
                        int idx = i + c;
                        if (idx < filtered.Count) DrawVehicleTile(filtered[idx], selectedTarget);
                        else GUILayout.Space(246f);
                    }
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();
            DrawSectionEnd();
        }

        private void DrawVehicleTile(VehicleEntry entry, PlayerController selectedTarget)
        {
            if (entry.ThumbTex == null && !entry.ThumbQueued && !entry.ThumbFailed)
            {
                RequestVehicleThumbnail(entry);
            }

            bool isFav = !string.IsNullOrEmpty(entry.GuidKey) && _favoriteVehicleGuids.Contains(entry.GuidKey);
            GUILayout.BeginVertical(_subCardStyle, GUILayout.Width(242f), GUILayout.Height(168f));

            Rect imgBox = GUILayoutUtility.GetRect(226f, 92f, GUILayout.Width(226f), GUILayout.Height(92f));
            GUI.Box(imgBox, "", _richPreviewStyle);

            Rect inner = new Rect(imgBox.x + 4f, imgBox.y + 4f, imgBox.width - 8f, imgBox.height - 8f);
            DrawPreviewTextureBox(inner, entry.ThumbTex, entry.SpriteIcon, entry.ThumbFailed, null);

            string title = entry.Name;
            if (title.Length > 26) title = title.Substring(0, 24) + "..";
            GUILayout.Label(title, _headerStyle, GUILayout.Height(20f));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Spawnen" + (_vehSpawnCount > 1 ? "x" + _vehSpawnCount : ""), _accentBtnStyle, GUILayout.Height(26f)))
            {
                if (_modPaintIdx > 0 || (selectedTarget != null && !selectedTarget.IsLocal()))
                {
                    PlayerController tgt = selectedTarget ?? GetLocalPlayerController();
                    for (int s = 0; s < _vehSpawnCount; s++) GiveModdedVehicleToTarget(tgt, entry, _modPaintIdx, _modVehAssignPersonal && s == 0, _modVehGodmode);
                }
                else
                {
                    for (int s = 0; s < _vehSpawnCount; s++) SpawnVehicleFromCatalog(entry, s);
                }
            }
            if (GUILayout.Button("Garage+", _goldBtnStyle, GUILayout.Width(64f), GUILayout.Height(26f)))
            {
                SaveModdedVehicleToLocalGarage(entry, _modPaintIdx);
            }
            if (GUILayout.Button(isFav ? "*" : "+", isFav ? _goldBtnStyle : _btnStyle, GUILayout.Width(28f), GUILayout.Height(26f)))
            {
                ToggleVehicleFavorite(entry);
            }
            GUILayout.EndHorizontal();

            GUILayout.EndVertical();
        }

        private void DrawHybridVehicleBuilderSubTab(PlayerController selectedTarget, string targetLabel)
        {
            DrawSectionStart("2-Fahrzeug-Mischung / Hybrid Builder", "Schweisst 2 Fahrzeuge stabil mit FixedJoint zusammen (fuer ALLE sichtbar)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Monster + UFO", _goldBtnStyle, GUILayout.Height(26f))) SpawnHybridVehiclePreset(selectedTarget, "MonsterTruck", "Vehicle_UFO");
            if (GUILayout.Button("Heli + Yacht", _accentBtnStyle, GUILayout.Height(26f))) SpawnHybridVehiclePreset(selectedTarget, "HelicopterBig", "SuperYacht");
            if (GUILayout.Button("Panzer + Racer", _accentBtnStyle, GUILayout.Height(26f))) SpawnHybridVehiclePreset(selectedTarget, "WaterBalloonTank", "FormulaWobbly");
            if (GUILayout.Button("SpaceShip + Sofa", _btnStyle, GUILayout.Height(26f))) SpawnHybridVehiclePreset(selectedTarget, "SpaceShip_Beginner", "TalkingSofa");
            if (GUILayout.Button("Walze + Rocket", _btnStyle, GUILayout.Height(26f))) SpawnHybridVehiclePreset(selectedTarget, "RoadRoller", "RocketCar");
            if (GUILayout.Button("Zufall-Mix", _successBtnStyle, GUILayout.Height(26f))) SpawnHybridVehiclePreset(selectedTarget, "random", "random");
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Montage:", _mutedLabelStyle, GUILayout.Width(60f));
            if (GUILayout.Button("Auf Dach", _hybridMountMode == 0 ? _accentBtnStyle : _btnStyle, GUILayout.Width(82f), GUILayout.Height(24f))) _hybridMountMode = 0;
            if (GUILayout.Button("Vorne", _hybridMountMode == 1 ? _accentBtnStyle : _btnStyle, GUILayout.Width(68f), GUILayout.Height(24f))) _hybridMountMode = 1;
            if (GUILayout.Button("Hinten", _hybridMountMode == 2 ? _accentBtnStyle : _btnStyle, GUILayout.Width(68f), GUILayout.Height(24f))) _hybridMountMode = 2;
            _hybridLockAddonSeats = DrawMiniToggleBtn(_hybridLockAddonSeats, "Aufsatz-Sitz sperren", 140f);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Hybride loeschen (" + _hybridPairs.Count + ")", _dangerBtnStyle, GUILayout.Width(145f), GUILayout.Height(24f))) ClearHybridPairs();
            GUILayout.EndHorizontal();

            List<VehicleEntry> baseMatches = FilterVehiclePickerList(_hybridBaseFilter);
            List<VehicleEntry> addonMatches = FilterVehiclePickerList(_hybridAddonFilter);
            if (_hybridBaseIndex >= baseMatches.Count) _hybridBaseIndex = 0;
            if (_hybridAddonIndex >= addonMatches.Count) _hybridAddonIndex = 0;

            VehicleEntry pickA = baseMatches.Count > 0 ? baseMatches[_hybridBaseIndex] : null;
            VehicleEntry pickB = addonMatches.Count > 0 ? addonMatches[_hybridAddonIndex] : null;

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            // Left column: Base Vehicle
            GUILayout.BeginVertical(_subCardStyle, GUILayout.Width(382f));
            GUILayout.Label("1. Basis-Fahrzeug (faehrt): " + (pickA != null ? pickA.Name : "-"), _headerStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Filter:", _mutedLabelStyle, GUILayout.Width(40f));
            _hybridBaseFilter = GUILayout.TextField(_hybridBaseFilter, 30, _inputStyle);
            GUILayout.EndHorizontal();
            _hybridBaseScroll = GUILayout.BeginScrollView(_hybridBaseScroll, GUILayout.Height(220f));
            for (int i = 0; i < baseMatches.Count; i++)
            {
                if (GUILayout.Button(baseMatches[i].Name, i == _hybridBaseIndex ? _accentBtnStyle : _btnStyle, GUILayout.Height(22f))) _hybridBaseIndex = i;
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            // Right column: Addon Vehicle
            GUILayout.BeginVertical(_subCardStyle, GUILayout.Width(382f));
            GUILayout.Label("2. Aufsatz-Fahrzeug (verschweisst): " + (pickB != null ? pickB.Name : "-"), _headerStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Filter:", _mutedLabelStyle, GUILayout.Width(40f));
            _hybridAddonFilter = GUILayout.TextField(_hybridAddonFilter, 30, _inputStyle);
            GUILayout.EndHorizontal();
            _hybridAddonScroll = GUILayout.BeginScrollView(_hybridAddonScroll, GUILayout.Height(220f));
            for (int i = 0; i < addonMatches.Count; i++)
            {
                if (GUILayout.Button(addonMatches[i].Name, i == _hybridAddonIndex ? _goldBtnStyle : _btnStyle, GUILayout.Height(22f))) _hybridAddonIndex = i;
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            if (GUILayout.Button("HYBRID BAUEN & SPAWNEN (" + (pickA != null ? pickA.Name : "?") + " + " + (pickB != null ? pickB.Name : "?") + ") -> " + targetLabel, _goldBtnStyle, GUILayout.Height(34f)))
            {
                SpawnHybridVehicleForTarget(selectedTarget ?? GetLocalPlayerController(), pickA, pickB, _hybridMountMode, _modPaintIdx, _modVehGodmode, _modVehAssignPersonal);
            }
            DrawSectionEnd();
        }

        private List<VehicleEntry> FilterVehiclePickerList(string q)
        {
            List<VehicleEntry> res = new List<VehicleEntry>();
            string s = q != null ? q.Trim().ToLowerInvariant() : "";
            for (int i = 0; i < _vehicleCatalog.Count; i++)
            {
                VehicleEntry e = _vehicleCatalog[i];
                if (s.Length == 0 || (e.Name != null && e.Name.ToLowerInvariant().Contains(s)) || (e.RawPath != null && e.RawPath.ToLowerInvariant().Contains(s)))
                {
                    res.Add(e);
                }
            }
            return res;
        }

        private List<PlayerController> GetRemoteTargetsList()
        {
            List<PlayerController> res = new List<PlayerController>();
            if (!GameInstance.InstanceExists) return res;
            PlayerController localPc = GetLocalPlayerController();
            List<PlayerController> all = GameInstance.Instance.GetPlayerControllers();
            if (all != null)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i] != null && all[i] != localPc) res.Add(all[i]);
                }
            }
            return res;
        }

        private void GiveModdedVehicleToAllRemote(string kw, int paintIdx)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            VehicleEntry match = FindVehicleEntryByKeyword(kw);
            if (match == null) return;
            List<PlayerController> rem = GetRemoteTargetsList();
            for (int i = 0; i < rem.Count; i++) GiveModdedVehicleToTarget(rem[i], match, paintIdx, true, _modVehGodmode);
            SetStatus(match.Name + " (" + ModPaintNames[paintIdx] + ") an " + rem.Count + " Spieler gegeben!");
        }

        private void SpawnHybridPresetForAllRemote(string baseKw, string addonKw)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            List<PlayerController> rem = GetRemoteTargetsList();
            for (int i = 0; i < rem.Count; i++) SpawnHybridPresetForSingleRemote(rem[i], baseKw, addonKw);
            SetStatus("2-Auto-Hybrid fuer " + rem.Count + " Spieler gestartet!");
        }

        private void SpawnHybridPresetForSingleRemote(PlayerController target, string baseKw, string addonKw)
        {
            VehicleEntry a = FindVehicleEntryByKeyword(baseKw);
            VehicleEntry b = FindVehicleEntryByKeyword(addonKw);
            if (a != null && b != null) SpawnHybridVehicleForTarget(target, a, b, 0, _modPaintIdx > 0 ? _modPaintIdx : 1, true, true);
        }

        private void DrawModdedOutfitsSelfBlock()
        {
            EnsureCatalogScanned();
            string[] targetLabels;
            List<PlayerController> targetPlayers = GetAllSessionPlayersOrdered(out targetLabels);
            if (_modOutfitTargetIdx >= targetPlayers.Count) _modOutfitTargetIdx = 0;
            PlayerController targetPc = targetPlayers.Count > 0 ? targetPlayers[_modOutfitTargetIdx] : GetLocalPlayerController();
            List<PlayerController> targetList = targetPc != null ? new List<PlayerController> { targetPc } : new List<PlayerController>();

            GUILayout.Label("Entwickler-Huete, Geheime Teile & Modded Outfits:", _mutedLabelStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Ziel:", _mutedLabelStyle, GUILayout.Width(32f));
            if (GUILayout.Button(targetLabels.Length > 0 ? targetLabels[_modOutfitTargetIdx] : "DU", _accentBtnStyle, GUILayout.Width(145f), GUILayout.Height(24f)))
            {
                if (targetPlayers.Count > 1) _modOutfitTargetIdx = (_modOutfitTargetIdx + 1) % targetPlayers.Count;
            }
            GUILayout.Label(" Farbstoff:", _mutedLabelStyle, GUILayout.Width(68f));
            if (GUILayout.Button(ModPaintNames[_modClothColorIdx], _goldBtnStyle, GUILayout.Width(115f), GUILayout.Height(24f)))
            {
                _modClothColorIdx = (_modClothColorIdx + 1) % 8;
            }
            if (GUILayout.Button(_showClothingBrowser ? "Browser zuklappen [^]" : "Alle Kleidungs-Dateien [v]", _btnStyle, GUILayout.Height(24f)))
            {
                _showClothingBrowser = !_showClothingBrowser;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Dev: Alex", _goldBtnStyle, GUILayout.Height(24f))) EquipOrGiveClothingKey(targetList, "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatAlex.prefab", _modClothColorIdx, "Dev Hat Alex");
            if (GUILayout.Button("Dev: Mark", _goldBtnStyle, GUILayout.Height(24f))) EquipOrGiveClothingKey(targetList, "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatMark.prefab", _modClothColorIdx, "Dev Hat Mark");
            if (GUILayout.Button("Dev: Tom", _goldBtnStyle, GUILayout.Height(24f))) EquipOrGiveClothingKey(targetList, "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatTom.prefab", _modClothColorIdx, "Dev Hat Tom");
            if (GUILayout.Button("Dev: Will", _goldBtnStyle, GUILayout.Height(24f))) EquipOrGiveClothingKey(targetList, "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatWill.prefab", _modClothColorIdx, "Dev Hat Will");
            if (GUILayout.Button("Test-Outfit", _accentBtnStyle, GUILayout.Height(24f))) EquipModdedOutfitPreset(targetList, "testoutfit", _modClothColorIdx);
            if (GUILayout.Button("Rubberband-Top", _accentBtnStyle, GUILayout.Height(24f))) EquipOrGiveClothingKey(targetList, "Assets/Content/Game/Prefabs/Clothes/Tops/Shirt_Rubberband.prefab", _modClothColorIdx, "RubberBand Shirt");
            if (GUILayout.Button("BigCrown", _goldBtnStyle, GUILayout.Height(24f))) EquipOrGiveClothingKey(targetList, "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_BigCrown.prefab", _modClothColorIdx, "Riesen-Krone");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Set: Alex VIP", _btnStyle, GUILayout.Height(24f))) EquipModdedOutfitPreset(targetList, "alex", _modClothColorIdx);
            if (GUILayout.Button("Set: Mark Neon", _btnStyle, GUILayout.Height(24f))) EquipModdedOutfitPreset(targetList, "mark", _modClothColorIdx);
            if (GUILayout.Button("Set: Tom Chaos", _btnStyle, GUILayout.Height(24f))) EquipModdedOutfitPreset(targetList, "tom", _modClothColorIdx);
            if (GUILayout.Button("Set: Will Space", _btnStyle, GUILayout.Height(24f))) EquipModdedOutfitPreset(targetList, "will", _modClothColorIdx);
            if (GUILayout.Button("Set: BlackHole", _btnStyle, GUILayout.Height(24f))) EquipModdedOutfitPreset(targetList, "blackhole", _modClothColorIdx);
            if (GUILayout.Button("Set: Arcade-Trash", _btnStyle, GUILayout.Height(24f))) EquipModdedOutfitPreset(targetList, "trash", _modClothColorIdx);
            GUILayout.EndHorizontal();

            if (_showClothingBrowser)
            {
                GUILayout.Space(4f);
                GUILayout.BeginVertical(_subCardStyle);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Suche:", _mutedLabelStyle, GUILayout.Width(45f));
                _clothSearch = GUILayout.TextField(_clothSearch, 40, _inputStyle, GUILayout.Width(170f));
                for (int c = 0; c < ClothingCategories.Length; c++)
                {
                    string cat = ClothingCategories[c];
                    if (GUILayout.Button(cat, _clothCategory == cat ? _accentBtnStyle : _btnStyle, GUILayout.Height(22f))) _clothCategory = cat;
                }
                GUILayout.EndHorizontal();

                string q = _clothSearch != null ? _clothSearch.Trim().ToLowerInvariant() : "";
                _clothListScroll = GUILayout.BeginScrollView(_clothListScroll, GUILayout.Height(180f));
                int shown = 0;
                for (int i = 0; i < _catalogClothing.Count; i++)
                {
                    CatalogClothingEntry ce = _catalogClothing[i];
                    if (_clothCategory == "Dev & Geheim" && !ce.IsDevOrHidden) continue;
                    else if (_clothCategory != "Alle" && _clothCategory != "Dev & Geheim" && ce.Category != _clothCategory) continue;
                    if (q.Length > 0 && !ce.Name.ToLowerInvariant().Contains(q) && !ce.Key.ToLowerInvariant().Contains(q)) continue;

                    GUILayout.BeginHorizontal();
                    GUILayout.Label((ce.IsDevOrHidden ? "[DEV/GEHEIM] " : "[" + ce.Category + "] ") + ce.Name, _mutedLabelStyle, GUILayout.ExpandWidth(true));
                    if (GUILayout.Button("Anziehen / Geben", _accentBtnStyle, GUILayout.Width(124f), GUILayout.Height(21f)))
                    {
                        EquipOrGiveClothingKey(targetList, ce.Key, _modClothColorIdx, ce.Name);
                    }
                    GUILayout.EndHorizontal();
                    shown++;
                    if (shown >= 140) break;
                }
                if (shown == 0) GUILayout.Label("Keine passenden Kleidungsstuecke gefunden.", _mutedLabelStyle);
                GUILayout.EndScrollView();
                GUILayout.EndVertical();
            }
        }

        // ======================== IMPLEMENTATION HELPERS ========================

        private void ShowToast(string msg, string kind)
        {
            if (!_showToasts || string.IsNullOrEmpty(msg)) return;
            float now = Time.unscaledTime;
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                if (_toasts[i].Text == msg && (now - _toasts[i].CreatedAt) < 1.1f)
                {
                    _toasts[i].CreatedAt = now;
                    return;
                }
            }
            if (_toasts.Count >= 4) _toasts.RemoveAt(0);
            _toasts.Add(new ToastEntry { Text = msg, Kind = kind, CreatedAt = now, Duration = 3.2f });
        }

        private static string ClassifyToastKind(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return "info";
            string low = msg.ToLowerInvariant();
            if (low.Contains("fehler") || low.Contains("nicht") || low.Contains("nur als host") || low.Contains("ungueltig") || low.Contains("boom") || low.Contains("stop"))
                return "error";
            if (low.Contains("gespeichert") || low.Contains("geladen") || low.Contains("freigeschaltet") || low.Contains("an!") || low.Contains("beigetreten"))
                return "success";
            if (low.Contains("kaefig") || low.Contains("ufo") || low.Contains("schrott") || low.Contains("abgeworfen") || low.Contains("aus!"))
                return "warn";
            return "info";
        }

        private void DrawToasts(float virtW)
        {
            float now = Time.unscaledTime;
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                if (now - _toasts[i].CreatedAt >= _toasts[i].Duration) _toasts.RemoveAt(i);
            }
            if (_toasts.Count == 0 || _toastBoxStyle == null) return;

            Color prevC = GUI.color;
            for (int i = 0; i < _toasts.Count; i++)
            {
                ToastEntry te = _toasts[i];
                float age = now - te.CreatedAt;
                float rem = te.Duration - age;
                float alpha = 1f;
                if (age < 0.16f) alpha = Mathf.Clamp01(age / 0.16f);
                else if (rem < 0.55f) alpha = Mathf.Clamp01(rem / 0.55f);

                float slide = age < 0.16f ? (1f - alpha) * 40f : 0f;
                float w = 320f;
                float h = 34f;
                Rect tr = new Rect(virtW - w - 16f + slide, 14f + i * 40f, w, h);

                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.Box(tr, te.Text, _toastBoxStyle);

                if (Event.current.type == EventType.Repaint && _whiteTex != null)
                {
                    bool winter = (_uiThemeIdx == 0);
                    Color accent = winter ? new Color(0.76f, 0.80f, 0.86f, alpha) : new Color(0.20f, 0.78f, 0.98f, alpha);
                    if (te.Kind == "success") accent = winter ? new Color(0.32f, 0.68f, 0.48f, alpha) : new Color(0.20f, 0.88f, 0.48f, alpha);
                    else if (te.Kind == "warn") accent = winter ? new Color(0.86f, 0.74f, 0.44f, alpha) : new Color(1f, 0.78f, 0.20f, alpha);
                    else if (te.Kind == "error") accent = winter ? new Color(0.78f, 0.30f, 0.33f, alpha) : new Color(0.98f, 0.28f, 0.34f, alpha);
                    GUI.color = accent;
                    GUI.DrawTexture(new Rect(tr.x + 4f, tr.y + 5f, 4f, tr.height - 10f), _whiteTex);
                    float lifeRatio = Mathf.Clamp01(rem / Mathf.Max(0.1f, te.Duration));
                    GUI.color = new Color(accent.r, accent.g, accent.b, 0.65f * alpha);
                    GUI.DrawTexture(new Rect(tr.x + 6f, tr.yMax - 3f, Mathf.Max(0f, (tr.width - 12f) * lifeRatio), 2f), _whiteTex);
                }
            }
            GUI.color = prevC;
        }

        private void SetStatus(string msg)
        {
            _statusMessage = msg;
            _statusTimer = 5f;
            ShowToast(msg, ClassifyToastKind(msg));
        }

        private static bool IsServerOrSingleplayer()
        {
            return HawkNetworkManager.InstanceExists && HawkNetworkManager.DefaultInstance.IsServer();
        }

        private static PlayerController GetLocalPlayerController()
        {
            if (!GameInstance.InstanceExists) return null;
            return GameInstance.Instance.GetFirstLocalPlayerController();
        }

        private static string SafeGetPlayerName(PlayerController pc)
        {
            if (pc == null) return "Unbekannt";
            try
            {
                string n = pc.GetPlayerName();
                if (!string.IsNullOrEmpty(n)) return n;
            }
            catch { }
            return "Spieler";
        }

        private void SaveWaypoint()
        {
            PlayerController pc = GetLocalPlayerController();
            PlayerCharacter ch = pc != null ? pc.GetPlayerCharacter() : null;
            if (ch == null) { SetStatus("Kein Spielercharakter zum Speichern!"); return; }
            _savedPos = ch.GetPlayerPosition();
            _savedRot = ch.GetPlayerRotation();
            _hasSavedPos = true;
            SetStatus("Position gespeichert (F6)!");
        }

        private void LoadWaypoint()
        {
            if (!_hasSavedPos) { SetStatus("Erst mit F6 eine Position speichern!"); return; }
            PlayerController pc = GetLocalPlayerController();
            PlayerCharacter ch = pc != null ? pc.GetPlayerCharacter() : null;
            if (ch == null) return;
            TeleportCharacterSafe(pc, ch, _savedPos, _savedRot);
            SetStatus("Zur gespeicherten Position teleportiert (F5)!");
        }

        private static void TeleportCharacterSafe(PlayerController pc, PlayerCharacter ch, Vector3 pos, Quaternion rot)
        {
            if (ch == null) return;
            try
            {
                if (pc != null)
                {
                    PlayerControllerInteractor interactor = pc.GetPlayerControllerInteractor();
                    if (interactor != null && interactor.HasEnteredAction()) interactor.ForceRequestExit();
                }
            }
            catch { }

            try
            {
                if (ch.GetPlayerBody() != null) ch.GetPlayerBody().ForceLetGoEverything();
            }
            catch { }

            ch.SetPlayerPositionAndRotation(pos, rot, true);
        }

        private void TeleportLocalTo(Vector3 pos, string label)
        {
            PlayerController pc = GetLocalPlayerController();
            PlayerCharacter ch = pc != null ? pc.GetPlayerCharacter() : null;
            if (ch == null) { SetStatus("Kein Spielercharakter gefunden!"); return; }
            TeleportCharacterSafe(pc, ch, pos, ch.GetPlayerRotation());
            SetStatus("Teleportiert nach: " + label);
        }

        private void TeleportAllToPosition(Vector3 pos, string label)
        {
            if (!IsServerOrSingleplayer())
            {
                SetStatus("Nur als Host moeglich!");
                return;
            }
            if (!GameInstance.InstanceExists) return;
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            if (players == null) return;

            int moved = 0;
            int cols = 5;
            float spacing = 1.6f;

            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p == null) continue;
                PlayerCharacter ch = p.GetPlayerCharacter();
                if (ch == null) continue;

                int row = moved / cols;
                int col = moved % cols;
                Vector3 offset = new Vector3((col - (cols - 1) * 0.5f) * spacing, 0.5f, row * spacing);
                TeleportCharacterSafe(p, ch, pos + offset, ch.GetPlayerRotation());
                moved++;
            }
            SetStatus(moved + " Spieler teleportiert nach: " + label);
        }

        private void BringPlayer(PlayerController target)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerController localPc = GetLocalPlayerController();
            PlayerCharacter myChar = localPc != null ? localPc.GetPlayerCharacter() : null;
            PlayerCharacter targetChar = target != null ? target.GetPlayerCharacter() : null;
            if (myChar == null || targetChar == null) { SetStatus("Spielercharakter nicht gefunden!"); return; }

            Vector3 fwd = myChar.GetPlayerForward();
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();

            TeleportCharacterSafe(target, targetChar, myChar.GetPlayerPosition() + fwd * 2.2f + Vector3.up * 0.5f, myChar.GetPlayerRotation());
            SetStatus(SafeGetPlayerName(target) + " zu dir teleportiert!");
        }

        private void BringPlayerInFront(PlayerController target)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerController localPc = GetLocalPlayerController();
            PlayerCharacter myChar = localPc != null ? localPc.GetPlayerCharacter() : null;
            PlayerCharacter targetChar = target != null ? target.GetPlayerCharacter() : null;
            if (myChar == null || targetChar == null) { SetStatus("Spielercharakter nicht gefunden!"); return; }

            Camera cam = Camera.main;
            Vector3 fwd = cam != null ? cam.transform.forward : myChar.GetPlayerForward();
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();

            TeleportCharacterSafe(target, targetChar, myChar.GetPlayerPosition() + fwd * 3.0f + Vector3.up * 0.4f, myChar.GetPlayerRotation());
            SetStatus(SafeGetPlayerName(target) + " direkt vor dich geholt!");
        }

        private void StrikePlayerWithLightning(PlayerController target, string pName)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerCharacter ch = target != null ? target.GetPlayerCharacter() : null;
            if (ch == null) return;
            StrikeLightningAt(ch.GetPlayerPosition());
            SetStatus("Blitz auf " + pName + "!");
        }

        private void StrikeAllPlayersWithLightning()
        {
            if (!IsServerOrSingleplayer() || !GameInstance.InstanceExists) { SetStatus("Nur als Host moeglich!"); return; }
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            int count = 0;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p == null || p.IsLocal()) continue;
                PlayerCharacter ch = p.GetPlayerCharacter();
                if (ch != null)
                {
                    StrikeLightningAt(ch.GetPlayerPosition());
                    count++;
                }
            }
            SetStatus("Blitz auf " + count + " Spieler!");
        }

        private void RocketPlayer(PlayerController target, string pName)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerCharacter ch = target != null ? target.GetPlayerCharacter() : null;
            if (ch == null) return;
            TriggerExplosionAt(ch.GetPlayerPosition() - Vector3.up * 0.8f, Math.Max(1800f, _explosionForce), 6f);
            PlayerCharacterMovement pcm = ch.GetPlayerCharacterMovement();
            if (pcm != null) pcm.AddForceToBody(Vector3.up * 45f, ForceMode.VelocityChange);
            SetStatus(pName + " als Rakete gestartet!");
        }

        private void GotoPlayer(PlayerController target)
        {
            PlayerController localPc = GetLocalPlayerController();
            PlayerCharacter myChar = localPc != null ? localPc.GetPlayerCharacter() : null;
            PlayerCharacter targetChar = target != null ? target.GetPlayerCharacter() : null;
            if (myChar == null || targetChar == null) { SetStatus("Spielercharakter nicht gefunden!"); return; }

            Vector3 fwd = targetChar.GetPlayerForward();
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();

            TeleportCharacterSafe(localPc, myChar, targetChar.GetPlayerPosition() + fwd * 2.2f + Vector3.up * 0.5f, targetChar.GetPlayerRotation());
            SetStatus("Zu " + SafeGetPlayerName(target) + " teleportiert!");
        }

        private void SwapWithPlayer(PlayerController target)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerController localPc = GetLocalPlayerController();
            PlayerCharacter myChar = localPc != null ? localPc.GetPlayerCharacter() : null;
            PlayerCharacter targetChar = target != null ? target.GetPlayerCharacter() : null;
            if (myChar == null || targetChar == null) return;

            Vector3 p1 = myChar.GetPlayerPosition();
            Quaternion r1 = myChar.GetPlayerRotation();
            Vector3 p2 = targetChar.GetPlayerPosition();
            Quaternion r2 = targetChar.GetPlayerRotation();

            TeleportCharacterSafe(localPc, myChar, p2 + Vector3.up * 0.3f, r2);
            TeleportCharacterSafe(target, targetChar, p1 + Vector3.up * 0.3f, r1);
            SetStatus("Position mit " + SafeGetPlayerName(target) + " getauscht!");
        }

        private void TeleportAllToMe()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerController localPc = GetLocalPlayerController();
            PlayerCharacter myChar = localPc != null ? localPc.GetPlayerCharacter() : null;
            if (myChar == null || !GameInstance.InstanceExists) return;

            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            if (players == null) return;

            Vector3 origin = myChar.GetPlayerPosition();
            Vector3 fwd = myChar.GetPlayerForward();
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

            int moved = 0;
            int cols = 5;
            float spacing = 1.6f;

            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p == null || p.IsLocal()) continue;
                PlayerCharacter ch = p.GetPlayerCharacter();
                if (ch == null) continue;

                int row = moved / cols;
                int col = moved % cols;
                float xOff = (col - (cols - 1) * 0.5f) * spacing;
                float zOff = 2.5f + row * spacing;
                TeleportCharacterSafe(p, ch, origin + fwd * zOff + right * xOff + Vector3.up * 0.6f, myChar.GetPlayerRotation());
                moved++;
            }

            SetStatus(moved > 0 ? (moved + " Spieler zu dir teleportiert!") : "Keine anderen Spieler in der Welt.");
        }

        private void ToggleFreezePlayer(PlayerController target, string pName)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            if (target == null || target.networkObject == null) return;
            uint netId = target.networkObject.GetNetworkID();
            bool freeze = !_frozenPlayerNetIds.Contains(netId);
            ApplyFreezeToPlayer(target, freeze);
            SetStatus(pName + (freeze ? " eingefroren!" : " aufgetaut!"));
        }

        private void SetFreezeAll(bool freeze)
        {
            if (!IsServerOrSingleplayer() || !GameInstance.InstanceExists) { SetStatus("Nur als Host moeglich!"); return; }
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            int count = 0;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p == null || p.IsLocal()) continue;
                ApplyFreezeToPlayer(p, freeze);
                count++;
            }
            SetStatus(count + " Spieler " + (freeze ? "eingefroren!" : "aufgetaut!"));
        }

        private void ApplyFreezeToPlayer(PlayerController target, bool freeze)
        {
            if (target == null || target.networkObject == null) return;
            uint netId = target.networkObject.GetNetworkID();
            PlayerCharacter ch = target.GetPlayerCharacter();
            PlayerCharacterMovement pcm = ch != null ? ch.GetPlayerCharacterMovement() : null;

            if (freeze)
            {
                _frozenPlayerNetIds.Add(netId);
                if (pcm != null)
                {
                    pcm.AddStopMovement("TM_Freeze");
                    if (pcm.GetHipRigidbody() != null)
                    {
                        pcm.GetHipRigidbody().velocity = Vector3.zero;
                        pcm.GetHipRigidbody().isKinematic = true;
                    }
                }
            }
            else
            {
                _frozenPlayerNetIds.Remove(netId);
                if (pcm != null)
                {
                    pcm.RemoveStopMovement("TM_Freeze");
                    if (pcm.GetHipRigidbody() != null) pcm.GetHipRigidbody().isKinematic = false;
                }
            }
        }

        private void LaunchAllPlayers()
        {
            if (!IsServerOrSingleplayer() || !GameInstance.InstanceExists) { SetStatus("Nur als Host moeglich!"); return; }
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            int count = 0;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p == null || p.IsLocal()) continue;
                PlayerCharacter ch = p.GetPlayerCharacter();
                if (ch != null)
                {
                    TriggerExplosionAt(ch.GetPlayerPosition(), _explosionForce, 6f);
                    count++;
                }
            }
            SetStatus(count + " Spieler in die Luft geschleudert!");
        }

        private void ActionOnAllRemotePlayers(string action)
        {
            if (!IsServerOrSingleplayer() || !GameInstance.InstanceExists) { SetStatus("Nur als Host moeglich!"); return; }
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            int count = 0;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p == null || p.IsLocal()) continue;
                PlayerCharacter ch = p.GetPlayerCharacter();
                if (ch == null) continue;
                if (action == "ragdoll" && ch.GetRagdollController() != null) { ch.GetRagdollController().Knockout(); count++; }
                else if (action == "kill") { ch.Kill(0f); count++; }
                else if (action == "respawn") { if (RespawnRemotePlayerInternal(p)) count++; }
            }
            SetStatus("Aktion auf " + count + " Spieler ausgefuehrt.");
        }

        private void KickPlayer(PlayerController target, string pName)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            try
            {
                HawkConnection owner = target != null && target.networkObject != null ? target.networkObject.GetOwner() : null;
                if (owner != null && WobblyNetworkManager.InstanceExists)
                {
                    WobblyNetworkManager.Instance.KickPlayer(owner);
                    SetStatus(pName + " gekickt!");
                }
            }
            catch (Exception ex) { SetStatus("Kick Fehler: " + ex.Message); }
        }

        // ======================== LOCATIONS & PRESENTS ========================

        private void ScanLocations()
        {
            _locations.Clear();
            HashSet<string> seen = new HashSet<string>();

            try
            {
                MinimapIcon[] icons = UnityEngine.Object.FindObjectsOfType<MinimapIcon>();
                if (icons != null)
                {
                    for (int i = 0; i < icons.Length; i++)
                    {
                        MinimapIcon icon = icons[i];
                        if (icon == null) continue;
                        MinimapCategory cat = icon.GetMinimapCategory();
                        if (cat == MinimapCategory.Player || cat == MinimapCategory.Waypoint) continue;

                        string title = null;
                        try
                        {
                            MinimapIconMapInfo info = icon.GetInfoData();
                            if (info != null) title = info.GetTitle();
                        }
                        catch { }

                        if (string.IsNullOrWhiteSpace(title))
                        {
                            title = icon.gameObject.name.Replace("(Clone)", "").Replace("MinimapIcon", "").Trim();
                        }
                        if (string.IsNullOrWhiteSpace(title)) continue;

                        Vector3 pos = icon.GetIconPosition();
                        string key = title + "_" + Mathf.RoundToInt(pos.x / 10f) + "_" + Mathf.RoundToInt(pos.z / 10f);
                        if (seen.Contains(key)) continue;
                        seen.Add(key);

                        LocationEntry entry = new LocationEntry();
                        entry.Title = title.Trim();
                        entry.Category = cat.ToString();
                        entry.Position = pos;
                        _locations.Add(entry);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogWarning("ScanLocations Fehler: " + ex.Message);
            }

            _locations.Sort(delegate(LocationEntry a, LocationEntry b)
            {
                return string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase);
            });

            if (_currentTab == 2) SetStatus(_locations.Count + " Orte in dieser Welt gefunden!");
        }

        private void TeleportToNextPresent(bool allPlayers)
        {
            PlayerController localPc = GetLocalPlayerController();
            if (localPc == null) { SetStatus("Kein lokaler Spieler!"); return; }
            PlayerCharacter myChar = localPc.GetPlayerCharacter();
            PlayerControllerUnlocker unlocker = localPc.GetPlayerControllerUnlocker();
            if (myChar == null) { SetStatus("Kein Spielercharakter!"); return; }

            Present[] presents = UnityEngine.Object.FindObjectsOfType<Present>();
            if (presents == null || presents.Length == 0)
            {
                SetStatus("Keine geladenen Geschenke gefunden (evtl. Minimap-Option aktivieren).");
                return;
            }

            Vector3 myPos = myChar.GetPlayerPosition();
            Present best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < presents.Length; i++)
            {
                Present p = presents[i];
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                if (unlocker != null && unlocker.IsPresentUnlocked(p)) continue;

                float d = Vector3.Distance(myPos, p.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }

            if (best == null)
            {
                SetStatus("Alle geladenen Geschenke sind bereits eingesammelt!");
                return;
            }

            Vector3 targetPos = best.transform.position + Vector3.up * 1.5f;
            if (allPlayers)
            {
                TeleportAllToPosition(targetPos, "Geschenk (" + bestDist.ToString("F0") + "m)");
            }
            else
            {
                TeleportLocalTo(targetPos, "Geschenk (" + bestDist.ToString("F0") + "m)");
            }
        }

        private static List<Present> CollectAllLoadedPresents()
        {
            List<Present> list = new List<Present>();
            HashSet<Present> seen = new HashSet<Present>();

            if (PresentManager.InstanceExists)
            {
                try
                {
                    FieldInfo pf = typeof(PresentManager).GetField("presents", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    List<Present> mgrList = pf != null ? pf.GetValue(PresentManager.Instance) as List<Present> : null;
                    if (mgrList != null)
                    {
                        for (int i = 0; i < mgrList.Count; i++)
                        {
                            if (mgrList[i] != null && seen.Add(mgrList[i])) list.Add(mgrList[i]);
                        }
                    }
                }
                catch { }
            }

            Present[] found = UnityEngine.Object.FindObjectsOfType<Present>();
            if (found != null)
            {
                for (int i = 0; i < found.Length; i++)
                {
                    if (found[i] != null && seen.Add(found[i])) list.Add(found[i]);
                }
            }
            return list;
        }

        private int UnlockLoadedPresentsForTargets(List<PlayerController> targets, string label, bool showStatus)
        {
            if (!GameInstance.InstanceExists) return 0;
            bool isServer = IsServerOrSingleplayer();
            if (!isServer)
            {
                bool anyRemote = false;
                if (targets != null)
                {
                    for (int i = 0; i < targets.Count; i++)
                    {
                        if (targets[i] != null && !targets[i].IsLocal()) { anyRemote = true; break; }
                    }
                }
                if (anyRemote)
                {
                    if (showStatus) SetStatus("Geschenke fuer andere Spieler nur als Host moeglich!");
                    return 0;
                }
            }

            List<Present> presents = CollectAllLoadedPresents();
            if (presents.Count == 0)
            {
                if (showStatus) SetStatus("Keine geladenen Geschenke gefunden (fuer weit entfernte 'Tour' nutzen).");
                return 0;
            }

            int unlocks = 0;
            if (targets != null)
            {
                for (int i = 0; i < presents.Count; i++)
                {
                    Present pres = presents[i];
                    if (pres == null) continue;
                    for (int p = 0; p < targets.Count; p++)
                    {
                        PlayerController t = targets[p];
                        if (t == null) continue;
                        if (t.IsLocal())
                        {
                            PlayerControllerUnlocker u = t.GetPlayerControllerUnlocker();
                            if (u != null && !u.IsPresentUnlocked(pres))
                            {
                                u.UnlockPresent(pres);
                                unlocks++;
                            }
                        }
                        if (isServer)
                        {
                            try { pres.UnlockPresent(t); unlocks++; } catch { }
                        }
                    }
                }
            }
            if (showStatus) SetStatus(presents.Count + " geladene Geschenke fuer " + label + " freigeschaltet!");
            return unlocks;
        }

        private int CollectNearbyLoadedPresentsInternal(bool showStatus)
        {
            if (!GameInstance.InstanceExists) return 0;
            List<PlayerController> targets = IsServerOrSingleplayer()
                ? GameInstance.Instance.GetPlayerControllers()
                : new List<PlayerController> { GetLocalPlayerController() };
            return UnlockLoadedPresentsForTargets(targets, "alle Spieler", showStatus);
        }

        private void StartAutoFarmWizardPresents()
        {
            if (!GameInstance.InstanceExists) return;
            StartAutoFarmWizardPresentsForTargets(GameInstance.Instance.GetPlayerControllers(), "alle Spieler");
        }

        private void StartAutoFarmWizardPresentsForTargets(List<PlayerController> targets, string label)
        {
            if (_isAutoFarmingPresents) return;
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            if (targets == null || targets.Count == 0) { SetStatus("Keine Zielspieler gefunden!"); return; }
            WizardTentManager wtm = UnityEngine.Object.FindObjectOfType<WizardTentManager>();
            WizardPresentData wpd = wtm != null ? wtm.GetWizardPresentData() : null;
            WizardPresent[] list = wpd != null ? wpd.GetWizardPresents() : null;
            if (list == null || list.Length == 0)
            {
                SetStatus("WizardPresentData nicht verfuegbar (nur auf Wobbly Island).");
                return;
            }
            StartCoroutine(AutoFarmWizardPresentsCoroutine(list, new List<PlayerController>(targets), label));
        }

        private IEnumerator AutoFarmWizardPresentsCoroutine(WizardPresent[] list, List<PlayerController> targets, string label)
        {
            _isAutoFarmingPresents = true;
            PlayerController localPc = GetLocalPlayerController();
            PlayerCharacter ch = localPc != null ? localPc.GetPlayerCharacter() : null;
            Vector3 startPos = ch != null ? ch.GetPlayerPosition() : Vector3.zero;
            Quaternion startRot = ch != null ? ch.GetPlayerRotation() : Quaternion.identity;
            int stops = 0;

            try
            {
                SetStatus("Geschenk-Tour fuer " + label + " gestartet (" + list.Length + " Positionen)...");
                for (int i = 0; i < list.Length; i++)
                {
                    if (!_isAutoFarmingPresents) break;
                    WizardPresent wp = list[i];
                    if (wp == null) continue;

                    localPc = GetLocalPlayerController();
                    ch = localPc != null ? localPc.GetPlayerCharacter() : null;
                    if (ch == null) break;

                    Vector3 targetPos = wp.presentPosition;
                    if (targetPos.sqrMagnitude < 0.1f) continue;

                    TeleportCharacterSafe(localPc, ch, targetPos + Vector3.up * 2.0f, ch.GetPlayerRotation());
                    stops++;
                    yield return new WaitForSeconds(0.22f);
                    UnlockLoadedPresentsForTargets(targets, label, false);
                    yield return new WaitForSeconds(0.08f);
                }

                localPc = GetLocalPlayerController();
                ch = localPc != null ? localPc.GetPlayerCharacter() : null;
                if (ch != null && startPos.sqrMagnitude > 0.1f)
                {
                    TeleportCharacterSafe(localPc, ch, startPos, startRot);
                }
                SetStatus("Geschenk-Tour fuer " + label + " beendet (" + stops + " Positionen angeflogen)!");
            }
            finally
            {
                _isAutoFarmingPresents = false;
            }
        }

        // ======================== WORLD, TIME, GRAVITY, EXPLOSIONS, UNLOCKS ========================

        private void SetWorldTimePreset(string preset)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            if (!DayNightCycle.InstanceExists) { SetStatus("DayNightCycle nicht aktiv!"); return; }
            DayNightCycle dnc = DayNightCycle.Instance;
            if (preset == "morning") { dnc.SetMorning(); _timeSliderValue = 0f; }
            else if (preset == "midday") { dnc.SetMidday(); _timeSliderValue = 90f; }
            else if (preset == "evening") { dnc.SetEvening(); _timeSliderValue = 180f; }
            else if (preset == "midnight") { dnc.SetMidnight(); _timeSliderValue = 270f; }
            SetStatus("Tageszeit geaendert: " + dnc.GetTimeString());
        }

        private void SetWorldTimeSpeed(float spd)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            if (!DayNightCycle.InstanceExists) return;
            _timeSpeed = spd;
            DayNightCycle.Instance.SetSpeed(spd);
            SetStatus("Zeit-Tempo: " + spd.ToString("F1") + "x");
        }

        private void SetWorldGravity(float y)
        {
            _gravityY = y;
            if (WorldManager.InstanceExists)
            {
                WorldManager.Instance.SetGravity(new Vector3(0f, y, 0f));
            }
            else
            {
                Physics.gravity = new Vector3(0f, y, 0f);
            }
            SetStatus("Schwerkraft gesetzt auf Y = " + y.ToString("F2"));
        }

        private static PlayerVehicle GetCurrentDrivenVehicle(PlayerController pc)
        {
            if (pc == null || !VehicleManager.InstanceExists) return null;
            List<PlayerVehicle> vehicles = VehicleManager.Instance.GetVehicles();
            if (vehicles == null) return null;
            for (int i = 0; i < vehicles.Count; i++)
            {
                PlayerVehicle v = vehicles[i];
                if (v != null && v.GetDriverPlayerController() == pc) return v;
            }
            return null;
        }

        private void BringAllVehiclesToMe()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            if (!VehicleManager.InstanceExists) { SetStatus("VehicleManager nicht aktiv!"); return; }
            PlayerController pc = GetLocalPlayerController();
            PlayerCharacter ch = pc != null ? pc.GetPlayerCharacter() : null;
            if (ch == null) return;

            List<PlayerVehicle> vehicles = VehicleManager.Instance.GetVehicles();
            if (vehicles == null || vehicles.Count == 0) { SetStatus("Keine geladenen Fahrzeuge gefunden."); return; }

            Vector3 center = ch.GetPlayerPosition();
            int moved = 0;
            for (int i = 0; i < vehicles.Count; i++)
            {
                PlayerVehicle v = vehicles[i];
                if (v == null || v.GetDriverPlayerController() != null) continue;
                float angle = moved * 0.7f;
                float radius = 5f + (moved / 9) * 4f;
                Vector3 dest = center + new Vector3(Mathf.Cos(angle) * radius, 1.5f, Mathf.Sin(angle) * radius);
                PlayerVehicleMovement pvm = v.GetVehicleMovementBase();
                Rigidbody rb = pvm != null ? pvm.GetRigidbody() : v.GetComponentInChildren<Rigidbody>();
                if (rb != null)
                {
                    rb.velocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    rb.position = dest;
                }
                v.transform.position = dest;
                moved++;
                if (moved >= 25) break;
            }
            SetStatus(moved + " Fahrzeuge zu dir teleportiert!");
        }

        private void ToggleLockAllVehicles()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            if (!VehicleManager.InstanceExists) { SetStatus("VehicleManager nicht aktiv!"); return; }
            _vehiclesLocked = !_vehiclesLocked;
            VehicleManager.Instance.SetMakeAllVehiclesNonInteractable(_vehiclesLocked);
            SetStatus(_vehiclesLocked ? "Alle Fahrzeuge gesperrt (niemand kann einsteigen)!" : "Alle Fahrzeuge wieder entsperrt!");
        }

        private void ExplodeNearbyVehicles()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            if (!VehicleManager.InstanceExists) return;
            PlayerController pc = GetLocalPlayerController();
            PlayerCharacter ch = pc != null ? pc.GetPlayerCharacter() : null;
            if (ch == null) return;
            Vector3 myPos = ch.GetPlayerPosition();
            PlayerVehicle myVeh = GetCurrentDrivenVehicle(pc);

            List<PlayerVehicle> vehicles = VehicleManager.Instance.GetVehicles();
            int count = 0;
            if (vehicles != null)
            {
                for (int i = 0; i < vehicles.Count; i++)
                {
                    PlayerVehicle v = vehicles[i];
                    if (v == null || v == myVeh) continue;
                    if (Vector3.Distance(myPos, v.transform.position) <= 60f)
                    {
                        TriggerExplosionAt(v.transform.position, _explosionForce, 8f);
                        count++;
                    }
                }
            }
            SetStatus(count + " Fahrzeuge weggesprengt!");
        }

        private void SetWeatherIndex(int index, string title)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            if (!WeatherSystem.InstanceExists) { SetStatus("WeatherSystem nicht aktiv!"); return; }
            WeatherSystem.Instance.ServerSetWeatherByIndex(index, true, null);
            SetStatus("Wetter geaendert: " + title);
        }

        private void NextWeather()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            if (!WeatherSystem.InstanceExists) { SetStatus("WeatherSystem nicht aktiv!"); return; }
            WeatherSystem.Instance.NextRndWeatherType();
            SetStatus("Naechstes Wetter aktiviert!");
        }

        private void ResetWeather()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            if (!WeatherSystem.InstanceExists) { SetStatus("WeatherSystem nicht aktiv!"); return; }
            WeatherSystem.Instance.ResetWeather(true);
            SetStatus("Wetter auf Standard zurueckgesetzt!");
        }

        private static bool TryGetCrosshairWorldPoint(float maxDist, out Vector3 targetPos)
        {
            Camera cam = GetActiveCamera();
            if (cam == null)
            {
                targetPos = Vector3.zero;
                return false;
            }
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, maxDist))
            {
                targetPos = hit.point;
            }
            else
            {
                targetPos = ray.origin + ray.direction * 35f;
            }
            return true;
        }

        private void TriggerCrosshairExplosion()
        {
            Vector3 targetPos;
            if (!TryGetCrosshairWorldPoint(250f, out targetPos)) return;
            TriggerExplosionAt(targetPos, _explosionForce, _explosionRadius);
            SetStatus("Explosion gezuendet!");
        }

        private void TriggerCrosshairLightning()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Blitzschlag nur als Host moeglich!"); return; }
            Vector3 targetPos;
            if (!TryGetCrosshairWorldPoint(250f, out targetPos)) return;
            StrikeLightningAt(targetPos);
            SetStatus("Blitzschlag gezuendet!");
        }

        private void StrikeLightningAt(Vector3 pos)
        {
            if (!IsServerOrSingleplayer() || !WeatherSystem.InstanceExists) return;
            WeatherSystem.Instance.ServerLightingStrike(pos);
        }

        private void TriggerExplosionAt(Vector3 pos, float force, float radius)
        {
            ExplodeData data = new ExplodeData();
            data.position = pos;
            data.force = force;
            data.radius = radius;
            data.explodeGameObject = gameObject;

            Collider[] hits = Physics.OverlapSphere(pos, radius);
            HashSet<IModExplode> exploded = new HashSet<IModExplode>();
            HashSet<Rigidbody> pushedBodies = new HashSet<Rigidbody>();

            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i];
                if (c == null) continue;

                IModExplode[] expHandlers = c.GetComponentsInParent<IModExplode>();
                for (int e = 0; e < expHandlers.Length; e++)
                {
                    if (expHandlers[e] != null && !exploded.Contains(expHandlers[e]))
                    {
                        exploded.Add(expHandlers[e]);
                        try { expHandlers[e].Explode(data); } catch { }
                    }
                }

                Rigidbody rb = c.attachedRigidbody;
                if (rb != null && !rb.isKinematic && !pushedBodies.Contains(rb))
                {
                    pushedBodies.Add(rb);
                    rb.AddExplosionForce(force, pos, radius, 2.0f, ForceMode.Impulse);
                }
            }

            try
            {
                UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<GameObject>("Assets/Content/Game/Prefabs/Particles/Explosions/Snowman Explode.prefab").Completed +=
                    delegate(UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle<GameObject> handle)
                    {
                        if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded && handle.Result != null)
                        {
                            GameObject fx = UnityEngine.Object.Instantiate(handle.Result, pos, Quaternion.identity);
                            UnityEngine.Object.Destroy(fx, 4f);
                        }
                    };
            }
            catch { }
        }

        private int UnlockAllAchievementsInternal(PlayerController pc)
        {
            if (pc == null || !AchievementManager.InstanceExists) return -1;
            AchievementManager am = AchievementManager.Instance;
            int unlocked = 0;
            foreach (WobblyAchievement ach in Enum.GetValues(typeof(WobblyAchievement)))
            {
                if (ach == WobblyAchievement.NONE) continue;
                try
                {
                    am.UnlockAchievement(ach, pc);
                    unlocked++;
                }
                catch { }
            }
            return unlocked;
        }

        private void UnlockAllAchievements()
        {
            PlayerController pc = GetLocalPlayerController();
            int unlocked = UnlockAllAchievementsInternal(pc);
            if (unlocked < 0)
            {
                SetStatus("Spieler oder AchievementManager nicht bereit!");
                return;
            }
            SetStatus(unlocked + " Achievements freigeschaltet!");
        }

        private bool UnlockSpaceWithoutTraining(bool showStatus)
        {
            try
            {
                WobblySceneTransitionReason checkReason = AllWobblySceneRequirements.IsAllRequirementsMetForScene(LoadScene.Space, null);
                FieldInfo instField = typeof(AllWobblySceneRequirements).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                AllWobblySceneRequirements allReqs = instField != null ? instField.GetValue(null) as AllWobblySceneRequirements : null;
                if (allReqs == null)
                {
                    allReqs = Resources.Load<AllWobblySceneRequirements>("ScriptableObject/Data/AllWobblySceneRequirements");
                }

                SaveMissionData saveMission = SaveGameManager.InstanceExists ? SaveGameManager.Instance.GetSaveMissionData() : null;
                SaveSlotInfoData activeSlot = SaveGameManager.InstanceExists ? SaveGameManager.Instance.GetActiveSlotData() : null;
                SaveMissionData slotMission = activeSlot != null ? activeSlot.missionData : null;

                SaveMissionData worldMissionData = null;
                if (WorldMissionManager.InstanceExists)
                {
                    FieldInfo wmdField = typeof(WorldMissionManager).GetField("localWorldMissionData", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    if (wmdField != null) worldMissionData = wmdField.GetValue(WorldMissionManager.Instance) as SaveMissionData;
                }

                if (saveMission == null && slotMission == null && worldMissionData == null)
                {
                    if (showStatus) SetStatus("Savegame noch nicht geladen (erst Welt laden)!");
                    return false;
                }

                int missionsMarked = 0;
                FieldInfo srField = typeof(AllWobblySceneRequirements).GetField("sceneRequirements", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Array entries = (allReqs != null && srField != null) ? srField.GetValue(allReqs) as Array : null;

                if (entries != null)
                {
                    FieldInfo reqsField = null;
                    MethodInfo getSceneMethod = null;
                    FieldInfo mcField = typeof(WobblySceneMissionRequirement).GetField("missionsCompleted", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

                    for (int i = 0; i < entries.Length; i++)
                    {
                        object entry = entries.GetValue(i);
                        if (entry == null) continue;
                        if (getSceneMethod == null) getSceneMethod = entry.GetType().GetMethod("GetLoadScene", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (reqsField == null) reqsField = entry.GetType().GetField("requirements", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (getSceneMethod == null || reqsField == null) continue;

                        object sceneVal = getSceneMethod.Invoke(entry, null);
                        if (!(sceneVal is LoadScene) || (LoadScene)sceneVal != LoadScene.Space) continue;

                        WobblySceneRequirement[] reqs = reqsField.GetValue(entry) as WobblySceneRequirement[];
                        if (reqs == null) continue;

                        for (int r = 0; r < reqs.Length; r++)
                        {
                            WobblySceneMissionRequirement mr = reqs[r] as WobblySceneMissionRequirement;
                            if (mr == null || mcField == null) continue;
                            string[] guidStrings = mcField.GetValue(mr) as string[];
                            if (guidStrings == null) continue;

                            for (int g = 0; g < guidStrings.Length; g++)
                            {
                                Guid missionGuid;
                                if (!Guid.TryParse(guidStrings[g], out missionGuid)) continue;

                                if (saveMission != null) saveMission.Complete(missionGuid);
                                if (slotMission != null && slotMission != saveMission) slotMission.Complete(missionGuid);
                                if (worldMissionData != null && worldMissionData != saveMission && worldMissionData != slotMission) worldMissionData.Complete(missionGuid);

                                if (WorldMissionManager.InstanceExists)
                                {
                                    WorldMission wm = WorldMissionManager.Instance.GetMission(missionGuid);
                                    if (wm != null && !wm.IsCompleted())
                                    {
                                        wm.CompleteMission(false);
                                    }
                                }
                                missionsMarked++;
                            }
                        }
                    }
                }

                // Update any rocket / space scene transition markers currently loaded in the world
                try
                {
                    WobblySceneTransitionActionInteract[] interacts = UnityEngine.Object.FindObjectsOfType<WobblySceneTransitionActionInteract>();
                    if (interacts != null)
                    {
                        MethodInfo onMissionComp = typeof(WobblySceneTransitionActionInteract).GetMethod("OnMissionCompleted", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                        if (onMissionComp != null)
                        {
                            for (int i = 0; i < interacts.Length; i++)
                            {
                                if (interacts[i] != null) onMissionComp.Invoke(interacts[i], new object[] { null });
                            }
                        }
                    }
                }
                catch { }

                if (SaveGameManager.InstanceExists) SaveGameManager.Instance.ForceSaveNextFrame();

                checkReason = AllWobblySceneRequirements.IsAllRequirementsMetForScene(LoadScene.Space, null);
                bool accepted = checkReason != null && checkReason.result == WobblySceneTransitionResultType.Accepted;
                if (showStatus)
                {
                    SetStatus(accepted
                        ? "Space freigeschaltet (" + missionsMarked + " Voraussetzung(en) abgeschlossen - keine Ausbildung noetig)!"
                        : "Space-Missionen gesetzt (" + missionsMarked + "), Status pruefen.");
                }
                return accepted;
            }
            catch (Exception ex)
            {
                Logger.LogError("Space Unlock Fehler: " + ex);
                if (showStatus) SetStatus("Space Unlock Fehler: " + ex.Message);
                return false;
            }
        }

        private int UnlockAllPresentsLocal(bool showStatus)
        {
            PlayerController pc = GetLocalPlayerController();
            PlayerControllerUnlocker unlocker = pc != null ? pc.GetPlayerControllerUnlocker() : null;
            if (pc == null || unlocker == null || !PresentManager.InstanceExists)
            {
                if (showStatus) SetStatus("PresentManager oder Spieler nicht bereit!");
                return -1;
            }

            string[] allGuids = PresentManager.Instance.GetAllPresentGuids();
            int newlyUnlocked = 0;
            int total = allGuids != null ? allGuids.Length : 0;

            if (allGuids != null)
            {
                for (int i = 0; i < allGuids.Length; i++)
                {
                    Guid g;
                    if (!Guid.TryParse(allGuids[i], out g)) continue;
                    if (!unlocker.IsPresentUnlocked(g))
                    {
                        unlocker.UnlockPresent(g);
                        newlyUnlocked++;
                    }
                }
            }

            try
            {
                PresentManager.Instance.UnlockSavedPresents(pc);
            }
            catch { }

            if (IsServerOrSingleplayer())
            {
                try
                {
                    Present[] loadedPresents = UnityEngine.Object.FindObjectsOfType<Present>();
                    if (loadedPresents != null)
                    {
                        for (int i = 0; i < loadedPresents.Length; i++)
                        {
                            if (loadedPresents[i] != null) loadedPresents[i].UnlockPresent(pc);
                        }
                    }
                }
                catch { }
            }

            if (SaveGameManager.InstanceExists) SaveGameManager.Instance.ForceSaveNextFrame();
            if (showStatus) SetStatus(newlyUnlocked + " neue Geschenke freigeschaltet (Gesamt: " + total + " in dieser Welt)!");
            return newlyUnlocked;
        }

        private void StartUnlockAllEverythingLocal()
        {
            if (_isUnlockingBulk) return;
            PlayerController pc = GetLocalPlayerController();
            if (pc == null)
            {
                SetStatus("Spieler nicht bereit (erst Welt laden)!");
                return;
            }
            StartCoroutine(UnlockAllEverythingLocalCoroutine(pc));
        }

        private IEnumerator UnlockAllEverythingLocalCoroutine(PlayerController pc)
        {
            _isUnlockingBulk = true;
            int clothCount = 0;
            int vehCount = 0;
            int achCount = 0;
            int presCount = 0;
            bool spaceOk = false;

            try
            {
                spaceOk = UnlockSpaceWithoutTraining(false);
                achCount = UnlockAllAchievementsInternal(pc);
                if (achCount < 0) achCount = 0;
                presCount = UnlockAllPresentsLocal(false);
                if (presCount < 0) presCount = 0;

                PlayerControllerUnlocker unlocker = pc.GetPlayerControllerUnlocker();
                if (unlocker != null)
                {
                    if (ClothingManager.InstanceExists)
                    {
                        ClothingAssetReference[] all = ClothingManager.Instance.GetAllClothingReferences();
                        if (all != null)
                        {
                            SetStatus("Unlock All: Kleidung (" + all.Length + ") + Geschenke + Autos + Space...");
                            for (int i = 0; i < all.Length; i++)
                            {
                                ClothingAssetReference c = all[i];
                                if (c == null) continue;
                                if (!unlocker.IsClothingUnlocked(c))
                                {
                                    unlocker.UnlockClothing(this, c);
                                    clothCount++;
                                    if (clothCount % 8 == 0) yield return null;
                                }
                            }
                        }
                    }

                    vehCount = UnlockAllVehiclesInternal(unlocker);
                }

                int petCount = UnlockAllPetsLocal(false);

                int[] scanStats = new int[4];
                yield return StartCoroutine(ScanAndUnlockAllGameFileAssetsCoroutine(pc, unlocker, scanStats));
                clothCount += scanStats[0];
                vehCount += scanStats[1];
                petCount += scanStats[2];

                // Also send RewardPetData / RewardClothesData / RewardVehicleData via RewardManager if Host/SP
                if (IsServerOrSingleplayer() && RewardManagerInstance.InstanceExists && RewardManagerDatabase.Instance != null)
                {
                    FieldInfo mapField = typeof(RewardManagerDatabase).GetField("registeredRewardsHashMap", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    MethodInfo serverRewardLocal = typeof(RewardManager).GetMethod("ServerRewardLocal", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    Dictionary<Guid, RewardData> dict = mapField != null ? mapField.GetValue(RewardManagerDatabase.Instance) as Dictionary<Guid, RewardData> : null;
                    if (dict != null && serverRewardLocal != null)
                    {
                        RewardManager rm = RewardManagerInstance.Instance;
                        int step = 0;
                        foreach (KeyValuePair<Guid, RewardData> kv in dict)
                        {
                            RewardData rd = kv.Value;
                            if (rd is RewardPetData || rd is RewardClothesData || rd is RewardVehicleData)
                            {
                                try { serverRewardLocal.Invoke(rm, new object[] { pc, rd }); } catch { }
                                step++;
                                if (step % 8 == 0) yield return null;
                            }
                        }
                    }
                }

                if (SaveGameManager.InstanceExists) SaveGameManager.Instance.ForceSaveNextFrame();
                yield return null;
                SetStatus("UNLOCK ALL fertig! Space: " + (spaceOk ? "OK" : "?") + " | +" + presCount + " Geschenke | +" + clothCount + " Kleidung | +" + vehCount + " Autos | +" + petCount + " Pets | +" + scanStats[3] + " Rewards | " + achCount + " Erfolge");
            }
            finally
            {
                _isUnlockingBulk = false;
            }
        }

        private void StartUnlockAllClothing()
        {
            if (_isUnlockingBulk) return;
            PlayerController pc = GetLocalPlayerController();
            PlayerControllerUnlocker unlocker = pc != null ? pc.GetPlayerControllerUnlocker() : null;
            if (unlocker == null || !ClothingManager.InstanceExists)
            {
                SetStatus("ClothingManager oder Spieler nicht bereit!");
                return;
            }
            StartCoroutine(UnlockAllClothingCoroutine(unlocker));
        }

        private IEnumerator UnlockAllClothingCoroutine(PlayerControllerUnlocker unlocker)
        {
            _isUnlockingBulk = true;
            try
            {
                ClothingAssetReference[] all = ClothingManager.Instance.GetAllClothingReferences();
                int count = 0;
                if (all != null)
                {
                    SetStatus("Schalte " + all.Length + " Kleidungsstuecke frei...");
                    for (int i = 0; i < all.Length; i++)
                    {
                        ClothingAssetReference c = all[i];
                        if (c == null) continue;
                        if (!unlocker.IsClothingUnlocked(c))
                        {
                            unlocker.UnlockClothing(this, c);
                            count++;
                            if (count % 8 == 0) yield return null;
                        }
                    }
                }
                SetStatus(count + " neue Kleidungsstuecke freigeschaltet!");
            }
            finally
            {
                _isUnlockingBulk = false;
            }
        }

        private void StartUnlockAllVehicles()
        {
            if (_isUnlockingBulk) return;
            PlayerController pc = GetLocalPlayerController();
            PlayerControllerUnlocker unlocker = pc != null ? pc.GetPlayerControllerUnlocker() : null;
            if (unlocker == null || !VehicleManager.InstanceExists)
            {
                SetStatus("VehicleManager oder Spieler nicht bereit!");
                return;
            }
            StartCoroutine(UnlockAllVehiclesCoroutine(unlocker));
        }

        private int UnlockAllVehiclesInternal(PlayerControllerUnlocker unlocker)
        {
            int count = 0;
            if (unlocker == null || !VehicleManager.InstanceExists) return 0;
            try
            {
                FieldInfo field = typeof(VehicleManager).GetField("allVehiclesAssetReferences", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                List<AllVehiclesAssetReferences> lists = field != null ? field.GetValue(VehicleManager.Instance) as List<AllVehiclesAssetReferences> : null;
                if (lists != null)
                {
                    for (int i = 0; i < lists.Count; i++)
                    {
                        if (lists[i] == null) continue;
                        VehicleAssetReference[] refs = lists[i].GetAllVehicleReferences();
                        if (refs == null) continue;
                        for (int j = 0; j < refs.Length; j++)
                        {
                            VehicleAssetReference vr = refs[j];
                            if (vr == null) continue;
                            if (!unlocker.IsVehicleUnlocked(vr.vehicleGuid))
                            {
                                unlocker.UnlockVehicle(vr);
                                count++;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogWarning("UnlockVehicles Fehler: " + ex.Message);
            }
            return count;
        }

        private IEnumerator UnlockAllVehiclesCoroutine(PlayerControllerUnlocker unlocker)
        {
            _isUnlockingBulk = true;
            try
            {
                int count = UnlockAllVehiclesInternal(unlocker);
                yield return null;
                SetStatus(count + " neue Fahrzeuge freigeschaltet!");
            }
            finally
            {
                _isUnlockingBulk = false;
            }
        }

        private void StartUnlockRewardsForTargets(List<PlayerController> targets, string label)
        {
            StartUnlockOrMassForTargets(targets, label, false);
        }

        private void StartMassUnlockAllForTargets(List<PlayerController> targets, string label)
        {
            StartUnlockOrMassForTargets(targets, label, true);
        }

        private void StartUnlockOrMassForTargets(List<PlayerController> targets, string label, bool fullUnlockAll)
        {
            if (_isUnlockingBulk) { SetStatus("Ein Unlock laeuft bereits, bitte kurz warten..."); return; }
            if (!IsServerOrSingleplayer())
            {
                SetStatus("Nur als Host moeglich!");
                return;
            }
            if (targets == null || targets.Count == 0)
            {
                SetStatus("Keine Zielspieler gefunden!");
                return;
            }
            if (!RewardManagerInstance.InstanceExists || RewardManagerDatabase.Instance == null)
            {
                SetStatus("RewardManager noch nicht bereit!");
                return;
            }
            StartCoroutine(UnlockRewardsForTargetsCoroutine(new List<PlayerController>(targets), label, fullUnlockAll));
        }

        private IEnumerator UnlockRewardsForTargetsCoroutine(List<PlayerController> targets, string label, bool fullUnlockAll)
        {
            _isUnlockingBulk = true;

            try
            {
                PlayerController localPc = GetLocalPlayerController();
                bool includesLocal = false;
                for (int p = 0; p < targets.Count; p++)
                {
                    if (targets[p] != null && (targets[p].IsLocal() || targets[p] == localPc))
                    {
                        includesLocal = true;
                        break;
                    }
                }

                if (fullUnlockAll && includesLocal && localPc != null)
                {
                    SetStatus("Unlock All (" + label + "): Space, Erfolge, Kleidung, Autos & Pets...");
                    UnlockSpaceWithoutTraining(false);
                    UnlockAllAchievementsInternal(localPc);
                    UnlockAllPresentsLocal(false);

                    PlayerControllerUnlocker unlocker = localPc.GetPlayerControllerUnlocker();
                    if (unlocker != null)
                    {
                        if (ClothingManager.InstanceExists)
                        {
                            ClothingAssetReference[] all = ClothingManager.Instance.GetAllClothingReferences();
                            if (all != null)
                            {
                                int clothStep = 0;
                                for (int i = 0; i < all.Length; i++)
                                {
                                    ClothingAssetReference c = all[i];
                                    if (c != null && !unlocker.IsClothingUnlocked(c))
                                    {
                                        unlocker.UnlockClothing(this, c);
                                        clothStep++;
                                        if (clothStep % 10 == 0) yield return null;
                                    }
                                }
                            }
                        }
                        UnlockAllVehiclesInternal(unlocker);
                    }
                    UnlockAllPetsLocal(false);
                    int[] dummyScan = new int[4];
                    yield return StartCoroutine(ScanAndUnlockAllGameFileAssetsCoroutine(localPc, unlocker, dummyScan));
                }
                else if (fullUnlockAll && RewardManagerDatabase.Instance != null)
                {
                    // Ensure all hidden/Space RewardData entries from game files are also loaded in host DB before sending
                    int[] dummyRew = new int[4];
                    yield return StartCoroutine(ScanAndUnlockAllGameFileAssetsCoroutine(null, null, dummyRew));
                }

                MethodInfo serverRewardLocal = typeof(RewardManager).GetMethod("ServerRewardLocal", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                FieldInfo mapField = typeof(RewardManagerDatabase).GetField("registeredRewardsHashMap", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Dictionary<Guid, RewardData> dict = mapField != null ? mapField.GetValue(RewardManagerDatabase.Instance) as Dictionary<Guid, RewardData> : null;

                if (serverRewardLocal == null || dict == null)
                {
                    SetStatus("RewardManager-Datenbank nicht lesbar!");
                    yield break;
                }

                List<RewardData> rewards = new List<RewardData>();
                foreach (KeyValuePair<Guid, RewardData> kv in dict)
                {
                    RewardData rd = kv.Value;
                    if (rd == null) continue;
                    if (rd is RewardClothesData || rd is RewardVehicleData || rd is RewardPetData)
                    {
                        rewards.Add(rd);
                    }
                }

                SetStatus("Sende " + rewards.Count + " Belohnungen an " + label + "...");
                RewardManager rm = RewardManagerInstance.Instance;

                for (int r = 0; r < rewards.Count; r++)
                {
                    RewardData rd = rewards[r];
                    for (int p = 0; p < targets.Count; p++)
                    {
                        PlayerController target = targets[p];
                        if (target == null) continue;
                        try { serverRewardLocal.Invoke(rm, new object[] { target, rd }); } catch { }
                    }
                    if (r % 6 == 0) yield return null;
                }

                if (fullUnlockAll)
                {
                    UnlockAllHousesForTargets(targets, label, false);
                }

                int presUnlocks = UnlockLoadedPresentsForTargets(targets, label, false);

                if (SaveGameManager.InstanceExists) SaveGameManager.Instance.ForceSaveNextFrame();
                SetStatus((fullUnlockAll ? "UNLOCK ALL fertig fuer " : "Rewards fertig fuer ") + label + " (" + rewards.Count + " Belohnungen + " + presUnlocks + " Geschenk-Unlocks" + (fullUnlockAll ? " + Haeuser" : "") + ")!");
            }
            finally
            {
                _isUnlockingBulk = false;
            }
        }

        private void UnlockLoadedPresentsForAll()
        {
            if (!IsServerOrSingleplayer() || !GameInstance.InstanceExists)
            {
                SetStatus("Nur als Host moeglich!");
                return;
            }
            UnlockLoadedPresentsForTargets(GameInstance.Instance.GetPlayerControllers(), "alle Spieler", true);
        }

        private void UnlockAllHousesForTargets(List<PlayerController> targets, string label, bool showStatus = true)
        {
            if (!IsServerOrSingleplayer()) { if (showStatus) SetStatus("Nur als Host moeglich!"); return; }
            if (targets == null || targets.Count == 0) { if (showStatus) SetStatus("Keine Zielspieler gefunden!"); return; }

            List<BuyableHouse> houseList = new List<BuyableHouse>();
            HashSet<Guid> seen = new HashSet<Guid>();

            if (BuyableHouseManager.InstanceExists)
            {
                try
                {
                    FieldInfo f = typeof(BuyableHouseManager).GetField("houses", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    List<BuyableHouse> mgrHouses = f != null ? f.GetValue(BuyableHouseManager.Instance) as List<BuyableHouse> : null;
                    if (mgrHouses != null)
                    {
                        for (int i = 0; i < mgrHouses.Count; i++)
                        {
                            if (mgrHouses[i] != null && seen.Add(mgrHouses[i].GetHouseGUID())) houseList.Add(mgrHouses[i]);
                        }
                    }
                }
                catch { }
            }

            BuyableHouse[] found = UnityEngine.Object.FindObjectsOfType<BuyableHouse>();
            if (found != null)
            {
                for (int i = 0; i < found.Length; i++)
                {
                    if (found[i] != null && seen.Add(found[i].GetHouseGUID())) houseList.Add(found[i]);
                }
            }

            if (houseList.Count == 0)
            {
                if (showStatus) SetStatus("Keine kaufbaren Haeuser in dieser Szene geladen!");
                return;
            }

            UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            for (int i = 0; i < houseList.Count; i++)
            {
                BuyableHouse h = houseList[i];
                Guid g = h.GetHouseGUID();
                for (int p = 0; p < targets.Count; p++)
                {
                    PlayerController t = targets[p];
                    if (t == null) continue;
                    try { h.HouseOwned(t); } catch { }
                    if (BuyableHouseManager.InstanceExists)
                    {
                        try { BuyableHouseManager.Instance.HouseUnlocked(t, g); } catch { }
                    }
                    PlayerControllerUnlocker u = t.GetPlayerControllerUnlocker();
                    if (u != null)
                    {
                        try { u.UnlockHouse(scene, g); } catch { }
                    }
                }
            }
            if (showStatus) SetStatus(houseList.Count + " Haeuser fuer " + label + " freigeschaltet!");
        }

        // ======================== MONEY, ARTIFACTS, CHAT, LOBBY ========================

        private static bool TryParseAmount(string raw, out int amount)
        {
            amount = 0;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string cleaned = raw.Trim().Replace(".", "").Replace(",", "").Replace("$", "");
            int val;
            if (!int.TryParse(cleaned, out val)) return false;
            if (val <= 0 || val > 2147000000) return false;
            amount = val;
            return true;
        }

        private void SpawnBagsFromInput(int count)
        {
            int amount;
            if (!TryParseAmount(_bagAmountInput, out amount)) { SetStatus("Ungueltige Zahl (1 bis 2.147.000.000)!"); return; }
            PlayerController pc = GetLocalPlayerController();
            string msg = "";
            for (int i = 0; i < count; i++)
            {
                if (!SpawnMoneyBag(pc, amount, out msg, i)) break;
            }
            SetStatus(count > 1 && msg.Contains("gespawnt") ? (count + "x Geldsack ($" + amount.ToString("N0") + ") gespawnt!") : msg);
        }

        private static void SpawnMoneyBagAt(Vector3 spawnPos, int amount)
        {
            NetworkPrefab.SpawnNetworkPrefab(
                "Game/Prefabs/Props/MoneyBag.prefab",
                delegate(HawkNetworkBehaviour behaviour)
                {
                    if (behaviour == null) return;
                    MoneyBag bag = behaviour.GetComponent<MoneyBag>();
                    if (bag != null) bag.SetMoney(amount);
                },
                spawnPos,
                Quaternion.identity,
                null,
                true,
                true,
                false,
                true
            );
        }

        private static bool SpawnMoneyBag(PlayerController pc, int amount, out string message, int indexOffset = 0)
        {
            if (!GameInstance.InstanceExists || !HawkNetworkManager.InstanceExists) { message = "Bitte erst eine Welt laden!"; return false; }
            if (!IsServerOrSingleplayer()) { message = "Nur als Host / im Einzelspieler moeglich!"; return false; }
            if (pc == null) { message = "Kein lokaler Spieler gefunden!"; return false; }

            Vector3 spawnPos, flatFwd, right;
            Quaternion yawRot;
            if (!ResolveLocalOrFreecamSpawnPose(pc, 2.0f + indexOffset * 0.4f, 0.9f + indexOffset * 0.25f, true, out spawnPos, out flatFwd, out right, out yawRot))
            {
                message = "Spielercharakter nicht gefunden!";
                return false;
            }
            SpawnMoneyBagAt(spawnPos, amount);

            message = string.Format("Geldsack (${0:N0}) gespawnt!", amount);
            return true;
        }

        private void GiveMoneyToLocal(int amount)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host / im Einzelspieler moeglich!"); return; }
            PlayerController pc = GetLocalPlayerController();
            if (pc == null || pc.GetPlayerControllerEmployment() == null) { SetStatus("Kein Spieler/Konto gefunden!"); return; }
            pc.GetPlayerControllerEmployment().UpdateMoney(amount);
            SetStatus("+$" + amount.ToString("N0") + " gutgeschrieben!");
        }

        private void GiveMoneyToAll(int amount)
        {
            if (!IsServerOrSingleplayer() || !GameInstance.InstanceExists) { SetStatus("Nur als Host moeglich!"); return; }
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            int count = 0;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] != null && players[i].GetPlayerControllerEmployment() != null)
                {
                    players[i].GetPlayerControllerEmployment().UpdateMoney(amount);
                    count++;
                }
            }
            SetStatus("+$" + amount.ToString("N0") + " an " + count + " Spieler gegeben!");
        }

        private void GiveMoneyToPlayer(PlayerController target, string pName, int amount)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            if (target == null || target.GetPlayerControllerEmployment() == null) { SetStatus("Spieler/Konto nicht bereit!"); return; }
            target.GetPlayerControllerEmployment().UpdateMoney(amount);
            SetStatus("+$" + amount.ToString("N0") + " an " + pName + " gegeben!");
        }

        private void FireMoneyCannon(int salvoCount)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host / im Einzelspieler moeglich!"); return; }
            int amount;
            if (!TryParseAmount(_bagAmountInput, out amount)) { SetStatus("Ungueltige Zahl im Geld-Feld!"); return; }
            PlayerController pc = GetLocalPlayerController();
            PlayerCharacter ch = pc != null ? pc.GetPlayerCharacter() : null;
            Camera cam = GetActiveCamera();
            if (ch == null && cam == null) { SetStatus("Kamera/Spieler nicht gefunden!"); return; }

            Vector3 origin = cam != null ? cam.transform.position : (ch.GetPlayerPosition() + Vector3.up * 1.4f);
            Vector3 fwd = cam != null ? cam.transform.forward : ch.GetPlayerForward();
            Vector3 right = cam != null ? cam.transform.right : Vector3.Cross(Vector3.up, fwd).normalized;

            for (int i = 0; i < salvoCount; i++)
            {
                float spread = (salvoCount > 1) ? ((i - (salvoCount - 1) * 0.5f) * 0.55f) : 0f;
                Vector3 pos = origin + fwd * 2.8f + right * spread + Vector3.up * 0.35f;
                Vector3 launchVel = (fwd + right * (spread * 0.14f) + Vector3.up * 0.12f).normalized * _moneyCannonForce;

                NetworkPrefab.SpawnNetworkPrefab(
                    "Game/Prefabs/Props/MoneyBag.prefab",
                    delegate(HawkNetworkBehaviour behaviour)
                    {
                        if (behaviour == null) return;
                        MoneyBag bag = behaviour.GetComponent<MoneyBag>();
                        if (bag != null) bag.SetMoney(amount);
                        Rigidbody rb = behaviour.GetComponentInChildren<Rigidbody>(true);
                        if (rb != null) rb.AddForce(launchVel, ForceMode.VelocityChange);
                    },
                    pos,
                    Quaternion.identity,
                    null,
                    true,
                    true,
                    false,
                    true
                );
            }
            SetStatus("Geld-Kanone: " + salvoCount + "x $" + amount.ToString("N0") + " abgefeuert!");
        }

        private void CashInAllGroundMoneyBags()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerController pc = GetLocalPlayerController();
            if (pc == null) return;
            MoneyBag[] bags = UnityEngine.Object.FindObjectsOfType<MoneyBag>();
            int cashed = 0;
            if (bags != null)
            {
                for (int i = 0; i < bags.Length; i++)
                {
                    MoneyBag b = bags[i];
                    if (b == null || !b.gameObject.activeInHierarchy) continue;
                    try
                    {
                        b.OnCashedIn(pc);
                        cashed++;
                    }
                    catch { }
                }
            }
            SetStatus(cashed + " Geldsaecke auf der Map eingesammelt!");
        }

        private void ClearGroundMoneyBags()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            MoneyBag[] bags = UnityEngine.Object.FindObjectsOfType<MoneyBag>();
            int removed = 0;
            if (bags != null)
            {
                for (int i = 0; i < bags.Length; i++)
                {
                    MoneyBag b = bags[i];
                    if (b == null) continue;
                    HawkNetworkObject no = b.GetNetworkObject();
                    if (no != null)
                    {
                        try { no.Destroy(); removed++; continue; } catch { }
                    }
                    UnityEngine.Object.Destroy(b.gameObject);
                    removed++;
                }
            }
            SetStatus(removed + " Geldsaecke entfernt!");
        }

        // ======================== V2.0 SELF / SPECTATE / WAYPOINT / PETS / LOBBY HELPERS ========================

        private void LoadFavoriteVehicles()
        {
            _favoriteVehicleGuids.Clear();
            string raw = _cfgFavoriteVehicles != null ? _cfgFavoriteVehicles.Value : "";
            if (string.IsNullOrEmpty(raw)) return;
            string[] parts = raw.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i] != null ? parts[i].Trim() : "";
                if (p.Length > 0) _favoriteVehicleGuids.Add(p);
            }
        }

        private void ToggleVehicleFavorite(VehicleEntry entry)
        {
            if (entry == null || string.IsNullOrEmpty(entry.GuidKey)) return;
            if (_favoriteVehicleGuids.Contains(entry.GuidKey))
            {
                _favoriteVehicleGuids.Remove(entry.GuidKey);
                SetStatus("Favorit entfernt: " + entry.Name);
            }
            else
            {
                _favoriteVehicleGuids.Add(entry.GuidKey);
                SetStatus("Als Favorit gespeichert: " + entry.Name);
            }

            if (_cfgFavoriteVehicles != null)
            {
                List<string> list = new List<string>(_favoriteVehicleGuids);
                _cfgFavoriteVehicles.Value = string.Join(",", list.ToArray());
                Config.Save();
            }
        }

        private void FlipCurrentVehicle()
        {
            PlayerController pc = GetLocalPlayerController();
            PlayerVehicle drv = GetCurrentDrivenVehicle(pc);
            if (drv == null) { SetStatus("Du sitzt gerade in keinem Fahrzeug!"); return; }
            FlipVehicleUpright(drv);
            SetStatus("Fahrzeug aufgerichtet!");
        }

        private static void FlipVehicleUpright(PlayerVehicle pv)
        {
            if (pv == null) return;
            Vector3 fwd = pv.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            Quaternion upright = Quaternion.LookRotation(fwd, Vector3.up);
            Vector3 liftPos = pv.transform.position + Vector3.up * 1.35f;

            PlayerVehicleMovement pvm = pv.GetVehicleMovementBase();
            Rigidbody rb = pvm != null ? pvm.GetRigidbody() : pv.GetComponentInChildren<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.position = liftPos;
                rb.rotation = upright;
            }
            pv.transform.position = liftPos;
            pv.transform.rotation = upright;
        }

        private void TeleportToCrosshair()
        {
            Vector3 targetPos;
            if (!TryGetCrosshairWorldPoint(250f, out targetPos)) { SetStatus("Kein Zielpunkt gefunden!"); return; }
            TeleportLocalTo(targetPos + Vector3.up * 1.2f, "Zielpunkt");
        }

        private void SetLocalSkinColor(Color col)
        {
            _rainbowSkin = false;
            PlayerController pc = GetLocalPlayerController();
            PlayerCharacter ch = pc != null ? pc.GetPlayerCharacter() : null;
            CharacterCustomize cc = ch != null ? ch.GetPlayerCharacterCustomize() : null;
            if (cc == null) { SetStatus("Charakter nicht bereit!"); return; }
            cc.SetCharacterColor(col, false, 999f);
            SetStatus("Hautfarbe aktualisiert!");
        }

        private void ApplyOutfitAction(PlayerController target, string mode)
        {
            if (target == null) return;
            if (!target.IsLocal() && !IsServerOrSingleplayer()) { SetStatus("Fremde Outfits nur als Host moeglich!"); return; }
            PlayerCharacter ch = target.GetPlayerCharacter();
            CharacterCustomize cc = ch != null ? ch.GetPlayerCharacterCustomize() : null;
            if (cc == null) { SetStatus("Charakter/Customize nicht bereit!"); return; }

            if (mode == "naked")
            {
                cc.RemoveAllClothes(true);
                if (target.IsLocal()) SetStatus("Alle Kleidung ausgezogen!");
            }
            else if (mode == "outfit")
            {
                cc.RndClothing(ClothingSelectionType.Outfit, (ClothingAssetReferenceScriptableObject)null);
                if (target.IsLocal()) SetStatus("Zufalls-Outfit angezogen!");
            }
            else
            {
                cc.RndClothing(ClothingSelectionType.Hat, (ClothingAssetReferenceScriptableObject)null);
                cc.RndClothing(ClothingSelectionType.Top, (ClothingAssetReferenceScriptableObject)null);
                cc.RndClothing(ClothingSelectionType.Bottom, (ClothingAssetReferenceScriptableObject)null);
                if (target.IsLocal()) SetStatus("Zufalls Outfit-Mix gewuerfelt!");
            }
        }

        private void RandomizeAllPlayersOutfit()
        {
            if (!IsServerOrSingleplayer() || !GameInstance.InstanceExists) { SetStatus("Nur als Host moeglich!"); return; }
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            int count = 0;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] != null && players[i].GetPlayerCharacter() != null)
                {
                    ApplyOutfitAction(players[i], "mix");
                    count++;
                }
            }
            SetStatus("Outfit-Mix fuer " + count + " Spieler angewandt!");
        }

        private void EvacuateAllVehicles()
        {
            if (!IsServerOrSingleplayer() || !VehicleManager.InstanceExists) { SetStatus("Nur als Host moeglich!"); return; }
            List<PlayerVehicle> vehicles = VehicleManager.Instance.GetVehicles();
            int count = 0;
            if (vehicles != null)
            {
                for (int i = 0; i < vehicles.Count; i++)
                {
                    if (vehicles[i] != null && vehicles[i].GetDriverPlayerController() != null)
                    {
                        try { vehicles[i].EvacuateAll(); count++; } catch { }
                    }
                }
            }
            SetStatus(count + " besetzte Fahrzeuge geleert!");
        }

        private void ToggleSpectateMode()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Spectate-Umschaltung nur als Host!"); return; }
            PlayerController pc = GetLocalPlayerController();
            PlayerControllerSpectate spec = pc != null ? pc.GetPlayerControllerSpectate() : null;
            if (spec == null) { SetStatus("Spectate-Modul nicht bereit!"); return; }
            bool next = !spec.IsSpectating();
            spec.ServerSetSpectating(next);
            SetStatus(next ? "Spectate-Modus AN!" : "Spectate-Modus AUS!");
        }

        private void StepSpectate(bool forward)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Spectate nur als Host!"); return; }
            PlayerController pc = GetLocalPlayerController();
            PlayerControllerSpectate spec = pc != null ? pc.GetPlayerControllerSpectate() : null;
            if (spec == null) return;
            if (!spec.IsSpectating()) spec.ServerSetSpectating(true);
            if (forward) spec.ClientNextSpectator();
            else spec.ClientPreviousSpectator();
        }

        private void TeleportToMapWaypoint(bool allPlayers)
        {
            PlayerController pc = GetLocalPlayerController();
            PlayerControllerWaypoint wp = pc != null ? pc.GetPlayerControllerWaypoint() : null;
            if (wp == null || !wp.IsWaypointCreated())
            {
                SetStatus("Kein aktiver Karten-Marker gefunden (auf Karte setzen)!");
                return;
            }

            try
            {
                FieldInfo fi = typeof(PlayerControllerWaypoint).GetField("waypointIconLocal", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                MinimapIcon icon = fi != null ? fi.GetValue(wp) as MinimapIcon : null;
                if (icon == null) { SetStatus("Waypoint-Icon nicht gefunden!"); return; }

                Vector3 pos = icon.GetIconPosition();
                RaycastHit hit;
                if (Physics.Raycast(new Vector3(pos.x, 550f, pos.z), Vector3.down, out hit, 1100f))
                {
                    pos = hit.point + Vector3.up * 1.6f;
                }
                else
                {
                    pos.y = Math.Max(pos.y, 8f) + 2f;
                }

                if (allPlayers) TeleportAllToPosition(pos, "Karten-Marker");
                else TeleportLocalTo(pos, "Karten-Marker");
            }
            catch (Exception ex)
            {
                SetStatus("Marker-TP Fehler: " + ex.Message);
            }
        }

        private void SaveCustomWaypoint()
        {
            PlayerController pc = GetLocalPlayerController();
            PlayerCharacter ch = pc != null ? pc.GetPlayerCharacter() : null;
            if (ch == null) { SetStatus("Kein Spielercharakter gefunden!"); return; }
            string label = string.IsNullOrWhiteSpace(_customWpName) ? ("Spot " + (_customWaypoints.Count + 1)) : _customWpName.Trim();
            _customWaypoints.Add(new LocationEntry { Title = label, Category = "Eigener Spot", Position = ch.GetPlayerPosition() });
            MarkConfigDirty();
            SetStatus("Wegpunkt gespeichert: " + label);
        }

        private void CompleteCurrentJob()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host / im Einzelspieler moeglich!"); return; }
            int completed = 0;
            if (GameInstance.InstanceExists)
            {
                List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
                for (int i = 0; i < players.Count; i++)
                {
                    PlayerController p = players[i];
                    PlayerControllerEmployment emp = p != null ? p.GetPlayerControllerEmployment() : null;
                    JobMission job = emp != null ? emp.GetActiveJob() : null;
                    if (job != null && !job.IsJobCompleted())
                    {
                        try { job.ServerJobCompleted(); completed++; } catch { }
                    }
                }
            }
            SetStatus(completed > 0 ? "Aktiver Job sofort abgeschlossen!" : "Gerade ist kein aktiver Job gestartet.");
        }

        private int UnlockAllPetsLocal(bool showStatus)
        {
            PlayerController pc = GetLocalPlayerController();
            PlayerControllerUnlocker unlocker = pc != null ? pc.GetPlayerControllerUnlocker() : null;
            if (unlocker == null || !PetManager.InstanceExists)
            {
                if (showStatus) SetStatus("PetManager oder Spieler nicht bereit!");
                return 0;
            }

            PetAssetReference[] pets = PetManager.Instance.GetAllPets();
            int unlocked = 0;
            if (pets != null)
            {
                for (int i = 0; i < pets.Length; i++)
                {
                    PetAssetReference p = pets[i];
                    if (p == null || p.prefab == null) continue;
                    try
                    {
                        if (!unlocker.IsPetUnlocked(p))
                        {
                            unlocker.UnlockPet(p.prefab);
                            unlocked++;
                        }
                    }
                    catch { }
                }
            }
            if (SaveGameManager.InstanceExists) SaveGameManager.Instance.ForceSaveNextFrame();
            if (showStatus) SetStatus(unlocked + " neue Haustiere freigeschaltet!");
            return unlocked;
        }

        private void OnGamePlayerControllerAssigned(PlayerController pc)
        {
            if (pc == null) return;
            if (pc.IsLocal())
            {
                if (_autoApplySavedSelfOnStart) StartCoroutine(ApplySavedSelfOnJoinCoroutine());
                return;
            }
            ShowToast("Spieler beigetreten: " + StripColorTags(SafeGetPlayerName(pc)), "success");
            if (!_autoWelcomePlayers || !IsServerOrSingleplayer()) return;
            StartCoroutine(DelayedAutoWelcomeCoroutine(pc));
        }

        private IEnumerator ApplySavedSelfOnJoinCoroutine()
        {
            yield return new WaitForSeconds(1.0f);
            PlayerController lpc = GetLocalPlayerController();
            if (lpc != null && !string.IsNullOrWhiteSpace(_overheadNameInput) && IsServerOrSingleplayer())
            {
                SetOverheadName(_overheadNameInput);
            }
        }

        private IEnumerator DelayedAutoWelcomeCoroutine(PlayerController pc)
        {
            yield return new WaitForSeconds(2.5f);
            if (pc == null || !_autoWelcomePlayers || !IsServerOrSingleplayer()) yield break;
            string pName = SafeGetPlayerName(pc);
            string tpl = string.IsNullOrWhiteSpace(_autoWelcomeTemplate) ? "Willkommen {player}!" : _autoWelcomeTemplate;
            string msg = tpl.Replace("{player}", StripColorTags(pName));
            SendVanillaBroadcast(msg, false, true);
        }

        private static string GetLiveInviteCode()
        {
            try
            {
                UIMultiplayerMenuCanvas menu = UnityEngine.Object.FindObjectOfType<UIMultiplayerMenuCanvas>();
                if (menu == null) return "";
                FieldInfo codeField = typeof(UIMultiplayerMenuCanvas).GetField("inviteCode", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                object tmpObj = codeField != null ? codeField.GetValue(menu) : null;
                if (tmpObj == null) return "";
                PropertyInfo textProp = tmpObj.GetType().GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
                string val = textProp != null ? textProp.GetValue(tmpObj, null) as string : null;
                return val != null ? val.Trim() : "";
            }
            catch { }
            return "";
        }

        private void CopyInviteCode(string code)
        {
            if (string.IsNullOrEmpty(code) || code == "-")
            {
                SetStatus("Kein aktiver Invite-Code verfuegbar (Multiplayer-Pausemenue oeffnen).");
                return;
            }
            GUIUtility.systemCopyBuffer = code;
            SetStatus("Invite-Code kopiert: " + code);
        }

        private static string GetLivePublicTypeLabel()
        {
            try
            {
                if (!HawkNetworkManager.InstanceExists) return "Offline";
                FieldInfo ptField = typeof(HawkNetworkManager).GetField("publicType", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (ptField == null) return "Online";
                HawkPublicType pt = (HawkPublicType)ptField.GetValue(HawkNetworkManager.DefaultInstance);
                if (pt == HawkPublicType.FriendsOnly) return "Nur Freunde";
                if (pt == HawkPublicType.Private) return "Privat";
                return "Oeffentlich";
            }
            catch { }
            return "Online";
        }

        private void SetLivePublicType(HawkPublicType pt, string label)
        {
            if (!HawkNetworkManager.InstanceExists || !IsServerOrSingleplayer())
            {
                SetStatus("Nur als Host in einer laufenden Lobby moeglich!");
                return;
            }
            HawkNetworkManager.DefaultInstance.SetPublicType(pt);
            SetStatus("Lobby-Sichtbarkeit geaendert: " + label);
        }

        private List<ArtifactEntry> GetFilteredArtifacts()
        {
            List<ArtifactEntry> list = new List<ArtifactEntry>();
            string query = _artSearch != null ? _artSearch.Trim().ToLowerInvariant() : "";
            for (int i = 0; i < AllArtifacts.Length; i++)
            {
                ArtifactEntry entry = AllArtifacts[i];
                if (_artCategory == "Wobbly Island" && entry.IsSpace) continue;
                else if (_artCategory == "Space" && !entry.IsSpace) continue;
                else if (_artCategory != "Alle" && _artCategory != "Wobbly Island" && _artCategory != "Space" && entry.Category != _artCategory) continue;
                if (query.Length > 0 && !entry.Name.ToLowerInvariant().Contains(query) && !entry.Category.ToLowerInvariant().Contains(query)) continue;
                list.Add(entry);
            }
            return list;
        }

        private void SpawnSingleArtifact(ArtifactEntry item)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host / im Einzelspieler moeglich!"); return; }
            PlayerController pc = GetLocalPlayerController();
            PlayerCharacter ch = pc != null ? pc.GetPlayerCharacter() : null;
            if (ch == null) { SetStatus("Kein Spielercharakter gefunden!"); return; }

            Vector3 spawnPos;
            if (_artSpawnAtCrosshair && TryGetCrosshairWorldPoint(180f, out spawnPos))
            {
                spawnPos += Vector3.up * 0.6f;
            }
            else
            {
                Vector3 fwd, right;
                Quaternion yawRot;
                if (!ResolveLocalOrFreecamSpawnPose(pc, 2.5f, 1.1f, true, out spawnPos, out fwd, out right, out yawRot))
                {
                    SetStatus("Spielercharakter nicht gefunden!");
                    return;
                }
            }
            SpawnArtifactAt(item, spawnPos, true);
        }

        private void SpawnArtifactAt(ArtifactEntry item, Vector3 pos, bool updateStatus)
        {
            NetworkPrefab.SpawnNetworkPrefab(
                item.Address,
                delegate(HawkNetworkBehaviour behaviour)
                {
                    if (behaviour == null)
                    {
                        if (updateStatus) SetStatus("Nicht auf dieser Map verfuegbar: " + item.Name);
                    }
                    else
                    {
                        _spawnedArtifacts.Add(behaviour.gameObject);
                        if (updateStatus) SetStatus("Artefakt gespawnt: " + item.Name);
                    }
                },
                pos,
                Quaternion.identity,
                null,
                true,
                true,
                false,
                true
            );
        }

        private void ClearSpawnedArtifacts()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            int removed = 0;
            for (int i = _spawnedArtifacts.Count - 1; i >= 0; i--)
            {
                GameObject go = _spawnedArtifacts[i];
                if (go == null) continue;
                HawkNetworkObject no = go.GetComponent<HawkNetworkObject>();
                if (no != null)
                {
                    try { no.Destroy(); removed++; continue; } catch { }
                }
                UnityEngine.Object.Destroy(go);
                removed++;
            }
            _spawnedArtifacts.Clear();
            SetStatus(removed + " gespawnte Artefakte entfernt!");
        }

        private void StartBatchSpawn(List<ArtifactEntry> items)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host / im Einzelspieler moeglich!"); return; }
            PlayerController pc = GetLocalPlayerController();
            Vector3 origin, fwd, right;
            Quaternion yawRot;
            if (!ResolveLocalOrFreecamSpawnPose(pc, 2.5f, 0.4f, false, out origin, out fwd, out right, out yawRot))
            {
                SetStatus("Kein Spielercharakter gefunden!");
                return;
            }
            StartCoroutine(BatchSpawnCoroutine(new List<ArtifactEntry>(items), origin, fwd));
        }

        private IEnumerator BatchSpawnCoroutine(List<ArtifactEntry> items, Vector3 origin, Vector3 fwd)
        {
            _isBatchSpawning = true;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

            int cols = 6;
            float spacing = 1.6f;
            SetStatus("Spawne " + items.Count + " Artefakte einzeln...");

            for (int i = 0; i < items.Count; i++)
            {
                Vector3 targetPos;
                if (_artCircleBatch)
                {
                    float ringRadius = 3.5f + (i / 14) * 2.2f;
                    int ringCount = Math.Min(14, Math.Max(1, items.Count - (i / 14) * 14));
                    float angle = (i % 14) * (Mathf.PI * 2f / ringCount);
                    targetPos = origin + new Vector3(Mathf.Cos(angle) * ringRadius, 1.8f, Mathf.Sin(angle) * ringRadius);
                }
                else
                {
                    int row = i / cols;
                    int col = i % cols;
                    float xOff = (col - (cols - 1) * 0.5f) * spacing;
                    float zOff = 2.5f + row * spacing;
                    targetPos = origin + fwd * zOff + right * xOff + Vector3.up * 1.6f;
                }
                SpawnArtifactAt(items[i], targetPos, false);
                yield return new WaitForSeconds(0.06f);
            }

            SetStatus(items.Count + " Artefakte einzeln gespawnt!");
            _isBatchSpawning = false;
        }

        private void UnlockCurrentMuseum()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host / im Einzelspieler moeglich!"); return; }
            PlayerController pc = GetLocalPlayerController();
            Transform tr = pc != null ? pc.GetPlayerTransform() : null;
            if (tr == null && pc != null && pc.GetPlayerCharacter() != null) tr = pc.GetPlayerCharacter().transform;
            if (tr == null || !WorldMissionManager.InstanceExists) { SetStatus("Welt/Museum noch nicht bereit!"); return; }

            WorldMissionMuseum museum = WorldMissionManager.Instance.GetFirstActiveMissionByType<WorldMissionMuseum>();
            if (museum == null) { SetStatus("Kein aktives Museum in dieser Welt gefunden!"); return; }

            try
            {
                FieldInfo collectionsField = typeof(WorldMissionMuseum).GetField("collectionDatas", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                FieldInfo museumDataField = typeof(WorldMissionMuseum).GetField("museumData", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                FieldInfo reqGuidsField = typeof(MissionMuseumCollectionData).GetField("requiredArtifactsGUID", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

                MissionMuseumCollectionData[] collections = collectionsField != null ? collectionsField.GetValue(museum) as MissionMuseumCollectionData[] : null;
                MissionMuseumData museumData = museumDataField != null ? museumDataField.GetValue(museum) as MissionMuseumData : null;
                if (collections == null) return;

                int count = 0;
                for (int i = 0; i < collections.Length; i++)
                {
                    MissionMuseumCollectionData col = collections[i];
                    if (col == null) continue;
                    if (reqGuidsField != null)
                    {
                        List<Guid> guids = reqGuidsField.GetValue(col) as List<Guid>;
                        if (guids != null)
                        {
                            for (int g = 0; g < guids.Count; g++)
                            {
                                museum.SetFound(tr, true, guids[g]);
                                count++;
                            }
                        }
                    }
                    if (museumData != null) col.Unlock(museumData);
                }

                SetStatus("Museum freigeschaltet (" + count + " Artefakte)!");
            }
            catch (Exception ex)
            {
                Logger.LogError("Museum Unlock Fehler: " + ex);
                SetStatus("Fehler beim Freischalten.");
            }
        }

        private static string StripColorTags(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            string s = input;
            while (true)
            {
                int start = s.IndexOf("<color=", StringComparison.OrdinalIgnoreCase);
                if (start < 0) break;
                int end = s.IndexOf('>', start);
                if (end < 0) break;
                s = s.Remove(start, end - start + 1);
            }
            return s.Replace("</color>", "").Replace("</COLOR>", "");
        }

        private static string WrapColorString(string input, string hex)
        {
            string plain = StripColorTags(input);
            if (string.IsNullOrWhiteSpace(plain)) return "";
            return "<color=" + hex + ">" + plain + "</color>";
        }

        private static string MakeRainbowString(string input, int startOffset = 0)
        {
            string plain = StripColorTags(input);
            if (string.IsNullOrWhiteSpace(plain)) return "";
            string[] palette = new string[] { "#FF3B30", "#FF9500", "#FFD60A", "#34C759", "#32ADE6", "#007AFF", "#AF52DE", "#FF2D55" };
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            int colorIdx = startOffset;
            for (int i = 0; i < plain.Length; i++)
            {
                char c = plain[i];
                if (c == ' ') sb.Append(' ');
                else
                {
                    int idx = ((colorIdx % palette.Length) + palette.Length) % palette.Length;
                    sb.Append("<color=").Append(palette[idx]).Append('>').Append(c).Append("</color>");
                    colorIdx++;
                }
            }
            return sb.ToString();
        }

        private void WrapLobbyColor(string hex)
        {
            string plain = StripColorTags(_lobbyNameInput);
            if (string.IsNullOrWhiteSpace(plain)) plain = "Talentless Lobby";
            _lobbyNameInput = "<color=" + hex + ">" + plain + "</color>";
        }

        private void MakeRainbowLobbyName()
        {
            string plain = StripColorTags(_lobbyNameInput);
            if (string.IsNullOrWhiteSpace(plain)) plain = "Talentless Lobby";
            _lobbyNameInput = MakeRainbowString(plain);
        }

        public static void Postfix_TZChatSend(string content)
        {
            if (!_mirrorToolzChat || Instance == null) return;
            if (!IsServerOrSingleplayer()) return;
            if (string.IsNullOrWhiteSpace(content)) return;
            if (content.TrimStart().StartsWith("/")) return;
            Instance.SendVanillaBroadcast(content.Trim(), true, false);
        }

        private string FormatBroadcastText(string raw, bool includeSender)
        {
            string msg = string.IsNullOrEmpty(raw) ? "..." : raw.Trim();
            if (!includeSender) return msg;
            PlayerController pc = GetLocalPlayerController();
            string sender = pc != null ? SafeGetPlayerName(pc) : "Host";
            return "<color=#FFD60A>[" + StripColorTags(sender) + "]:</color> " + msg;
        }

        private void SendVanillaBroadcast(string rawMessage, bool includeSender, bool alsoMirrorToToolzChat)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            NotificationManager nm = NotificationManagerInstance.InstanceExists
                ? NotificationManagerInstance.Instance
                : UnityEngine.Object.FindObjectOfType<NotificationManager>();

            if (nm == null) { SetStatus("NotificationManager nicht bereit (erst Welt laden)!"); return; }

            nm.ServerQueuePrompt(FormatBroadcastText(rawMessage, includeSender));
            if (alsoMirrorToToolzChat) ReplyChat("[An ALLE gesendet]: " + StripColorTags(rawMessage));

            _sentChatHistory.Add(DateTime.Now.ToString("HH:mm:ss") + " - " + StripColorTags(rawMessage));
            if (_sentChatHistory.Count > 30) _sentChatHistory.RemoveAt(0);
            SetStatus("Nachricht an ALLE Spieler gesendet!");
        }

        private void SetOverheadName(string newName)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerController pc = GetLocalPlayerController();
            if (pc == null || string.IsNullOrWhiteSpace(newName)) { SetStatus("Bitte Text/Namen eingeben!"); return; }
            if (string.IsNullOrEmpty(_savedOriginalName)) _savedOriginalName = SafeGetPlayerName(pc);
            pc.SetServerPlayerName(newName.Trim());
            SetStatus("Kopf-Name fuer alle geaendert!");
        }

        private void RestoreOverheadName()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerController pc = GetLocalPlayerController();
            if (pc == null) return;
            string restore = !string.IsNullOrEmpty(_savedOriginalName) ? _savedOriginalName : "Host";
            pc.SetServerPlayerName(restore);
            SetStatus("Original-Name wiederhergestellt: " + restore);
        }

        private void ApplyLobbySettings()
        {
            int maxPlayers;
            if (!int.TryParse(_lobbySizeInput.Trim(), out maxPlayers) || maxPlayers < 1 || maxPlayers > 250)
            {
                SetStatus("Ungueltige Spielerzahl (1 bis 250)!");
                return;
            }

            string cleanName = string.IsNullOrWhiteSpace(_lobbyNameInput) ? "%{Player.Name}" : _lobbyNameInput.Trim();
            SaveAndApplyLobbySettings(cleanName, maxPlayers, "Lobby gespeichert: Max " + maxPlayers + " Spieler | Name gesetzt!");
        }

        private void ResetLobbySettings()
        {
            const string defaultName = "%{Player.Name}";
            const int defaultMaxPlayers = 4;

            _lobbyNameInput = defaultName;
            _lobbySizeInput = defaultMaxPlayers.ToString();
            SaveAndApplyLobbySettings(defaultName, defaultMaxPlayers, "Lobby auf Standard zurueckgesetzt (Name: %{Player.Name}, Max 4)!");
        }

        private void SaveAndApplyLobbySettings(string lobbyName, int maxPlayers, string statusMessage)
        {
            _activeLobbyName = lobbyName;
            _activeLobbySize = maxPlayers;

            _cfgLobbyName.Value = lobbyName;
            _cfgLobbySize.Value = maxPlayers;
            Config.Save();

            if (_hasWobblyLobby)
            {
                try
                {
                    if (_wlSetLobbySize != null) _wlSetLobbySize.Invoke(null, new object[] { maxPlayers });
                    if (_wlSetLobbyName != null) _wlSetLobbyName.Invoke(null, new object[] { lobbyName });
                }
                catch { }
            }

            ApplyLiveLobbyChanges(lobbyName, maxPlayers);
            SetStatus(statusMessage);
        }

        private void ApplyLiveLobbyChanges(string lobbyName, int maxPlayers)
        {
            string resolved = ResolveLobbyName(lobbyName);
            int eosPlayers = Math.Max(1, Math.Min(maxPlayers, 64));
            BindingFlags bf = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            // 1. Update active HawkNetworkManager (DefaultInstance)
            try
            {
                if (HawkNetworkManager.InstanceExists)
                {
                    HawkNetworkManager hnm = HawkNetworkManager.DefaultInstance;
                    if (hnm.IsServer())
                    {
                        bool isEosMgr = hnm.GetType().Name.Contains("EOS");
                        int hnmLimit = isEosMgr ? eosPlayers : maxPlayers;

                        hnm.SetServerName(resolved);
                        hnm.SetServerData("playermaxcount", hnmLimit.ToString());

                        // serverInformation is a ValueType struct (HawkServerInformationMessage) -> box, mutate, write back
                        FieldInfo siFi = typeof(HawkNetworkManager).GetField("serverInformation", bf);
                        if (siFi != null)
                        {
                            object boxedInfo = siFi.GetValue(hnm);
                            if (boxedInfo != null)
                            {
                                FieldInfo maxFi = boxedInfo.GetType().GetField("maxPlayers", bf);
                                if (maxFi != null)
                                {
                                    maxFi.SetValue(boxedInfo, hnmLimit);
                                    siFi.SetValue(hnm, boxedInfo);
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            // 2. Update live SteamP2PNetworkManager & EOSNetworkManager & EOSSessionManager
            try
            {
                Type steamType = null;
                Type eosNetType = null;
                Type eosSessType = null;
                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (steamType == null) steamType = asm.GetType("SteamP2PNetworkManager");
                    if (eosNetType == null) eosNetType = asm.GetType("HawkNetworking.EOSNetworkManager");
                    if (eosSessType == null) eosSessType = asm.GetType("EOSSessionManager");
                }

                if (steamType != null)
                {
                    PropertyInfo spi = steamType.GetProperty("SteamInstance", BindingFlags.Public | BindingFlags.Static);
                    object steamInst = spi != null ? spi.GetValue(null, null) : null;
                    if (steamInst != null)
                    {
                        FieldInfo mpFi = steamType.GetField("maxPlayers", bf);
                        if (mpFi != null) mpFi.SetValue(steamInst, maxPlayers);

                        FieldInfo lobbyFi = steamType.GetField("lobby", bf);
                        object boxedLobby = lobbyFi != null ? lobbyFi.GetValue(steamInst) : null;
                        if (boxedLobby != null)
                        {
                            Type lobType = boxedLobby.GetType();
                            PropertyInfo maxMemProp = lobType.GetProperty("MaxMembers", BindingFlags.Public | BindingFlags.Instance);
                            if (maxMemProp != null && maxMemProp.CanWrite)
                            {
                                maxMemProp.SetValue(boxedLobby, maxPlayers, null);
                            }
                            MethodInfo setDataMi = lobType.GetMethod("SetData", new Type[] { typeof(string), typeof(string) });
                            if (setDataMi != null)
                            {
                                setDataMi.Invoke(boxedLobby, new object[] { "lobbyname", resolved });
                                setDataMi.Invoke(boxedLobby, new object[] { "playermaxcount", maxPlayers.ToString() });
                            }
                        }
                    }
                }

                if (eosNetType != null)
                {
                    PropertyInfo epi = eosNetType.GetProperty("EOSInstance", BindingFlags.Public | BindingFlags.Static);
                    object eosInst = epi != null ? epi.GetValue(null, null) : null;
                    if (eosInst != null)
                    {
                        FieldInfo empFi = eosNetType.GetField("maxPlayers", bf);
                        if (empFi != null) empFi.SetValue(eosInst, (uint)eosPlayers);

                        MethodInfo sdnMi = eosInst.GetType().GetMethod("SetServerName", new Type[] { typeof(string) });
                        if (sdnMi != null) sdnMi.Invoke(eosInst, new object[] { resolved });

                        MethodInfo sdMi = eosNetType.GetMethod("SetServerData", new Type[] { typeof(string), typeof(string) });
                        if (sdMi != null) sdMi.Invoke(eosInst, new object[] { "playermaxcount", eosPlayers.ToString() });
                    }
                }

                if (eosSessType != null)
                {
                    MethodInfo getModMi = eosSessType.GetMethod("GetSesssionModification", bf);
                    object sessMod = getModMi != null ? getModMi.Invoke(null, null) : null;
                    if (sessMod != null)
                    {
                        Type optsType = sessMod.GetType().Assembly.GetType("Epic.OnlineServices.Sessions.SessionModificationSetMaxPlayersOptions");
                        if (optsType != null)
                        {
                            object opts = Activator.CreateInstance(optsType);
                            PropertyInfo maxProp = optsType.GetProperty("MaxPlayers", BindingFlags.Public | BindingFlags.Instance);
                            if (maxProp != null) maxProp.SetValue(opts, (uint)eosPlayers, null);
                            MethodInfo setMaxMi = sessMod.GetType().GetMethod("SetMaxPlayers", new Type[] { optsType.MakeByRefType() });
                            if (setMaxMi != null) setMaxMi.Invoke(sessMod, new object[] { opts });
                        }

                        MethodInfo addAttrMi = null;
                        foreach (MethodInfo m in eosSessType.GetMethods(bf))
                        {
                            if (m.Name == "AddAttribute" && m.GetParameters().Length == 3) { addAttrMi = m; break; }
                        }
                        if (addAttrMi != null)
                        {
                            Type attrValType = addAttrMi.GetParameters()[2].ParameterType;
                            MethodInfo opImp = attrValType.GetMethod("op_Implicit", new Type[] { typeof(string) });
                            if (opImp != null)
                            {
                                object attrVal = opImp.Invoke(null, new object[] { resolved });
                                addAttrMi.Invoke(null, new object[] { sessMod, "SERVER_NAME", attrVal });
                            }
                        }

                        MethodInfo updMi = eosSessType.GetMethod("UpdateSession", bf, null, new Type[] { sessMod.GetType() }, null);
                        if (updMi != null) updMi.Invoke(null, new object[] { sessMod });
                    }
                }
            }
            catch { }
        }

        // ======================== VEHICLE CATALOG, 3D THUMBNAILS & SPAWNER ========================

        private static string GetVehicleThumbDir()
        {
            return Path.Combine(Paths.CachePath, "TalentlessMenu", "thumbs");
        }

        private static string GetToolzThumbDir()
        {
            return Path.Combine(Paths.CachePath, "tdToolz", "thumbs");
        }

        private static string CleanVehicleName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "Fahrzeug";
            string s = Path.GetFileNameWithoutExtension(raw);
            string[] prefixes = new string[] { "PlayerVehicle_", "Vehicle_", "Prefab_", "Prop_" };
            for (int i = 0; i < prefixes.Length; i++)
            {
                if (s.StartsWith(prefixes[i], StringComparison.OrdinalIgnoreCase)) s = s.Substring(prefixes[i].Length);
            }
            s = s.Replace('_', ' ').Replace('-', ' ').Trim();
            while (s.Contains("  ")) s = s.Replace("  ", " ");
            return string.IsNullOrEmpty(s) ? "Fahrzeug" : s;
        }

        private static string ClassifyVehicleCategory(string rawPath, string name)
        {
            string combined = ((rawPath ?? "") + " " + (name ?? "")).ToLowerInvariant();
            if (combined.Contains("space") || combined.Contains("moon") || combined.Contains("lunar") || combined.Contains("mars") || combined.Contains("rover") || combined.Contains("astro") || combined.Contains("shuttle"))
                return "Space";
            if (combined.Contains("heli") || combined.Contains("plane") || combined.Contains("jet") || combined.Contains("ufo") || combined.Contains("blimp") || combined.Contains("chopper") || combined.Contains("glider") || combined.Contains("air"))
                return "Flug & UFO";
            if (combined.Contains("boat") || combined.Contains("ship") || combined.Contains("yacht") || combined.Contains("jetski") || combined.Contains("sub") || combined.Contains("canoe") || combined.Contains("dinghy") || combined.Contains("raft") || combined.Contains("sea") || combined.Contains("hover"))
                return "Boote & Wasser";
            if (combined.Contains("tank") || combined.Contains("police") || combined.Contains("fire") || combined.Contains("ambulance") || combined.Contains("garbage") || combined.Contains("excavator") || combined.Contains("crane") || combined.Contains("forklift") || combined.Contains("tractor") || combined.Contains("bus") || combined.Contains("icecream") || combined.Contains("lawn") || combined.Contains("rocket"))
                return "Spezial & Jobs";
            return "Autos & Bikes";
        }

        private static bool CanLocateAddressableType(object keyOrRef, Type expectedType)
        {
            if (keyOrRef == null || expectedType == null) return false;
            AssetReference ar = keyOrRef as AssetReference;
            object lookupKey = ar != null ? (!string.IsNullOrEmpty(ar.AssetGUID) ? (object)ar.AssetGUID : ar.RuntimeKey) : keyOrRef;
            if (lookupKey == null) return false;
            try
            {
                foreach (IResourceLocator loc in Addressables.ResourceLocators)
                {
                    if (loc == null) continue;
                    IList<IResourceLocation> locs;
                    if (loc.Locate(lookupKey, expectedType, out locs) && locs != null && locs.Count > 0)
                    {
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static string ResolveAddressablePath(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return null;
            try
            {
                foreach (IResourceLocator loc in Addressables.ResourceLocators)
                {
                    if (loc == null) continue;
                    IList<IResourceLocation> locations;
                    if (loc.Locate(guid, typeof(GameObject), out locations) && locations != null && locations.Count > 0)
                    {
                        if (!string.IsNullOrEmpty(locations[0].PrimaryKey)) return locations[0].PrimaryKey;
                    }
                }
            }
            catch { }
            return null;
        }

        private void BuildVehicleCatalog()
        {
            _vehicleCatalog.Clear();
            Dictionary<string, VehicleEntry> byGuid = new Dictionary<string, VehicleEntry>(StringComparer.OrdinalIgnoreCase);

            // 1. Collect all registered vehicles from VehicleManager
            if (VehicleManager.InstanceExists)
            {
                try
                {
                    FieldInfo field = typeof(VehicleManager).GetField("allVehiclesAssetReferences", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    List<AllVehiclesAssetReferences> lists = field != null ? field.GetValue(VehicleManager.Instance) as List<AllVehiclesAssetReferences> : null;
                    if (lists != null)
                    {
                        for (int i = 0; i < lists.Count; i++)
                        {
                            if (lists[i] == null) continue;
                            VehicleAssetReference[] refs = lists[i].GetAllVehicleReferences();
                            if (refs == null) continue;
                            for (int j = 0; j < refs.Length; j++)
                            {
                                VehicleAssetReference vr = refs[j];
                                if (vr == null || vr.prefab == null) continue;
                                string guid = vr.prefab.AssetGUID;
                                if (string.IsNullOrEmpty(guid)) guid = vr.guidStr;
                                if (string.IsNullOrEmpty(guid) || byGuid.ContainsKey(guid)) continue;
                                if (!CanLocateAddressableType(vr.prefab, typeof(GameObject))) continue;

                                string rawPath = ResolveAddressablePath(guid) ?? guid;
                                string name = CleanVehicleName(rawPath);
                                VehicleEntry e = new VehicleEntry();
                                e.GuidKey = guid;
                                e.PrefabRef = vr.prefab;
                                e.RawPath = rawPath;
                                e.Name = name;
                                e.Category = ClassifyVehicleCategory(rawPath, name);
                                byGuid[guid] = e;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogWarning("BuildVehicleCatalog VehicleManager Fehler: " + ex.Message);
                }
            }

            // 2. Enrich names & sprites from RewardVehicleData
            if (RewardManagerDatabase.Instance != null)
            {
                try
                {
                    FieldInfo mapField = typeof(RewardManagerDatabase).GetField("registeredRewardsHashMap", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    Dictionary<Guid, RewardData> dict = mapField != null ? mapField.GetValue(RewardManagerDatabase.Instance) as Dictionary<Guid, RewardData> : null;
                    FieldInfo sprField = typeof(RewardVehicleData).GetField("unlockSprite", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    FieldInfo prefField = typeof(RewardVehicleData).GetField("vehiclePrefab", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    FieldInfo txtField = typeof(RewardVehicleData).GetField("textLocalized", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

                    if (dict != null)
                    {
                        foreach (KeyValuePair<Guid, RewardData> kv in dict)
                        {
                            RewardVehicleData rvd = kv.Value as RewardVehicleData;
                            if (rvd == null) continue;
                            AssetReference ar = prefField != null ? prefField.GetValue(rvd) as AssetReference : null;
                            if (ar == null || string.IsNullOrEmpty(ar.AssetGUID)) continue;
                            if (!CanLocateAddressableType(ar, typeof(GameObject))) continue;

                            VehicleEntry e;
                            if (!byGuid.TryGetValue(ar.AssetGUID, out e))
                            {
                                string rawPath = ResolveAddressablePath(ar.AssetGUID) ?? ar.AssetGUID;
                                e = new VehicleEntry();
                                e.GuidKey = ar.AssetGUID;
                                e.PrefabRef = ar;
                                e.RawPath = rawPath;
                                e.Name = CleanVehicleName(rawPath);
                                e.Category = ClassifyVehicleCategory(rawPath, e.Name);
                                byGuid[ar.AssetGUID] = e;
                            }

                            if (sprField != null && e.SpriteIcon == null)
                            {
                                e.SpriteIcon = sprField.GetValue(rvd) as Sprite;
                            }

                            if (txtField != null)
                            {
                                try
                                {
                                    UnityEngine.Localization.LocalizedString ls = txtField.GetValue(rvd) as UnityEngine.Localization.LocalizedString;
                                    if (ls != null && !ls.IsEmpty)
                                    {
                                        string loc = ls.GetLocalizedString();
                                        if (!string.IsNullOrWhiteSpace(loc)) e.Name = loc.Trim();
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                }
                catch { }
            }

            // 3. Enrich with ALL Vehicle_* & Arcade_Vehicle_* prefabs discovered from Addressables / Game Files
            EnsureCatalogScanned();
            for (int i = 0; i < _catalogVehicleKeys.Count; i++)
            {
                string key = _catalogVehicleKeys[i];
                if (string.IsNullOrEmpty(key)) continue;
                string guid = ResolveAddressableGuidFromKey(key, typeof(GameObject));
                if (string.IsNullOrEmpty(guid) || byGuid.ContainsKey(guid)) continue;
                if (!CanLocateAddressableType(guid, typeof(GameObject))) continue;

                string name = CleanVehicleName(key);
                VehicleEntry e = new VehicleEntry();
                e.GuidKey = guid;
                e.PrefabRef = new AssetReference(guid);
                e.RawPath = key;
                e.Name = name;
                e.Category = ClassifyVehicleCategory(key, name);
                byGuid[guid] = e;
            }

            foreach (KeyValuePair<string, VehicleEntry> kv in byGuid)
            {
                Texture2D cached;
                if (_vehThumbCache.TryGetValue(kv.Key, out cached))
                {
                    kv.Value.ThumbTex = cached;
                }
                _vehicleCatalog.Add(kv.Value);
            }

            _vehicleCatalog.Sort(delegate(VehicleEntry a, VehicleEntry b)
            {
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });

            _vehicleCatalogBuilt = _vehicleCatalog.Count > 0;
        }

        private List<VehicleEntry> GetFilteredVehicles()
        {
            List<VehicleEntry> list = new List<VehicleEntry>();
            string q = _vehSearch != null ? _vehSearch.Trim().ToLowerInvariant() : "";
            for (int i = 0; i < _vehicleCatalog.Count; i++)
            {
                VehicleEntry e = _vehicleCatalog[i];
                if (_vehCategory == "* Favoriten")
                {
                    if (string.IsNullOrEmpty(e.GuidKey) || !_favoriteVehicleGuids.Contains(e.GuidKey)) continue;
                }
                else if (_vehCategory != "Alle" && e.Category != _vehCategory)
                {
                    continue;
                }
                if (q.Length > 0)
                {
                    bool hit = (e.Name != null && e.Name.ToLowerInvariant().Contains(q))
                        || (e.RawPath != null && e.RawPath.ToLowerInvariant().Contains(q))
                        || (e.Category != null && e.Category.ToLowerInvariant().Contains(q));
                    if (!hit) continue;
                }
                list.Add(e);
            }
            return list;
        }

        private void RequestVehicleThumbnail(VehicleEntry entry)
        {
            if (entry == null || entry.ThumbQueued || entry.ThumbTex != null || entry.ThumbFailed) return;

            Texture2D existing;
            if (_vehThumbCache.TryGetValue(entry.GuidKey, out existing))
            {
                entry.ThumbTex = existing;
                return;
            }

            if (TryLoadCachedThumbnailFromDisk(entry.GuidKey, out existing))
            {
                _vehThumbCache[entry.GuidKey] = existing;
                entry.ThumbTex = existing;
                return;
            }

            entry.ThumbQueued = true;
            _vehThumbQueue.Enqueue(entry);
            if (!_isPumpingThumbs) StartCoroutine(PumpVehicleThumbnailsCoroutine());
        }

        private void QueueAllVehicleThumbnails()
        {
            int queued = 0;
            for (int i = 0; i < _vehicleCatalog.Count; i++)
            {
                VehicleEntry e = _vehicleCatalog[i];
                if (e.ThumbTex == null && !e.ThumbQueued && !e.ThumbFailed)
                {
                    RequestVehicleThumbnail(e);
                    queued++;
                }
            }
            SetStatus(queued > 0 ? ("Rendere " + queued + " Fahrzeug-Vorschaubilder...") : "Alle Fahrzeugbilder bereits geladen!");
        }

        private bool TryLoadCachedThumbnailFromDisk(string guid, out Texture2D tex)
        {
            tex = null;
            if (string.IsNullOrEmpty(guid)) return false;

            string[] paths = new string[]
            {
                Path.Combine(GetVehicleThumbDir(), guid + ".png"),
                Path.Combine(GetToolzThumbDir(), guid + ".png")
            };

            for (int i = 0; i < paths.Length; i++)
            {
                try
                {
                    if (File.Exists(paths[i]))
                    {
                        byte[] bytes = File.ReadAllBytes(paths[i]);
                        Texture2D loaded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        loaded.hideFlags = HideFlags.HideAndDontSave;
                        if (ImageConversion.LoadImage(loaded, bytes))
                        {
                            tex = loaded;
                            return true;
                        }
                        UnityEngine.Object.Destroy(loaded);
                    }
                }
                catch { }
            }
            return false;
        }

        private IEnumerator PumpVehicleThumbnailsCoroutine()
        {
            _isPumpingThumbs = true;
            try
            {
                while (_vehThumbQueue.Count > 0)
                {
                    VehicleEntry entry = _vehThumbQueue.Dequeue();
                    if (entry == null || entry.PrefabRef == null) continue;

                    Texture2D cached;
                    if (_vehThumbCache.TryGetValue(entry.GuidKey, out cached))
                    {
                        entry.ThumbTex = cached;
                        entry.ThumbQueued = false;
                        continue;
                    }

                    if (!CanLocateAddressableType(entry.PrefabRef, typeof(GameObject)))
                    {
                        entry.ThumbFailed = true;
                        entry.ThumbQueued = false;
                        continue;
                    }

                    AsyncOperationHandle<GameObject> handle = Addressables.LoadAssetAsync<GameObject>(entry.PrefabRef);
                    while (!handle.IsDone) yield return null;

                    if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result != null)
                    {
                        Texture2D rendered = RenderVehicleThumbnail(handle.Result, entry.GuidKey);
                        if (rendered != null)
                        {
                            _vehThumbCache[entry.GuidKey] = rendered;
                            entry.ThumbTex = rendered;
                        }
                        else
                        {
                            entry.ThumbFailed = true;
                        }
                    }
                    else
                    {
                        entry.ThumbFailed = true;
                    }

                    try { Addressables.Release(handle); } catch { }
                    entry.ThumbQueued = false;
                    yield return null;
                }
            }
            finally
            {
                _isPumpingThumbs = false;
            }
        }

        private static Texture2D RenderVehicleThumbnail(GameObject prefab, string guid)
        {
            GameObject stageRoot = null;
            GameObject clone = null;
            RenderTexture rt = null;
            RenderTexture prevRt = RenderTexture.active;

            try
            {
                int thumbLayer = 31;
                for (int i = 31; i >= 8; i--)
                {
                    if (string.IsNullOrEmpty(LayerMask.LayerToName(i))) { thumbLayer = i; break; }
                }

                Vector3 stagePos = new Vector3(0f, -2500f, 0f);
                stageRoot = new GameObject("TM_ThumbStage");
                stageRoot.transform.position = stagePos;

                clone = UnityEngine.Object.Instantiate(prefab, stagePos, Quaternion.identity);
                clone.SetActive(true);

                MonoBehaviour[] behaviours = clone.GetComponentsInChildren<MonoBehaviour>(true);
                for (int i = 0; i < behaviours.Length; i++)
                {
                    if (behaviours[i] != null) behaviours[i].enabled = false;
                }
                AudioSource[] audios = clone.GetComponentsInChildren<AudioSource>(true);
                for (int i = 0; i < audios.Length; i++)
                {
                    if (audios[i] != null) audios[i].enabled = false;
                }
                Rigidbody[] bodies = clone.GetComponentsInChildren<Rigidbody>(true);
                for (int i = 0; i < bodies.Length; i++)
                {
                    if (bodies[i] != null) bodies[i].isKinematic = true;
                }
                Collider[] cols = clone.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] != null) cols[i].enabled = false;
                }

                Renderer[] renderers = clone.GetComponentsInChildren<Renderer>(true);
                Bounds b = new Bounds(stagePos, Vector3.zero);
                bool hasBounds = false;
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null || !r.enabled) continue;
                    if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                    r.gameObject.layer = thumbLayer;
                    if (!hasBounds) { b = r.bounds; hasBounds = true; }
                    else b.Encapsulate(r.bounds);
                }

                if (!hasBounds) return null;

                Transform[] allTr = clone.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < allTr.Length; i++)
                {
                    if (allTr[i] != null) allTr[i].gameObject.layer = thumbLayer;
                }

                GameObject camGo = new GameObject("TM_ThumbCam");
                camGo.transform.SetParent(stageRoot.transform, false);
                Camera cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.14f, 0.17f, 0.24f, 1f);
                cam.cullingMask = (1 << thumbLayer);
                cam.fieldOfView = 32f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 250f;
                cam.allowHDR = false;

                float radius = Mathf.Max(b.extents.magnitude, 0.5f);
                float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.88f;
                Vector3 dir = new Vector3(0.75f, 0.42f, -0.75f).normalized;
                camGo.transform.position = b.center + dir * dist;
                camGo.transform.LookAt(b.center);

                GameObject lightGo = new GameObject("TM_ThumbLight");
                lightGo.transform.SetParent(stageRoot.transform, false);
                Light l = lightGo.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.35f;
                l.color = Color.white;
                l.cullingMask = (1 << thumbLayer);
                lightGo.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

                const int size = 160;
                rt = RenderTexture.GetTemporary(size, size, 16, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                RenderTexture.active = rt;
                cam.Render();

                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.hideFlags = HideFlags.HideAndDontSave;
                tex.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
                tex.Apply();

                try
                {
                    string dirPath = GetVehicleThumbDir();
                    Directory.CreateDirectory(dirPath);
                    File.WriteAllBytes(Path.Combine(dirPath, guid + ".png"), ImageConversion.EncodeToPNG(tex));
                }
                catch { }

                return tex;
            }
            catch
            {
                return null;
            }
            finally
            {
                RenderTexture.active = prevRt;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (clone != null) UnityEngine.Object.Destroy(clone);
                if (stageRoot != null) UnityEngine.Object.Destroy(stageRoot);
            }
        }

        private void SpawnVehicleFromCatalog(VehicleEntry entry, int indexOffset = 0)
        {
            if (entry == null || entry.PrefabRef == null) return;
            if (!GameInstance.InstanceExists || !HawkNetworkManager.InstanceExists) { SetStatus("Bitte erst eine Welt laden!"); return; }
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host / im Einzelspieler moeglich!"); return; }

            PlayerController pc = GetLocalPlayerController();
            Vector3 basePos, fwd, right;
            Quaternion rot;
            if (!ResolveLocalOrFreecamSpawnPose(pc, 5.0f + indexOffset * 2.2f, 1.2f, true, out basePos, out fwd, out right, out rot, true))
            {
                SetStatus("Spielercharakter nicht gefunden!");
                return;
            }

            float sideOffset = (indexOffset > 0) ? ((indexOffset - 1f) * 4.5f) : 0f;
            Vector3 spawnPos = basePos + right * sideOffset;

            SetStatus("Spawne " + entry.Name + "...");
            NetworkPrefab.SpawnNetworkPrefab(
                entry.PrefabRef,
                delegate(HawkNetworkBehaviour behaviour)
                {
                    if (behaviour == null)
                    {
                        SetStatus("Spawnen fehlgeschlagen: " + entry.Name);
                        return;
                    }

                    GameObject go = behaviour.gameObject;
                    _spawnedVehicles.Add(go);

                    PlayerVehicle pv = go.GetComponentInChildren<PlayerVehicle>(true);
                    if (pv != null)
                    {
                        try
                        {
                            pv.SetIsOptimized(false);
                            pv.SetInteractable(true);
                            pv.SetVehicleEnabled(true, true, true);
                        }
                        catch { }

                        PlayerVehicleMovement pvm = pv.GetVehicleMovementBase();
                        if (pvm != null && pvm.IsLockedMovement())
                        {
                            try
                            {
                                FieldInfo lockField = typeof(PlayerVehicleMovement).GetField("lockMovementHandles", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                                IList handles = lockField != null ? lockField.GetValue(pvm) as IList : null;
                                if (handles != null && handles.Count > 0)
                                {
                                    object[] copy = new object[handles.Count];
                                    handles.CopyTo(copy, 0);
                                    for (int i = 0; i < copy.Length; i++) pvm.ServerSetLockMovement(copy[i], false);
                                }
                            }
                            catch { }
                        }
                    }

                    SetStatus("Fahrzeug gespawnt: " + entry.Name);
                },
                spawnPos,
                rot,
                null,
                true,
                true,
                false,
                true
            );
        }

        private void ClearSpawnedVehicles()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            int removed = 0;
            for (int i = _spawnedVehicles.Count - 1; i >= 0; i--)
            {
                GameObject go = _spawnedVehicles[i];
                if (go == null) continue;
                PlayerVehicle pv = go.GetComponentInChildren<PlayerVehicle>(true);
                if (pv != null)
                {
                    try { pv.DestroyGameObject(); removed++; continue; } catch { }
                }
                UnityEngine.Object.Destroy(go);
                removed++;
            }
            _spawnedVehicles.Clear();
            _hybridPairs.Clear();
            _rainbowVehicles.Clear();
            SetStatus(removed + " gespawnte Fahrzeuge entfernt!");
        }

        // ======================== FREECAM SPAWNER MENU (NPCs, PETS, PROPS WITH IMAGES) ========================

        private static bool IsFreecamSpawnerSearchFocused()
        {
            return string.Equals(GUI.GetNameOfFocusedControl(), "FC_SpawnerSearch", StringComparison.Ordinal);
        }

        private void ToggleFreecamSpawner(bool open, string source)
        {
            if (!_freecamMode)
            {
                _freecamSpawnerOpen = false;
                return;
            }
            if (_lastFreecamSpawnerToggleFrame == Time.frameCount || (Time.unscaledTime - _lastFreecamSpawnerToggleTime) < 0.08f) return;
            _lastFreecamSpawnerToggleFrame = Time.frameCount;
            _lastFreecamSpawnerToggleTime = Time.unscaledTime;

            _freecamSpawnerOpen = open;
            if (_freecamSpawnerOpen)
            {
                if (!_freecamCatalogBuilt) BuildFreecamSpawnCatalog();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                GUIUtility.keyboardControl = 0;
                if (!_menuVisible && GameInstance.InstanceExists)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }

        private static void DrawPreviewTextureBox(Rect inner, Texture2D thumbTex, Sprite spr, bool thumbFailed, string customTextFallback)
        {
            if (thumbTex != null)
            {
                GUI.DrawTexture(inner, thumbTex, ScaleMode.ScaleToFit, true);
            }
            else if (spr != null && spr.texture != null && (!spr.packed || spr.packingMode == SpritePackingMode.Rectangle))
            {
                Texture2D st = spr.texture;
                Rect tr = spr.textureRect;
                Rect uv = new Rect(tr.x / st.width, tr.y / st.height, tr.width / st.width, tr.height / st.height);
                GUI.DrawTextureWithTexCoords(inner, st, uv, true);
            }
            else if (!string.IsNullOrEmpty(customTextFallback))
            {
                GUI.Label(inner, customTextFallback, Instance != null && Instance._goldBtnStyle != null ? Instance._headerStyle : GUI.skin.label);
            }
            else if (Instance != null)
            {
                GUI.Label(inner, thumbFailed ? "[Kein Bild]" : "[Lade Bild...]", Instance._mutedLabelStyle);
            }
        }

        private static Texture2D CopyTextureToPersistentThumb(Texture2D src, string cacheId)
        {
            if (src == null) return null;
            const int size = 160;
            RenderTexture rt = null;
            RenderTexture prev = RenderTexture.active;
            try
            {
                rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;

                Texture2D copy = new Texture2D(size, size, TextureFormat.RGBA32, false);
                copy.hideFlags = HideFlags.HideAndDontSave;
                copy.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
                copy.Apply();

                try
                {
                    if (!string.IsNullOrEmpty(cacheId))
                    {
                        string dirPath = GetVehicleThumbDir();
                        Directory.CreateDirectory(dirPath);
                        File.WriteAllBytes(Path.Combine(dirPath, cacheId + ".png"), ImageConversion.EncodeToPNG(copy));
                    }
                }
                catch { }
                return copy;
            }
            catch
            {
                return null;
            }
            finally
            {
                RenderTexture.active = prev;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
            }
        }

        private static string MapSandboxCategory(string rawCat, string rawName)
        {
            string c = ((rawCat ?? "") + " " + (rawName ?? "")).ToLowerInvariant();
            if (c.Contains("explosiv") || c.Contains("tnt") || c.Contains("cannon") || c.Contains("bomb") || c.Contains("sport") || c.Contains("toy") || c.Contains("trampolin") || c.Contains("ball") || c.Contains("balloon") || c.Contains("piano"))
                return "Explosives & Fun";
            if (c.Contains("food") || c.Contains("fish") || c.Contains("essen") || c.Contains("pizza") || c.Contains("burger") || c.Contains("worm"))
                return "Essen & Fische";
            if (c.Contains("furniture") || c.Contains("household") || c.Contains("tv") || c.Contains("chair") || c.Contains("table") || c.Contains("bed") || c.Contains("lamp") || c.Contains("sofa") || c.Contains("toilet"))
                return "Moebel & Deko";
            return "Bauen & Tools";
        }

        private void AddFreecamItemIfUnique(HashSet<string> seenIds, FreecamSpawnItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.Id) || !seenIds.Add(item.Id)) return;
            Texture2D cached;
            if (_vehThumbCache.TryGetValue(item.Id, out cached)) item.ThumbTex = cached;
            _freecamCatalog.Add(item);
        }

        private void BuildFreecamSpawnCatalog()
        {
            _freecamCatalog.Clear();
            HashSet<string> seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Live NPCs
            AddFreecamItemIfUnique(seenIds, new FreecamSpawnItem { Id = "npc_wobbly_std", Name = "NPC Wobbly", Category = "NPCs & Pets", SubTag = "NPC", AddressKey = "d1ff676207d1d3a408836ba8b4ca3b5c", PrefabRef = new AssetReference("d1ff676207d1d3a408836ba8b4ca3b5c") });
            AddFreecamItemIfUnique(seenIds, new FreecamSpawnItem { Id = "npc_wobbly_rnd", Name = "NPC Wobbly (Zufall-Outfit)", Category = "NPCs & Pets", SubTag = "NPC+Outfit", AddressKey = "d1ff676207d1d3a408836ba8b4ca3b5c", PrefabRef = new AssetReference("d1ff676207d1d3a408836ba8b4ca3b5c"), RandomizeNpcOutfit = true });
            AddFreecamItemIfUnique(seenIds, new FreecamSpawnItem { Id = "npc_dialog_base", Name = "NPC Basis", Category = "NPCs & Pets", SubTag = "NPC", AddressKey = "8b3dfe4d98b09cd488319f23e6433623", PrefabRef = new AssetReference("8b3dfe4d98b09cd488319f23e6433623") });

            // 2. Pets from PetManager + RewardPetData sprites
            Dictionary<string, Sprite> petSprites = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
            if (RewardManagerDatabase.Instance != null)
            {
                try
                {
                    FieldInfo mapField = typeof(RewardManagerDatabase).GetField("registeredRewardsHashMap", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    Dictionary<Guid, RewardData> dict = mapField != null ? mapField.GetValue(RewardManagerDatabase.Instance) as Dictionary<Guid, RewardData> : null;
                    FieldInfo pRefField = typeof(RewardPetData).GetField("petPrefab", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    FieldInfo sprField = typeof(RewardPetData).GetField("unlockSprite", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    if (dict != null)
                    {
                        foreach (KeyValuePair<Guid, RewardData> kv in dict)
                        {
                            RewardPetData rpd = kv.Value as RewardPetData;
                            if (rpd == null) continue;
                            AssetReference par = pRefField != null ? pRefField.GetValue(rpd) as AssetReference : null;
                            Sprite sp = sprField != null ? sprField.GetValue(rpd) as Sprite : null;
                            if (par != null && !string.IsNullOrEmpty(par.AssetGUID) && sp != null && !petSprites.ContainsKey(par.AssetGUID))
                            {
                                petSprites[par.AssetGUID] = sp;
                            }
                        }
                    }
                }
                catch { }
            }

            if (PetManager.InstanceExists)
            {
                try
                {
                    PetAssetReference[] pets = PetManager.Instance.GetAllPets();
                    if (pets != null)
                    {
                        for (int i = 0; i < pets.Length; i++)
                        {
                            PetAssetReference pr = pets[i];
                            if (pr == null || pr.prefab == null) continue;
                            string guid = pr.prefab.AssetGUID;
                            if (string.IsNullOrEmpty(guid))
                            {
                                Guid pg = pr.GetGuid();
                                if (pg != Guid.Empty) guid = pg.ToString("N");
                            }
                            if (string.IsNullOrEmpty(guid)) continue;
                            string pName = pr.GetPetName();
                            if (string.IsNullOrEmpty(pName)) pName = CleanVehicleName(ResolveAddressablePath(guid) ?? guid);
                            Sprite petSpr;
                            petSprites.TryGetValue(guid, out petSpr);
                            AddFreecamItemIfUnique(seenIds, new FreecamSpawnItem
                            {
                                Id = "pet_" + guid,
                                Name = pName,
                                Category = "NPCs & Pets",
                                SubTag = "Pet / Tier",
                                AddressKey = guid,
                                PrefabRef = pr.prefab,
                                SpriteIcon = petSpr,
                                IsPet = true
                            });
                        }
                    }
                }
                catch { }
            }

            // 3. Curated Instant Fun Props (always ready even before Sandbox catalog load completes)
            AddFreecamItemIfUnique(seenIds, new FreecamSpawnItem { Id = "prop_b139dbb4506d867479208873ed8defbe", Name = "Fass Rot (Barrel Red)", Category = "Explosives & Fun", SubTag = "Prop", AddressKey = "b139dbb4506d867479208873ed8defbe", PrefabRef = new AssetReference("b139dbb4506d867479208873ed8defbe") });
            AddFreecamItemIfUnique(seenIds, new FreecamSpawnItem { Id = "prop_3b615fd4165a5aa449599a693120c0b5", Name = "Fass Blau (Barrel Blue)", Category = "Explosives & Fun", SubTag = "Prop", AddressKey = "3b615fd4165a5aa449599a693120c0b5", PrefabRef = new AssetReference("3b615fd4165a5aa449599a693120c0b5") });
            AddFreecamItemIfUnique(seenIds, new FreecamSpawnItem { Id = "prop_33daaaf31885a4d4eafd24acf72409d0", Name = "Basketball", Category = "Explosives & Fun", SubTag = "Sport", AddressKey = "33daaaf31885a4d4eafd24acf72409d0", PrefabRef = new AssetReference("33daaaf31885a4d4eafd24acf72409d0") });
            AddFreecamItemIfUnique(seenIds, new FreecamSpawnItem { Id = "prop_0d7f5be9016585e488dee47f2209ac14", Name = "Trampolin Blau", Category = "Explosives & Fun", SubTag = "Fun", AddressKey = "0d7f5be9016585e488dee47f2209ac14", PrefabRef = new AssetReference("0d7f5be9016585e488dee47f2209ac14") });
            AddFreecamItemIfUnique(seenIds, new FreecamSpawnItem { Id = "prop_02c1a5aff3e7c7443953fab1c1217db5", Name = "Trampolin Rot", Category = "Explosives & Fun", SubTag = "Fun", AddressKey = "02c1a5aff3e7c7443953fab1c1217db5", PrefabRef = new AssetReference("02c1a5aff3e7c7443953fab1c1217db5") });
            AddFreecamItemIfUnique(seenIds, new FreecamSpawnItem { Id = "prop_87df7b046a3b858498a7d24d3bcf4bc1", Name = "Klavier (Broken Piano)", Category = "Moebel & Deko", SubTag = "Prop", AddressKey = "87df7b046a3b858498a7d24d3bcf4bc1", PrefabRef = new AssetReference("87df7b046a3b858498a7d24d3bcf4bc1") });

            // 4. Money Bags
            int[] moneyVals = new int[] { 100, 1000, 10000, 100000 };
            for (int i = 0; i < moneyVals.Length; i++)
            {
                int mv = moneyVals[i];
                string coinGuid = mv >= 10000 ? "3ad26919a9daf92459affce672677232" : "8eaa7a519d9e5554cad3cd9f391e4dd4";
                AddFreecamItemIfUnique(seenIds, new FreecamSpawnItem
                {
                    Id = "money_" + mv,
                    Name = "Geldsack $" + mv.ToString("N0"),
                    Category = "Geld",
                    SubTag = "Money Bag",
                    AddressKey = coinGuid,
                    PrefabRef = new AssetReference(coinGuid),
                    MoneyAmount = mv
                });
            }

            // 5. All Vehicles from VehicleCatalog
            if (!_vehicleCatalogBuilt) BuildVehicleCatalog();
            for (int i = 0; i < _vehicleCatalog.Count; i++)
            {
                VehicleEntry ve = _vehicleCatalog[i];
                if (ve == null) continue;
                AddFreecamItemIfUnique(seenIds, new FreecamSpawnItem
                {
                    Id = ve.GuidKey,
                    Name = ve.Name,
                    Category = "Fahrzeuge",
                    SubTag = ve.Category,
                    AddressKey = ve.GuidKey,
                    PrefabRef = ve.PrefabRef,
                    SpriteIcon = ve.SpriteIcon,
                    ThumbTex = ve.ThumbTex,
                    VehicleRef = ve
                });
            }

            // 6. All 69 Artifacts
            for (int i = 0; i < AllArtifacts.Length; i++)
            {
                ArtifactEntry ae = AllArtifacts[i];
                if (ae == null) continue;
                AddFreecamItemIfUnique(seenIds, new FreecamSpawnItem
                {
                    Id = "art_" + ae.Address,
                    Name = ae.Name,
                    Category = "Artefakte",
                    SubTag = ae.Category,
                    AddressKey = ae.Address,
                    PrefabRef = new AssetReference(ae.Address),
                    ArtifactRef = ae
                });
            }

            _freecamCatalogBuilt = true;
            if (!_freecamSandboxLoaded && !_freecamSandboxLoading)
            {
                StartCoroutine(LoadSandboxPropsCoroutine());
            }
        }

        private IEnumerator LoadSandboxPropsCoroutine()
        {
            _freecamSandboxLoading = true;
            try
            {
                if (!CanLocateAddressableType("d3cb612795e4aed409a71888dbfc60e0", typeof(ScriptableObject)))
                {
                    _freecamSandboxLoaded = true;
                    yield break;
                }

                AsyncOperationHandle<ScriptableObject> handle = Addressables.LoadAssetAsync<ScriptableObject>("d3cb612795e4aed409a71888dbfc60e0");
                while (!handle.IsDone) yield return null;

                if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result != null)
                {
                    ScriptableObject rootSO = handle.Result;
                    MethodInfo miGetSpawners = rootSO.GetType().GetMethod("GetPropSpawners", BindingFlags.Public | BindingFlags.Instance);
                    Array spawners = miGetSpawners != null ? miGetSpawners.Invoke(rootSO, null) as Array : null;
                    if (spawners != null)
                    {
                        HashSet<string> existingIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        for (int i = 0; i < _freecamCatalog.Count; i++) existingIds.Add(_freecamCatalog[i].Id);

                        for (int sIdx = 0; sIdx < spawners.Length; sIdx++)
                        {
                            object spawnerCat = spawners.GetValue(sIdx);
                            if (spawnerCat == null) continue;
                            FieldInfo fiCats = spawnerCat.GetType().GetField("sandboxMenuCategories", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                            Array subCats = fiCats != null ? fiCats.GetValue(spawnerCat) as Array : null;
                            if (subCats == null) continue;

                            for (int cIdx = 0; cIdx < subCats.Length; cIdx++)
                            {
                                object subCat = subCats.GetValue(cIdx);
                                if (subCat == null) continue;
                                MethodInfo miTitle = subCat.GetType().GetMethod("GetCategoryTitle", BindingFlags.Public | BindingFlags.Instance);
                                MethodInfo miProps = subCat.GetType().GetMethod("GetProps", BindingFlags.Public | BindingFlags.Instance);
                                string subCatTitle = miTitle != null ? (miTitle.Invoke(subCat, null) as string) : "Props";
                                Array props = miProps != null ? miProps.Invoke(subCat, null) as Array : null;
                                if (props == null) continue;

                                for (int pIdx = 0; pIdx < props.Length; pIdx++)
                                {
                                    object propSO = props.GetValue(pIdx);
                                    if (propSO == null) continue;
                                    MethodInfo miPref = propSO.GetType().GetMethod("GetPropPrefab", BindingFlags.Public | BindingFlags.Instance);
                                    MethodInfo miTex = propSO.GetType().GetMethod("GetPropTexture", BindingFlags.Public | BindingFlags.Instance);
                                    AssetReference prefRef = miPref != null ? miPref.Invoke(propSO, null) as AssetReference : null;
                                    AssetReference texRef = miTex != null ? miTex.Invoke(propSO, null) as AssetReference : null;
                                    if (prefRef == null || string.IsNullOrEmpty(prefRef.AssetGUID)) continue;

                                    string guid = prefRef.AssetGUID;
                                    string itemId = "prop_" + guid;
                                    if (existingIds.Contains(itemId) || existingIds.Contains(guid)) continue;

                                    string rawPath = ResolveAddressablePath(guid) ?? guid;
                                    string cleanName = CleanVehicleName(rawPath);
                                    FreecamSpawnItem newItem = new FreecamSpawnItem
                                    {
                                        Id = itemId,
                                        Name = cleanName,
                                        Category = MapSandboxCategory(subCatTitle, cleanName),
                                        SubTag = string.IsNullOrEmpty(subCatTitle) ? "Sandbox" : subCatTitle,
                                        AddressKey = guid,
                                        PrefabRef = prefRef,
                                        TexRef = texRef
                                    };
                                    AddFreecamItemIfUnique(existingIds, newItem);
                                }
                            }
                        }
                    }
                    _freecamSandboxLoaded = true;
                }
                try { Addressables.Release(handle); } catch { }
            }
            finally
            {
                _freecamSandboxLoading = false;
            }
        }

        private void RequestFreecamThumbnail(FreecamSpawnItem item)
        {
            if (item == null || item.ThumbQueued || item.ThumbTex != null || item.ThumbFailed) return;

            Texture2D existing;
            if (_vehThumbCache.TryGetValue(item.Id, out existing))
            {
                item.ThumbTex = existing;
                return;
            }
            if (TryLoadCachedThumbnailFromDisk(item.Id, out existing))
            {
                _vehThumbCache[item.Id] = existing;
                item.ThumbTex = existing;
                return;
            }

            item.ThumbQueued = true;
            _freecamThumbQueue.Enqueue(item);
            if (!_isPumpingFreecamThumbs) StartCoroutine(PumpFreecamThumbnailsCoroutine());
        }

        private IEnumerator PumpFreecamThumbnailsCoroutine()
        {
            _isPumpingFreecamThumbs = true;
            try
            {
                while (_freecamThumbQueue.Count > 0)
                {
                    FreecamSpawnItem item = _freecamThumbQueue.Dequeue();
                    if (item == null) continue;

                    Texture2D cached;
                    if (_vehThumbCache.TryGetValue(item.Id, out cached))
                    {
                        item.ThumbTex = cached;
                        item.ThumbQueued = false;
                        continue;
                    }

                    Texture2D rendered = null;
                    if (item.TexRef != null && !string.IsNullOrEmpty(item.TexRef.AssetGUID) && CanLocateAddressableType(item.TexRef, typeof(Texture2D)))
                    {
                        AsyncOperationHandle<Texture2D> th = Addressables.LoadAssetAsync<Texture2D>(item.TexRef);
                        while (!th.IsDone) yield return null;
                        if (th.Status == AsyncOperationStatus.Succeeded && th.Result != null)
                        {
                            rendered = CopyTextureToPersistentThumb(th.Result, item.Id);
                        }
                        try { Addressables.Release(th); } catch { }
                    }

                    if (rendered == null)
                    {
                        object goKey = item.PrefabRef != null && item.PrefabRef.RuntimeKeyIsValid() ? (object)item.PrefabRef : item.AddressKey;
                        if (goKey != null && CanLocateAddressableType(goKey, typeof(GameObject)))
                        {
                            AsyncOperationHandle<GameObject> gh = item.PrefabRef != null && item.PrefabRef.RuntimeKeyIsValid()
                                ? Addressables.LoadAssetAsync<GameObject>(item.PrefabRef)
                                : Addressables.LoadAssetAsync<GameObject>(item.AddressKey);
                            while (!gh.IsDone) yield return null;
                            if (gh.Status == AsyncOperationStatus.Succeeded && gh.Result != null)
                            {
                                rendered = RenderVehicleThumbnail(gh.Result, item.Id);
                            }
                            try { Addressables.Release(gh); } catch { }
                        }
                    }

                    if (rendered != null)
                    {
                        _vehThumbCache[item.Id] = rendered;
                        item.ThumbTex = rendered;
                    }
                    else
                    {
                        item.ThumbFailed = true;
                    }
                    item.ThumbQueued = false;
                    yield return null;
                }
            }
            finally
            {
                _isPumpingFreecamThumbs = false;
            }
        }

        private void ClearSpawnedProps()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            int removed = 0;
            for (int i = _spawnedProps.Count - 1; i >= 0; i--)
            {
                GameObject go = _spawnedProps[i];
                if (go != null)
                {
                    DestroyNetworkObjectCleanly(go);
                    removed++;
                }
            }
            _spawnedProps.Clear();
            SetStatus(removed + " gespawnte Props/NPCs entfernt!");
        }

        private void UndoLastSpawnedProp()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            while (_spawnedProps.Count > 0)
            {
                int last = _spawnedProps.Count - 1;
                GameObject go = _spawnedProps[last];
                _spawnedProps.RemoveAt(last);
                if (go != null)
                {
                    DestroyNetworkObjectCleanly(go);
                    SetStatus("Letztes gespawntes Objekt entfernt!");
                    return;
                }
            }
            SetStatus("Keine Props/NPCs zum Rueckgaengig machen.");
        }

        private void SpawnFreecamCatalogItem(FreecamSpawnItem item)
        {
            if (item == null) return;
            if (!GameInstance.InstanceExists || !HawkNetworkManager.InstanceExists) { SetStatus("Bitte erst eine Welt laden!"); return; }
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host / SP moeglich!"); return; }

            PlayerController localPc = GetLocalPlayerController();
            int count = Mathf.Clamp(_freecamSpawnerCount, 1, 10);

            if (item.VehicleRef != null)
            {
                for (int i = 0; i < count; i++) SpawnVehicleFromCatalog(item.VehicleRef, i);
                if (_freecamSpawnerCloseOnSpawn) ToggleFreecamSpawner(false, "AfterSpawn");
                return;
            }

            Vector3 basePos, fwd, right;
            Quaternion rot;
            if (!ResolveLocalOrFreecamSpawnPose(localPc, 5.2f, 0.9f, true, out basePos, out fwd, out right, out rot, true))
            {
                SetStatus("Kamera-/Spielerposition nicht gefunden!");
                return;
            }

            if (item.ArtifactRef != null)
            {
                for (int i = 0; i < count; i++)
                {
                    Vector3 off = count > 1 ? Quaternion.Euler(0f, (360f / count) * i, 0f) * Vector3.forward * 1.4f : Vector3.zero;
                    SpawnArtifactAt(item.ArtifactRef, basePos + off, i == 0);
                }
                if (_freecamSpawnerCloseOnSpawn) ToggleFreecamSpawner(false, "AfterSpawn");
                return;
            }

            if (item.MoneyAmount > 0)
            {
                for (int i = 0; i < count; i++)
                {
                    Vector3 off = count > 1 ? new Vector3((i % 5 - 2) * 0.75f, 0.25f * (i / 5), (i / 5) * 0.75f) : Vector3.zero;
                    SpawnMoneyBagAt(basePos + off, item.MoneyAmount);
                }
                SetStatus(count + "x " + item.Name + " gespawnt!");
                if (_freecamSpawnerCloseOnSpawn) ToggleFreecamSpawner(false, "AfterSpawn");
                return;
            }

            HawkConnection ownerConn = (item.IsPet && localPc != null && localPc.networkObject != null) ? localPc.networkObject.GetOwner() : null;
            for (int i = 0; i < count; i++)
            {
                Vector3 ringOff = count > 1 ? Quaternion.Euler(0f, (360f / count) * i, 0f) * Vector3.forward * 1.35f : Vector3.zero;
                Vector3 pos = basePos + ringOff;
                SpawnSingleFreecamPrefab(item, pos, rot, ownerConn);
            }
            SetStatus("Spawne " + count + "x " + item.Name + "...");
            if (_freecamSpawnerCloseOnSpawn) ToggleFreecamSpawner(false, "AfterSpawn");
        }

        private void SpawnSingleFreecamPrefab(FreecamSpawnItem item, Vector3 pos, Quaternion rot, HawkConnection ownerConn)
        {
            Action<HawkNetworkBehaviour> onNetDone = delegate(HawkNetworkBehaviour behaviour)
            {
                if (behaviour != null)
                {
                    GameObject go = behaviour.gameObject;
                    _spawnedProps.Add(go);
                    if (item.RandomizeNpcOutfit)
                    {
                        CharacterCustomize cc = go.GetComponentInChildren<CharacterCustomize>(true);
                        if (cc != null)
                        {
                            try
                            {
                                cc.RndClothing(ClothingSelectionType.Hat, (ClothingAssetReferenceScriptableObject)null);
                                cc.RndClothing(ClothingSelectionType.Top, (ClothingAssetReferenceScriptableObject)null);
                                cc.RndClothing(ClothingSelectionType.Bottom, (ClothingAssetReferenceScriptableObject)null);
                                cc.SetCharacterColor(Color.HSVToRGB(UnityEngine.Random.value, 0.72f, 0.96f), false, 999f);
                            }
                            catch { }
                        }
                    }
                    SetStatus("Gespawnt: " + item.Name);
                    return;
                }

                // Fallback for static Addressable prefabs that do not carry a HawkNetworkObject
                StartCoroutine(SpawnLocalStaticPropFallbackCoroutine(item, pos, rot));
            };

            if (item.PrefabRef != null && item.PrefabRef.RuntimeKeyIsValid())
            {
                NetworkPrefab.SpawnNetworkPrefab(item.PrefabRef, onNetDone, pos, rot, ownerConn, true, false, false, true);
            }
            else if (!string.IsNullOrEmpty(item.AddressKey))
            {
                NetworkPrefab.SpawnNetworkPrefab(item.AddressKey, onNetDone, pos, rot, ownerConn, true, false, false, true);
            }
        }

        private IEnumerator SpawnLocalStaticPropFallbackCoroutine(FreecamSpawnItem item, Vector3 pos, Quaternion rot)
        {
            object key = item.PrefabRef != null && item.PrefabRef.RuntimeKeyIsValid() ? (object)item.PrefabRef : item.AddressKey;
            if (key == null || !CanLocateAddressableType(key, typeof(GameObject))) yield break;
            AsyncOperationHandle<GameObject> h = Addressables.InstantiateAsync(key, pos, rot);
            while (!h.IsDone) yield return null;
            if (h.Status == AsyncOperationStatus.Succeeded && h.Result != null)
            {
                _spawnedProps.Add(h.Result);
                SetStatus("Lokal gespawnt: " + item.Name);
            }
            else
            {
                SetStatus("Spawnen fehlgeschlagen: " + item.Name);
            }
        }

        private List<FreecamSpawnItem> GetFilteredFreecamItems()
        {
            List<FreecamSpawnItem> result = new List<FreecamSpawnItem>();
            string q = _freecamSpawnerSearch != null ? _freecamSpawnerSearch.Trim().ToLowerInvariant() : "";
            for (int i = 0; i < _freecamCatalog.Count; i++)
            {
                FreecamSpawnItem it = _freecamCatalog[i];
                if (_freecamSpawnerCategory != "Alle" && !string.Equals(it.Category, _freecamSpawnerCategory, StringComparison.OrdinalIgnoreCase)) continue;
                if (q.Length > 0)
                {
                    bool hit = (it.Name != null && it.Name.ToLowerInvariant().Contains(q))
                        || (it.SubTag != null && it.SubTag.ToLowerInvariant().Contains(q))
                        || (it.Category != null && it.Category.ToLowerInvariant().Contains(q));
                    if (!hit) continue;
                }
                result.Add(it);
            }
            return result;
        }

        private void DrawFreecamSpawnerOverlay(float virtW, float virtH)
        {
            if (!_freecamCatalogBuilt) BuildFreecamSpawnCatalog();

            float panelW = Mathf.Clamp(virtW - 60f, 760f, 1020f);
            float panelH = Mathf.Clamp(virtH - 70f, 480f, 660f);
            Rect boxRect = new Rect((virtW - panelW) * 0.5f, (virtH - panelH) * 0.5f, panelW, panelH);

            GUILayout.BeginArea(boxRect, _winStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label(">> FREECAM SPAWNER [" + FormatKeyLabel(_hkFreecamSpawner) + "]", _titleBrandStyle, GUILayout.Width(280f));
            GUILayout.Label(_freecamCatalog.Count + " Objekte" + (_freecamSandboxLoading ? " (lade Props...)" : ""), _titleBadgeStyle, GUILayout.Width(170f));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Letztes weg", _btnStyle, GUILayout.Width(96f), GUILayout.Height(24f))) UndoLastSpawnedProp();
            if (GUILayout.Button("Props weg (" + _spawnedProps.Count + ")", _dangerBtnStyle, GUILayout.Width(112f), GUILayout.Height(24f))) ClearSpawnedProps();
            if (GUILayout.Button("X [" + FormatKeyLabel(_hkFreecamSpawner) + "/ESC]", _dangerBtnStyle, GUILayout.Width(90f), GUILayout.Height(24f))) ToggleFreecamSpawner(false, "CloseBtn");
            GUILayout.EndHorizontal();

            GUILayout.Space(5f);
            GUILayout.BeginHorizontal(_subCardStyle);
            GUILayout.Label("Suche:", _mutedLabelStyle, GUILayout.Width(46f));
            GUI.SetNextControlName("FC_SpawnerSearch");
            _freecamSpawnerSearch = GUILayout.TextField(_freecamSpawnerSearch ?? "", 40, _inputStyle, GUILayout.Width(220f), GUILayout.Height(24f));
            if (GUILayout.Button("X", _btnStyle, GUILayout.Width(26f), GUILayout.Height(24f))) { _freecamSpawnerSearch = ""; GUIUtility.keyboardControl = 0; }

            GUILayout.Space(10f);
            GUILayout.Label("Anzahl:", _mutedLabelStyle, GUILayout.Width(50f));
            int[] cnts = new int[] { 1, 3, 5, 10 };
            for (int c = 0; c < cnts.Length; c++)
            {
                int cv = cnts[c];
                if (GUILayout.Button(cv + "x", _freecamSpawnerCount == cv ? _accentBtnStyle : _btnStyle, GUILayout.Width(36f), GUILayout.Height(24f))) _freecamSpawnerCount = cv;
            }
            GUILayout.FlexibleSpace();
            _freecamSpawnerCloseOnSpawn = DrawSwitchButton(_freecamSpawnerCloseOnSpawn, "Nach Spawn zu");
            GUILayout.EndHorizontal();

            GUILayout.Space(3f);
            _freecamSpawnerCatScroll = GUILayout.BeginScrollView(_freecamSpawnerCatScroll, false, false, GUILayout.Height(36f));
            GUILayout.BeginHorizontal();
            for (int i = 0; i < FreecamSpawnerCategories.Length; i++)
            {
                string cat = FreecamSpawnerCategories[i];
                if (GUILayout.Button(cat, _freecamSpawnerCategory == cat ? _accentBtnStyle : _btnStyle, GUILayout.Height(24f))) _freecamSpawnerCategory = cat;
            }
            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();

            List<FreecamSpawnItem> filtered = GetFilteredFreecamItems();
            _freecamSpawnerGridScroll = GUILayout.BeginScrollView(_freecamSpawnerGridScroll, GUILayout.ExpandHeight(true));
            if (filtered.Count == 0)
            {
                GUILayout.Label("Keine passenden NPCs / Props gefunden.", _mutedLabelStyle);
            }
            else
            {
                const int cols = 4;
                for (int i = 0; i < filtered.Count; i += cols)
                {
                    GUILayout.BeginHorizontal();
                    for (int c = 0; c < cols; c++)
                    {
                        int idx = i + c;
                        if (idx < filtered.Count) DrawFreecamSpawnerTile(filtered[idx]);
                        else GUILayout.Space(224f);
                    }
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawFreecamSpawnerTile(FreecamSpawnItem item)
        {
            if (item.ThumbTex == null && !item.ThumbQueued && !item.ThumbFailed)
            {
                RequestFreecamThumbnail(item);
            }

            GUILayout.BeginVertical(_subCardStyle, GUILayout.Width(220f), GUILayout.Height(154f));
            Rect imgBox = GUILayoutUtility.GetRect(204f, 76f, GUILayout.Width(204f), GUILayout.Height(76f));
            GUI.Box(imgBox, "", _richPreviewStyle);

            Rect inner = new Rect(imgBox.x + 4f, imgBox.y + 4f, imgBox.width - 8f, imgBox.height - 8f);
            string moneyTxt = item.MoneyAmount > 0 ? ("$" + item.MoneyAmount.ToString("N0")) : null;
            DrawPreviewTextureBox(inner, item.ThumbTex, item.SpriteIcon, item.ThumbFailed, moneyTxt);

            string title = item.Name ?? "Objekt";
            if (title.Length > 24) title = title.Substring(0, 22) + "..";
            GUILayout.Label(title, _headerStyle, GUILayout.Height(19f));

            GUILayout.BeginHorizontal();
            GUILayout.Label(item.SubTag ?? item.Category, _mutedLabelStyle, GUILayout.ExpandWidth(true));
            if (GUILayout.Button("Spawnen", _successBtnStyle, GUILayout.Width(76f), GUILayout.Height(24f)))
            {
                SpawnFreecamCatalogItem(item);
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        // ======================== DEEP GAME-FILE SCANNER, MODDED GARAGE, HYBRIDS & DEV OUTFITS ========================

        private static bool IsHexGuidString(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length != 32) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'))) return false;
            }
            return true;
        }

        private string ResolveAddressableGuidFromKey(string key, Type assetType)
        {
            if (string.IsNullOrEmpty(key)) return null;
            string cachedGuid;
            if (_keyToAssetGuid.TryGetValue(key, out cachedGuid) && !string.IsNullOrEmpty(cachedGuid)) return cachedGuid;
            try
            {
                foreach (IResourceLocator loc in Addressables.ResourceLocators)
                {
                    if (loc == null) continue;
                    IList<IResourceLocation> keyLocs;
                    if (!loc.Locate(key, assetType, out keyLocs) || keyLocs == null || keyLocs.Count == 0) continue;
                    string targetInternalId = keyLocs[0].InternalId;
                    if (string.IsNullOrEmpty(targetInternalId)) continue;

                    foreach (object kObj in loc.Keys)
                    {
                        string g = kObj as string;
                        if (!IsHexGuidString(g)) continue;
                        IList<IResourceLocation> gLocs;
                        if (loc.Locate(g, assetType, out gLocs) && gLocs != null && gLocs.Count > 0)
                        {
                            if (string.Equals(gLocs[0].InternalId, targetInternalId, StringComparison.OrdinalIgnoreCase))
                            {
                                _keyToAssetGuid[key] = g;
                                return g;
                            }
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private static bool IsDevOrUnobtainableKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            string low = key.ToLowerInvariant();
            if (low.Contains("devhat") || low.Contains("outfittest") || low.Contains("shirt_custom1") || low.Contains("rubberband")) return true;
            if (low.Contains("trashman") || low.Contains("hat_bigcrown") || low.Contains("hat_crown") || low.Contains("hat_ob.prefab")) return true;
            if (low.Contains("spycakes") || low.Contains("dariobros") || low.Contains("joonbug") || low.Contains("woollybear")) return true;
            if (low.Contains("early space suit") || low.Contains("black hole") || low.Contains("dream king") || low.Contains("secretservice")) return true;
            if (low.Contains("_none.prefab")) return false;
            return false;
        }

        private static string CleanClothingName(string key)
        {
            string s = Path.GetFileNameWithoutExtension(key ?? "");
            string[] prefixes = new string[] { "Hat_DevHat", "Hat_", "Shirt_", "Pants_", "Space Hat_", "Space Helmet_", "Space Top_", "Space Pants_" };
            if (s.StartsWith("Hat_DevHat", StringComparison.OrdinalIgnoreCase))
            {
                return "Dev Hut: " + s.Substring("Hat_DevHat".Length);
            }
            for (int i = 1; i < prefixes.Length; i++)
            {
                if (s.StartsWith(prefixes[i], StringComparison.OrdinalIgnoreCase))
                {
                    s = s.Substring(prefixes[i].Length);
                    break;
                }
            }
            return s.Replace('_', ' ').Trim();
        }

        private void EnsureCatalogScanned()
        {
            if (_catalogScanDone) return;
            _catalogClothing.Clear();
            _catalogVehicleKeys.Clear();
            _catalogRewardKeys.Clear();
            _keyToAssetGuid.Clear();

            HashSet<string> seenClothKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> seenVehKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> seenRewardKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string> internalIdToGuid = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                // Pass 1: Build O(1) InternalId -> 32-hex GUID table across all locators
                foreach (IResourceLocator loc in Addressables.ResourceLocators)
                {
                    if (loc == null) continue;
                    foreach (object keyObj in loc.Keys)
                    {
                        string g = keyObj as string;
                        if (!IsHexGuidString(g)) continue;
                        IList<IResourceLocation> gLocs;
                        if (loc.Locate(g, typeof(GameObject), out gLocs) && gLocs != null && gLocs.Count > 0)
                        {
                            string iid = gLocs[0].InternalId;
                            if (!string.IsNullOrEmpty(iid) && !internalIdToGuid.ContainsKey(iid))
                            {
                                internalIdToGuid[iid] = g;
                            }
                        }
                    }
                }

                // Pass 2: Classify all named Addressables keys in O(1)
                foreach (IResourceLocator loc in Addressables.ResourceLocators)
                {
                    if (loc == null) continue;
                    foreach (object keyObj in loc.Keys)
                    {
                        string k = keyObj as string;
                        if (string.IsNullOrEmpty(k) || IsHexGuidString(k)) continue;

                        if (k.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                        {
                            string low = k.ToLowerInvariant();
                            if ((low.Contains("/clothes/") || low.Contains("prefabs/clothes/")) && !low.Contains("/particles/") && !low.Contains("wardrobe") && !low.Contains("_none.prefab"))
                            {
                                if (seenClothKeys.Add(k))
                                {
                                    CatalogClothingEntry ce = new CatalogClothingEntry();
                                    ce.Key = k;
                                    ce.Name = CleanClothingName(k);
                                    ce.IsDevOrHidden = IsDevOrUnobtainableKey(k);
                                    if (low.StartsWith("space/") || low.Contains("/space ")) ce.Category = "Space";
                                    else if (low.Contains("/hats/") || low.Contains("/helmet/")) ce.Category = "Huete";
                                    else if (low.Contains("/tops/") || low.Contains("shirt")) ce.Category = "Tops";
                                    else if (low.Contains("/bottoms/") || low.Contains("pants")) ce.Category = "Hosen";
                                    else if (low.Contains("/outfits/")) ce.Category = "Outfits";
                                    else ce.Category = "Tops";

                                    IList<IResourceLocation> cLocs;
                                    if (loc.Locate(k, typeof(GameObject), out cLocs) && cLocs != null && cLocs.Count > 0 && !string.IsNullOrEmpty(cLocs[0].InternalId))
                                    {
                                        string mappedG;
                                        if (internalIdToGuid.TryGetValue(cLocs[0].InternalId, out mappedG))
                                        {
                                            ce.GuidStr = mappedG;
                                            _keyToAssetGuid[k] = mappedG;
                                        }
                                    }
                                    _catalogClothing.Add(ce);
                                }
                            }
                        }
                        else if (k.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                        {
                            IList<IResourceLocation> rLocs;
                            if (loc.Locate(k, typeof(RewardData), out rLocs) && rLocs != null && rLocs.Count > 0)
                            {
                                if (seenRewardKeys.Add(k)) _catalogRewardKeys.Add(k);
                            }
                        }
                        else
                        {
                            if ((k.StartsWith("Vehicle_", StringComparison.OrdinalIgnoreCase) || k.StartsWith("Arcade_Vehicle_", StringComparison.OrdinalIgnoreCase))
                                && !k.StartsWith("VehicleSpawn_", StringComparison.OrdinalIgnoreCase))
                            {
                                IList<IResourceLocation> vLocs;
                                if (loc.Locate(k, typeof(GameObject), out vLocs) && vLocs != null && vLocs.Count > 0)
                                {
                                    if (seenVehKeys.Add(k))
                                    {
                                        _catalogVehicleKeys.Add(k);
                                        if (!string.IsNullOrEmpty(vLocs[0].InternalId))
                                        {
                                            string mappedG;
                                            if (internalIdToGuid.TryGetValue(vLocs[0].InternalId, out mappedG))
                                            {
                                                _keyToAssetGuid[k] = mappedG;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogWarning("Catalog-Scan Fehler: " + ex.Message);
            }

            _catalogClothing.Sort(delegate(CatalogClothingEntry a, CatalogClothingEntry b)
            {
                if (a.IsDevOrHidden != b.IsDevOrHidden) return a.IsDevOrHidden ? -1 : 1;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            _catalogVehicleKeys.Sort(StringComparer.OrdinalIgnoreCase);
            _catalogScanDone = _catalogClothing.Count > 0 || _catalogVehicleKeys.Count > 0 || _catalogRewardKeys.Count > 0;
        }

        private void EnsureExtraVehicleSOAttached()
        {
            if (!VehicleManager.InstanceExists) return;
            if (_runtimeExtraVehiclesSO == null)
            {
                _runtimeExtraVehiclesSO = ScriptableObject.CreateInstance<AllVehiclesAssetReferences>();
                try
                {
                    MethodInfo regMi = typeof(VehicleManager).GetMethod("Register", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    if (regMi != null) regMi.Invoke(VehicleManager.Instance, new object[] { _runtimeExtraVehiclesSO });
                }
                catch { }
            }
        }

        private VehicleAssetReference RegisterExtraVehicleReference(string assetGuid, Guid vehicleGuid)
        {
            if (string.IsNullOrEmpty(assetGuid) || vehicleGuid == Guid.Empty) return null;
            VehicleAssetReference existing = VehicleManager.InstanceExists ? VehicleManager.Instance.GetVehicleReference(vehicleGuid) : null;
            if (existing != null)
            {
                _extraGarageVehicleRefs[vehicleGuid] = existing;
                return existing;
            }

            VehicleAssetReference vr;
            if (_extraGarageVehicleRefs.TryGetValue(vehicleGuid, out vr) && vr != null) return vr;

            vr = new VehicleAssetReference();
            vr.prefab = new AssetReference(assetGuid);
            vr.vehicleGuid = vehicleGuid;
            vr.guidStr = vehicleGuid.ToString();
            _extraGarageVehicleRefs[vehicleGuid] = vr;

            if (VehicleManager.InstanceExists)
            {
                EnsureExtraVehicleSOAttached();
                if (_runtimeExtraVehiclesSO != null)
                {
                    try
                    {
                        FieldInfo fArr = typeof(AllVehiclesAssetReferences).GetField("vehicleAssetReferences", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                        FieldInfo fByGuid = typeof(AllVehiclesAssetReferences).GetField("vehiclesDicByVehicleGuid", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                        FieldInfo fByAsset = typeof(AllVehiclesAssetReferences).GetField("vehiclesDicByAssetID", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

                        VehicleAssetReference[] cur = fArr != null ? fArr.GetValue(_runtimeExtraVehiclesSO) as VehicleAssetReference[] : null;
                        List<VehicleAssetReference> list = cur != null ? new List<VehicleAssetReference>(cur) : new List<VehicleAssetReference>();
                        list.Add(vr);
                        if (fArr != null) fArr.SetValue(_runtimeExtraVehiclesSO, list.ToArray());

                        _runtimeExtraVehiclesSO.GetVehicle(vehicleGuid); // trigger Bake() if null
                        Dictionary<Guid, VehicleAssetReference> dGuid = fByGuid != null ? fByGuid.GetValue(_runtimeExtraVehiclesSO) as Dictionary<Guid, VehicleAssetReference> : null;
                        Dictionary<string, VehicleAssetReference> dAsset = fByAsset != null ? fByAsset.GetValue(_runtimeExtraVehiclesSO) as Dictionary<string, VehicleAssetReference> : null;
                        if (dGuid != null) dGuid[vehicleGuid] = vr;
                        if (dAsset != null) dAsset[assetGuid] = vr;
                    }
                    catch { }
                }
            }
            return vr;
        }

        private IEnumerator ScanAndUnlockAllGameFileAssetsCoroutine(PlayerController pc, PlayerControllerUnlocker unlocker, int[] stats)
        {
            EnsureCatalogScanned();

            // 1. Register & unlock AllVehiclesAssetReferences from both Island & Space
            string[] vehSoKeys = new string[]
            {
                "Game/ScriptableObject/Data/AllVehiclesAssetReferences.asset",
                "Space/ScriptableObject/Data/AllVehiclesAssetReferences.asset"
            };
            MethodInfo vehRegMi = typeof(VehicleManager).GetMethod("Register", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            for (int i = 0; i < vehSoKeys.Length; i++)
            {
                AsyncOperationHandle<AllVehiclesAssetReferences> hVehSo = Addressables.LoadAssetAsync<AllVehiclesAssetReferences>(vehSoKeys[i]);
                while (!hVehSo.IsDone) yield return null;
                if (hVehSo.Status == AsyncOperationStatus.Succeeded && hVehSo.Result != null)
                {
                    if (VehicleManager.InstanceExists && vehRegMi != null)
                    {
                        try { vehRegMi.Invoke(VehicleManager.Instance, new object[] { hVehSo.Result }); } catch { }
                    }
                    if (unlocker != null)
                    {
                        VehicleAssetReference[] vrs = hVehSo.Result.GetAllVehicleReferences();
                        if (vrs != null)
                        {
                            for (int j = 0; j < vrs.Length; j++)
                            {
                                VehicleAssetReference vr = vrs[j];
                                if (vr != null && !unlocker.IsVehicleUnlocked(vr.vehicleGuid))
                                {
                                    unlocker.UnlockVehicle(vr);
                                    stats[1]++;
                                }
                            }
                        }
                    }
                }
            }

            // 2. Unlock standalone / unobtainable Vehicle_* & Arcade_Vehicle_* prefabs directly into SavePlayerPersistentData.VehiclesData
            if (pc != null && unlocker != null)
            {
                SavePlayerPersistentData saveData = pc.GetPlayerPersistentData();
                PlayerVehiclesData pvd = saveData != null ? saveData.VehiclesData : null;
                for (int i = 0; i < _catalogVehicleKeys.Count; i++)
                {
                    string vKey = _catalogVehicleKeys[i];
                    string assetGuid = ResolveAddressableGuidFromKey(vKey, typeof(GameObject));
                    if (string.IsNullOrEmpty(assetGuid)) continue;

                    VehicleAssetReference existingVr = VehicleManager.InstanceExists ? VehicleManager.Instance.GetVehicleReference(new AssetReference(assetGuid)) : null;
                    if (existingVr != null && unlocker.IsVehicleUnlocked(existingVr.vehicleGuid)) continue;
                    if (!CanLocateAddressableType(vKey, typeof(GameObject))) continue;

                    AsyncOperationHandle<GameObject> hVeh = Addressables.LoadAssetAsync<GameObject>(vKey);
                    while (!hVeh.IsDone) yield return null;
                    if (hVeh.Status == AsyncOperationStatus.Succeeded && hVeh.Result != null)
                    {
                        PlayerVehicle pv = hVeh.Result.GetComponentInChildren<PlayerVehicle>(true);
                        if (pv != null && pvd != null)
                        {
                            GUIDComponent gc = pv.GetGUIDComponent();
                            if (gc != null && gc.GetGUID() != Guid.Empty)
                            {
                                RegisterExtraVehicleReference(assetGuid, gc.GetGUID());
                                if (!pvd.IsVehicleUnlocked(gc.GetGUID()))
                                {
                                    pvd.UnlockVehicle(pv);
                                    stats[1]++;
                                }
                            }
                        }
                    }
                    try { Addressables.Release(hVeh); } catch { }
                    if (i % 5 == 0) yield return null;
                }
            }

            // 3. Scan & unlock EVERY hidden/dev/cross-world ClothingPiece from catalog (incl. DevHatAlex/Mark/Tom/Will, OutfitTest, Shirt_Custom1, Shirt_Rubberband, TrashMan, Space clothes)
            if (unlocker != null && ClothingManager.InstanceExists)
            {
                for (int i = 0; i < _catalogClothing.Count; i++)
                {
                    CatalogClothingEntry ce = _catalogClothing[i];
                    if (string.IsNullOrEmpty(ce.GuidStr)) ce.GuidStr = ResolveAddressableGuidFromKey(ce.Key, typeof(GameObject));
                    if (!string.IsNullOrEmpty(ce.GuidStr))
                    {
                        ClothingAssetReference regCar = ClothingManager.Instance.GetClothingReference(new AssetReference(ce.GuidStr));
                        if (regCar != null && unlocker.IsClothingUnlocked(regCar)) continue;
                    }
                    if (!CanLocateAddressableType(ce.Key, typeof(GameObject))) continue;

                    AsyncOperationHandle<GameObject> hCloth = Addressables.LoadAssetAsync<GameObject>(ce.Key);
                    while (!hCloth.IsDone) yield return null;
                    bool retain = false;
                    if (hCloth.Status == AsyncOperationStatus.Succeeded && hCloth.Result != null)
                    {
                        ClothingPiece piece = hCloth.Result.GetComponentInChildren<ClothingPiece>(true);
                        if (piece != null)
                        {
                            ce.CachedPrefab = piece;
                            if (!ClothingManager.Instance.IsRegistered(piece))
                            {
                                try { ClothingManager.Instance.Register(piece); retain = true; } catch { }
                            }
                            if (!unlocker.IsClothingUnlocked(piece))
                            {
                                try { unlocker.UnlockClothing(this, piece); stats[0]++; } catch { }
                            }
                        }
                    }
                    if (retain)
                    {
                        _retainedAssetHandles.Add(hCloth);
                        _cachedClothingPieces[ce.Key] = ce.CachedPrefab;
                    }
                    else { try { Addressables.Release(hCloth); } catch { } }

                    if (i % 10 == 0) yield return null;
                }
            }

            // 4. Register & unlock AllPets from Game & Space
            string[] petSoKeys = new string[]
            {
                "Game/ScriptableObject/Data/AllPets.asset",
                "Space/ScriptableObject/Data/AllPets.asset"
            };
            for (int i = 0; i < petSoKeys.Length; i++)
            {
                AsyncOperationHandle<AllPetsScriptableObject> hPetSo = Addressables.LoadAssetAsync<AllPetsScriptableObject>(petSoKeys[i]);
                while (!hPetSo.IsDone) yield return null;
                if (hPetSo.Status == AsyncOperationStatus.Succeeded && hPetSo.Result != null)
                {
                    try { hPetSo.Result.Register(); } catch { }
                }
            }
            if (pc != null) stats[2] += UnlockAllPetsLocal(false);

            // 5. Load & register ALL RewardData ScriptableObjects across Wobbly Island + Space
            if (RewardManagerDatabase.Instance != null)
            {
                for (int i = 0; i < _catalogRewardKeys.Count; i++)
                {
                    string rk = _catalogRewardKeys[i];
                    AsyncOperationHandle<RewardData> hRd = Addressables.LoadAssetAsync<RewardData>(rk);
                    while (!hRd.IsDone) yield return null;
                    if (hRd.Status == AsyncOperationStatus.Succeeded && hRd.Result != null)
                    {
                        RewardData rd = hRd.Result;
                        try
                        {
                            if (!RewardManagerDatabase.Instance.IsRegistered(rd))
                            {
                                RewardManagerDatabase.Instance.Register(rd);
                                stats[3]++;
                            }
                        }
                        catch { }
                    }
                    if (i % 12 == 0) yield return null;
                }
            }
        }

        private static Color GetModColorPreset(int idx)
        {
            switch (idx)
            {
                case 1: return new Color(2.4f, 1.75f, 0.12f, 1f);  // Gold HDR
                case 2: return new Color(0.05f, 2.2f, 2.6f, 1f);   // Neon-Cyan HDR
                case 3: return new Color(2.6f, 0.12f, 1.95f, 1f);  // Cyber-Pink HDR
                case 4: return new Color(0.22f, 2.5f, 0.25f, 1f);  // Giftgruen HDR
                case 5: return new Color(2.5f, 0.08f, 0.14f, 1f);  // Blutrot HDR
                case 6: return new Color(0.015f, 0.015f, 0.02f, 1f); // Pitch-Black
                case 7: return new Color(2.3f, 2.35f, 2.5f, 1f);   // Pure Chrome HDR
                case 8: return Color.HSVToRGB((Time.time * 0.45f) % 1f, 0.95f, 1.5f); // Rainbow LIVE
                default: return Color.white;
            }
        }

        private void ApplyVehiclePaint(PlayerVehicle pv, int paintIdx)
        {
            if (pv == null || paintIdx <= 0) return;
            Color col = GetModColorPreset(paintIdx);
            PlayerVehicleCustomizeBase baseCust = pv.GetVehicleCustomize();
            PlayerVehicleCustomizeColour colCust = baseCust as PlayerVehicleCustomizeColour;
            if (colCust == null) colCust = pv.GetComponentInChildren<PlayerVehicleCustomizeColour>(true);

            if (colCust != null)
            {
                try { colCust.SetPrimaryColour(col, true); } catch { }
            }
            else
            {
                Renderer[] rends = pv.GetComponentsInChildren<Renderer>(true);
                MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                for (int i = 0; i < rends.Length; i++)
                {
                    if (rends[i] == null) continue;
                    try
                    {
                        rends[i].GetPropertyBlock(mpb);
                        mpb.SetColor("_Color", col);
                        mpb.SetColor("_BaseColor", col);
                        rends[i].SetPropertyBlock(mpb);
                    }
                    catch { }
                }
            }

            if (paintIdx == 8 && colCust != null)
            {
                RainbowVehicleState rvs = new RainbowVehicleState();
                rvs.Vehicle = pv;
                rvs.ColourComp = colCust;
                rvs.HueOffset = UnityEngine.Random.Range(0f, 1f);
                _rainbowVehicles.Add(rvs);
            }
        }

        private void UpdateRainbowVehicles()
        {
            if (_rainbowVehicles.Count == 0 || Time.time - _lastRainbowVehicleTime < 0.12f) return;
            _lastRainbowVehicleTime = Time.time;
            _rainbowVehicleHue = (_rainbowVehicleHue + 0.035f) % 1f;
            for (int i = _rainbowVehicles.Count - 1; i >= 0; i--)
            {
                RainbowVehicleState rvs = _rainbowVehicles[i];
                if (rvs == null || rvs.Vehicle == null || rvs.ColourComp == null)
                {
                    _rainbowVehicles.RemoveAt(i);
                    continue;
                }
                try
                {
                    Color c = Color.HSVToRGB((_rainbowVehicleHue + rvs.HueOffset) % 1f, 0.95f, 1.45f);
                    rvs.ColourComp.SetPrimaryColour(c, IsServerOrSingleplayer());
                }
                catch { }
            }
        }

        private List<PlayerController> GetAllSessionPlayersOrdered(out string[] labels)
        {
            List<PlayerController> result = new List<PlayerController>();
            List<string> lblList = new List<string>();
            PlayerController localPc = GetLocalPlayerController();
            if (localPc != null)
            {
                result.Add(localPc);
                lblList.Add("DU (" + StripColorTags(SafeGetPlayerName(localPc)) + ")");
            }
            if (GameInstance.InstanceExists)
            {
                List<PlayerController> all = GameInstance.Instance.GetPlayerControllers();
                if (all != null)
                {
                    for (int i = 0; i < all.Count; i++)
                    {
                        PlayerController p = all[i];
                        if (p == null || p == localPc) continue;
                        result.Add(p);
                        lblList.Add(StripColorTags(SafeGetPlayerName(p)));
                    }
                }
            }
            labels = lblList.ToArray();
            return result;
        }

        private PlayerController ResolveSelectedModTarget(int idx)
        {
            string[] dummy;
            List<PlayerController> list = GetAllSessionPlayersOrdered(out dummy);
            if (list.Count == 0) return null;
            if (idx < 0 || idx >= list.Count) idx = 0;
            return list[idx];
        }

        private void SaveModdedVehicleToLocalGarage(VehicleEntry entry, int paintIdx)
        {
            if (entry == null || entry.PrefabRef == null) { SetStatus("Kein Fahrzeug gewaehlt!"); return; }
            PlayerController localPc = GetLocalPlayerController();
            if (localPc == null) { SetStatus("Spieler nicht bereit!"); return; }
            StartCoroutine(SaveModdedVehicleToLocalGarageCoroutine(localPc, entry, paintIdx));
        }

        private IEnumerator SaveModdedVehicleToLocalGarageCoroutine(PlayerController pc, VehicleEntry entry, int paintIdx)
        {
            SetStatus("Speichere " + entry.Name + " mit Mod-Lack in deine Garage...");
            AsyncOperationHandle<GameObject> handle = Addressables.LoadAssetAsync<GameObject>(entry.PrefabRef);
            while (!handle.IsDone) yield return null;

            if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result != null)
            {
                PlayerVehicle pv = handle.Result.GetComponentInChildren<PlayerVehicle>(true);
                GUIDComponent gc = pv != null ? pv.GetGUIDComponent() : null;
                SavePlayerPersistentData data = pc != null ? pc.GetPlayerPersistentData() : null;
                PlayerVehiclesData pvd = data != null ? data.VehiclesData : null;

                if (pv != null && gc != null && gc.GetGUID() != Guid.Empty && pvd != null)
                {
                    Guid vid = gc.GetGUID();
                    RegisterExtraVehicleReference(entry.GuidKey, vid);
                    if (!pvd.IsVehicleUnlocked(vid)) pvd.UnlockVehicle(pv);

                    VehicleData vd = pvd.GetUnlockedData(pv);
                    if (vd == null)
                    {
                        for (int i = 0; i < pvd.Vehicles.Count; i++)
                        {
                            if (pvd.Vehicles[i] != null && pvd.Vehicles[i].VehicleID == vid)
                            {
                                vd = pvd.Vehicles[i];
                                break;
                            }
                        }
                    }
                    if (vd != null && paintIdx > 0)
                    {
                        VehicleCustomizeColourData vccd = vd.CustomizeData as VehicleCustomizeColourData;
                        if (vccd == null) vccd = new VehicleCustomizeColourData();
                        vccd.primaryColor = GetModColorPreset(paintIdx);
                        vd.CustomizeData = vccd;
                    }
                    if (SaveGameManager.InstanceExists) SaveGameManager.Instance.ForceSaveNextFrame();
                    SetStatus(entry.Name + " (" + ModPaintNames[paintIdx] + ") in deine Garage gespeichert! Im Telefon / Garage spawnen.");
                }
                else
                {
                    SetStatus("Konnte Garage-Daten fuer " + entry.Name + " nicht schreiben!");
                }
            }
            else
            {
                SetStatus("Fahrzeug-Asset konnte nicht geladen werden: " + entry.Name);
            }
            try { Addressables.Release(handle); } catch { }
        }

        private void GiveModdedVehicleToTarget(PlayerController target, VehicleEntry entry, int paintIdx, bool assignPersonal, bool godmode)
        {
            if (target == null || entry == null || entry.PrefabRef == null) return;
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerCharacter ch = target.GetPlayerCharacter();
            if (ch == null) { SetStatus("Spieler hat keinen aktiven Charakter!"); return; }

            Vector3 spawnPos, fwd, right;
            Quaternion rot;
            if (!ResolveLocalOrFreecamSpawnPose(target, 5.2f, 1.3f, true, out spawnPos, out fwd, out right, out rot, true))
            {
                SetStatus("Spieler hat keinen aktiven Charakter!");
                return;
            }
            string pName = StripColorTags(SafeGetPlayerName(target));

            SetStatus("Spawne Mod-" + entry.Name + " fuer " + pName + "...");
            NetworkPrefab.SpawnNetworkPrefab(
                entry.PrefabRef,
                delegate(HawkNetworkBehaviour behaviour)
                {
                    if (behaviour == null) return;
                    _spawnedVehicles.Add(behaviour.gameObject);
                    PlayerVehicle pv = behaviour.GetComponentInChildren<PlayerVehicle>(true);
                    if (pv != null)
                    {
                        try
                        {
                            pv.SetIsOptimized(false);
                            pv.SetInteractable(true);
                            pv.SetVehicleEnabled(true, true, true);
                            if (godmode) pv.SetIndestructable(this, true);
                        }
                        catch { }

                        ApplyVehiclePaint(pv, paintIdx);

                        if (assignPersonal)
                        {
                            try
                            {
                                PlayerControllerEmployment emp = target.GetPlayerControllerEmployment();
                                if (emp != null) emp.SetPersonalVehicle(pv);
                            }
                            catch { }
                        }

                        if (target.IsLocal())
                        {
                            try
                            {
                                SavePlayerPersistentData spd = target.GetPlayerPersistentData();
                                if (spd != null && spd.VehiclesData != null)
                                {
                                    GUIDComponent gc = pv.GetGUIDComponent();
                                    if (gc != null && gc.GetGUID() != Guid.Empty)
                                    {
                                        RegisterExtraVehicleReference(entry.GuidKey, gc.GetGUID());
                                        if (!spd.VehiclesData.IsVehicleUnlocked(gc.GetGUID())) spd.VehiclesData.UnlockVehicle(pv);
                                        if (paintIdx > 0)
                                        {
                                            VehicleData vd = spd.VehiclesData.GetUnlockedData(pv);
                                            if (vd != null)
                                            {
                                                VehicleCustomizeColourData vccd = (vd.CustomizeData as VehicleCustomizeColourData) ?? new VehicleCustomizeColourData();
                                                vccd.primaryColor = GetModColorPreset(paintIdx);
                                                vd.CustomizeData = vccd;
                                            }
                                        }
                                        if (SaveGameManager.InstanceExists) SaveGameManager.Instance.ForceSaveNextFrame();
                                    }
                                }
                            }
                            catch { }
                        }
                        else if (RewardManagerInstance.InstanceExists && RewardManagerDatabase.Instance != null)
                        {
                            // Also unlock matching vanilla RewardVehicleData into their save if one exists
                            try
                            {
                                FieldInfo mapField = typeof(RewardManagerDatabase).GetField("registeredRewardsHashMap", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                                FieldInfo prefField = typeof(RewardVehicleData).GetField("vehiclePrefab", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                                MethodInfo srvRew = typeof(RewardManager).GetMethod("ServerRewardLocal", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                                Dictionary<Guid, RewardData> dict = mapField != null ? mapField.GetValue(RewardManagerDatabase.Instance) as Dictionary<Guid, RewardData> : null;
                                if (dict != null && prefField != null && srvRew != null)
                                {
                                    foreach (KeyValuePair<Guid, RewardData> kv in dict)
                                    {
                                        RewardVehicleData rvd = kv.Value as RewardVehicleData;
                                        if (rvd == null) continue;
                                        AssetReference ar = prefField.GetValue(rvd) as AssetReference;
                                        if (ar != null && string.Equals(ar.AssetGUID, entry.GuidKey, StringComparison.OrdinalIgnoreCase))
                                        {
                                            srvRew.Invoke(RewardManagerInstance.Instance, new object[] { target, rvd });
                                            break;
                                        }
                                    }
                                }
                            }
                            catch { }
                        }
                    }
                    SetStatus("Mod-" + entry.Name + " (" + ModPaintNames[paintIdx] + ") an " + pName + " gegeben!");
                },
                spawnPos, rot, null, true, true, false, true
            );
        }

        private VehicleEntry FindVehicleEntryByKeyword(string kw)
        {
            if (!_vehicleCatalogBuilt) BuildVehicleCatalog();
            if (_vehicleCatalog.Count == 0) return null;
            if (string.IsNullOrEmpty(kw) || kw == "random") return _vehicleCatalog[UnityEngine.Random.Range(0, _vehicleCatalog.Count)];
            string q = kw.ToLowerInvariant();
            for (int i = 0; i < _vehicleCatalog.Count; i++)
            {
                if ((_vehicleCatalog[i].Name != null && _vehicleCatalog[i].Name.ToLowerInvariant().Contains(q))
                    || (_vehicleCatalog[i].RawPath != null && _vehicleCatalog[i].RawPath.ToLowerInvariant().Contains(q)))
                {
                    return _vehicleCatalog[i];
                }
            }
            return _vehicleCatalog[0];
        }

        private void SpawnHybridVehiclePreset(PlayerController target, string baseKw, string addonKw)
        {
            VehicleEntry a = FindVehicleEntryByKeyword(baseKw);
            VehicleEntry b = FindVehicleEntryByKeyword(addonKw);
            if (a == null || b == null) { SetStatus("Fahrzeug-Katalog nicht bereit!"); return; }
            SpawnHybridVehicleForTarget(target, a, b, _hybridMountMode, _modPaintIdx, _modVehGodmode, _modVehAssignPersonal);
        }

        private void SpawnHybridVehicleForTarget(PlayerController target, VehicleEntry baseEntry, VehicleEntry addonEntry, int mountMode, int paintIdx, bool godmode, bool assignPersonal)
        {
            if (target == null || baseEntry == null || addonEntry == null) { SetStatus("Bitte Basis & Aufsatz waehlen!"); return; }
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host / SP moeglich!"); return; }
            StartCoroutine(SpawnHybridVehicleCoroutine(target, baseEntry, addonEntry, mountMode, paintIdx, godmode, assignPersonal));
        }

        private static Bounds ComputeVehicleBounds(PlayerVehicle pv)
        {
            Bounds b = new Bounds(pv.transform.position, Vector3.one * 2f);
            bool has = false;
            Collider[] cols = pv.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] == null || cols[i].isTrigger) continue;
                if (!has) { b = cols[i].bounds; has = true; }
                else b.Encapsulate(cols[i].bounds);
            }
            return b;
        }

        private IEnumerator SpawnHybridVehicleCoroutine(PlayerController target, VehicleEntry baseEntry, VehicleEntry addonEntry, int mountMode, int paintIdx, bool godmode, bool assignPersonal)
        {
            PlayerCharacter ch = target.GetPlayerCharacter();
            if (ch == null) { SetStatus("Ziel-Spieler hat keinen Charakter!"); yield break; }

            Vector3 basePos, fwd, right;
            Quaternion baseRot;
            if (!ResolveLocalOrFreecamSpawnPose(target, 5.8f, 1.3f, true, out basePos, out fwd, out right, out baseRot, true))
            {
                SetStatus("Ziel-Spieler hat keinen Charakter!");
                yield break;
            }
            string pName = StripColorTags(SafeGetPlayerName(target));

            SetStatus("Baue 2-Auto-Hybrid (" + baseEntry.Name + " + " + addonEntry.Name + ") fuer " + pName + "...");

            PlayerVehicle pvA = null;
            bool doneA = false;
            NetworkPrefab.SpawnNetworkPrefab(
                baseEntry.PrefabRef,
                delegate(HawkNetworkBehaviour bA)
                {
                    if (bA != null)
                    {
                        _spawnedVehicles.Add(bA.gameObject);
                        pvA = bA.GetComponentInChildren<PlayerVehicle>(true);
                    }
                    doneA = true;
                },
                basePos, baseRot, null, true, true, false, true
            );

            float waitA = Time.unscaledTime + 6f;
            while (!doneA && Time.unscaledTime < waitA) yield return null;
            if (pvA == null) { SetStatus("Basis-Fahrzeug fehlgeschlagen!"); yield break; }

            try
            {
                pvA.SetIsOptimized(false);
                pvA.SetInteractable(true);
                pvA.SetVehicleEnabled(true, true, true);
                if (godmode) pvA.SetIndestructable(this, true);
                ApplyVehiclePaint(pvA, paintIdx);
                if (assignPersonal && target != null && target.GetPlayerControllerEmployment() != null)
                {
                    target.GetPlayerControllerEmployment().SetPersonalVehicle(pvA);
                }
            }
            catch { }

            yield return null;
            Bounds boundsA = ComputeVehicleBounds(pvA);
            Vector3 addonPos;
            if (mountMode == 1) addonPos = pvA.transform.position + pvA.transform.forward * (boundsA.extents.z + 2.3f) + Vector3.up * 0.4f;
            else if (mountMode == 2) addonPos = pvA.transform.position - pvA.transform.forward * (boundsA.extents.z + 2.3f) + Vector3.up * 0.4f;
            else addonPos = boundsA.center + Vector3.up * (boundsA.extents.y + 1.15f);

            PlayerVehicle pvB = null;
            bool doneB = false;
            NetworkPrefab.SpawnNetworkPrefab(
                addonEntry.PrefabRef,
                delegate(HawkNetworkBehaviour bB)
                {
                    if (bB != null)
                    {
                        _spawnedVehicles.Add(bB.gameObject);
                        pvB = bB.GetComponentInChildren<PlayerVehicle>(true);
                    }
                    doneB = true;
                },
                addonPos, pvA.transform.rotation, null, true, true, false, true
            );

            float waitB = Time.unscaledTime + 6f;
            while (!doneB && Time.unscaledTime < waitB) yield return null;
            if (pvB == null) { SetStatus("Aufsatz-Fahrzeug fehlgeschlagen (Basis bleibt)."); yield break; }

            try
            {
                pvB.SetIsOptimized(false);
                pvB.SetInteractable(!_hybridLockAddonSeats);
                pvB.SetVehicleEnabled(true, true, true);
                if (godmode) pvB.SetIndestructable(this, true);
                ApplyVehiclePaint(pvB, paintIdx);

                // Ignore all internal collisions between Vehicle A and Vehicle B so physics stays rock solid
                Collider[] colsA = pvA.GetComponentsInChildren<Collider>(true);
                Collider[] colsB = pvB.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < colsA.Length; i++)
                {
                    if (colsA[i] == null) continue;
                    for (int j = 0; j < colsB.Length; j++)
                    {
                        if (colsB[j] != null) Physics.IgnoreCollision(colsA[i], colsB[j], true);
                    }
                }

                // Lighten Vehicle B rigidbodies so Vehicle A carries it effortlessly
                Rigidbody rbA = pvA.GetVehicleMovementBase() != null ? pvA.GetVehicleMovementBase().GetRigidbody() : pvA.GetComponentInChildren<Rigidbody>();
                Rigidbody rbB = pvB.GetVehicleMovementBase() != null ? pvB.GetVehicleMovementBase().GetRigidbody() : pvB.GetComponentInChildren<Rigidbody>();
                Rigidbody[] bodiesB = pvB.GetComponentsInChildren<Rigidbody>(true);
                for (int i = 0; i < bodiesB.Length; i++)
                {
                    if (bodiesB[i] == null) continue;
                    bodiesB[i].mass = Mathf.Clamp(bodiesB[i].mass * 0.08f, 0.5f, 5f);
                }

                if (rbA != null && rbB != null)
                {
                    FixedJoint fj = rbB.gameObject.AddComponent<FixedJoint>();
                    fj.connectedBody = rbA;
                    fj.breakForce = Mathf.Infinity;
                    fj.breakTorque = Mathf.Infinity;
                    fj.enableCollision = false;
                }

                HybridVehiclePair pair = new HybridVehiclePair();
                pair.BaseVeh = pvA;
                pair.AddonVeh = pvB;
                _hybridPairs.Add(pair);
            }
            catch (Exception ex)
            {
                Logger.LogWarning("Hybrid-Verbindung Fehler: " + ex.Message);
            }

            SetStatus("Hybrid gespawnt: " + baseEntry.Name + " + " + addonEntry.Name + " fuer " + pName + "!");
        }

        private void ClearHybridPairs()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            int cnt = 0;
            for (int i = _hybridPairs.Count - 1; i >= 0; i--)
            {
                HybridVehiclePair pair = _hybridPairs[i];
                if (pair == null) continue;
                try { if (pair.AddonVeh != null) { pair.AddonVeh.DestroyGameObject(); cnt++; } } catch { }
                try { if (pair.BaseVeh != null) { pair.BaseVeh.DestroyGameObject(); cnt++; } } catch { }
            }
            _hybridPairs.Clear();
            SetStatus(cnt + " Hybrid-Teile entfernt!");
        }

        private void EquipOrGiveClothingKey(List<PlayerController> targets, string key, int colorIdx, string label)
        {
            if (targets == null || targets.Count == 0) { SetStatus("Kein Zielspieler gewaehlt!"); return; }
            StartCoroutine(ApplyClothingByKeyCoroutine(new List<PlayerController>(targets), key, colorIdx, label));
        }

        private void EquipModdedOutfitPreset(List<PlayerController> targets, string presetId, int colorIdx)
        {
            if (targets == null || targets.Count == 0) { SetStatus("Kein Zielspieler gewaehlt!"); return; }
            StartCoroutine(ApplyModdedOutfitPresetCoroutine(new List<PlayerController>(targets), presetId, colorIdx));
        }

        private static ClothingPieceData MakeModifiedClothingData(ClothingPiece piece, int colorIdx)
        {
            ClothingPieceData cpd = piece.ExportClothingPieceData();
            if (colorIdx > 0) cpd.clothingPrimaryColor = GetModColorPreset(colorIdx);
            return cpd;
        }

        private static void ApplyClothesDataPieceToStruct(ref PlayerClothesData pcd, ClothingSelectionType slot, ClothingPieceData pieceData)
        {
            if (slot == ClothingSelectionType.Hat) pcd.ClothingHat = pieceData;
            else if (slot == ClothingSelectionType.Top) pcd.ClothingTop = pieceData;
            else if (slot == ClothingSelectionType.Bottom) pcd.ClothingBottom = pieceData;
            else if (slot == ClothingSelectionType.Outfit) pcd.ClothingOutfit = pieceData;
        }

        private IEnumerator LoadAndRegisterClothingPiece(string key, Action<ClothingPiece> onLoaded)
        {
            ClothingPiece cached;
            if (!string.IsNullOrEmpty(key) && _cachedClothingPieces.TryGetValue(key, out cached) && cached != null)
            {
                if (onLoaded != null) onLoaded(cached);
                yield break;
            }

            if (string.IsNullOrEmpty(key) || !CanLocateAddressableType(key, typeof(GameObject)))
            {
                if (onLoaded != null) onLoaded(null);
                yield break;
            }

            AsyncOperationHandle<GameObject> h = Addressables.LoadAssetAsync<GameObject>(key);
            while (!h.IsDone) yield return null;
            ClothingPiece piece = null;
            if (h.Status == AsyncOperationStatus.Succeeded && h.Result != null)
            {
                piece = h.Result.GetComponentInChildren<ClothingPiece>(true);
                if (piece != null)
                {
                    _cachedClothingPieces[key] = piece;
                    _retainedAssetHandles.Add(h);
                    if (ClothingManager.InstanceExists && !ClothingManager.Instance.IsRegistered(piece))
                    {
                        try { ClothingManager.Instance.Register(piece); } catch { }
                    }
                }
                else
                {
                    try { Addressables.Release(h); } catch { }
                }
            }
            else
            {
                try { Addressables.Release(h); } catch { }
            }
            if (onLoaded != null) onLoaded(piece);
        }

        private IEnumerator ApplyClothingByKeyCoroutine(List<PlayerController> targets, string key, int colorIdx, string label)
        {
            ClothingPiece piece = null;
            yield return StartCoroutine(LoadAndRegisterClothingPiece(key, delegate(ClothingPiece loaded) { piece = loaded; }));
            if (piece == null) { SetStatus("Kleidungsstueck nicht gefunden: " + label); yield break; }

            ClothingSelectionType slot = piece.GetClothingSelectionType();
            ClothingPieceData cpd = MakeModifiedClothingData(piece, colorIdx);
            int applied = 0;

            for (int i = 0; i < targets.Count; i++)
            {
                PlayerController target = targets[i];
                if (target == null) continue;
                if (!target.IsLocal() && !IsServerOrSingleplayer()) continue;

                if (target.IsLocal())
                {
                    PlayerControllerUnlocker unlocker = target.GetPlayerControllerUnlocker();
                    if (unlocker != null && !unlocker.IsClothingUnlocked(piece))
                    {
                        try { unlocker.UnlockClothing(this, piece); } catch { }
                    }
                }

                PlayerCharacter ch = target.GetPlayerCharacter();
                CharacterCustomize cc = ch != null ? ch.GetPlayerCharacterCustomize() : null;
                if (cc != null)
                {
                    if (slot != ClothingSelectionType.Outfit && cc.IsWearingOutfit())
                    {
                        try { cc.RemoveClothing(ClothingSelectionType.Outfit); } catch { }
                    }
                    try
                    {
                        cc.SetClothingPiece(slot, piece, cpd);
                        PlayerClothesData pcd = cc.GetClothesData();
                        ApplyClothesDataPieceToStruct(ref pcd, slot, cpd);
                        if (slot != ClothingSelectionType.Outfit)
                        {
                            ClothingPieceData noneOutfit = new ClothingPieceData();
                            pcd.ClothingOutfit = noneOutfit;
                        }
                        if (IsServerOrSingleplayer()) target.ServerUpdateClothes(pcd);
                        applied++;
                    }
                    catch { }
                }
            }
            if (SaveGameManager.InstanceExists) SaveGameManager.Instance.ForceSaveNextFrame();
            SetStatus(label + " auf " + applied + " Spieler angewandt!");
        }

        private IEnumerator ApplyModdedOutfitPresetCoroutine(List<PlayerController> targets, string presetId, int colorIdx)
        {
            string hatKey = null;
            string topKey = null;
            string botKey = null;
            string outKey = null;
            int effectiveColor = colorIdx > 0 ? colorIdx : 1;
            string title = presetId;

            if (presetId == "alex")
            {
                title = "Alex Dev-VIP";
                hatKey = "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatAlex.prefab";
                topKey = "Assets/Content/Game/Prefabs/Clothes/Tops/Shirt_Rubberband.prefab";
                botKey = "Assets/Content/Game/Prefabs/Clothes/Bottoms/Pants_Golden Pants.prefab";
            }
            else if (presetId == "mark")
            {
                title = "Mark Dev-Neon";
                hatKey = "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatMark.prefab";
                topKey = "Assets/Content/Game/Prefabs/Clothes/Tops/Shirt_Custom1.prefab";
                botKey = "Assets/Content/Game/Prefabs/Clothes/Bottoms/Pants_Disco.prefab";
                if (colorIdx == 0) effectiveColor = 2;
            }
            else if (presetId == "tom")
            {
                title = "Tom Dev-Chaos";
                hatKey = "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatTom.prefab";
                topKey = "Assets/Content/Game/Prefabs/Clothes/Tops/Shirt_Dream King.prefab";
                botKey = "Assets/Content/Game/Prefabs/Clothes/Bottoms/Pants_DreamKing.prefab";
                if (colorIdx == 0) effectiveColor = 5;
            }
            else if (presetId == "will")
            {
                title = "Will Dev-Space";
                hatKey = "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatWill.prefab";
                topKey = "Space/Prefabs/Clothes/Space Tops/Space Top_Early Space Suit.prefab";
                botKey = "Space/Prefabs/Clothes/Space Pants/Space Pants_Early Space Suit.prefab";
                if (colorIdx == 0) effectiveColor = 4;
            }
            else if (presetId == "blackhole")
            {
                title = "Black-Hole Cyber";
                hatKey = "Space/Prefabs/Clothes/Helmet/Hat_Space Helmet_Black Hole.prefab";
                topKey = "Space/Prefabs/Clothes/Space Tops/Space Top_Hoodie BlackHole.prefab";
                botKey = "Space/Prefabs/Clothes/Space Pants/Space Pants_Void Crystals.prefab";
                if (colorIdx == 0) effectiveColor = 3;
            }
            else if (presetId == "trash")
            {
                title = "Arcade-Trash Geheim";
                hatKey = "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_BigCrown.prefab";
                topKey = "Assets/Content/Arcade/Trash Man/Prefabs/Clothes/TrashMan Shirt.prefab";
                botKey = "Assets/Content/Arcade/Trash Man/Prefabs/Clothes/TrashMan Pants.prefab";
                if (colorIdx == 0) effectiveColor = 1;
            }
            else if (presetId == "testoutfit")
            {
                title = "Entwickler Test-Outfit";
                outKey = "Assets/Content/Game/Prefabs/Clothes/Outfits/OutfitTest.prefab";
            }

            ClothingPiece pHat = null, pTop = null, pBot = null, pOut = null;
            if (outKey != null) yield return StartCoroutine(LoadAndRegisterClothingPiece(outKey, delegate(ClothingPiece cp) { pOut = cp; }));
            if (hatKey != null) yield return StartCoroutine(LoadAndRegisterClothingPiece(hatKey, delegate(ClothingPiece cp) { pHat = cp; }));
            if (topKey != null) yield return StartCoroutine(LoadAndRegisterClothingPiece(topKey, delegate(ClothingPiece cp) { pTop = cp; }));
            if (botKey != null) yield return StartCoroutine(LoadAndRegisterClothingPiece(botKey, delegate(ClothingPiece cp) { pBot = cp; }));

            int count = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                PlayerController target = targets[i];
                if (target == null) continue;
                if (!target.IsLocal() && !IsServerOrSingleplayer()) continue;

                PlayerControllerUnlocker unlocker = target.IsLocal() ? target.GetPlayerControllerUnlocker() : null;
                PlayerCharacter ch = target.GetPlayerCharacter();
                CharacterCustomize cc = ch != null ? ch.GetPlayerCharacterCustomize() : null;
                if (cc == null) continue;

                if (pOut != null)
                {
                    if (unlocker != null && !unlocker.IsClothingUnlocked(pOut)) { try { unlocker.UnlockClothing(this, pOut); } catch { } }
                    ClothingPieceData dOut = MakeModifiedClothingData(pOut, effectiveColor);
                    cc.SetClothingPiece(ClothingSelectionType.Outfit, pOut, dOut);
                }
                else
                {
                    try { cc.RemoveClothing(ClothingSelectionType.Outfit); } catch { }
                    if (pHat != null)
                    {
                        if (unlocker != null && !unlocker.IsClothingUnlocked(pHat)) { try { unlocker.UnlockClothing(this, pHat); } catch { } }
                        cc.SetClothingPiece(ClothingSelectionType.Hat, pHat, MakeModifiedClothingData(pHat, effectiveColor));
                    }
                    if (pTop != null)
                    {
                        if (unlocker != null && !unlocker.IsClothingUnlocked(pTop)) { try { unlocker.UnlockClothing(this, pTop); } catch { } }
                        cc.SetClothingPiece(ClothingSelectionType.Top, pTop, MakeModifiedClothingData(pTop, effectiveColor));
                    }
                    if (pBot != null)
                    {
                        if (unlocker != null && !unlocker.IsClothingUnlocked(pBot)) { try { unlocker.UnlockClothing(this, pBot); } catch { } }
                        cc.SetClothingPiece(ClothingSelectionType.Bottom, pBot, MakeModifiedClothingData(pBot, effectiveColor));
                    }
                }

                if (IsServerOrSingleplayer())
                {
                    PlayerClothesData pcd = cc.GetClothesData();
                    if (pOut != null) pcd.ClothingOutfit = MakeModifiedClothingData(pOut, effectiveColor);
                    else
                    {
                        pcd.ClothingOutfit = new ClothingPieceData();
                        if (pHat != null) pcd.ClothingHat = MakeModifiedClothingData(pHat, effectiveColor);
                        if (pTop != null) pcd.ClothingTop = MakeModifiedClothingData(pTop, effectiveColor);
                        if (pBot != null) pcd.ClothingBottom = MakeModifiedClothingData(pBot, effectiveColor);
                    }
                    target.ServerUpdateClothes(pcd);
                }
                count++;
            }
            if (SaveGameManager.InstanceExists) SaveGameManager.Instance.ForceSaveNextFrame();
            SetStatus("Modded Outfit '" + title + "' auf " + count + " Spieler angewandt!");
        }

        // ======================== TAB 10: MINISPIELE & SECRETS ========================

        private void DrawMinigamesAndSecretsTab()
        {
            InitOptionalGameReflection();
            if (Event.current.type == EventType.Layout && (Time.unscaledTime - _lastMinigameScanTime >= 0.30f || _minigameEntries.Count == 0))
            {
                RefreshMinigameCatalog(true);
            }

            DrawSectionStart("Minispiele & Secrets", "Auto-Erkennung + Teleporter");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Suche:", GUILayout.Width(48f));
            _miniSecretSearch = GUILayout.TextField(_miniSecretSearch, 48, _inputStyle);
            if (GUILayout.Button("X", _btnStyle, GUILayout.Width(28f))) _miniSecretSearch = "";
            if (GUILayout.Button("Neu scannen", _accentBtnStyle, GUILayout.Width(105f)))
            {
                RefreshMinigameCatalog(true);
                ScanSecrets(true);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Beide Ansichten", _miniSecretSubFilter == 0 ? _accentBtnStyle : _btnStyle, GUILayout.Height(24f))) _miniSecretSubFilter = 0;
            if (GUILayout.Button("Nur Minispiele (" + _minigameEntries.Count + ")", _miniSecretSubFilter == 1 ? _accentBtnStyle : _btnStyle, GUILayout.Height(24f))) _miniSecretSubFilter = 1;
            if (GUILayout.Button("Nur Secrets (" + _secretsList.Count + ")", _miniSecretSubFilter == 2 ? _accentBtnStyle : _btnStyle, GUILayout.Height(24f))) _miniSecretSubFilter = 2;
            if (!string.IsNullOrEmpty(_runningBotId))
            {
                if (GUILayout.Button("Bot STOPPEN", _dangerBtnStyle, GUILayout.Width(118f), GUILayout.Height(24f)))
                {
                    StopActiveMinigameBot("Minispiel-Bot manuell gestoppt.");
                }
            }
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_detectedActiveMinigameId))
            {
                MinigameEntry activeEntry = FindMinigameById(_detectedActiveMinigameId);
                if (activeEntry != null)
                {
                    GUILayout.BeginHorizontal(_minigameActiveCardStyle);
                    GUILayout.Label("ERKANNT: " + activeEntry.Title + (string.IsNullOrEmpty(activeEntry.LiveStatus) ? "" : ("  [" + activeEntry.LiveStatus + "]")), _minigameActiveTitleStyle, GUILayout.ExpandWidth(true));
                    bool isBotRunning = (_runningBotId == activeEntry.Id);
                    if (!isBotRunning)
                    {
                        if (GUILayout.Button("Start", _successBtnStyle, GUILayout.Width(82f), GUILayout.Height(24f))) StartMinigameBot(activeEntry);
                    }
                    else
                    {
                        if (GUILayout.Button("Stopp", _dangerBtnStyle, GUILayout.Width(82f), GUILayout.Height(24f))) StopActiveMinigameBot("Minispiel-Bot gestoppt.");
                    }
                    GUILayout.EndHorizontal();
                }
            }
            DrawSectionEnd();

            string query = _miniSecretSearch != null ? _miniSecretSearch.Trim().ToLowerInvariant() : "";

            if (_miniSecretSubFilter == 0 || _miniSecretSubFilter == 1)
            {
                float miniHeight = (_miniSecretSubFilter == 1) ? 430f : 235f;
                DrawSectionStart("Minispiele (Erkanntes Spiel immer ganz oben & gruen)", string.IsNullOrEmpty(_runningBotId) ? "Bereit" : ("Bot laeuft: " + _runningBotId));
                _miniScroll = GUILayout.BeginScrollView(_miniScroll, GUILayout.Height(miniHeight));

                int drawnMini = 0;
                for (int i = 0; i < _minigameEntries.Count; i++)
                {
                    MinigameEntry m = _minigameEntries[i];
                    bool isHighlightedGreen = (m.IsActivePlaying || m.IsNearby || m.Id == _runningBotId);
                    if (query.Length > 0 && !isHighlightedGreen)
                    {
                        if (!m.Title.ToLowerInvariant().Contains(query) && !m.Subtitle.ToLowerInvariant().Contains(query) && !m.Id.ToLowerInvariant().Contains(query))
                            continue;
                    }
                    DrawMinigameCard(m, isHighlightedGreen);
                    drawnMini++;
                }

                if (drawnMini == 0)
                {
                    GUILayout.Label("Kein Minispiel passt zur Suche.", _mutedLabelStyle);
                }
                GUILayout.EndScrollView();
                DrawSectionEnd();
            }

            if (_miniSecretSubFilter == 0 || _miniSecretSubFilter == 2)
            {
                DrawSectionStart("Secrets & Geheime Raeume (Teleporter)", _secretsList.Count + " in aktueller Welt gefunden");
                _secretScroll = GUILayout.BeginScrollView(_secretScroll, GUILayout.ExpandHeight(true));

                PlayerController lpc = GetLocalPlayerController();
                PlayerCharacter lch = lpc != null ? lpc.GetPlayerCharacter() : null;
                Vector3 playerPos = lch != null ? lch.GetPlayerPosition() : Vector3.zero;
                bool hasPlayerPos = (lch != null);

                int drawnSec = 0;
                for (int i = 0; i < _secretsList.Count; i++)
                {
                    LocationEntry sec = _secretsList[i];
                    if (query.Length > 0 && !sec.Title.ToLowerInvariant().Contains(query) && !sec.Category.ToLowerInvariant().Contains(query))
                        continue;

                    drawnSec++;
                    GUILayout.BeginHorizontal(_subCardStyle);
                    string distText = hasPlayerPos ? (" (" + Mathf.RoundToInt(Vector3.Distance(playerPos, sec.Position)) + "m)") : "";
                    GUILayout.Label(sec.Title + "  [" + sec.Category + "]" + distText, GUILayout.ExpandWidth(true));
                    if (GUILayout.Button("Hin", _accentBtnStyle, GUILayout.Width(54f), GUILayout.Height(24f)))
                    {
                        TeleportLocalTo(sec.Position + Vector3.up * 1.4f, sec.Title);
                    }
                    if (GUILayout.Button("Alle hin", _btnStyle, GUILayout.Width(72f), GUILayout.Height(24f)))
                    {
                        TeleportAllToPosition(sec.Position + Vector3.up * 1.4f, sec.Title);
                    }
                    GUILayout.EndHorizontal();
                }

                if (drawnSec == 0)
                {
                    GUILayout.Label("Keine passenden Secrets in der aktuell geladenen Szene. Nutze 'Neu scannen' nach Weltwechsel (Wobbly Island / Space / Tunnel).", _mutedLabelStyle);
                }
                GUILayout.EndScrollView();
                DrawSectionEnd();
            }
        }

        private void DrawMinigameCard(MinigameEntry m, bool isHighlightedGreen)
        {
            GUIStyle cardStyle = isHighlightedGreen ? _minigameActiveCardStyle : _subCardStyle;
            GUILayout.BeginHorizontal(cardStyle);

            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            string tag = "";
            if (m.Id == _runningBotId) tag = "[LAEUFT]  ";
            else if (m.IsActivePlaying) tag = "[AKTIV ERKANNT]  ";
            else if (m.IsNearby) tag = "[IN DER NAEHE]  ";

            GUILayout.Label(tag + m.Title, isHighlightedGreen ? _minigameActiveTitleStyle : _headerStyle);
            string sub = string.IsNullOrEmpty(m.LiveStatus) ? m.Subtitle : (m.Subtitle + "  |  " + m.LiveStatus);
            GUILayout.Label(sub, _mutedLabelStyle);
            GUILayout.EndVertical();

            if (m.HasSceneInstance)
            {
                if (GUILayout.Button("Hin", _btnStyle, GUILayout.Width(48f), GUILayout.Height(30f)))
                {
                    TeleportLocalTo(m.NearestPos + Vector3.up * 1.4f, m.Title);
                }
            }

            bool thisRunning = (_runningBotId == m.Id);
            if (!thisRunning)
            {
                if (GUILayout.Button("Start", isHighlightedGreen ? _successBtnStyle : _accentBtnStyle, GUILayout.Width(76f), GUILayout.Height(30f)))
                {
                    StartMinigameBot(m);
                }
            }
            else
            {
                if (GUILayout.Button("Stopp", _dangerBtnStyle, GUILayout.Width(76f), GUILayout.Height(30f)))
                {
                    StopActiveMinigameBot("Bot fuer " + m.Title + " gestoppt.");
                }
            }

            GUILayout.EndHorizontal();
        }

        private MinigameEntry FindMinigameById(string id)
        {
            for (int i = 0; i < _minigameEntries.Count; i++)
            {
                if (_minigameEntries[i].Id == id) return _minigameEntries[i];
            }
            return null;
        }

        private void StartMinigameBot(MinigameEntry entry)
        {
            if (entry == null) return;
            if (entry.Id == "cowride" || entry.Id == "fishing")
            {
                EnsureRewiredBotHook();
            }
            _runningBotId = entry.Id;
            _botWasSeatedInActiveGame = entry.IsActivePlaying;
            _lastSpeedwayMoveTime = 0f;
            _lastBotActionTime = 0f;
            _lastSimonStepIdx = -1;
            SetStatus("Minispiel-Bot gestartet: " + entry.Title + " (laeuft bis Stopp oder Tod)");
        }

        private void StopActiveMinigameBot(string reason)
        {
            _runningBotId = "";
            _botWasSeatedInActiveGame = false;
            _botRewiredActionName = "";
            _botRewiredFrame = -1;
            if (!string.IsNullOrEmpty(reason)) SetStatus(reason);
        }

        private void EnsureRewiredBotHook()
        {
            if (_rewiredBotHooked) return;
            _rewiredBotHooked = true;
            try
            {
                Type rwType = AccessTools.TypeByName("Rewired.Player");
                if (rwType == null) return;
                MethodInfo orig = AccessTools.Method(rwType, "GetButtonDown", new Type[] { typeof(string) });
                MethodInfo post = AccessTools.Method(typeof(TalentlessMenuPlugin), "OnRewiredGetButtonDownPostfix");
                if (orig != null && post != null)
                {
                    Harmony h = _harmony != null ? _harmony : new Harmony("custom.wobblylife.talentlessmenu.bot");
                    h.Patch(orig, null, new HarmonyMethod(post));
                }
            }
            catch { }
        }

        private static void OnRewiredGetButtonDownPostfix(string __0, ref bool __result)
        {
            if (!__result && _botRewiredFrame >= Time.frameCount - 1 && !string.IsNullOrEmpty(_botRewiredActionName))
            {
                if (string.Equals(__0, _botRewiredActionName, StringComparison.Ordinal))
                {
                    __result = true;
                }
            }
        }

        private void InitOptionalGameReflection()
        {
            Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
            if (_lastScannedAssemblyCount == asms.Length && _typeSpeedwayArcadeGame != null) return;
            _lastScannedAssemblyCount = asms.Length;

            BindingFlags bf = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            try
            {
                for (int i = 0; i < asms.Length; i++)
                {
                    Assembly a = asms[i];
                    if (a == null) continue;
                    string an = a.GetName().Name;

                    if (string.Equals(an, "Space", StringComparison.OrdinalIgnoreCase))
                    {
                        _typeSpeedwayArcadeGame = a.GetType("SpeedwayArcadeGame");
                        _typeSpeedwayInput = a.GetType("SpeedwayArcadeGameInput");
                        Type bulletLineType = a.GetType("SpeedwayArcadeGameBulletLine");
                        if (_typeSpeedwayArcadeGame != null)
                        {
                            _fiSpeedwayOccupied = _typeSpeedwayArcadeGame.GetField("bOccupied", bf);
                            _fiSpeedwayCurrentController = _typeSpeedwayArcadeGame.GetField("currentController", bf);
                            _fiSpeedwayBikePos = _typeSpeedwayArcadeGame.GetField("bikePos", bf);
                            _fiSpeedwayBikePositions = _typeSpeedwayArcadeGame.GetField("bikePositions", bf);
                            _fiSpeedwayBikeRb = _typeSpeedwayArcadeGame.GetField("bikeRigidbody", bf);
                            _fiSpeedwayBulletLines = _typeSpeedwayArcadeGame.GetField("bulletLines", bf);
                            _fiSpeedwayCurrentSpeed = _typeSpeedwayArcadeGame.GetField("currentSpeed", bf);
                            _fiSpeedwayPlayerHitTransform = _typeSpeedwayArcadeGame.GetField("playerHitTransform", bf);
                            _fiSpeedwayPlayerHitRadius = _typeSpeedwayArcadeGame.GetField("playerHitRadius", bf);
                            _fiSpeedwaySpawnedBullets = _typeSpeedwayArcadeGame.GetField("spawnedBullets", bf);
                            _fiSpeedwayRpcInput = _typeSpeedwayArcadeGame.GetField("RPC_SERVER_RELIABLE_INPUT", bf);
                            _fiSpeedwayScoreText = _typeSpeedwayArcadeGame.GetField("scoreText", bf);
                            _miSpeedwayServerMoveBike = _typeSpeedwayArcadeGame.GetMethod("ServerMoveBike", bf);
                        }
                        if (_typeSpeedwayInput != null)
                        {
                            _fiSpeedwayInputLeft = _typeSpeedwayInput.GetField("bLeft", bf);
                            _fiSpeedwayInputRight = _typeSpeedwayInput.GetField("bRight", bf);
                        }
                        if (bulletLineType != null)
                        {
                            _fiBulletLineStart = bulletLineType.GetField("start", bf);
                            _fiBulletLineEnd = bulletLineType.GetField("end", bf);
                        }

                        _typeGForceArcadeGame = a.GetType("GForceArcadeGame");
                        _typeUIGForceArcadeGame = a.GetType("UIGForceArcadeGame");
                        if (_typeGForceArcadeGame != null)
                        {
                            _fiGForceOccupied = _typeGForceArcadeGame.GetField("bOccupied", bf);
                            _fiGForceController = _typeGForceArcadeGame.GetField("currentController", bf);
                        }
                        if (_typeUIGForceArcadeGame != null)
                        {
                            _fiUIGForceGame = _typeUIGForceArcadeGame.GetField("game", bf);
                            _fiUIGForceGameValue = _typeUIGForceArcadeGame.GetField("gameValue", bf);
                            _fiUIGForceGameStarted = _typeUIGForceArcadeGame.GetField("bGameStarted", bf);
                            _fiUIGForcePlayerHit = _typeUIGForceArcadeGame.GetField("bPlayerHit", bf);
                            _fiUIGForceScore = _typeUIGForceArcadeGame.GetField("currentScore", bf);
                        }

                        _typeWormBoppersArcade = a.GetType("WormBoppersArcade");
                        Type wormType = a.GetType("WormBoppersArcadeWorm");
                        if (_typeWormBoppersArcade != null)
                        {
                            _fiWormActionEnter = _typeWormBoppersArcade.GetField("actionEnter", bf);
                            _fiWormWorms = _typeWormBoppersArcade.GetField("worms", bf);
                            _fiWormScore = _typeWormBoppersArcade.GetField("score", bf);
                        }
                        if (wormType != null)
                        {
                            _miWormIsUp = wormType.GetMethod("IsUp", bf);
                            _miWormIsAWorm = wormType.GetMethod("IsAWorm", bf);
                            _miWormOwnerWacked = wormType.GetMethod("OwnerWacked", bf);
                            _fiWormIsWacking = wormType.GetField("bIsWacking", bf);
                        }

                        _typeMoonComputerMinigame = a.GetType("MissionToTheMoonComputerMinigame");
                        _typeUIMoonComputer = a.GetType("UIMoonComputerMinigame");
                        Type moonGlyphType = a.GetType("UIMoonComputerMinigameGlypth");
                        if (_typeUIMoonComputer != null)
                        {
                            _fiMoonGlyphs = _typeUIMoonComputer.GetField("buttonGlyphs", bf);
                            _fiMoonStop = _typeUIMoonComputer.GetField("bStop", bf);
                            _fiMoonTimer = _typeUIMoonComputer.GetField("timerSeconds", bf);
                            _miMoonOnQuickTimeClicked = _typeUIMoonComputer.GetMethod("OnQuickTimeButtonClicked", bf);
                        }
                        if (moonGlyphType != null)
                        {
                            _fiMoonGlyphImage = moonGlyphType.GetField("glyphImage", bf);
                            _fiMoonGlyphActionName = moonGlyphType.GetField("actionName", bf);
                            _fiMoonGlyphOnComplete = moonGlyphType.GetField("onComplete", bf);
                        }

                        _spaceSecretTypes = new Type[]
                        {
                            a.GetType("SpaceMansionRamp"),
                            a.GetType("SpeedwayArcadeGame"),
                            a.GetType("SpaceTurtleEasterEgg"),
                            a.GetType("AlienSecretTestDoor"),
                            a.GetType("AlienSecretGravityPuzzleBallManager"),
                            a.GetType("AlienSecretIQTest_Balls"),
                            a.GetType("SpaceVoidCrystalPuzzle"),
                            a.GetType("SpaceMuseumMiniBlackHoleTransitionDoor")
                        };
                        _spaceSecretLabels = new string[]
                        {
                            "Space Mansion Geheime Rampe / Eingang",
                            "Space Mansion Geheimraum (Speedway Arcade)",
                            "Space Schildkroeten Easter Egg",
                            "Alien Geheim-Test Tuer",
                            "Alien Gravity-Ball Geheimraum",
                            "Alien IQ-Test Geheimraum",
                            "Space Void Kristall-Puzzle",
                            "Museum Mini-Schwarzes-Loch Tuer"
                        };
                        _spaceSecretCats = new string[]
                        {
                            "Space Secret", "Space Secret", "Space Easter Egg", "Alien Secret",
                            "Alien Secret", "Alien Secret", "Space Puzzle", "Space Secret"
                        };
                    }
                    else if (string.Equals(an, "ArcadeMachine", StringComparison.OrdinalIgnoreCase))
                    {
                        _typeArcadeMachine = a.GetType("ArcadeMachine");
                        if (_typeArcadeMachine != null)
                        {
                            _fiArcadeActionInteract = _typeArcadeMachine.GetField("actionInteract", bf);
                            _fiArcadeUiInstances = _typeArcadeMachine.GetField("uiInstances", bf);
                        }
                    }
                }
            }
            catch { }
        }

        private static object GetFieldVal(object obj, Type t, string name)
        {
            if (obj == null) return null;
            try
            {
                Type tt = t != null ? t : obj.GetType();
                FieldInfo fi = tt.GetField(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                return fi != null ? fi.GetValue(obj) : null;
            }
            catch { return null; }
        }

        private static MinigameEntry MakeMinigameBase(string id, string title, string sub)
        {
            MinigameEntry e = new MinigameEntry();
            e.Id = id;
            e.Title = title;
            e.Subtitle = sub;
            e.NearestDistance = 99999f;
            return e;
        }

        private void EvalProximityAndActive(MinigameEntry entry, Type compType, bool hasPlayerPos, Vector3 playerPos, float nearbyDist, Func<UnityEngine.Object, bool> activePred, Func<UnityEngine.Object, string> statusPred)
        {
            if (compType == null) return;
            try
            {
                UnityEngine.Object[] objs = UnityEngine.Object.FindObjectsOfType(compType);
                if (objs == null) return;
                for (int i = 0; i < objs.Length; i++)
                {
                    Component c = objs[i] as Component;
                    if (c == null || !c.gameObject.activeInHierarchy) continue;
                    entry.HasSceneInstance = true;
                    float dist = hasPlayerPos ? Vector3.Distance(playerPos, c.transform.position) : 99999f;
                    bool isAct = activePred != null && activePred(c);
                    if (isAct)
                    {
                        entry.IsActivePlaying = true;
                        entry.ActiveTarget = c;
                        entry.NearestPos = c.transform.position;
                        entry.NearestDistance = dist;
                        if (statusPred != null) entry.LiveStatus = statusPred(c);
                        return;
                    }
                    if (dist < entry.NearestDistance)
                    {
                        entry.NearestDistance = dist;
                        entry.NearestPos = c.transform.position;
                        entry.ActiveTarget = c;
                    }
                }
                if (!entry.IsActivePlaying && entry.HasSceneInstance)
                {
                    entry.IsNearby = (entry.NearestDistance <= nearbyDist);
                    entry.LiveStatus = entry.IsNearby
                        ? string.Format("In der Naehe ({0:F1}m)", entry.NearestDistance)
                        : string.Format("Gefunden ({0:F0}m entfernt)", entry.NearestDistance);
                }
            }
            catch { }
        }

        private void RefreshMinigameCatalog(bool forceScan)
        {
            if (!forceScan && Time.unscaledTime - _lastMinigameScanTime < 0.25f) return;
            _lastMinigameScanTime = Time.unscaledTime;
            InitOptionalGameReflection();

            PlayerController localPc = GetLocalPlayerController();
            PlayerCharacter localChar = localPc != null ? localPc.GetPlayerCharacter() : null;
            bool hasPos = (localChar != null);
            Vector3 playerPos = hasPos ? localChar.GetPlayerPosition() : Vector3.zero;

            List<MinigameEntry> list = new List<MinigameEntry>();

            // 1. Space Speedway Arcade (Screenshot Minigame!)
            MinigameEntry eSpeedway = MakeMinigameBase("speedway", "Space Speedway Arcade (Laser-Ausweichen)", "Weicht Laser-Kugeln automatisch & endlos auf den Spuren aus");
            EvalProximityAndActive(eSpeedway, _typeSpeedwayArcadeGame, hasPos, playerPos, 6.5f,
                delegate(UnityEngine.Object o)
                {
                    if (localPc == null || _fiSpeedwayCurrentController == null) return false;
                    PlayerController pc = _fiSpeedwayCurrentController.GetValue(o) as PlayerController;
                    return pc != null && pc == localPc;
                },
                delegate(UnityEngine.Object o)
                {
                    int lane = 1;
                    Transform[] arr = _fiSpeedwayBikePositions != null ? _fiSpeedwayBikePositions.GetValue(o) as Transform[] : null;
                    int total = arr != null ? arr.Length : 3;
                    if (arr != null && arr.Length > 0)
                    {
                        HawkNetworkBehaviour nb = o as HawkNetworkBehaviour;
                        if (nb != null && nb.networkObject != null && nb.networkObject.IsServer() && _fiSpeedwayBikePos != null)
                        {
                            lane = Convert.ToInt32(_fiSpeedwayBikePos.GetValue(o)) + 1;
                        }
                        else
                        {
                            lane = DetectSpeedwayBikeLane(o, arr) + 1;
                        }
                    }
                    string scoreTxt = "";
                    try
                    {
                        object tm = _fiSpeedwayScoreText != null ? _fiSpeedwayScoreText.GetValue(o) : null;
                        if (tm != null)
                        {
                            PropertyInfo pi = tm.GetType().GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
                            if (pi != null) scoreTxt = " | Score: " + (pi.GetValue(tm, null) ?? "");
                        }
                    }
                    catch { }
                    return "IM SPIEL | Spur " + lane + "/" + total + scoreTxt;
                });
            if (!eSpeedway.HasSceneInstance) eSpeedway.LiveStatus = _typeSpeedwayArcadeGame == null ? "Space-Map noch nicht geladen" : "Nicht in aktueller Szene";
            list.Add(eSpeedway);

            // 2. G-Force Arcade
            MinigameEntry eGForce = MakeMinigameBase("gforce", "Space G-Force Arcade (QTE Booster)", "Haelt den G-Force Balken automatisch hoch & verhindert Rauswurf");
            EvalProximityAndActive(eGForce, _typeGForceArcadeGame, hasPos, playerPos, 6.5f,
                delegate(UnityEngine.Object o)
                {
                    if (localPc == null || _fiGForceController == null) return false;
                    PlayerController pc = _fiGForceController.GetValue(o) as PlayerController;
                    return pc != null && pc == localPc;
                },
                delegate(UnityEngine.Object o) { return "IM SPIEL | G-Force QTE aktiv"; });
            if (_typeUIGForceArcadeGame != null && localPc != null)
            {
                try
                {
                    UnityEngine.Object[] uis = UnityEngine.Object.FindObjectsOfType(_typeUIGForceArcadeGame);
                    if (uis != null)
                    {
                        for (int i = 0; i < uis.Length; i++)
                        {
                            UIPlayerBasedCanvas pbc = uis[i] as UIPlayerBasedCanvas;
                            if (pbc != null && pbc.GetPlayerController() == localPc)
                            {
                                eGForce.IsActivePlaying = true;
                                eGForce.ActiveUi = uis[i];
                                if (_fiUIGForceScore != null)
                                {
                                    eGForce.LiveStatus = "IM SPIEL | Score: " + _fiUIGForceScore.GetValue(uis[i]);
                                }
                                break;
                            }
                        }
                    }
                }
                catch { }
            }
            if (!eGForce.HasSceneInstance && !eGForce.IsActivePlaying) eGForce.LiveStatus = _typeGForceArcadeGame == null ? "Space-Map noch nicht geladen" : "Nicht in aktueller Szene";
            list.Add(eGForce);

            // 3. Worm Boppers Arcade
            MinigameEntry eWorm = MakeMinigameBase("wormboppers", "Space Worm Boppers (Auto-Schlagen)", "Schlaegt echte Wuermer automatisch & ignoriert Fallen");
            EvalProximityAndActive(eWorm, _typeWormBoppersArcade, hasPos, playerPos, 6.5f,
                delegate(UnityEngine.Object o)
                {
                    if (localPc == null || _fiWormActionEnter == null) return false;
                    ActionEnterExitInteract ae = _fiWormActionEnter.GetValue(o) as ActionEnterExitInteract;
                    return ae != null && ae.GetDriverController() == localPc;
                },
                delegate(UnityEngine.Object o)
                {
                    int sc = _fiWormScore != null ? Convert.ToInt32(_fiWormScore.GetValue(o)) : 0;
                    return "IM SPIEL | Punkte: " + sc;
                });
            if (!eWorm.HasSceneInstance) eWorm.LiveStatus = _typeWormBoppersArcade == null ? "Space-Map noch nicht geladen" : "Nicht in aktueller Szene";
            list.Add(eWorm);

            // 4. Moon Computer Minigame
            MinigameEntry eMoon = MakeMinigameBase("moonpc", "Moon Computer Terminal (QTE Auto-Hack)", "Loest Terminal-Tasten im Mond/Space Computer automatisch");
            EvalProximityAndActive(eMoon, _typeMoonComputerMinigame, hasPos, playerPos, 6.5f,
                delegate(UnityEngine.Object o) { return false; },
                null);
            if (_typeUIMoonComputer != null && localPc != null)
            {
                try
                {
                    UnityEngine.Object[] uis = UnityEngine.Object.FindObjectsOfType(_typeUIMoonComputer);
                    if (uis != null)
                    {
                        for (int i = 0; i < uis.Length; i++)
                        {
                            UIPlayerBasedCanvas pbc = uis[i] as UIPlayerBasedCanvas;
                            if (pbc != null && pbc.GetPlayerController() == localPc)
                            {
                                bool bStop = _fiMoonStop != null && Convert.ToBoolean(_fiMoonStop.GetValue(uis[i]));
                                if (!bStop)
                                {
                                    eMoon.IsActivePlaying = true;
                                    eMoon.ActiveUi = uis[i];
                                    eMoon.LiveStatus = "IM SPIEL | Terminal QTE aktiv";
                                    break;
                                }
                            }
                        }
                    }
                }
                catch { }
            }
            if (!eMoon.HasSceneInstance && !eMoon.IsActivePlaying) eMoon.LiveStatus = _typeMoonComputerMinigame == null ? "Space-Map noch nicht geladen" : "Nicht in aktueller Szene";
            list.Add(eMoon);

            // 5. Cow Ride Machine
            MinigameEntry eCow = MakeMinigameBase("cowride", "Cow Ride Bulle (QTE Auto-Balance)", "Drueckt die QTE-Tasten auf dem mechanischen Bullen automatisch");
            EvalProximityAndActive(eCow, typeof(CowRideMachine), hasPos, playerPos, 6.5f,
                delegate(UnityEngine.Object o)
                {
                    if (localPc == null) return false;
                    ActionEnterExitInteract ae = GetFieldVal(o, typeof(CowRideMachine), "actionEnterExitInteract") as ActionEnterExitInteract;
                    return ae != null && ae.GetDriverController() == localPc;
                },
                delegate(UnityEngine.Object o) { return "IM SPIEL | Bullen-QTE aktiv"; });
            list.Add(eCow);

            // 6. Disco Dance Floor
            MinigameEntry eDisco = MakeMinigameBase("discodance", "Disco Tanzflaeche (Auto-Felder)", "Laeuft automatisch auf leuchtende Disco-Felder im Takt");
            EvalProximityAndActive(eDisco, typeof(DiscoDanceFloor), hasPos, playerPos, 14f,
                delegate(UnityEngine.Object o)
                {
                    if (localPc == null) return false;
                    IList inUse = GetFieldVal(o, typeof(DiscoDanceFloor), "inUse") as IList;
                    return inUse != null && inUse.Contains(localPc);
                },
                delegate(UnityEngine.Object o) { return "IM SPIEL | Disco-Runde aktiv"; });
            list.Add(eDisco);

            // 7. Puzzle Temple Simon Says
            MinigameEntry eSimon = MakeMinigameBase("simonsays", "Tempel Simon Says (Auto-Loeser)", "Loest die Symbol-Sequenzen im Dschungel-Tempel automatisch");
            EvalProximityAndActive(eSimon, typeof(PuzzleTempleSimpleSimonSays), hasPos, playerPos, 16f,
                delegate(UnityEngine.Object o)
                {
                    object bCompObj = GetFieldVal(o, typeof(PuzzleTempleSimpleSimonSays), "bComplete");
                    bool comp = bCompObj != null && Convert.ToBoolean(bCompObj);
                    if (comp || !hasPos) return false;
                    Component c = o as Component;
                    return c != null && Vector3.Distance(playerPos, c.transform.position) <= 14f;
                },
                delegate(UnityEngine.Object o)
                {
                    int lvl = Convert.ToInt32(GetFieldVal(o, typeof(PuzzleTempleSimpleSimonSays), "level") ?? 0) + 1;
                    return "BEREIT | Level " + lvl;
                });
            list.Add(eSimon);

            // 8. Strength Test
            MinigameEntry eStrength = MakeMinigameBase("strengthtest", "Hau den Lukas (Auto-Glocke)", "Laesst den Gewicht-Block direkt zur Glocke hochschnellen");
            EvalProximityAndActive(eStrength, typeof(StrengthTest), hasPos, playerPos, 6.5f, null, null);
            list.Add(eStrength);

            // 9. Fishing Rod
            MinigameEntry eFish = MakeMinigameBase("fishing", "Angeln (Auto-Biss & Einholen)", "Schlaegt bei Fischbiss automatisch an & hilft beim Einholen");
            EvalProximityAndActive(eFish, typeof(FishingRod), hasPos, playerPos, 4f,
                delegate(UnityEngine.Object o)
                {
                    Component c = o as Component;
                    if (c == null || !hasPos || Vector3.Distance(playerPos, c.transform.position) > 4.2f) return false;
                    object bFish = GetFieldVal(o, typeof(FishingRod), "bIsFishing");
                    object bCatch = GetFieldVal(o, typeof(FishingRod), "bIsCatching");
                    return (bFish != null && Convert.ToBoolean(bFish)) || (bCatch != null && Convert.ToBoolean(bCatch));
                },
                delegate(UnityEngine.Object o)
                {
                    object bCatch = GetFieldVal(o, typeof(FishingRod), "bIsCatching");
                    return (bCatch != null && Convert.ToBoolean(bCatch)) ? "IM SPIEL | Fisch am Haken!" : "IM SPIEL | Wartet auf Biss...";
                });
            list.Add(eFish);

            // 10. Classic Arcade Machine
            MinigameEntry eClassic = MakeMinigameBase("classicarcade", "Klassischer Arcade-Automat (Erkennung)", "Plumbers / Super Shopping / Wobbly Run Automat");
            EvalProximityAndActive(eClassic, _typeArcadeMachine, hasPos, playerPos, 5.5f,
                delegate(UnityEngine.Object o)
                {
                    if (localPc == null || _fiArcadeUiInstances == null) return false;
                    IDictionary dict = _fiArcadeUiInstances.GetValue(o) as IDictionary;
                    return dict != null && dict.Contains(localPc);
                },
                delegate(UnityEngine.Object o) { return "IM SPIEL | Arcade UI offen"; });
            list.Add(eClassic);

            // Sort: ActivePlaying -> RunningBot -> Nearby -> HasSceneInstance -> Default order
            list.Sort(delegate(MinigameEntry a, MinigameEntry b)
            {
                int ra = GetMinigameSortRank(a);
                int rb = GetMinigameSortRank(b);
                if (ra != rb) return ra.CompareTo(rb);
                return a.NearestDistance.CompareTo(b.NearestDistance);
            });

            _minigameEntries.Clear();
            _minigameEntries.AddRange(list);

            _detectedActiveMinigameId = "";
            for (int i = 0; i < _minigameEntries.Count; i++)
            {
                if (_minigameEntries[i].IsActivePlaying)
                {
                    _detectedActiveMinigameId = _minigameEntries[i].Id;
                    break;
                }
            }
            if (string.IsNullOrEmpty(_detectedActiveMinigameId))
            {
                for (int i = 0; i < _minigameEntries.Count; i++)
                {
                    if (_minigameEntries[i].IsNearby && _minigameEntries[i].NearestDistance <= 4.5f)
                    {
                        _detectedActiveMinigameId = _minigameEntries[i].Id;
                        break;
                    }
                }
            }
        }

        private int GetMinigameSortRank(MinigameEntry e)
        {
            if (e.IsActivePlaying) return 0;
            if (e.Id == _runningBotId) return 1;
            if (e.IsNearby) return 2;
            if (e.HasSceneInstance) return 3;
            return 4;
        }

        private void UpdateMinigameDetectionAndBots(bool isFixed)
        {
            if (!isFixed && (_menuVisible || !string.IsNullOrEmpty(_runningBotId)))
            {
                RefreshMinigameCatalog(false);
            }

            if (string.IsNullOrEmpty(_runningBotId)) return;

            PlayerController localPc = GetLocalPlayerController();
            PlayerCharacter localChar = localPc != null ? localPc.GetPlayerCharacter() : null;
            if (localPc == null || localChar == null || localChar.IsDead())
            {
                StopActiveMinigameBot("Minispiel-Bot gestoppt (Spieler gestorben)!");
                return;
            }

            MinigameEntry active = FindMinigameById(_runningBotId);
            if (active == null) return;

            if (active.IsActivePlaying)
            {
                _botWasSeatedInActiveGame = true;
            }
            else if (_botWasSeatedInActiveGame && (_runningBotId == "speedway" || _runningBotId == "gforce" || _runningBotId == "wormboppers" || _runningBotId == "moonpc" || _runningBotId == "cowride" || _runningBotId == "discodance"))
            {
                StopActiveMinigameBot("Minispiel-Bot gestoppt (Runde beendet / ausgeschieden)!");
                return;
            }

            if (_runningBotId == "speedway")
            {
                if (active.IsActivePlaying && active.ActiveTarget != null)
                {
                    StepSpeedwayBot(active.ActiveTarget as MonoBehaviour);
                }
                return;
            }

            if (isFixed) return;

            if (_runningBotId == "gforce")
            {
                StepGForceBot(active.ActiveUi);
            }
            else if (_runningBotId == "wormboppers")
            {
                if (active.IsActivePlaying && active.ActiveTarget != null) StepWormBoppersBot(active.ActiveTarget);
            }
            else if (_runningBotId == "moonpc")
            {
                if (active.IsActivePlaying && active.ActiveUi != null) StepMoonComputerBot(active.ActiveUi);
            }
            else if (_runningBotId == "cowride")
            {
                if (active.IsActivePlaying && active.ActiveTarget != null) StepCowRideBot(active.ActiveTarget as CowRideMachine, localPc);
            }
            else if (_runningBotId == "discodance")
            {
                if (active.IsActivePlaying && active.ActiveTarget != null) StepDiscoFloorBot(active.ActiveTarget as DiscoDanceFloor, localPc, localChar);
            }
            else if (_runningBotId == "simonsays")
            {
                if (active.ActiveTarget != null) StepSimonSaysBot(active.ActiveTarget as PuzzleTempleSimpleSimonSays, localChar);
            }
            else if (_runningBotId == "strengthtest")
            {
                if (active.ActiveTarget != null) StepStrengthTestBot(active.ActiveTarget as StrengthTest);
            }
            else if (_runningBotId == "fishing")
            {
                if (active.ActiveTarget != null) StepFishingBot(active.ActiveTarget as FishingRod);
            }
        }

        private static Vector3 ProjectPointOnSegment(Vector3 a, Vector3 b, Vector3 p, out float along, out float segLen)
        {
            Vector3 ab = b - a;
            segLen = ab.magnitude;
            if (segLen < 0.0001f)
            {
                along = 0f;
                return a;
            }
            Vector3 dir = ab / segLen;
            along = Vector3.Dot(p - a, dir);
            float clamped = Mathf.Clamp(along, 0f, segLen);
            return a + dir * clamped;
        }

        private int DetectSpeedwayBikeLane(UnityEngine.Object sw, Transform[] bikePositions)
        {
            if (sw == null || bikePositions == null || bikePositions.Length == 0) return 0;
            Vector3 refPos = Vector3.zero;
            bool hasRef = false;
            Rigidbody rb = _fiSpeedwayBikeRb != null ? _fiSpeedwayBikeRb.GetValue(sw) as Rigidbody : null;
            if (rb != null) { refPos = rb.position; hasRef = true; }
            else
            {
                Transform hitTr = _fiSpeedwayPlayerHitTransform != null ? _fiSpeedwayPlayerHitTransform.GetValue(sw) as Transform : null;
                if (hitTr != null) { refPos = hitTr.position; hasRef = true; }
            }
            if (!hasRef) return 0;
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < bikePositions.Length; i++)
            {
                if (bikePositions[i] == null) continue;
                float d = Vector3.Distance(refPos, bikePositions[i].position);
                if (d < bestD)
                {
                    bestD = d;
                    best = i;
                }
            }
            return best;
        }

        private void StepSpeedwayBot(MonoBehaviour sw)
        {
            if (sw == null || _fiSpeedwayBikePositions == null || _fiSpeedwayBulletLines == null || _fiSpeedwayBikePos == null) return;
            try
            {
                Transform[] bikePositions = _fiSpeedwayBikePositions.GetValue(sw) as Transform[];
                Array bulletLines = _fiSpeedwayBulletLines.GetValue(sw) as Array;
                if (bikePositions == null || bikePositions.Length < 2 || bulletLines == null || bulletLines.Length < 2) return;

                int laneCount = bikePositions.Length;
                HawkNetworkBehaviour nb = sw as HawkNetworkBehaviour;
                bool isHost = (nb != null && nb.networkObject != null && nb.networkObject.IsServer());
                int curLane = isHost
                    ? Mathf.Clamp(Convert.ToInt32(_fiSpeedwayBikePos.GetValue(sw)), 0, laneCount - 1)
                    : DetectSpeedwayBikeLane(sw, bikePositions);
                float speed = _fiSpeedwayCurrentSpeed != null ? Convert.ToSingle(_fiSpeedwayCurrentSpeed.GetValue(sw)) : 10f;
                float effSpeed = Mathf.Max(speed, 2.5f);
                Transform hitTr = _fiSpeedwayPlayerHitTransform != null ? _fiSpeedwayPlayerHitTransform.GetValue(sw) as Transform : null;
                Rigidbody bikeRb = _fiSpeedwayBikeRb != null ? _fiSpeedwayBikeRb.GetValue(sw) as Rigidbody : null;
                float hitRadius = _fiSpeedwayPlayerHitRadius != null ? Convert.ToSingle(_fiSpeedwayPlayerHitRadius.GetValue(sw)) : 0.7f;

                int lineCount = bulletLines.Length;
                Vector3[] lineStarts = new Vector3[lineCount];
                Vector3[] lineEnds = new Vector3[lineCount];
                int[] lineToLane = new int[lineCount];

                Vector3 minB = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                Vector3 maxB = new Vector3(float.MinValue, float.MinValue, float.MinValue);

                for (int li = 0; li < lineCount; li++)
                {
                    object lineObj = bulletLines.GetValue(li);
                    Transform ts = _fiBulletLineStart != null ? _fiBulletLineStart.GetValue(lineObj) as Transform : null;
                    Transform te = _fiBulletLineEnd != null ? _fiBulletLineEnd.GetValue(lineObj) as Transform : null;
                    if (ts == null || te == null) continue;
                    lineStarts[li] = ts.position;
                    lineEnds[li] = te.position;

                    minB = Vector3.Min(minB, Vector3.Min(lineStarts[li], lineEnds[li]));
                    maxB = Vector3.Max(maxB, Vector3.Max(lineStarts[li], lineEnds[li]));

                    int bestLane = 0;
                    float bestLaneDist = float.MaxValue;
                    for (int k = 0; k < laneCount; k++)
                    {
                        if (bikePositions[k] == null) continue;
                        float al, sl;
                        Vector3 cp = ProjectPointOnSegment(lineStarts[li], lineEnds[li], bikePositions[k].position, out al, out sl);
                        float d = Vector3.Distance(cp, bikePositions[k].position);
                        if (d < bestLaneDist)
                        {
                            bestLaneDist = d;
                            bestLane = k;
                        }
                    }
                    lineToLane[li] = bestLane;
                }

                float laneSep = 1.4f;
                if (laneCount >= 2 && bikePositions[0] != null && bikePositions[1] != null)
                {
                    laneSep = Mathf.Max(0.8f, Vector3.Distance(bikePositions[0].position, bikePositions[1].position));
                }

                // Collect active bullets from Host spawnedBullets + Physics OverlapBox (also works on Client!)
                List<Vector3> bulletPosList = new List<Vector3>();
                HashSet<int> seenIds = new HashSet<int>();

                IList spawnedList = _fiSpeedwaySpawnedBullets != null ? _fiSpeedwaySpawnedBullets.GetValue(sw) as IList : null;
                if (spawnedList != null)
                {
                    for (int i = 0; i < spawnedList.Count; i++)
                    {
                        Component bc = spawnedList[i] as Component;
                        if (bc == null) continue;
                        if (seenIds.Add(bc.gameObject.GetInstanceID()))
                        {
                            bulletPosList.Add(bc.transform.position);
                        }
                    }
                }

                Vector3 boxCenter = (minB + maxB) * 0.5f;
                Vector3 halfExtents = (maxB - minB) * 0.5f + new Vector3(laneSep + 1.5f, 2.5f, laneSep + 1.5f);
                Collider[] cols = Physics.OverlapBox(boxCenter, halfExtents, Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
                if (cols != null)
                {
                    for (int i = 0; i < cols.Length; i++)
                    {
                        Collider col = cols[i];
                        if (col == null) continue;
                        Rigidbody crb = col.attachedRigidbody;
                        if (crb == null) continue;
                        if (bikeRb != null && crb == bikeRb) continue;
                        if (crb.transform.IsChildOf(sw.transform)) continue;
                        if (crb.GetComponentInParent<PlayerCharacter>() != null) continue;
                        if (crb.GetComponentInParent<PlayerVehicle>() != null) continue;
                        if (!seenIds.Add(crb.gameObject.GetInstanceID())) continue;
                        bulletPosList.Add(crb.position);
                    }
                }

                float[] laneMinEta = new float[laneCount];
                bool[] laneBlockedNow = new bool[laneCount];
                for (int l = 0; l < laneCount; l++) laneMinEta[l] = 999f;

                float immediateWindowDist = Mathf.Max(1.45f, hitRadius + effSpeed * 0.17f);
                float maxPerp = Mathf.Max(0.75f, laneSep * 0.46f);

                for (int bi = 0; bi < bulletPosList.Count; bi++)
                {
                    Vector3 bp = bulletPosList[bi];
                    int matchLine = -1;
                    float matchPerp = float.MaxValue;
                    float matchAlong = 0f;
                    float matchLen = 1f;

                    for (int li = 0; li < lineCount; li++)
                    {
                        float al, sl;
                        Vector3 proj = ProjectPointOnSegment(lineStarts[li], lineEnds[li], bp, out al, out sl);
                        if (al < -0.5f || al > sl + 1.2f) continue;
                        float pd = Vector3.Distance(proj, bp);
                        if (pd < maxPerp && pd < matchPerp)
                        {
                            matchPerp = pd;
                            matchLine = li;
                            matchAlong = al;
                            matchLen = sl;
                        }
                    }

                    if (matchLine < 0) continue;
                    int lane = lineToLane[matchLine];
                    Vector3 targetPt = hitTr != null ? hitTr.position : (bikePositions[lane] != null ? bikePositions[lane].position : lineEnds[matchLine]);
                    float bikeAl, dummyLen;
                    ProjectPointOnSegment(lineStarts[matchLine], lineEnds[matchLine], targetPt, out bikeAl, out dummyLen);

                    float distToBike = bikeAl - matchAlong;
                    if (distToBike < -(Mathf.Max(0.5f, hitRadius) + 0.65f)) continue; // already passed safely

                    float eta = distToBike <= hitRadius ? 0f : Mathf.Max(0f, (distToBike - hitRadius) / effSpeed);
                    if (eta < laneMinEta[lane]) laneMinEta[lane] = eta;
                    if (distToBike <= immediateWindowDist) laneBlockedNow[lane] = true;
                }

                // Only step into adjacent lanes not blocked right next to the player
                bool[] reachable = new bool[laneCount];
                reachable[curLane] = true;
                for (int l = curLane - 1; l >= 0; l--)
                {
                    if (!laneBlockedNow[l]) reachable[l] = true; else break;
                }
                for (int l = curLane + 1; l < laneCount; l++)
                {
                    if (!laneBlockedNow[l]) reachable[l] = true; else break;
                }

                int bestTarget = curLane;
                if (laneBlockedNow[curLane] || laneMinEta[curLane] < 0.72f)
                {
                    float bestScore = -99999f;
                    int centerLane = laneCount / 2;
                    for (int l = 0; l < laneCount; l++)
                    {
                        if (!reachable[l]) continue;
                        float score = laneMinEta[l];
                        if (laneBlockedNow[l]) score -= 5000f;
                        if (l == centerLane) score += 0.08f;
                        if (l == curLane) score += 0.04f;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestTarget = l;
                        }
                    }
                }

                if (bestTarget == curLane) return;

                HawkNetworkBehaviour sendNb = sw as HawkNetworkBehaviour;
                bool sendHost = (sendNb != null && sendNb.networkObject != null && sendNb.networkObject.IsServer());
                float cooldown = sendHost ? 0.045f : (laneMinEta[curLane] < 0.25f ? 0.06f : 0.11f);
                if (Time.unscaledTime - _lastSpeedwayMoveTime < cooldown) return;

                sbyte stepDir = (sbyte)(bestTarget < curLane ? -1 : 1);
                if (sendHost && _miSpeedwayServerMoveBike != null)
                {
                    _miSpeedwayServerMoveBike.Invoke(sw, new object[] { stepDir });
                    _lastSpeedwayMoveTime = Time.unscaledTime;
                }
                else if (sendNb != null && sendNb.networkObject != null && _fiSpeedwayRpcInput != null && _typeSpeedwayInput != null)
                {
                    object inputObj = Activator.CreateInstance(_typeSpeedwayInput);
                    if (_fiSpeedwayInputLeft != null) _fiSpeedwayInputLeft.SetValue(inputObj, stepDir < 0);
                    if (_fiSpeedwayInputRight != null) _fiSpeedwayInputRight.SetValue(inputObj, stepDir > 0);
                    IHawkMessage msg = inputObj as IHawkMessage;
                    if (msg != null)
                    {
                        byte rpcId = Convert.ToByte(_fiSpeedwayRpcInput.GetValue(sw));
                        ArraySegment<byte> payload = SerializerDeserializerExtensions.SerializeNonAlloc(msg);
                        sendNb.networkObject.SendRPC(rpcId, RPCRecievers.Server, (object)payload);
                        _lastSpeedwayMoveTime = Time.unscaledTime;
                    }
                }
            }
            catch { }
        }

        private void StepGForceBot(UnityEngine.Object uiObj)
        {
            if (uiObj == null) return;
            try
            {
                bool started = _fiUIGForceGameStarted != null && Convert.ToBoolean(_fiUIGForceGameStarted.GetValue(uiObj));
                if (!started) return;
                if (_fiUIGForceGameValue != null)
                {
                    float cur = Convert.ToSingle(_fiUIGForceGameValue.GetValue(uiObj));
                    if (cur < 0.88f) _fiUIGForceGameValue.SetValue(uiObj, 0.96f);
                }
                if (_fiUIGForcePlayerHit != null)
                {
                    bool hit = Convert.ToBoolean(_fiUIGForcePlayerHit.GetValue(uiObj));
                    if (!hit) _fiUIGForcePlayerHit.SetValue(uiObj, true);
                }
            }
            catch { }
        }

        private void StepWormBoppersBot(UnityEngine.Object wbObj)
        {
            if (wbObj == null || _fiWormWorms == null || _miWormIsUp == null || _miWormIsAWorm == null || _miWormOwnerWacked == null) return;
            if (Time.unscaledTime - _lastBotActionTime < 0.08f) return;
            try
            {
                Array worms = _fiWormWorms.GetValue(wbObj) as Array;
                if (worms == null) return;
                for (int i = 0; i < worms.Length; i++)
                {
                    object worm = worms.GetValue(i);
                    if (worm == null) continue;
                    bool isUp = Convert.ToBoolean(_miWormIsUp.Invoke(worm, null));
                    bool isWorm = Convert.ToBoolean(_miWormIsAWorm.Invoke(worm, null));
                    bool isWacking = _fiWormIsWacking != null && Convert.ToBoolean(_fiWormIsWacking.GetValue(worm));
                    if (isUp && isWorm && !isWacking)
                    {
                        _miWormOwnerWacked.Invoke(worm, null);
                        _lastBotActionTime = Time.unscaledTime;
                        break;
                    }
                }
            }
            catch { }
        }

        private void StepMoonComputerBot(UnityEngine.Object uiObj)
        {
            if (uiObj == null || _fiMoonGlyphs == null || _miMoonOnQuickTimeClicked == null) return;
            if (Time.unscaledTime - _lastBotActionTime < 0.12f) return;
            try
            {
                bool stopped = _fiMoonStop != null && Convert.ToBoolean(_fiMoonStop.GetValue(uiObj));
                if (stopped) return;
                Array glyphs = _fiMoonGlyphs.GetValue(uiObj) as Array;
                if (glyphs == null) return;
                for (int i = 0; i < glyphs.Length; i++)
                {
                    object g = glyphs.GetValue(i);
                    Component gc = g as Component;
                    if (gc == null || !gc.gameObject.activeInHierarchy) continue;
                    string actName = _fiMoonGlyphActionName != null ? (_fiMoonGlyphActionName.GetValue(g) as string) : null;
                    object onComp = _fiMoonGlyphOnComplete != null ? _fiMoonGlyphOnComplete.GetValue(g) : null;
                    UnityEngine.UI.Image img = _fiMoonGlyphImage != null ? (_fiMoonGlyphImage.GetValue(g) as UnityEngine.UI.Image) : null;
                    if (!string.IsNullOrEmpty(actName) && onComp != null && (img == null || img.enabled))
                    {
                        _miMoonOnQuickTimeClicked.Invoke(uiObj, new object[] { g, true });
                        _lastBotActionTime = Time.unscaledTime;
                        break;
                    }
                }
            }
            catch { }
        }

        private void StepCowRideBot(CowRideMachine cow, PlayerController localPc)
        {
            if (cow == null || localPc == null) return;
            if (Time.unscaledTime - _lastBotActionTime < 0.14f) return;
            try
            {
                IDictionary uiDic = GetFieldVal(cow, typeof(CowRideMachine), "uiDic") as IDictionary;
                if (uiDic == null || !uiDic.Contains(localPc)) return;
                UIPlayerBasedCowRideMachine ui = uiDic[localPc] as UIPlayerBasedCowRideMachine;
                if (ui == null || !ui.IsGlythShowing()) return;

                UnityEngine.UI.Image glythImg = GetFieldVal(ui, typeof(UIPlayerBasedCowRideMachine), "glythImage") as UnityEngine.UI.Image;
                if (glythImg == null || glythImg.sprite == null) return;

                string[] actions = GetFieldVal(null, typeof(CowRideMachine), "Action_Quicktime_Events") as string[];
                PlayerControllerInputManager im = localPc.GetPlayerControllerInputManager();
                if (actions == null || im == null) return;
                Rewired.Player rwp = im.GetRewiredPlayer();
                if (rwp == null) return;

                for (int i = 0; i < actions.Length; i++)
                {
                    Sprite expected = InputGlyphs.GetGlyph(rwp, actions[i]);
                    if (expected != null && expected == glythImg.sprite)
                    {
                        _botRewiredActionName = actions[i];
                        _botRewiredFrame = Time.frameCount;
                        _lastBotActionTime = Time.unscaledTime;
                        break;
                    }
                }
            }
            catch { }
        }

        private void StepDiscoFloorBot(DiscoDanceFloor disco, PlayerController localPc, PlayerCharacter localChar)
        {
            if (disco == null || localPc == null || localChar == null) return;
            if (Time.unscaledTime - _lastBotActionTime < 0.22f) return;
            try
            {
                DiscoDanceFloorPlayer[] fPlayers = GetFieldVal(disco, typeof(DiscoDanceFloor), "floorPlayers") as DiscoDanceFloorPlayer[];
                if (fPlayers == null) return;
                DiscoDanceFloorGrid targetGrid = null;
                for (int i = 0; i < fPlayers.Length; i++)
                {
                    DiscoDanceFloorPlayer fp = fPlayers[i];
                    if (fp == null) continue;
                    PlayerController ctrl = GetFieldVal(fp, typeof(DiscoDanceFloorPlayer), "controllerInUse") as PlayerController;
                    if (ctrl == localPc)
                    {
                        targetGrid = GetFieldVal(fp, typeof(DiscoDanceFloorPlayer), "grid") as DiscoDanceFloorGrid;
                        break;
                    }
                }
                if (targetGrid == null) return;

                DiscoDanceFloorTile[] tiles = GetFieldVal(targetGrid, typeof(DiscoDanceFloorGrid), "tiles") as DiscoDanceFloorTile[];
                if (tiles == null) return;

                DiscoDanceFloorTile bestTile = null;
                ulong bestTimestep = ulong.MaxValue;
                for (int i = 0; i < tiles.Length; i++)
                {
                    DiscoDanceFloorTile t = tiles[i];
                    if (t == null || !t.gameObject.activeInHierarchy) continue;
                    ulong ts = Convert.ToUInt64(GetFieldVal(t, typeof(DiscoDanceFloorTile), "litTimestep") ?? 0UL);
                    object cor = GetFieldVal(t, typeof(DiscoDanceFloorTile), "litCoroutine");
                    if ((ts > 0UL || cor != null) && ts < bestTimestep)
                    {
                        bestTimestep = ts;
                        bestTile = t;
                    }
                }
                if (bestTile != null)
                {
                    float d = Vector3.Distance(localChar.GetPlayerPosition(), bestTile.transform.position);
                    if (d > 0.65f)
                    {
                        TeleportCharacterSafe(localPc, localChar, bestTile.transform.position + Vector3.up * 0.25f, localChar.GetPlayerRotation());
                        _lastBotActionTime = Time.unscaledTime;
                    }
                }
            }
            catch { }
        }

        private void StepSimonSaysBot(PuzzleTempleSimpleSimonSays simon, PlayerCharacter localChar)
        {
            if (simon == null || localChar == null) return;
            if (Time.unscaledTime - _lastBotActionTime < 0.35f) return;
            try
            {
                bool comp = Convert.ToBoolean(GetFieldVal(simon, typeof(PuzzleTempleSimpleSimonSays), "bComplete") ?? false);
                if (comp)
                {
                    StopActiveMinigameBot("Simon Says Puzzle abgeschlossen!");
                    return;
                }
                object stateObj = GetFieldVal(simon, typeof(PuzzleTempleSimpleSimonSays), "sequenceState");
                if (stateObj == null || !stateObj.ToString().ToLowerInvariant().Contains("input"))
                {
                    _lastSimonStepIdx = -1;
                    return;
                }

                Array seqs = GetFieldVal(simon, typeof(PuzzleTempleSimpleSimonSays), "sequences") as Array;
                int level = Convert.ToInt32(GetFieldVal(simon, typeof(PuzzleTempleSimpleSimonSays), "level") ?? 0);
                List<char> pInput = GetFieldVal(simon, typeof(PuzzleTempleSimpleSimonSays), "playerInput") as List<char>;
                PuzzleTempleSymbolButton[] btns = GetFieldVal(simon, typeof(PuzzleTempleSimpleSimonSays), "buttons") as PuzzleTempleSymbolButton[];
                if (seqs == null || level < 0 || level >= seqs.Length || pInput == null || btns == null) return;

                object seqItem = seqs.GetValue(level);
                char[] expectedSeq = GetFieldVal(seqItem, null, "sequence") as char[];
                if (expectedSeq == null || pInput.Count >= expectedSeq.Length) return;

                int stepIdx = level * 1000 + pInput.Count;
                if (stepIdx == _lastSimonStepIdx) return;

                char targetSym = expectedSeq[pInput.Count];
                for (int i = 0; i < btns.Length; i++)
                {
                    if (btns[i] != null && btns[i].GetSymbolKey() == targetSym)
                    {
                        TeleportCharacterSafe(GetLocalPlayerController(), localChar, btns[i].transform.position + Vector3.up * 0.6f, localChar.GetPlayerRotation());
                        _lastSimonStepIdx = stepIdx;
                        _lastBotActionTime = Time.unscaledTime;
                        break;
                    }
                }
            }
            catch { }
        }

        private void StepStrengthTestBot(StrengthTest st)
        {
            if (st == null) return;
            if (Time.unscaledTime - _lastBotActionTime < 0.45f) return;
            try
            {
                Rigidbody nrb = GetFieldVal(st, typeof(StrengthTest), "nodeRigidbody") as Rigidbody;
                Transform endTr = GetFieldVal(st, typeof(StrengthTest), "nodeEnd") as Transform;
                if (nrb != null && endTr != null)
                {
                    nrb.MovePosition(endTr.position);
                    MethodInfo hitMi = typeof(StrengthTest).GetMethod("OnBellHit", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (hitMi != null) hitMi.Invoke(st, null);
                    _lastBotActionTime = Time.unscaledTime;
                }
            }
            catch { }
        }

        private void StepFishingBot(FishingRod rod)
        {
            if (rod == null) return;
            if (Time.unscaledTime - _lastBotActionTime < 0.14f) return;
            try
            {
                UIFishingJob ui = GetFieldVal(rod, typeof(FishingRod), "fishingJobUI") as UIFishingJob;
                if (ui == null) return;

                UnityEngine.UI.Image catchImg = GetFieldVal(ui, typeof(UIFishingJob), "readyToCatchGlythImage") as UnityEngine.UI.Image;
                if (catchImg != null && catchImg.enabled)
                {
                    string act = GetFieldVal(ui, typeof(UIFishingJob), "readyToCatch_ActionName") as string;
                    if (!string.IsNullOrEmpty(act))
                    {
                        _botRewiredActionName = act;
                        _botRewiredFrame = Time.frameCount;
                        _lastBotActionTime = Time.unscaledTime;
                        return;
                    }
                }

                UnityEngine.UI.Image reelImg = GetFieldVal(ui, typeof(UIFishingJob), "readyToRealInGlythImage") as UnityEngine.UI.Image;
                if (reelImg != null && reelImg.enabled)
                {
                    string act = GetFieldVal(ui, typeof(UIFishingJob), "readyToRealIn_ActionName") as string;
                    if (!string.IsNullOrEmpty(act))
                    {
                        _botRewiredActionName = act;
                        _botRewiredFrame = Time.frameCount;
                        _lastBotActionTime = Time.unscaledTime;
                    }
                }
            }
            catch { }
        }

        private void ScanSecrets(bool notify)
        {
            InitOptionalGameReflection();
            _secretsList.Clear();
            List<LocationEntry> raw = new List<LocationEntry>();

            // 1. Named Game.dll secret & puzzle components
            AddSecretByType(raw, typeof(ArcadeBowlingSecret), "Arcade Bowling Geheimraum", "Arcade Secret");
            AddSecretByType(raw, typeof(MineSecretRoom), "Geister-Mine Secret Room", "Mine Secret");
            AddSecretByType(raw, typeof(MineSecretTempleDoor), "Mine Tempel Geheimtuer", "Mine Secret");
            AddSecretByType(raw, typeof(JellyManBasementSecretDoorInteract), "Jelly Man Keller Geheimtuer", "Jelly Secret");
            AddSecretByType(raw, typeof(TempleLiftElevatorSecretDoor), "Tempel Geheim-Lift Tuer", "Tempel Secret");
            AddSecretByType(raw, typeof(BankVaultDoor), "Bank Tresor (Vault Door)", "Tresor Secret");
            AddSecretByType(raw, typeof(PuzzleTempleGoldenBanana), "Tempel Goldene Banane", "Tempel Secret");
            AddSecretByType(raw, typeof(PuzzleTempleSimpleSimonSays), "Tempel Simon Says Puzzle", "Tempel Puzzle");
            AddSecretByType(raw, typeof(PuzzleMaze), "Labyrinth Puzzle (Maze)", "Puzzle Secret");
            AddSecretByType(raw, typeof(FloorPiano), "Geheimes Boden-Klavier (Piano)", "Easter Egg");
            AddSecretByType(raw, typeof(SewerVillageJellyBridgeMachine), "Kanalisation Jelly-Bruecke", "Sewer Secret");
            AddSecretByType(raw, typeof(MountainBaseUFOMission), "Mountain Base UFO Geheimlabor", "UFO / Lab");
            AddSecretByType(raw, typeof(MountainBaseRocketTest), "Mountain Base Raketentest", "UFO / Lab");
            AddSecretByType(raw, typeof(ClothingWizardMagicCapeDoor), "Zauberer-Umhang Geheimtuer", "Magie Secret");
            AddSecretByType(raw, typeof(AncientTrialBeamPillarDoor), "Ancient Trial Tempel-Tuer", "Tempel Secret");

            // 2. Named Space.dll secret & puzzle components (resolved dynamically)
            if (_spaceSecretTypes != null)
            {
                for (int i = 0; i < _spaceSecretTypes.Length; i++)
                {
                    AddSecretByType(raw, _spaceSecretTypes[i], _spaceSecretLabels[i], _spaceSecretCats[i]);
                }
            }

            // 3. Secret / hidden TransitionDoors & Teleporters
            try
            {
                TransitionDoor[] tDoors = UnityEngine.Object.FindObjectsOfType<TransitionDoor>();
                if (tDoors != null)
                {
                    for (int i = 0; i < tDoors.Length; i++)
                    {
                        if (tDoors[i] == null) continue;
                        string n = GetHierarchyHint(tDoors[i].transform);
                        if (!LooksLikeSecretName(n)) continue;
                        AddSecretEntry(raw, FormatSecretName(n, "Geheime Tuer"), "Secret Tuer", tDoors[i].transform.position);
                    }
                }
            }
            catch { }

            try
            {
                TeleportEnter[] tpEnters = UnityEngine.Object.FindObjectsOfType<TeleportEnter>();
                if (tpEnters != null)
                {
                    for (int i = 0; i < tpEnters.Length; i++)
                    {
                        if (tpEnters[i] == null) continue;
                        string n = GetHierarchyHint(tpEnters[i].transform);
                        if (!LooksLikeSecretName(n)) continue;
                        AddSecretEntry(raw, FormatSecretName(n, "Geheim-Teleporter"), "Teleporter", tpEnters[i].transform.position);
                    }
                }
            }
            catch { }

            try
            {
                TeleportExit[] tpExits = UnityEngine.Object.FindObjectsOfType<TeleportExit>();
                if (tpExits != null)
                {
                    for (int i = 0; i < tpExits.Length; i++)
                    {
                        if (tpExits[i] == null) continue;
                        string n = GetHierarchyHint(tpExits[i].transform);
                        if (!LooksLikeSecretName(n)) continue;
                        AddSecretEntry(raw, FormatSecretName(n, "Geheimraum Ausgang"), "Geheimraum", tpExits[i].transform.position);
                    }
                }
            }
            catch { }

            // 4. Special MinimapIcons (UFO / Temple / Lab / Bunker / Secret)
            try
            {
                MinimapIcon[] icons = UnityEngine.Object.FindObjectsOfType<MinimapIcon>();
                if (icons != null)
                {
                    for (int i = 0; i < icons.Length; i++)
                    {
                        if (icons[i] == null) continue;
                        string title = null;
                        try
                        {
                            MinimapIconMapInfo info = icons[i].GetInfoData();
                            if (info != null) title = info.GetTitle();
                        }
                        catch { }
                        if (string.IsNullOrEmpty(title)) title = icons[i].gameObject.name;
                        if (!LooksLikeSecretName(title + " " + icons[i].gameObject.name)) continue;
                        AddSecretEntry(raw, FormatSecretName(title, "Map Secret"), "Map Secret", icons[i].GetIconPosition());
                    }
                }
            }
            catch { }

            // Deduplicate within 7m preferring curated descriptive entries first
            for (int i = 0; i < raw.Count; i++)
            {
                LocationEntry cand = raw[i];
                bool dup = false;
                for (int j = 0; j < _secretsList.Count; j++)
                {
                    if (Vector3.Distance(_secretsList[j].Position, cand.Position) < 7f)
                    {
                        dup = true;
                        break;
                    }
                }
                if (!dup) _secretsList.Add(cand);
            }

            _secretsList.Sort(delegate(LocationEntry a, LocationEntry b)
            {
                int c = string.Compare(a.Category, b.Category, StringComparison.OrdinalIgnoreCase);
                return c != 0 ? c : string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase);
            });

            if (notify) SetStatus(_secretsList.Count + " Secrets in aktueller Welt gefunden!");
        }

        private void AddSecretByType(List<LocationEntry> list, Type compType, string title, string category)
        {
            if (compType == null) return;
            try
            {
                UnityEngine.Object[] objs = UnityEngine.Object.FindObjectsOfType(compType);
                if (objs == null) return;
                for (int i = 0; i < objs.Length; i++)
                {
                    Component c = objs[i] as Component;
                    if (c == null) continue;
                    string label = (objs.Length > 1) ? (title + " #" + (i + 1)) : title;
                    AddSecretEntry(list, label, category, c.transform.position);
                }
            }
            catch { }
        }

        private static void AddSecretEntry(List<LocationEntry> list, string title, string category, Vector3 pos)
        {
            LocationEntry e = new LocationEntry();
            e.Title = title;
            e.Category = category;
            e.Position = pos;
            list.Add(e);
        }

        private static string GetHierarchyHint(Transform tr)
        {
            if (tr == null) return "";
            string s = tr.name;
            Transform p = tr.parent;
            int depth = 0;
            while (p != null && depth < 3)
            {
                s = p.name + " / " + s;
                p = p.parent;
                depth++;
            }
            return s;
        }

        private static bool LooksLikeSecretName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return false;
            string low = raw.ToLowerInvariant();
            return low.Contains("secret") || low.Contains("easter") || low.Contains("mansion")
                || low.Contains("vault") || low.Contains("bunker") || low.Contains("hidden")
                || low.Contains("alien") || low.Contains("simon") || low.Contains("piano")
                || low.Contains("temple") || low.Contains("maze") || low.Contains("blackhole")
                || low.Contains("wizard") || low.Contains("ghost") || low.Contains("ufo")
                || low.Contains("jelly") || low.Contains("crystal") || low.Contains("speedway");
        }

        private static string FormatSecretName(string raw, string fallback)
        {
            if (string.IsNullOrEmpty(raw)) return fallback;
            string cleaned = raw.Replace("(Clone)", "").Replace("_", " ").Trim();
            if (cleaned.Length > 54) cleaned = cleaned.Substring(cleaned.Length - 54);
            return string.IsNullOrEmpty(cleaned) ? fallback : cleaned;
        }

        // ======================== REMOTE PLAYER MODS (FLY, NOCLIP & MORE) ========================

        private RemotePlayerModState GetRemoteMods(uint netId, bool create)
        {
            RemotePlayerModState st;
            if (_remoteMods.TryGetValue(netId, out st)) return st;
            if (!create) return null;
            st = new RemotePlayerModState();
            _remoteMods[netId] = st;
            return st;
        }

        private bool DrawMiniToggleBtn(bool state, string label, float width)
        {
            GUIStyle st = state ? _successBtnStyle : _btnStyle;
            return GUILayout.Button((state ? "* " : "") + label, st, GUILayout.Width(width), GUILayout.Height(22f));
        }

        private bool DrawMassToggleBtn(bool state, string label)
        {
            GUIStyle st = state ? _successBtnStyle : _btnStyle;
            return GUILayout.Button((state ? "[AN] " : "") + label, st, GUILayout.Height(23f));
        }

        private static string BuildRemoteBadges(RemotePlayerModState st, bool isFrozen)
        {
            string b = "";
            if (isFrozen) b += " [EIS]";
            if (st == null) return b;
            if (st.Fly) b += " [FLY]";
            if (st.NoClip) b += " [NOCLIP]";
            if (st.Godmode) b += " [GOD]";
            if (st.NoRagdoll) b += " [NORAG]";
            if (st.InfiniteJump) b += " [AIRJMP]";
            if (st.LowGravity) b += " [MOON]";
            if (st.SpeedMult > 1.05f) b += string.Format(" [SPD {0:F1}x]", st.SpeedMult);
            if (st.JumpMult > 1.05f) b += string.Format(" [JMP {0:F1}x]", st.JumpMult);
            if (st.RainbowSkin) b += " [RAINBOW]";
            if (st.DiscoOutfit) b += " [DISCO]";
            if (st.Spin) b += " [SPIN]";
            if (st.Bounce) b += " [BOUNCE]";
            if (st.ExplosiveAura) b += " [BOOM]";
            if (st.MoneyRain) b += " [$$$]";
            if (st.MagnetToMe) b += " [MAGNET]";
            if (st.Sleeping) b += " [ZZZ]";
            if (!string.IsNullOrEmpty(st.CameraLockedLabel)) b += " [CAM:" + st.CameraLockedLabel + "]";
            return b;
        }

        private void DrawExpandedRemotePlayerControls(PlayerController target, PlayerCharacter targetChar, uint netId, string pName, RemotePlayerModState st)
        {
            GUILayout.Space(5f);

            GUILayout.Label("Tempo & Physik", _mutedLabelStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Tempo: " + st.SpeedMult.ToString("F1") + "x", _mutedLabelStyle, GUILayout.Width(84f));
            float newSpd = GUILayout.HorizontalSlider(st.SpeedMult, 1f, 10f, GUILayout.Width(115f));
            if (Math.Abs(newSpd - st.SpeedMult) > 0.05f)
            {
                if (!IsServerOrSingleplayer()) SetStatus("Nur als Host moeglich!");
                else st.SpeedMult = newSpd;
            }
            if (GUILayout.Button("1x", _btnStyle, GUILayout.Width(30f), GUILayout.Height(20f))) SetRemoteScalar(target, st, true, 1f);
            if (GUILayout.Button("4x", _accentBtnStyle, GUILayout.Width(30f), GUILayout.Height(20f))) SetRemoteScalar(target, st, true, 4f);

            GUILayout.Label("  Sprung: " + st.JumpMult.ToString("F1") + "x", _mutedLabelStyle, GUILayout.Width(92f));
            float newJmp = GUILayout.HorizontalSlider(st.JumpMult, 1f, 10f, GUILayout.Width(115f));
            if (Math.Abs(newJmp - st.JumpMult) > 0.05f)
            {
                if (!IsServerOrSingleplayer()) SetStatus("Nur als Host moeglich!");
                else st.JumpMult = newJmp;
            }
            if (GUILayout.Button("1x", _btnStyle, GUILayout.Width(30f), GUILayout.Height(20f))) SetRemoteScalar(target, st, false, 1f);
            if (GUILayout.Button("4x", _accentBtnStyle, GUILayout.Width(30f), GUILayout.Height(20f))) SetRemoteScalar(target, st, false, 4f);
            GUILayout.EndHorizontal();

            GUILayout.Space(3f);
            GUILayout.Label("Spezial-Modi & Effekte", _mutedLabelStyle);
            GUILayout.BeginHorizontal();
            if (DrawMiniToggleBtn(st.AntiGrab, "Anti-Grab", 82f)) ToggleRemoteMod(target, pName, "antigrab");
            if (DrawMiniToggleBtn(st.Spin, "Tornado-Spin", 98f)) ToggleRemoteMod(target, pName, "spin");
            if (DrawMiniToggleBtn(st.Bounce, "Trampolin", 84f)) ToggleRemoteMod(target, pName, "bounce");
            if (DrawMiniToggleBtn(st.MagnetToMe, "Magnet", 74f)) ToggleRemoteMod(target, pName, "magnet");
            if (DrawMiniToggleBtn(st.ExplosiveAura, "Boom-Aura", 88f)) ToggleRemoteMod(target, pName, "aura");
            if (DrawMiniToggleBtn(st.Sleeping, "Schlaf", 68f)) ToggleRemoteMod(target, pName, "sleep");
            if (DrawMiniToggleBtn(st.MoneyRain, "Geldregen", 86f)) ToggleRemoteMod(target, pName, "moneyrain");
            GUILayout.EndHorizontal();

            GUILayout.Space(3f);
            GUILayout.Label("Aussehen, Farben & Groesse", _mutedLabelStyle);
            GUILayout.BeginHorizontal();
            if (DrawMiniToggleBtn(st.RainbowSkin, "Rainbow", 78f)) ToggleRemoteMod(target, pName, "rainbow");
            if (DrawMiniToggleBtn(st.DiscoOutfit, "Disco-Outfit", 92f)) ToggleRemoteMod(target, pName, "disco");
            if (DrawMiniToggleBtn(st.BigHead, "Kopf+", 62f)) ToggleRemoteMod(target, pName, "bighead");
            if (GUILayout.Button("Winzig", _btnStyle, GUILayout.Width(54f), GUILayout.Height(22f))) SetRemoteScale(target, pName, st, 0.45f);
            if (GUILayout.Button("Normal", _btnStyle, GUILayout.Width(56f), GUILayout.Height(22f))) SetRemoteScale(target, pName, st, 1.0f);
            if (GUILayout.Button("Riese", _btnStyle, GUILayout.Width(50f), GUILayout.Height(22f))) SetRemoteScale(target, pName, st, 2.5f);
            if (GUILayout.Button("Gold", _goldBtnStyle, GUILayout.Width(46f), GUILayout.Height(22f))) SetRemoteColor(target, pName, st, new Color(1f, 0.82f, 0.1f));
            if (GUILayout.Button("Cyan", _accentBtnStyle, GUILayout.Width(46f), GUILayout.Height(22f))) SetRemoteColor(target, pName, st, new Color(0.15f, 0.88f, 1f));
            if (GUILayout.Button("Rot", _dangerBtnStyle, GUILayout.Width(40f), GUILayout.Height(22f))) SetRemoteColor(target, pName, st, new Color(0.95f, 0.22f, 0.26f));
            GUILayout.EndHorizontal();

            GUILayout.Space(3f);
            GUILayout.Label("Chaos, Outfits & Emotes", _mutedLabelStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Blitz", _goldBtnStyle, GUILayout.Width(48f), GUILayout.Height(22f))) StrikePlayerWithLightning(target, pName);
            if (GUILayout.Button("Rocket", _accentBtnStyle, GUILayout.Width(56f), GUILayout.Height(22f))) RocketPlayer(target, pName);
            if (GUILayout.Button("Boom", _dangerBtnStyle, GUILayout.Width(50f), GUILayout.Height(22f)))
            {
                if (IsServerOrSingleplayer() && targetChar != null) { TriggerExplosionAt(targetChar.GetPlayerPosition(), _explosionForce, 6f); SetStatus(pName + " weggeschleudert!"); }
                else SetStatus("Nur als Host moeglich!");
            }
            if (GUILayout.Button("Rag", _dangerBtnStyle, GUILayout.Width(42f), GUILayout.Height(22f)))
            {
                if (IsServerOrSingleplayer() && targetChar != null && targetChar.GetRagdollController() != null) { targetChar.GetRagdollController().Knockout(); SetStatus(pName + " umgeworfen!"); }
                else SetStatus("Nur als Host moeglich!");
            }
            if (GUILayout.Button("Kill", _dangerBtnStyle, GUILayout.Width(40f), GUILayout.Height(22f)))
            {
                if (IsServerOrSingleplayer() && targetChar != null) { targetChar.Kill(0f); SetStatus(pName + " getoetet!"); }
                else SetStatus("Nur als Host moeglich!");
            }
            if (GUILayout.Button("Respawn", _btnStyle, GUILayout.Width(64f), GUILayout.Height(22f)))
            {
                if (IsServerOrSingleplayer())
                {
                    if (RespawnRemotePlayerInternal(target)) SetStatus(pName + " neu gespawnt!");
                    else SetStatus("Respawn fuer " + pName + " nicht bereit.");
                }
                else SetStatus("Nur als Host moeglich!");
            }
            if (GUILayout.Button("Aus Auto", _btnStyle, GUILayout.Width(66f), GUILayout.Height(22f))) EjectPlayerFromVehicle(target, pName);
            if (GUILayout.Button("Outfit", _btnStyle, GUILayout.Width(50f), GUILayout.Height(22f))) { ApplyOutfitAction(target, "mix"); SetStatus("Outfit gewechselt: " + pName); }
            if (GUILayout.Button("Nackt", _btnStyle, GUILayout.Width(50f), GUILayout.Height(22f))) { ApplyOutfitAction(target, "naked"); SetStatus("Kleidung entfernt: " + pName); }
            if (GUILayout.Button("Winken", _btnStyle, GUILayout.Width(58f), GUILayout.Height(22f))) TriggerRemoteEmote(target, pName);
            GUILayout.EndHorizontal();

            GUILayout.Space(3f);
            GUILayout.Label("Geld, Fahrzeuge & Name", _mutedLabelStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+$50k", _successBtnStyle, GUILayout.Width(54f), GUILayout.Height(22f))) GiveMoneyToPlayer(target, pName, 50000);
            if (GUILayout.Button("-$10k", _dangerBtnStyle, GUILayout.Width(52f), GUILayout.Height(22f))) GiveMoneyToPlayer(target, pName, -10000);
            if (GUILayout.Button("Heli", _btnStyle, GUILayout.Width(44f), GUILayout.Height(22f))) SpawnVehicleNearPlayer(target, pName, "heli");
            if (GUILayout.Button("UFO", _btnStyle, GUILayout.Width(44f), GUILayout.Height(22f))) SpawnVehicleNearPlayer(target, pName, "ufo");
            if (GUILayout.Button("Zufall-Auto", _btnStyle, GUILayout.Width(82f), GUILayout.Height(22f))) SpawnVehicleNearPlayer(target, pName, "random");
            _remoteCustomName = GUILayout.TextField(_remoteCustomName, 32, _inputStyle, GUILayout.Width(110f), GUILayout.Height(22f));
            if (GUILayout.Button("Name", _accentBtnStyle, GUILayout.Width(50f), GUILayout.Height(22f))) SetRemoteCustomName(target, st, _remoteCustomName);
            if (GUILayout.Button("Regenb.", _goldBtnStyle, GUILayout.Width(62f), GUILayout.Height(22f))) SetRemoteCustomName(target, st, MakeRainbowString(StripColorTags(pName), 0));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Alles Reset", _dangerBtnStyle, GUILayout.Width(88f), GUILayout.Height(22f))) ResetSingleRemotePlayer(target, pName);
            GUILayout.EndHorizontal();

            GUILayout.Space(3f);
            GUILayout.Label("Modded Items, Dev-Huete & Hybride an " + pName + " geben", _mutedLabelStyle);
            GUILayout.BeginHorizontal();
            List<PlayerController> singleList = new List<PlayerController> { target };
            if (GUILayout.Button("Dev:Alex", _goldBtnStyle, GUILayout.Width(64f), GUILayout.Height(22f))) EquipOrGiveClothingKey(singleList, "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatAlex.prefab", 1, "Dev Hat Alex");
            if (GUILayout.Button("Dev:Mark", _goldBtnStyle, GUILayout.Width(66f), GUILayout.Height(22f))) EquipOrGiveClothingKey(singleList, "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatMark.prefab", 2, "Dev Hat Mark");
            if (GUILayout.Button("Dev:Tom", _goldBtnStyle, GUILayout.Width(62f), GUILayout.Height(22f))) EquipOrGiveClothingKey(singleList, "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatTom.prefab", 5, "Dev Hat Tom");
            if (GUILayout.Button("Dev:Will", _goldBtnStyle, GUILayout.Width(62f), GUILayout.Height(22f))) EquipOrGiveClothingKey(singleList, "Assets/Content/Game/Prefabs/Clothes/Hats/Hat_DevHatWill.prefab", 4, "Dev Hat Will");
            if (GUILayout.Button("Test-Outfit", _accentBtnStyle, GUILayout.Width(78f), GUILayout.Height(22f))) EquipModdedOutfitPreset(singleList, "testoutfit", 0);
            if (GUILayout.Button("Mod-VIP", _accentBtnStyle, GUILayout.Width(64f), GUILayout.Height(22f))) EquipModdedOutfitPreset(singleList, "alex", 1);
            if (GUILayout.Button("Neon-UFO", _successBtnStyle, GUILayout.Width(68f), GUILayout.Height(22f))) GiveModdedVehicleToTarget(target, FindVehicleEntryByKeyword("Vehicle_UFO"), 2, true, true);
            if (GUILayout.Button("Monster+UFO", _goldBtnStyle, GUILayout.Width(88f), GUILayout.Height(22f))) SpawnHybridPresetForSingleRemote(target, "MonsterTruck", "Vehicle_UFO");
            if (GUILayout.Button("Heli+Yacht", _btnStyle, GUILayout.Width(76f), GUILayout.Height(22f))) SpawnHybridPresetForSingleRemote(target, "HelicopterBig", "SuperYacht");
            GUILayout.EndHorizontal();

            GUILayout.Space(3f);
            GUILayout.Label("Spezial-Trolling (Kaefig, UFO, Schrott & Huckepack)", _mutedLabelStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(st.Caged ? "Kaefig*" : "Kaefig", st.Caged ? _dangerBtnStyle : _btnStyle, GUILayout.Width(64f), GUILayout.Height(22f))) SpawnJailCageForTarget(target, pName);
            if (GUILayout.Button("Kaefig weg", _successBtnStyle, GUILayout.Width(74f), GUILayout.Height(22f))) RemoveJailCageForTarget(target, pName);
            if (GUILayout.Button(st.Abducted ? "Entf. laeuft" : "UFO-Entf.", st.Abducted ? _goldBtnStyle : _accentBtnStyle, GUILayout.Width(78f), GUILayout.Height(22f))) StartFakeUfoAbduction(target, pName);
            if (GUILayout.Button("Schrott-Auto", _goldBtnStyle, GUILayout.Width(84f), GUILayout.Height(22f))) SwapVictimVehicleToScrap(target, pName, false);
            if (GUILayout.Button("3-Wheeler", _btnStyle, GUILayout.Width(72f), GUILayout.Height(22f))) SwapVictimVehicleToScrap(target, pName, true);
            if (GUILayout.Button(st.HuckepackMode == 1 ? "Ruecken [AN]" : "Ruecken", st.HuckepackMode == 1 ? _successBtnStyle : _btnStyle, GUILayout.Width(80f), GUILayout.Height(22f))) SetHuckepackMode(target, st, pName, st.HuckepackMode == 1 ? 0 : 1);
            if (GUILayout.Button(st.HuckepackMode == 2 ? "Kuehler [AN]" : "Kuehlerfigur", st.HuckepackMode == 2 ? _successBtnStyle : _btnStyle, GUILayout.Width(86f), GUILayout.Height(22f))) SetHuckepackMode(target, st, pName, st.HuckepackMode == 2 ? 0 : 2);
            if (GUILayout.Button("Abwerfen", _dangerBtnStyle, GUILayout.Width(66f), GUILayout.Height(22f))) SetHuckepackMode(target, st, pName, 0);
            GUILayout.EndHorizontal();

            GUILayout.Space(3f);
            GUILayout.Label("Puppenspieler (Kamera & Laufen) + Kamera-Zwang", _mutedLabelStyle);
            GUILayout.BeginHorizontal();
            bool puppetOnMe = (_puppetTarget == target);
            if (GUILayout.Button(puppetOnMe ? "Steuerung STOPP [ESC]" : "Steuern (Seine Sicht)", puppetOnMe ? _dangerBtnStyle : _goldBtnStyle, GUILayout.Width(150f), GUILayout.Height(22f)))
            {
                if (puppetOnMe) StopPuppetMode("Button");
                else StartPuppetMode(target, 0);
            }
            if (GUILayout.Button("Steuern (+ Mein Koerper)", _accentBtnStyle, GUILayout.Width(164f), GUILayout.Height(22f)))
            {
                StartPuppetMode(target, 1);
            }
            PlayerController lpcNow = GetLocalPlayerController();
            if (GUILayout.Button("Cam -> Auf mich", _accentBtnStyle, GUILayout.Width(108f), GUILayout.Height(22f))) ForcePlayerCameraFocus(target, lpcNow, "DU", false);
            if (GUILayout.Button("Cam -> Spieler+", _btnStyle, GUILayout.Width(106f), GUILayout.Height(22f))) CycleCameraFocusTargetForVictim(target, pName);
            if (GUILayout.Button("Cam Normal", _successBtnStyle, GUILayout.Width(86f), GUILayout.Height(22f))) ForcePlayerCameraFocus(target, null, "", false);
            GUILayout.EndHorizontal();
        }

        private void SetRemoteScalar(PlayerController target, RemotePlayerModState st, bool isSpeed, float val)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            if (isSpeed) st.SpeedMult = val;
            else st.JumpMult = val;
        }

        private void SetRemoteScale(PlayerController target, string pName, RemotePlayerModState st, float scale)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            st.Scale = scale;
            SetStatus(pName + " Groesse auf " + scale.ToString("F2") + "x gesetzt (Host-Ansicht).");
        }

        private void SetRemoteColor(PlayerController target, string pName, RemotePlayerModState st, Color col)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            st.RainbowSkin = false;
            PlayerCharacter ch = target != null ? target.GetPlayerCharacter() : null;
            CharacterCustomize cc = ch != null ? ch.GetPlayerCharacterCustomize() : null;
            if (cc != null) cc.SetCharacterColor(col, false, 999f);
            SetStatus("Hautfarbe von " + pName + " geaendert!");
        }

        private void SetRemoteCustomName(PlayerController target, RemotePlayerModState st, string newName)
        {
            if (!IsServerOrSingleplayer() || target == null) { SetStatus("Nur als Host moeglich!"); return; }
            if (string.IsNullOrEmpty(st.SavedOrigName)) st.SavedOrigName = SafeGetPlayerName(target);
            if (!string.IsNullOrWhiteSpace(newName))
            {
                target.SetServerPlayerName(newName.Trim());
                SetStatus("Name geaendert zu: " + StripColorTags(newName));
            }
        }

        private static bool RespawnRemotePlayerInternal(PlayerController target)
        {
            if (target == null) return false;
            try
            {
                MethodInfo mi = typeof(PlayerController).GetMethod("OnServerRespawnPlayerCharacter", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (mi != null)
                {
                    mi.Invoke(target, new object[] { 0 });
                    return true;
                }
            }
            catch { }
            return false;
        }

        private static bool EjectPlayerSilent(PlayerController target)
        {
            if (target == null) return false;
            try
            {
                PlayerControllerInteractor interactor = target.GetPlayerControllerInteractor();
                if (interactor != null && interactor.HasEnteredAction())
                {
                    interactor.ForceRequestExit();
                    return true;
                }
            }
            catch { }
            return false;
        }

        private void EjectPlayerFromVehicle(PlayerController target, string pName)
        {
            if (!IsServerOrSingleplayer() || target == null) { SetStatus("Nur als Host moeglich!"); return; }
            if (EjectPlayerSilent(target))
            {
                SetStatus(pName + " aus Fahrzeug/Aktion geworfen!");
                return;
            }
            SetStatus(pName + " sitzt in keinem Fahrzeug.");
        }

        private void TriggerRemoteEmote(PlayerController target, string pName)
        {
            if (!IsServerOrSingleplayer() || target == null) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerCharacter ch = target.GetPlayerCharacter();
            if (ch == null) return;
            try
            {
                FieldInfo edFi = typeof(PlayerCharacter).GetField("emoteDataScriptableObject", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                FieldInfo rpcFi = typeof(PlayerCharacter).GetField("RPC_CLIENT_EMOTE", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                object edObj = edFi != null ? edFi.GetValue(ch) : null;
                if (edObj != null && rpcFi != null && ch.networkObject != null)
                {
                    IDictionary dict = GetFieldVal(edObj, edObj.GetType(), "emoteDataDic") as IDictionary;
                    if (dict != null && dict.Count > 0)
                    {
                        List<string> keys = new List<string>();
                        foreach (object k in dict.Keys)
                        {
                            string ks = k as string;
                            if (!string.IsNullOrEmpty(ks)) keys.Add(ks);
                        }
                        if (keys.Count > 0)
                        {
                            string chosen = keys[UnityEngine.Random.Range(0, keys.Count)];
                            byte rpc = Convert.ToByte(rpcFi.GetValue(ch));
                            ch.networkObject.SendRPC(rpc, RPCRecievers.All, (object)chosen);
                            SetStatus(pName + " macht Emote (" + chosen + ")!");
                            return;
                        }
                    }
                }
                PlayerCharacterAnimController anim = ch.GetPlayerCharacterAnimController();
                if (anim != null) anim.PlayEmote(EmoteType.Wave, null, true);
                SetStatus(pName + " winkt!");
            }
            catch { }
        }

        private void SpawnVehicleNearPlayer(PlayerController target, string pName, string keyword)
        {
            if (!IsServerOrSingleplayer() || target == null) { SetStatus("Nur als Host moeglich!"); return; }
            if (!_vehicleCatalogBuilt) BuildVehicleCatalog();
            if (_vehicleCatalog.Count == 0) { SetStatus("Fahrzeug-Katalog erst laden lassen (Tab 09)."); return; }

            PlayerCharacter ch = target.GetPlayerCharacter();
            if (ch == null) { SetStatus("Spielercharakter nicht gefunden!"); return; }

            VehicleEntry match = null;
            if (keyword == "random")
            {
                match = _vehicleCatalog[UnityEngine.Random.Range(0, _vehicleCatalog.Count)];
            }
            else
            {
                string kw = keyword.ToLowerInvariant();
                for (int i = 0; i < _vehicleCatalog.Count; i++)
                {
                    if (_vehicleCatalog[i].Name.ToLowerInvariant().Contains(kw) || _vehicleCatalog[i].RawPath.ToLowerInvariant().Contains(kw))
                    {
                        match = _vehicleCatalog[i];
                        break;
                    }
                }
            }
            if (match == null) match = _vehicleCatalog[0];

            Vector3 fwd = ch.GetPlayerForward();
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 spawnPos = ch.GetPlayerPosition() + fwd * 4.5f + Vector3.up * 1.4f;
            Quaternion rot = Quaternion.LookRotation(right, Vector3.up);

            SetStatus("Spawne " + match.Name + " fuer " + pName + "...");
            NetworkPrefab.SpawnNetworkPrefab(
                match.PrefabRef,
                delegate(HawkNetworkBehaviour behaviour)
                {
                    if (behaviour == null) return;
                    _spawnedVehicles.Add(behaviour.gameObject);
                    PlayerVehicle pv = behaviour.GetComponentInChildren<PlayerVehicle>(true);
                    if (pv != null)
                    {
                        try { pv.SetIsOptimized(false); pv.SetInteractable(true); pv.SetVehicleEnabled(true, true, true); } catch { }
                    }
                },
                spawnPos, rot, null, true, true, false, true
            );
        }

        private void SpawnVehicleForAllRemote(string keyword)
        {
            if (!IsServerOrSingleplayer() || !GameInstance.InstanceExists) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerController localPc = GetLocalPlayerController();
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            if (players == null) return;
            int cnt = 0;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p == null || p == localPc || p.GetPlayerCharacter() == null) continue;
                SpawnVehicleNearPlayer(p, SafeGetPlayerName(p), keyword);
                cnt++;
            }
            SetStatus("Fahrzeug (" + keyword + ") fuer " + cnt + " Spieler gespawnt!");
        }

        private bool GetModFlag(RemotePlayerModState st, string key)
        {
            if (st == null) return false;
            if (key == "fly") return st.Fly;
            if (key == "noclip") return st.NoClip;
            if (key == "godmode") return st.Godmode;
            if (key == "noragdoll") return st.NoRagdoll;
            if (key == "antigrab") return st.AntiGrab;
            if (key == "airjump") return st.InfiniteJump;
            if (key == "lowgrav") return st.LowGravity;
            if (key == "rainbow") return st.RainbowSkin;
            if (key == "disco") return st.DiscoOutfit;
            if (key == "spin") return st.Spin;
            if (key == "bounce") return st.Bounce;
            if (key == "aura") return st.ExplosiveAura;
            if (key == "moneyrain") return st.MoneyRain;
            if (key == "magnet") return st.MagnetToMe;
            if (key == "sleep") return st.Sleeping;
            if (key == "bighead") return st.BigHead;
            return false;
        }

        private void ApplyModFlagValue(PlayerController target, RemotePlayerModState st, string key, bool val)
        {
            PlayerCharacter ch = target != null ? target.GetPlayerCharacter() : null;
            PlayerCharacterMovement pcm = ch != null ? ch.GetPlayerCharacterMovement() : null;
            RagdollController rc = ch != null ? ch.GetRagdollController() : null;
            PlayerBody body = ch != null ? ch.GetPlayerBody() : null;
            uint netId = (target != null && target.networkObject != null) ? target.networkObject.GetNetworkID() : 0;

            if (key == "fly")
            {
                st.Fly = val;
                if (val && st.NoClip && pcm != null) { st.NoClip = false; pcm.SetNoClipEnabled(false); }
                if (ch != null)
                {
                    Rigidbody[] rbs = ch.GetComponentsInChildren<Rigidbody>();
                    for (int i = 0; i < rbs.Length; i++) { if (rbs[i] != null) rbs[i].useGravity = !val; }
                }
            }
            else if (key == "noclip")
            {
                st.NoClip = val;
                if (val && st.Fly) { st.Fly = false; }
                if (pcm != null) pcm.SetNoClipEnabled(val);
            }
            else if (key == "godmode") { st.Godmode = val; }
            else if (key == "noragdoll")
            {
                st.NoRagdoll = val;
                if (rc != null)
                {
                    string handle = "TM_RemoteNoRag_" + netId;
                    if (val) rc.LockRagdollState(handle);
                    else rc.UnlockRagdollState(handle);
                }
            }
            else if (key == "antigrab")
            {
                st.AntiGrab = val;
                if (body != null)
                {
                    body.SetGrabable(!val);
                    if (val && body.IsBeingGrabbed()) body.ForceUngrab();
                }
            }
            else if (key == "airjump") { st.InfiniteJump = val; }
            else if (key == "lowgrav") { st.LowGravity = val; }
            else if (key == "rainbow") { st.RainbowSkin = val; }
            else if (key == "disco") { st.DiscoOutfit = val; }
            else if (key == "spin") { st.Spin = val; }
            else if (key == "bounce") { st.Bounce = val; }
            else if (key == "aura") { st.ExplosiveAura = val; }
            else if (key == "moneyrain") { st.MoneyRain = val; }
            else if (key == "magnet") { st.MagnetToMe = val; }
            else if (key == "sleep")
            {
                st.Sleeping = val;
                if (ch != null) ch.SetIsSleeping(val);
            }
            else if (key == "bighead")
            {
                st.BigHead = val;
                if (body != null && body.GetHead() != null)
                {
                    body.GetHead().transform.localScale = val ? Vector3.one * 2.5f : Vector3.one;
                }
            }
        }

        private void ToggleRemoteMod(PlayerController target, string pName, string key)
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            if (target == null || target.networkObject == null) return;
            RemotePlayerModState st = GetRemoteMods(target.networkObject.GetNetworkID(), true);
            bool nextVal = !GetModFlag(st, key);
            ApplyModFlagValue(target, st, key, nextVal);
            SetStatus(pName + ": " + key.ToUpperInvariant() + (nextVal ? " AN!" : " AUS!"));
        }

        private bool AreAllRemoteFlag(string key)
        {
            if (!GameInstance.InstanceExists) return false;
            PlayerController localPc = GetLocalPlayerController();
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            if (players == null) return false;
            int checkedCount = 0;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p == null || p == localPc || p.networkObject == null) continue;
                checkedCount++;
                RemotePlayerModState st = GetRemoteMods(p.networkObject.GetNetworkID(), false);
                if (!GetModFlag(st, key)) return false;
            }
            return checkedCount > 0;
        }

        private void ToggleMassRemoteFlag(string key, string label)
        {
            if (!IsServerOrSingleplayer() || !GameInstance.InstanceExists) { SetStatus("Nur als Host moeglich!"); return; }
            bool nextVal = !AreAllRemoteFlag(key);
            PlayerController localPc = GetLocalPlayerController();
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            int count = 0;
            if (players != null)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    PlayerController p = players[i];
                    if (p == null || p == localPc || p.networkObject == null) continue;
                    RemotePlayerModState st = GetRemoteMods(p.networkObject.GetNetworkID(), true);
                    ApplyModFlagValue(p, st, key, nextVal);
                    count++;
                }
            }
            SetStatus(label + (nextVal ? " AN" : " AUS") + " (" + count + " Spieler)!");
        }

        private void SetMassSpeedOrJump(bool isSpeed, float val)
        {
            if (!IsServerOrSingleplayer() || !GameInstance.InstanceExists) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerController localPc = GetLocalPlayerController();
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            int count = 0;
            if (players != null)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    PlayerController p = players[i];
                    if (p == null || p == localPc || p.networkObject == null) continue;
                    RemotePlayerModState st = GetRemoteMods(p.networkObject.GetNetworkID(), true);
                    if (isSpeed) st.SpeedMult = val;
                    else st.JumpMult = val;
                    count++;
                }
            }
            SetStatus((isSpeed ? "Tempo " : "Sprungkraft ") + val.ToString("F1") + "x fuer " + count + " Spieler!");
        }

        private void ResetSingleRemotePlayer(PlayerController p, string pName)
        {
            if (!IsServerOrSingleplayer() || p == null || p.networkObject == null) { SetStatus("Nur als Host moeglich!"); return; }
            uint nid = p.networkObject.GetNetworkID();
            RemotePlayerModState st = GetRemoteMods(nid, false);
            if (st != null)
            {
                string[] allKeys = new string[] { "fly", "noclip", "godmode", "noragdoll", "antigrab", "airjump", "lowgrav", "rainbow", "disco", "spin", "bounce", "aura", "moneyrain", "magnet", "sleep", "bighead" };
                for (int i = 0; i < allKeys.Length; i++) ApplyModFlagValue(p, st, allKeys[i], false);
                CleanupRemoteTrollingState(p, st, false);
                st.SpeedMult = 1f;
                st.JumpMult = 1f;
                st.Scale = 1f;
                if (!string.IsNullOrEmpty(st.SavedOrigName)) p.SetServerPlayerName(st.SavedOrigName);
                _remoteMods.Remove(nid);
            }
            PlayerCharacter ch = p.GetPlayerCharacter();
            if (ch != null)
            {
                ch.transform.localScale = Vector3.one;
                PlayerCharacterMovement pcm = ch.GetPlayerCharacterMovement();
                if (pcm != null) { pcm.SetSpeedMultiplier(1f); pcm.SetJumpMultiplier(1f); }
            }
            if (_puppetTarget == p) StopPuppetMode("Reset");
            ApplyFreezeToPlayer(p, false);
            if (IsServerOrSingleplayer())
            {
                try { p.SetOwnerCameraFocusPlayer(); } catch { }
            }
            SetStatus("Alle Mods fuer " + pName + " zurueckgesetzt!");
        }

        // ===================== 4 NETZWERK-TROLLING FEATURES =====================

        private static void DestroyNetworkObjectCleanly(GameObject go)
        {
            if (go == null) return;
            try
            {
                PlayerVehicle pv = go.GetComponentInChildren<PlayerVehicle>(true);
                if (pv != null)
                {
                    try { pv.EvacuateAll(); } catch { }
                    try { pv.DestroyGameObject(); return; } catch { }
                }
                HawkNetworkObject netObj = go.GetComponent<HawkNetworkObject>();
                if (netObj == null) netObj = go.GetComponentInChildren<HawkNetworkObject>(true);
                if (netObj != null)
                {
                    netObj.Destroy();
                    return;
                }
                try { VanishComponent.VanishAndDestroy(go); return; } catch { }
                UnityEngine.Object.Destroy(go);
            }
            catch
            {
                try { UnityEngine.Object.Destroy(go); } catch { }
            }
        }

        private static void SetCharacterGravityEnabled(PlayerCharacter ch, bool useGravity)
        {
            if (ch == null) return;
            Rigidbody[] rbs = ch.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < rbs.Length; i++)
            {
                if (rbs[i] != null) rbs[i].useGravity = useGravity;
            }
        }

        private static void SetRigidbodiesKinematic(GameObject go, bool isKinematic)
        {
            if (go == null) return;
            Rigidbody[] rbs = go.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < rbs.Length; i++)
            {
                if (rbs[i] == null) continue;
                rbs[i].velocity = Vector3.zero;
                rbs[i].angularVelocity = Vector3.zero;
                rbs[i].mass = 99999f;
                rbs[i].isKinematic = isKinematic;
            }
        }

        private AssetReference GetOrCreateVehicleRef(string keyword, string fallbackGuid, out string resolvedName)
        {
            if (!_vehicleCatalogBuilt) BuildVehicleCatalog();
            if (!string.IsNullOrEmpty(keyword) && _vehicleCatalog.Count > 0)
            {
                string q = keyword.ToLowerInvariant();
                for (int i = 0; i < _vehicleCatalog.Count; i++)
                {
                    VehicleEntry e = _vehicleCatalog[i];
                    if (e != null && e.PrefabRef != null &&
                        ((e.Name != null && e.Name.ToLowerInvariant().Contains(q)) ||
                         (e.RawPath != null && e.RawPath.ToLowerInvariant().Contains(q))))
                    {
                        resolvedName = e.Name;
                        return e.PrefabRef;
                    }
                }
            }
            resolvedName = keyword;
            return !string.IsNullOrEmpty(fallbackGuid) ? new AssetReference(fallbackGuid) : null;
        }

        private static void UnlockSpawnedVehicleMovement(PlayerVehicle pv)
        {
            if (pv == null) return;
            try
            {
                pv.SetIsOptimized(false);
                pv.SetInteractable(true);
                pv.SetVehicleEnabled(true, true, true);
            }
            catch { }
            PlayerVehicleMovement pvm = pv.GetVehicleMovementBase();
            if (pvm != null && pvm.IsLockedMovement())
            {
                try
                {
                    FieldInfo lockField = typeof(PlayerVehicleMovement).GetField("lockMovementHandles", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    IList handles = lockField != null ? lockField.GetValue(pvm) as IList : null;
                    if (handles != null && handles.Count > 0)
                    {
                        object[] copy = new object[handles.Count];
                        handles.CopyTo(copy, 0);
                        for (int i = 0; i < copy.Length; i++) pvm.ServerSetLockMovement(copy[i], false);
                    }
                }
                catch { }
            }
        }

        private void CleanupRemoteTrollingState(PlayerController p, RemotePlayerModState st, bool tossHuckepack)
        {
            if (st == null) return;
            if (st.HuckepackMode != 0) ReleaseHuckepack(p, st, tossHuckepack);
            RemoveJailCageInternal(st);
            if (st.AbductionRoutine != null)
            {
                try { StopCoroutine(st.AbductionRoutine); } catch { }
                st.AbductionRoutine = null;
            }
            st.Abducted = false;
            if (st.AbductionUfoGo != null)
            {
                DestroyNetworkObjectCleanly(st.AbductionUfoGo);
                _allSpawnedAbductionUfos.Remove(st.AbductionUfoGo);
                st.AbductionUfoGo = null;
            }
            if (p != null) SetCharacterGravityEnabled(p.GetPlayerCharacter(), true);
        }

        private void CleanupAllTrollingObjects()
        {
            foreach (KeyValuePair<uint, RemotePlayerModState> kv in _remoteMods)
            {
                RemotePlayerModState st = kv.Value;
                if (st == null) continue;
                st.HuckepackMode = 0;
                ClearHuckepackIgnoreLists(st);
                st.Caged = false;
                if (st.CageBoundsGo != null)
                {
                    try { UnityEngine.Object.Destroy(st.CageBoundsGo); } catch { }
                    st.CageBoundsGo = null;
                }
                if (st.AbductionRoutine != null)
                {
                    try { StopCoroutine(st.AbductionRoutine); } catch { }
                    st.AbductionRoutine = null;
                }
                st.Abducted = false;
            }
            for (int i = _localCageColliderBoxes.Count - 1; i >= 0; i--)
            {
                if (_localCageColliderBoxes[i] != null)
                {
                    try { UnityEngine.Object.Destroy(_localCageColliderBoxes[i]); } catch { }
                }
            }
            _localCageColliderBoxes.Clear();

            for (int i = _allSpawnedCageObjects.Count - 1; i >= 0; i--)
            {
                if (_allSpawnedCageObjects[i] != null) DestroyNetworkObjectCleanly(_allSpawnedCageObjects[i]);
            }
            _allSpawnedCageObjects.Clear();

            for (int i = _allSpawnedAbductionUfos.Count - 1; i >= 0; i--)
            {
                if (_allSpawnedAbductionUfos[i] != null) DestroyNetworkObjectCleanly(_allSpawnedAbductionUfos[i]);
            }
            _allSpawnedAbductionUfos.Clear();
        }

        // --- 1. Prop-Gefaengnis / Kaefig (PC + EOS + PS5 sichtbar + ausbruchssicher) ---

        private static Vector3 MeasurePrefabSize(GameObject prefab)
        {
            if (prefab == null) return new Vector3(2.4f, 1.5f, 0.35f);
            Bounds b = new Bounds(prefab.transform.position, Vector3.zero);
            bool hasBounds = false;
            Collider[] cols = prefab.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] == null) continue;
                if (!hasBounds) { b = cols[i].bounds; hasBounds = true; }
                else b.Encapsulate(cols[i].bounds);
            }
            if (!hasBounds)
            {
                Renderer[] rends = prefab.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rends.Length; i++)
                {
                    if (rends[i] == null) continue;
                    if (!hasBounds) { b = rends[i].bounds; hasBounds = true; }
                    else b.Encapsulate(rends[i].bounds);
                }
            }
            return (hasBounds && b.size.sqrMagnitude > 0.01f) ? b.size : new Vector3(2.4f, 1.5f, 0.35f);
        }

        private IEnumerator ResolveNetworkedCagePrefabsCoroutine()
        {
            if (!string.IsNullOrEmpty(_cachedCageWallKey) || _cachedCageWallRef != null) yield break;

            string[] wallCandidates = new string[]
            {
                "FenceSection_Dynamic",
                "Fence_BuildingSite_Dynamic",
                "CellDoor",
                "Fence_BuildingSite_WhithSign_Dynamic",
                "LobsterCage",
                "BrickWall_WobbleRun_Dynamic",
                "Assets/Content/Arcade/Sandbox/Prefabs/Props/FoamBlock/FoamCastle_2.prefab",
                "Assets/Content/Arcade/Sandbox/Prefabs/Props/FoamBlock/FoamCastle_1.prefab"
            };

            for (int i = 0; i < wallCandidates.Length; i++)
            {
                AsyncOperationHandle<GameObject> h = default(AsyncOperationHandle<GameObject>);
                bool started = false;
                try
                {
                    h = Addressables.LoadAssetAsync<GameObject>(wallCandidates[i]);
                    started = true;
                }
                catch { }
                if (!started) continue;
                while (!h.IsDone) yield return null;
                if (h.Status == AsyncOperationStatus.Succeeded && h.Result != null)
                {
                    if (h.Result.GetComponent<HawkNetworkObject>() != null)
                    {
                        _cachedCageWallKey = wallCandidates[i];
                        _cachedCageWallSize = MeasurePrefabSize(h.Result);
                        try { Addressables.Release(h); } catch { }
                        break;
                    }
                }
                try { if (h.IsValid()) Addressables.Release(h); } catch { }
            }

            // Load Sandbox Building Block ScriptableObjects (guaranteed HawkNetworkObject props for roof & wall fallback)
            string[] sandboxSoKeys = new string[]
            {
                "Assets/Content/Arcade/Sandbox/ScriptableObject/PropMenu/PropSpawner/Building Blocks/Foam Flat_SandboxMenuPropScriptableObject.asset",
                "Assets/Content/Arcade/Sandbox/ScriptableObject/PropMenu/PropSpawner/Building Blocks/Foam half Oblong_SandboxMenuPropScriptableObject.asset",
                "Assets/Content/Arcade/Sandbox/ScriptableObject/PropMenu/PropSpawner/Building Blocks/Foam Cube_SandboxMenuPropScriptableObject.asset",
                "Assets/Content/Arcade/Sandbox/ScriptableObject/PropMenu/PropSpawner/Construction/Prop_Wood Stack_SandboxMenuPropScriptableObject.asset"
            };

            for (int i = 0; i < sandboxSoKeys.Length; i++)
            {
                AsyncOperationHandle<ScriptableObject> hSo = default(AsyncOperationHandle<ScriptableObject>);
                bool startedSo = false;
                try
                {
                    hSo = Addressables.LoadAssetAsync<ScriptableObject>(sandboxSoKeys[i]);
                    startedSo = true;
                }
                catch { }
                if (!startedSo) continue;
                while (!hSo.IsDone) yield return null;
                if (hSo.Status == AsyncOperationStatus.Succeeded && hSo.Result != null)
                {
                    AssetReference ar = null;
                    try
                    {
                        FieldInfo pf = hSo.Result.GetType().GetField("propPrefab", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                        ar = pf != null ? pf.GetValue(hSo.Result) as AssetReference : null;
                    }
                    catch { }
                    if (ar != null && ar.RuntimeKeyIsValid())
                    {
                        if (_cachedCageRoofRef == null) _cachedCageRoofRef = ar;
                        if (string.IsNullOrEmpty(_cachedCageWallKey) && _cachedCageWallRef == null)
                        {
                            _cachedCageWallRef = ar;
                            AsyncOperationHandle<GameObject> hProp = default(AsyncOperationHandle<GameObject>);
                            bool propStarted = false;
                            try
                            {
                                hProp = Addressables.LoadAssetAsync<GameObject>(ar);
                                propStarted = true;
                            }
                            catch { }
                            if (propStarted)
                            {
                                while (!hProp.IsDone) yield return null;
                                if (hProp.Status == AsyncOperationStatus.Succeeded && hProp.Result != null)
                                {
                                    _cachedCageWallSize = MeasurePrefabSize(hProp.Result);
                                }
                                try { if (hProp.IsValid()) Addressables.Release(hProp); } catch { }
                            }
                        }
                    }
                }
                try { if (hSo.IsValid()) Addressables.Release(hSo); } catch { }
                if (_cachedCageRoofRef != null && (!string.IsNullOrEmpty(_cachedCageWallKey) || _cachedCageWallRef != null)) break;
            }
        }

        private static GameObject CreateLocalCageColliderEnclosure(uint netId, Vector3 center, float radius)
        {
            GameObject box = new GameObject("TM_CageBounds_" + netId);
            box.transform.position = center;
            float wallT = 0.5f;
            float span = radius * 2f + wallT * 2f;
            float wallH = 2.85f;
            float offset = radius + wallT * 0.5f;

            Vector3[] centers = new Vector3[]
            {
                new Vector3(0f, wallH * 0.5f, offset),
                new Vector3(0f, wallH * 0.5f, -offset),
                new Vector3(offset, wallH * 0.5f, 0f),
                new Vector3(-offset, wallH * 0.5f, 0f),
                new Vector3(0f, wallH + wallT * 0.5f, 0f),
                new Vector3(0f, -wallT * 0.5f - 0.1f, 0f)
            };
            Vector3[] sizes = new Vector3[]
            {
                new Vector3(span, wallH, wallT),
                new Vector3(span, wallH, wallT),
                new Vector3(wallT, wallH, span),
                new Vector3(wallT, wallH, span),
                new Vector3(span, wallT, span),
                new Vector3(span, wallT, span)
            };

            for (int i = 0; i < centers.Length; i++)
            {
                GameObject child = new GameObject("CageWall_" + i);
                child.transform.SetParent(box.transform, false);
                child.transform.localPosition = centers[i];
                BoxCollider bc = child.AddComponent<BoxCollider>();
                bc.size = sizes[i];
            }
            return box;
        }

        private void SpawnJailCagePiece(PlayerController target, RemotePlayerModState st, Vector3 pos, Quaternion rot)
        {
            Action<HawkNetworkBehaviour> onDone = delegate(HawkNetworkBehaviour behaviour)
            {
                if (behaviour == null) return;
                GameObject go = behaviour.gameObject;
                if (target == null || st == null || !st.Caged)
                {
                    DestroyNetworkObjectCleanly(go);
                    return;
                }
                SetRigidbodiesKinematic(go, true);
                st.CageObjects.Add(go);
                _allSpawnedCageObjects.Add(go);
            };

            if (!string.IsNullOrEmpty(_cachedCageWallKey))
            {
                NetworkPrefab.SpawnNetworkPrefab(_cachedCageWallKey, onDone, pos, rot, null, false, true, false, false);
            }
            else if (_cachedCageWallRef != null)
            {
                NetworkPrefab.SpawnNetworkPrefab(_cachedCageWallRef, onDone, pos, rot, null, false, true, false, false);
            }
        }

        private IEnumerator SpawnJailCageCoroutine(PlayerController target, string pName)
        {
            if (target == null || target.networkObject == null) yield break;
            PlayerCharacter ch = target.GetPlayerCharacter();
            if (ch == null) yield break;

            uint nid = target.networkObject.GetNetworkID();
            RemotePlayerModState st = GetRemoteMods(nid, true);
            RemoveJailCageInternal(st);
            if (st.HuckepackMode != 0) ReleaseHuckepack(target, st, false);
            st.MagnetToMe = false;

            EjectPlayerSilent(target);
            SetStatus("Baue Netzwerk-Kaefig um " + pName + "...");

            yield return StartCoroutine(ResolveNetworkedCagePrefabsCoroutine());

            ch = target != null ? target.GetPlayerCharacter() : null;
            if (target == null || ch == null) yield break;

            EjectPlayerSilent(target);
            Vector3 center = ch.GetPlayerPosition();
            Vector3 size = _cachedCageWallSize.sqrMagnitude > 0.01f ? _cachedCageWallSize : new Vector3(2.4f, 1.5f, 0.35f);
            bool longAlongZ = size.z > size.x;
            float panelLength = Mathf.Max(size.x, size.z);
            float panelHeight = Mathf.Max(0.8f, size.y);
            float radius = Mathf.Clamp(panelLength * 0.54f, 1.55f, 2.55f);

            st.CageCenter = center;
            st.CageRadius = Mathf.Max(1.30f, radius - 0.35f);
            st.Caged = true;

            st.CageBoundsGo = CreateLocalCageColliderEnclosure(nid, center, st.CageRadius + 0.15f);
            _localCageColliderBoxes.Add(st.CageBoundsGo);

            TeleportCharacterSafe(target, ch, center + Vector3.up * 0.35f, ch.GetPlayerRotation());

            if (!string.IsNullOrEmpty(_cachedCageWallKey) || _cachedCageWallRef != null)
            {
                bool twoTiers = panelHeight < 1.9f;
                int tiers = twoTiers ? 2 : 1;
                float extraYaw = longAlongZ ? 90f : 0f;

                for (int t = 0; t < tiers; t++)
                {
                    float yPos = center.y + 0.02f + (t * (panelHeight * 0.92f));
                    for (int s = 0; s < 4; s++)
                    {
                        float yaw = s * 90f;
                        Quaternion sideDir = Quaternion.Euler(0f, yaw, 0f);
                        Vector3 wallPos = new Vector3(center.x, yPos, center.z) + (sideDir * Vector3.forward) * radius;
                        Quaternion wallRot = Quaternion.Euler(0f, yaw + extraYaw, 0f);
                        SpawnJailCagePiece(target, st, wallPos, wallRot);
                    }
                }

                // Roof slab on top of cage so Fly/Bounce cannot see out of top
                if (_cachedCageRoofRef != null)
                {
                    Vector3 roofPos = center + Vector3.up * (twoTiers ? (panelHeight * 1.85f + 0.2f) : (panelHeight + 0.2f));
                    roofPos.y = Mathf.Max(roofPos.y, center.y + 2.45f);
                    NetworkPrefab.SpawnNetworkPrefab(_cachedCageRoofRef, delegate(HawkNetworkBehaviour behaviour)
                    {
                        if (behaviour == null) return;
                        GameObject go = behaviour.gameObject;
                        if (target == null || st == null || !st.Caged)
                        {
                            DestroyNetworkObjectCleanly(go);
                            return;
                        }
                        SetRigidbodiesKinematic(go, true);
                        st.CageObjects.Add(go);
                        _allSpawnedCageObjects.Add(go);
                    }, roofPos, Quaternion.identity, null, false, true, false, false);
                }
                SetStatus("Kaefig um " + pName + " gespawnt (ausbruchssicher + alle Clients)!");
            }
            else
            {
                SetStatus("Kaefig-Zone um " + pName + " aktiv (Collider-Sperre).");
            }
        }

        private void RemoveJailCageInternal(RemotePlayerModState st)
        {
            if (st == null) return;
            st.Caged = false;
            if (st.CageBoundsGo != null)
            {
                _localCageColliderBoxes.Remove(st.CageBoundsGo);
                try { UnityEngine.Object.Destroy(st.CageBoundsGo); } catch { }
                st.CageBoundsGo = null;
            }
            for (int i = st.CageObjects.Count - 1; i >= 0; i--)
            {
                GameObject go = st.CageObjects[i];
                _allSpawnedCageObjects.Remove(go);
                if (go != null) DestroyNetworkObjectCleanly(go);
            }
            st.CageObjects.Clear();
        }

        private void SpawnJailCageForTarget(PlayerController target, string pName)
        {
            if (!IsServerOrSingleplayer() || target == null) { SetStatus("Nur als Host moeglich!"); return; }
            StartCoroutine(SpawnJailCageCoroutine(target, pName));
        }

        private void RemoveJailCageForTarget(PlayerController target, string pName)
        {
            if (!IsServerOrSingleplayer() || target == null || target.networkObject == null) { SetStatus("Nur als Host moeglich!"); return; }
            RemotePlayerModState st = GetRemoteMods(target.networkObject.GetNetworkID(), false);
            RemoveJailCageInternal(st);
            SetStatus("Kaefig fuer " + pName + " entfernt!");
        }

        private void SpawnJailCageForAllRemote()
        {
            if (!IsServerOrSingleplayer() || !GameInstance.InstanceExists) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerController localPc = GetLocalPlayerController();
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            int count = 0;
            if (players != null)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    PlayerController p = players[i];
                    if (p == null || p == localPc || p.GetPlayerCharacter() == null) continue;
                    StartCoroutine(SpawnJailCageCoroutine(p, SafeGetPlayerName(p)));
                    count++;
                }
            }
            SetStatus("Spawne Kaefige um " + count + " Spieler!");
        }

        private void RemoveAllJailCages()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            foreach (KeyValuePair<uint, RemotePlayerModState> kv in _remoteMods)
            {
                RemoveJailCageInternal(kv.Value);
            }
            for (int i = _localCageColliderBoxes.Count - 1; i >= 0; i--)
            {
                if (_localCageColliderBoxes[i] != null)
                {
                    try { UnityEngine.Object.Destroy(_localCageColliderBoxes[i]); } catch { }
                }
            }
            _localCageColliderBoxes.Clear();
            for (int i = _allSpawnedCageObjects.Count - 1; i >= 0; i--)
            {
                if (_allSpawnedCageObjects[i] != null) DestroyNetworkObjectCleanly(_allSpawnedCageObjects[i]);
            }
            _allSpawnedCageObjects.Clear();
            SetStatus("Alle Kaefige entfernt!");
        }

        private static void StepCageContainmentFrame(PlayerController p, PlayerCharacter ch, RemotePlayerModState st)
        {
            if (p == null || ch == null || st == null || !st.Caged) return;
            EjectPlayerSilent(p);
            Vector3 cur = ch.GetPlayerPosition();
            float dx = cur.x - st.CageCenter.x;
            float dz = cur.z - st.CageCenter.z;
            float dy = cur.y - st.CageCenter.y;
            float distSq = dx * dx + dz * dz;
            if (distSq > (st.CageRadius * st.CageRadius) || dy < -0.9f || dy > 2.4f)
            {
                TeleportCharacterSafe(p, ch, st.CageCenter + Vector3.up * 0.38f, ch.GetPlayerRotation());
            }
        }

        // --- 2. Fake-UFO-Entfuehrung (UFO spawnt drueber, Strahl AN, hoch + raus aufs Meer + Drop) ---

        private void StartFakeUfoAbduction(PlayerController target, string pName)
        {
            if (!IsServerOrSingleplayer() || target == null || target.networkObject == null) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerCharacter ch = target.GetPlayerCharacter();
            if (ch == null) { SetStatus(pName + " hat keinen aktiven Charakter!"); return; }

            uint nid = target.networkObject.GetNetworkID();
            RemotePlayerModState st = GetRemoteMods(nid, true);
            if (st.Abducted)
            {
                SetStatus(pName + " wird bereits entfuehrt!");
                return;
            }
            if (st.HuckepackMode != 0) ReleaseHuckepack(target, st, false);
            RemoveJailCageInternal(st);
            st.MagnetToMe = false;

            st.AbductionRoutine = StartCoroutine(FakeUfoAbductionCoroutine(target, st, pName));
        }

        private void StartFakeUfoAbductionForAllRemote()
        {
            if (!IsServerOrSingleplayer() || !GameInstance.InstanceExists) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerController localPc = GetLocalPlayerController();
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            int started = 0;
            if (players != null)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    PlayerController p = players[i];
                    if (p == null || p == localPc || p.GetPlayerCharacter() == null) continue;
                    StartFakeUfoAbduction(p, SafeGetPlayerName(p));
                    started++;
                }
            }
            SetStatus("Fake-UFO-Entfuehrung fuer " + started + " Spieler gestartet!");
        }

        private void StopAllAbductions()
        {
            if (!IsServerOrSingleplayer()) { SetStatus("Nur als Host moeglich!"); return; }
            foreach (KeyValuePair<uint, RemotePlayerModState> kv in _remoteMods)
            {
                RemotePlayerModState st = kv.Value;
                if (st == null) continue;
                if (st.AbductionRoutine != null)
                {
                    try { StopCoroutine(st.AbductionRoutine); } catch { }
                    st.AbductionRoutine = null;
                }
                st.Abducted = false;
                if (st.AbductionUfoGo != null)
                {
                    DestroyNetworkObjectCleanly(st.AbductionUfoGo);
                    _allSpawnedAbductionUfos.Remove(st.AbductionUfoGo);
                    st.AbductionUfoGo = null;
                }
            }
            PlayerController localPc = GetLocalPlayerController();
            List<PlayerController> players = GameInstance.InstanceExists ? GameInstance.Instance.GetPlayerControllers() : null;
            if (players != null)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    if (players[i] != null && players[i] != localPc) SetCharacterGravityEnabled(players[i].GetPlayerCharacter(), true);
                }
            }
            for (int i = _allSpawnedAbductionUfos.Count - 1; i >= 0; i--)
            {
                if (_allSpawnedAbductionUfos[i] != null) DestroyNetworkObjectCleanly(_allSpawnedAbductionUfos[i]);
            }
            _allSpawnedAbductionUfos.Clear();
            SetStatus("Alle UFO-Entfuehrungen gestoppt!");
        }

        private IEnumerator FakeUfoAbductionCoroutine(PlayerController target, RemotePlayerModState st, string pName)
        {
            st.Abducted = true;
            EjectPlayerSilent(target);

            PlayerCharacter ch = target.GetPlayerCharacter();
            if (ch == null) { st.Abducted = false; st.AbductionRoutine = null; yield break; }

            Vector3 startPos = ch.GetPlayerPosition();
            string ufoName;
            AssetReference ufoRef = GetOrCreateVehicleRef("Vehicle_UFO", "c2d3391a281439741815d01bfe9b30f3", out ufoName);
            if (ufoRef == null)
            {
                st.Abducted = false;
                st.AbductionRoutine = null;
                SetStatus("Vehicle_UFO Asset nicht gefunden!");
                yield break;
            }

            SetStatus("UFO entfuehrt " + pName + "...");
            GameObject ufoGo = null;
            bool spawnFinished = false;

            NetworkPrefab.SpawnNetworkPrefab(
                ufoRef,
                delegate(HawkNetworkBehaviour behaviour)
                {
                    if (behaviour != null) ufoGo = behaviour.gameObject;
                    spawnFinished = true;
                },
                startPos + Vector3.up * 13.0f,
                Quaternion.identity,
                null,
                false,
                true,
                false,
                false
            );

            float waitElapsed = 0f;
            while (!spawnFinished && waitElapsed < 5.0f)
            {
                waitElapsed += Time.deltaTime;
                yield return null;
            }

            if (ufoGo == null || !st.Abducted || target == null || target.GetPlayerCharacter() == null)
            {
                if (ufoGo != null) DestroyNetworkObjectCleanly(ufoGo);
                st.Abducted = false;
                st.AbductionRoutine = null;
                yield break;
            }

            st.AbductionUfoGo = ufoGo;
            _allSpawnedAbductionUfos.Add(ufoGo);

            PlayerVehicle pv = ufoGo.GetComponentInChildren<PlayerVehicle>(true);
            Rigidbody ufoRb = ufoGo.GetComponentInChildren<Rigidbody>(true);
            PlayerUFO ufoComp = ufoGo.GetComponentInChildren<PlayerUFO>(true);
            PlayerUFOBeam ufoBeam = ufoGo.GetComponentInChildren<PlayerUFOBeam>(true);
            PlayerUFOSound ufoSound = ufoGo.GetComponentInChildren<PlayerUFOSound>(true);

            if (pv != null)
            {
                try
                {
                    pv.SetIsOptimized(false);
                    pv.SetVehicleEnabled(true, true, true);
                    pv.SetInteractable(false);
                    pv.SetIndestructable(this, true);
                }
                catch { }
            }
            if (ufoRb != null)
            {
                ufoRb.useGravity = false;
                ufoRb.isKinematic = true;
                ufoRb.velocity = Vector3.zero;
                ufoRb.angularVelocity = Vector3.zero;
            }
            if (ufoComp != null) { try { ufoComp.TurnEngineOn(); } catch { } }
            if (ufoBeam != null) { try { ufoBeam.SetBeamOn(true, false); ufoBeam.TurnOnBeam(); } catch { } }
            if (ufoSound != null) { try { ufoSound.SetEngineOn(true); ufoSound.SetTractorBeamOn(true); } catch { } }

            // Radial outward direction over open sea (away from map center)
            Vector3 radialFlat = new Vector3(startPos.x, 0f, startPos.z);
            Vector3 escapeDir = radialFlat.sqrMagnitude > 25f ? radialFlat.normalized : Vector3.forward;

            // Phase 1: Descend UFO to hover height + lock victim in beam (1.2s)
            Vector3 hoverPos = startPos + Vector3.up * 8.0f;
            Vector3 initialUfoPos = ufoGo.transform.position;
            float elapsed = 0f;
            while (elapsed < 1.2f && st.Abducted && ufoGo != null && target != null)
            {
                ch = target.GetPlayerCharacter();
                if (ch == null) break;
                EjectPlayerSilent(target);
                SetCharacterGravityEnabled(ch, false);
                float t = elapsed / 1.2f;
                Vector3 curUfoPos = Vector3.Lerp(initialUfoPos, hoverPos, t);
                MoveKinematicUfo(ufoGo, ufoRb, curUfoPos, elapsed);
                KeepVictimInUfoBeam(target, ch, curUfoPos - Vector3.up * 4.5f, elapsed, ufoBeam);
                elapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }

            // Phase 2: Lift victim +56m high into the air (3.0s)
            Vector3 highPos = new Vector3(startPos.x, startPos.y + 56f, startPos.z);
            elapsed = 0f;
            while (elapsed < 3.0f && st.Abducted && ufoGo != null && target != null)
            {
                ch = target.GetPlayerCharacter();
                if (ch == null) break;
                EjectPlayerSilent(target);
                SetCharacterGravityEnabled(ch, false);
                float t = Mathf.SmoothStep(0f, 1f, elapsed / 3.0f);
                Vector3 curUfoPos = Vector3.Lerp(hoverPos, highPos, t);
                MoveKinematicUfo(ufoGo, ufoRb, curUfoPos, elapsed + 1.2f);
                KeepVictimInUfoBeam(target, ch, curUfoPos - Vector3.up * 4.6f, elapsed + 1.2f, ufoBeam);
                elapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }

            // Phase 3: Carry victim +90m horizontally outward toward ocean (3.6s)
            Vector3 seaDropPos = highPos + escapeDir * 90f;
            elapsed = 0f;
            while (elapsed < 3.6f && st.Abducted && ufoGo != null && target != null)
            {
                ch = target.GetPlayerCharacter();
                if (ch == null) break;
                EjectPlayerSilent(target);
                SetCharacterGravityEnabled(ch, false);
                float t = Mathf.SmoothStep(0f, 1f, elapsed / 3.6f);
                Vector3 curUfoPos = Vector3.Lerp(highPos, seaDropPos, t);
                MoveKinematicUfo(ufoGo, ufoRb, curUfoPos, elapsed + 4.2f);
                KeepVictimInUfoBeam(target, ch, curUfoPos - Vector3.up * 4.6f, elapsed + 4.2f, ufoBeam);
                elapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }

            // Phase 4: Cut tractor beam, drop victim, fly UFO away and despawn
            if (ufoBeam != null) { try { ufoBeam.TurnOffBeam(); ufoBeam.SetBeamOn(false, false); } catch { } }
            if (ufoSound != null) { try { ufoSound.SetTractorBeamOn(false); } catch { } }

            ch = target != null ? target.GetPlayerCharacter() : null;
            if (ch != null)
            {
                SetCharacterGravityEnabled(ch, true);
                PlayerCharacterMovement pcm = ch.GetPlayerCharacterMovement();
                Rigidbody hip = pcm != null ? pcm.GetHipRigidbody() : ch.GetComponentInChildren<Rigidbody>();
                if (hip != null) hip.velocity = Vector3.down * 7f;
            }
            st.Abducted = false;

            if (ufoGo != null)
            {
                Vector3 departStart = ufoGo.transform.position;
                Vector3 departEnd = departStart + Vector3.up * 55f;
                elapsed = 0f;
                while (elapsed < 1.2f && ufoGo != null)
                {
                    float t = (elapsed / 1.2f) * (elapsed / 1.2f);
                    MoveKinematicUfo(ufoGo, ufoRb, Vector3.Lerp(departStart, departEnd, t), elapsed + 8.0f);
                    elapsed += Time.fixedDeltaTime;
                    yield return new WaitForFixedUpdate();
                }
                if (ufoSound != null) { try { ufoSound.SetEngineOn(false); } catch { } }
                if (ufoComp != null) { try { ufoComp.TurnEngineOff(); } catch { } }
                _allSpawnedAbductionUfos.Remove(ufoGo);
                DestroyNetworkObjectCleanly(ufoGo);
            }

            st.AbductionUfoGo = null;
            st.AbductionRoutine = null;
            SetStatus(pName + " wurde vom UFO abgeworfen!");
        }

        private static void MoveKinematicUfo(GameObject ufoGo, Rigidbody ufoRb, Vector3 pos, float timeSec)
        {
            Quaternion rot = Quaternion.Euler(Mathf.Sin(timeSec * 1.9f) * 4f, (timeSec * 95f) % 360f, Mathf.Cos(timeSec * 2.1f) * 4f);
            if (ufoRb != null)
            {
                ufoRb.MovePosition(pos);
                ufoRb.MoveRotation(rot);
            }
            else
            {
                ufoGo.transform.position = pos;
                ufoGo.transform.rotation = rot;
            }
        }

        private static void KeepVictimInUfoBeam(PlayerController target, PlayerCharacter ch, Vector3 beamTargetPos, float timeSec, PlayerUFOBeam beam)
        {
            if (beam != null && !beam.IsBeamOn())
            {
                try { beam.SetBeamOn(true, false); } catch { }
            }
            PlayerCharacterMovement pcm = ch.GetPlayerCharacterMovement();
            Rigidbody hip = pcm != null ? pcm.GetHipRigidbody() : ch.GetComponentInChildren<Rigidbody>();
            Vector3 cur = ch.GetPlayerPosition();
            Vector3 desired = beamTargetPos + new Vector3(Mathf.Sin(timeSec * 3.5f) * 0.35f, Mathf.Sin(timeSec * 5.0f) * 0.25f, Mathf.Cos(timeSec * 3.5f) * 0.35f);
            float dist = Vector3.Distance(cur, desired);
            if (dist > 6.5f || hip == null)
            {
                TeleportCharacterSafe(target, ch, desired, Quaternion.Euler(0f, (timeSec * 140f) % 360f, 0f));
            }
            else
            {
                hip.velocity = (desired - hip.position) * 14f;
                hip.angularVelocity = new Vector3(0f, 5.5f, 0f);
            }
        }

        // --- 3. Schrott-Tausch (Aktuelles Fahrzeug -> kaputtes Rost-Auto oder 3-Wheeler) ---

        private void SwapVictimVehicleToScrap(PlayerController target, string pName, bool threeWheeler)
        {
            if (!IsServerOrSingleplayer() || target == null) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerCharacter ch = target.GetPlayerCharacter();
            if (ch == null) { SetStatus(pName + " hat keinen aktiven Charakter!"); return; }

            PlayerVehicle oldVeh = GetCurrentDrivenVehicle(target);
            Vector3 spawnPos;
            Quaternion spawnRot;
            bool wasInVehicle = oldVeh != null;

            if (oldVeh != null)
            {
                spawnPos = oldVeh.transform.position + Vector3.up * 0.35f;
                spawnRot = oldVeh.transform.rotation;
                try { oldVeh.EvacuateAll(); } catch { }
                EjectPlayerSilent(target);
                DestroyNetworkObjectCleanly(oldVeh.gameObject);
            }
            else
            {
                EjectPlayerSilent(target);
                Vector3 fwd = ch.GetPlayerForward();
                spawnPos = ch.GetPlayerPosition() + fwd * 2.2f + Vector3.up * 0.45f;
                spawnRot = ch.GetPlayerRotation();
            }

            StartCoroutine(SpawnScrapAndSeatCoroutine(target, pName, spawnPos, spawnRot, threeWheeler, wasInVehicle));
        }

        private void SwapAllRemoteVehiclesToScrap(bool threeWheeler)
        {
            if (!IsServerOrSingleplayer() || !GameInstance.InstanceExists) { SetStatus("Nur als Host moeglich!"); return; }
            PlayerController localPc = GetLocalPlayerController();
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            int count = 0;
            if (players != null)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    PlayerController p = players[i];
                    if (p == null || p == localPc || p.GetPlayerCharacter() == null) continue;
                    SwapVictimVehicleToScrap(p, SafeGetPlayerName(p), threeWheeler);
                    count++;
                }
            }
            SetStatus("Schrott-Tausch (" + (threeWheeler ? "3-Wheeler" : "Schrott-Auto") + ") fuer " + count + " Spieler!");
        }

        private IEnumerator SpawnScrapAndSeatCoroutine(PlayerController target, string pName, Vector3 spawnPos, Quaternion spawnRot, bool threeWheeler, bool autoSeat)
        {
            // Small delay ensures HawkNetworking finishes clearing old vehicle references before spawning replacement
            yield return new WaitForSeconds(0.14f);
            if (target == null) yield break;

            string resolvedName;
            AssetReference scrapRef = threeWheeler
                ? GetOrCreateVehicleRef("Arcade_Vehicle_ThreeWheelCar", "14b10280fe41edc47913afef76471384", out resolvedName)
                : GetOrCreateVehicleRef("Vehicle_Destroyed Car", "023af0f7775137c4eae6b06ffafe4c11", out resolvedName);

            if (scrapRef == null)
            {
                SetStatus("Schrott-Fahrzeug Asset nicht gefunden!");
                yield break;
            }

            GameObject spawnedGo = null;
            bool spawnDone = false;
            NetworkPrefab.SpawnNetworkPrefab(
                scrapRef,
                delegate(HawkNetworkBehaviour behaviour)
                {
                    if (behaviour != null) spawnedGo = behaviour.gameObject;
                    spawnDone = true;
                },
                spawnPos,
                spawnRot,
                null,
                true,
                true,
                false,
                true
            );

            float wait = 0f;
            while (!spawnDone && wait < 4.0f) { wait += Time.deltaTime; yield return null; }

            if (spawnedGo == null)
            {
                SetStatus("Schrott-Tausch fehlgeschlagen fuer " + pName);
                yield break;
            }

            _spawnedVehicles.Add(spawnedGo);
            PlayerVehicle pv = spawnedGo.GetComponentInChildren<PlayerVehicle>(true);
            if (pv != null)
            {
                UnlockSpawnedVehicleMovement(pv);
                PlayerVehicleCustomizeColour colComp = pv.GetVehicleCustomize() as PlayerVehicleCustomizeColour;
                if (colComp != null)
                {
                    try { colComp.SetPrimaryColour(new Color(0.42f, 0.25f, 0.13f, 1f), true); } catch { }
                }
                if (autoSeat && target != null && target.GetPlayerCharacter() != null)
                {
                    yield return new WaitForFixedUpdate();
                    try
                    {
                        ActionEnterExitInteract aee = pv.GetActionEnterExitInteract();
                        if (aee != null && aee.IsAvaliableToEnter_NoInteract(target))
                        {
                            MethodInfo enterMi = aee.GetType().GetMethod("EnterAction", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                            if (enterMi != null) enterMi.Invoke(aee, new object[] { target, true });
                            else aee.RequestEnter(target);
                        }
                    }
                    catch { }
                }
            }
            SetStatus(pName + " faehrt jetzt: " + (threeWheeler ? "Klapp-3-Wheeler" : "Schrott-Auto") + "!");
        }

        // --- 4. Huckepack / Menschlicher Rucksack & Auto-Kuehlerfigur ---

        private static void ClearHuckepackIgnoreLists(RemotePlayerModState st)
        {
            if (st == null) return;
            for (int i = 0; i < st.HuckepackLocalCols.Count; i++)
            {
                Collider lc = st.HuckepackLocalCols[i];
                if (lc == null) continue;
                for (int j = 0; j < st.HuckepackTargetCols.Count; j++)
                {
                    Collider tc = st.HuckepackTargetCols[j];
                    if (tc != null)
                    {
                        try { Physics.IgnoreCollision(lc, tc, false); } catch { }
                    }
                }
            }
            st.HuckepackLocalCols.Clear();
            st.HuckepackTargetCols.Clear();
            st.HuckepackLastVehGo = null;
        }

        private static void SyncHuckepackCollisions(PlayerCharacter localChar, PlayerVehicle localVeh, PlayerCharacter targetChar, RemotePlayerModState st)
        {
            if (st == null || targetChar == null) return;
            GameObject curVehGo = localVeh != null ? localVeh.gameObject : null;
            if (Time.time < st.NextHuckepackCollisionSync && curVehGo == st.HuckepackLastVehGo && st.HuckepackTargetCols.Count > 0)
            {
                return;
            }
            ClearHuckepackIgnoreLists(st);
            st.NextHuckepackCollisionSync = Time.time + 1.0f;
            st.HuckepackLastVehGo = curVehGo;

            Collider[] tCols = targetChar.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < tCols.Length; i++)
            {
                if (tCols[i] != null) st.HuckepackTargetCols.Add(tCols[i]);
            }
            if (localChar != null)
            {
                Collider[] lCols = localChar.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < lCols.Length; i++)
                {
                    if (lCols[i] != null) st.HuckepackLocalCols.Add(lCols[i]);
                }
            }
            if (curVehGo != null)
            {
                Collider[] vCols = curVehGo.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < vCols.Length; i++)
                {
                    if (vCols[i] != null) st.HuckepackLocalCols.Add(vCols[i]);
                }
            }

            for (int i = 0; i < st.HuckepackLocalCols.Count; i++)
            {
                Collider lc = st.HuckepackLocalCols[i];
                if (lc == null) continue;
                for (int j = 0; j < st.HuckepackTargetCols.Count; j++)
                {
                    Collider tc = st.HuckepackTargetCols[j];
                    if (tc != null)
                    {
                        try { Physics.IgnoreCollision(lc, tc, true); } catch { }
                    }
                }
            }
        }

        private static bool ComputeHuckepackAnchor(PlayerController localPc, PlayerCharacter localChar, int mode, out Vector3 anchor, out Quaternion rot, out Vector3 carrierVel, out PlayerVehicle localVeh)
        {
            anchor = Vector3.zero;
            rot = Quaternion.identity;
            carrierVel = Vector3.zero;
            localVeh = null;
            if (localPc == null || localChar == null) return false;

            localVeh = GetCurrentDrivenVehicle(localPc);
            PlayerCharacterMovement localPcm = localChar.GetPlayerCharacterMovement();
            Rigidbody localHip = localPcm != null ? localPcm.GetHipRigidbody() : null;

            if (mode == 2 && localVeh != null)
            {
                Transform vTr = localVeh.transform;
                PlayerVehicleMovement pvm = localVeh.GetVehicleMovementBase();
                Rigidbody vRb = pvm != null ? pvm.GetRigidbody() : localVeh.GetComponentInChildren<Rigidbody>();
                if (vRb != null) carrierVel = vRb.velocity;
                else if (localHip != null) carrierVel = localHip.velocity;

                anchor = vTr.position + vTr.up * 1.45f + vTr.forward * 1.55f;
                rot = vTr.rotation;
                return true;
            }

            if (localHip != null) carrierVel = localHip.velocity;
            Vector3 carrierBase = localHip != null ? localHip.position : localChar.GetPlayerPosition();
            if (mode == 2)
            {
                // Front hood fallback when carrier is on foot
                anchor = carrierBase + localChar.GetPlayerForward() * 0.72f + Vector3.up * 0.35f;
            }
            else
            {
                // Mode 1: Backpack on carrier's back
                anchor = carrierBase - localChar.GetPlayerForward() * 0.52f + Vector3.up * 0.42f;
            }
            rot = localChar.GetPlayerRotation();
            return true;
        }

        private void ReleaseHuckepack(PlayerController target, RemotePlayerModState st, bool launchForward)
        {
            if (st != null)
            {
                st.HuckepackMode = 0;
                ClearHuckepackIgnoreLists(st);
            }
            PlayerCharacter ch = target != null ? target.GetPlayerCharacter() : null;
            if (ch != null)
            {
                SetCharacterGravityEnabled(ch, true);
                if (launchForward)
                {
                    PlayerController localPc = GetLocalPlayerController();
                    PlayerCharacter localChar = localPc != null ? localPc.GetPlayerCharacter() : null;
                    Vector3 fwd = localChar != null ? localChar.GetPlayerForward() : Vector3.forward;
                    PlayerCharacterMovement pcm = ch.GetPlayerCharacterMovement();
                    Rigidbody hip = pcm != null ? pcm.GetHipRigidbody() : ch.GetComponentInChildren<Rigidbody>();
                    if (hip != null)
                    {
                        hip.velocity = fwd * 12f + Vector3.up * 6f;
                    }
                }
            }
        }

        private void SetHuckepackMode(PlayerController target, RemotePlayerModState st, string pName, int mode)
        {
            if (!IsServerOrSingleplayer() || target == null || st == null) { SetStatus("Nur als Host moeglich!"); return; }
            if (mode <= 0)
            {
                ReleaseHuckepack(target, st, true);
                SetStatus(pName + " abgeworfen!");
                return;
            }

            PlayerController localPc = GetLocalPlayerController();
            PlayerCharacter localChar = localPc != null ? localPc.GetPlayerCharacter() : null;
            PlayerCharacter targetChar = target.GetPlayerCharacter();
            if (localChar == null || targetChar == null) { SetStatus("Charakter nicht bereit!"); return; }

            st.MagnetToMe = false;
            RemoveJailCageInternal(st);
            EjectPlayerSilent(target);
            st.HuckepackMode = mode;
            st.NextHuckepackCollisionSync = 0f;

            Vector3 anchor;
            Quaternion rot;
            Vector3 cVel;
            PlayerVehicle localVeh;
            if (ComputeHuckepackAnchor(localPc, localChar, mode, out anchor, out rot, out cVel, out localVeh))
            {
                SyncHuckepackCollisions(localChar, localVeh, targetChar, st);
                SetCharacterGravityEnabled(targetChar, false);
                TeleportCharacterSafe(target, targetChar, anchor, rot);
            }
            SetStatus(pName + (mode == 2 ? " sitzt jetzt als Auto-Kuehlerfigur!" : " klebt jetzt als Rucksack an deinem Ruecken!"));
        }

        private static void StepHuckepackFixed(PlayerController localPc, PlayerCharacter localChar, PlayerController target, PlayerCharacter targetChar, Rigidbody targetHip, RemotePlayerModState st)
        {
            if (st == null || st.HuckepackMode <= 0 || localChar == null || targetChar == null || targetHip == null) return;
            EjectPlayerSilent(target);
            SetCharacterGravityEnabled(targetChar, false);

            Vector3 anchor;
            Quaternion targetRot;
            Vector3 carrierVel;
            PlayerVehicle localVeh;
            if (!ComputeHuckepackAnchor(localPc, localChar, st.HuckepackMode, out anchor, out targetRot, out carrierVel, out localVeh)) return;

            SyncHuckepackCollisions(localChar, localVeh, targetChar, st);

            float dist = Vector3.Distance(targetHip.position, anchor);
            if (dist > 4.0f)
            {
                TeleportCharacterSafe(target, targetChar, anchor, targetRot);
            }
            else
            {
                targetHip.velocity = (anchor - targetHip.position) * 26f + carrierVel;
                targetHip.angularVelocity = Vector3.zero;
                targetHip.MoveRotation(Quaternion.Slerp(targetHip.rotation, targetRot, Time.fixedDeltaTime * 16f));
            }
        }

        private void ResetAllRemoteMods()
        {
            if (!IsServerOrSingleplayer() || !GameInstance.InstanceExists) { SetStatus("Nur als Host moeglich!"); return; }
            _playerOrbitMode = false;
            SetFreezeAll(false);
            PlayerController localPc = GetLocalPlayerController();
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            if (players != null)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    PlayerController p = players[i];
                    if (p == null || p == localPc) continue;
                    ResetSingleRemotePlayer(p, SafeGetPlayerName(p));
                }
            }
            CleanupAllTrollingObjects();
            CleanupAllTrollingObjects();
            _remoteMods.Clear();
            SetStatus("Alle Mods fuer alle anderen Spieler komplett zurueckgesetzt!");
        }

        private void ApplyRemoteFlyStep(PlayerCharacter ch, PlayerCharacterMovement pcm, Rigidbody hip)
        {
            if (ch == null || pcm == null || hip == null || pcm.IsNoClipEnabled()) return;
            Rigidbody[] bodies = ch.GetComponentsInChildren<Rigidbody>();
            for (int b = 0; b < bodies.Length; b++)
            {
                if (bodies[b] != null && bodies[b].useGravity) bodies[b].useGravity = false;
            }
            PlayerInput pin = pcm.GetLastInput();
            Vector3 right = hip.transform.right;
            Vector3 fwd = Quaternion.AngleAxis(pin.xRotationAngle, right) * hip.transform.forward;
            Vector3 dir = fwd * pin.vertical + right * pin.horizontal;
            if (pin.bJump) dir += Vector3.up;
            if (pin.bLeftArmGrab && pin.bRightArmGrab) dir -= Vector3.up;
            float mult = pin.bSprint ? 2.0f : 1.0f;
            hip.velocity = dir.sqrMagnitude > 0.001f ? (dir.normalized * (_remoteFlySpeed * mult)) : Vector3.zero;
        }

        private void ApplyContinuousRemoteMods(bool isFixed)
        {
            if (_remoteMods.Count == 0 || !IsServerOrSingleplayer() || !GameInstance.InstanceExists) return;
            PlayerController localPc = GetLocalPlayerController();
            PlayerCharacter localChar = localPc != null ? localPc.GetPlayerCharacter() : null;
            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            if (players == null) return;

            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p == null || p == localPc || p.networkObject == null) continue;
                uint nid = p.networkObject.GetNetworkID();
                RemotePlayerModState st;
                if (!_remoteMods.TryGetValue(nid, out st)) continue;

                PlayerCharacter ch = p.GetPlayerCharacter();
                if (ch == null) continue;
                PlayerCharacterMovement pcm = ch.GetPlayerCharacterMovement();
                RagdollController rc = ch.GetRagdollController();
                PlayerBody body = ch.GetPlayerBody();
                Rigidbody hip = pcm != null ? pcm.GetHipRigidbody() : null;

                if (isFixed)
                {
                    if (st.HuckepackMode > 0 && !st.Abducted)
                    {
                        StepHuckepackFixed(localPc, localChar, p, ch, hip, st);
                    }
                    else if (pcm != null && hip != null)
                    {
                        if (st.Fly)
                        {
                            ApplyRemoteFlyStep(ch, pcm, hip);
                        }
                        else if (st.LowGravity && !pcm.IsNoClipEnabled())
                        {
                            Rigidbody[] bodies = ch.GetComponentsInChildren<Rigidbody>();
                            Vector3 antiG = -Physics.gravity * 0.76f;
                            for (int b = 0; b < bodies.Length; b++)
                            {
                                if (bodies[b] != null && bodies[b].useGravity) bodies[b].AddForce(antiG, ForceMode.Acceleration);
                            }
                        }

                        if (st.InfiniteJump && !st.Fly && !pcm.IsNoClipEnabled())
                        {
                            PlayerInput pin = pcm.GetLastInput();
                            if (pin.bJump && !st.PrevJumpInput && !pcm.IsGrounded())
                            {
                                Vector3 v = hip.velocity;
                                v.y = 11f * Mathf.Max(1f, st.JumpMult);
                                hip.velocity = v;
                            }
                            st.PrevJumpInput = pin.bJump;
                        }

                        if (st.Bounce && !st.Fly && !pcm.IsNoClipEnabled() && pcm.IsGrounded() && hip.velocity.y < 3f)
                        {
                            Vector3 bv = hip.velocity;
                            bv.y = 18f * Mathf.Max(1f, st.JumpMult);
                            hip.velocity = bv;
                        }

                        if (st.Spin)
                        {
                            hip.angularVelocity = new Vector3(0f, 26f, 0f);
                        }
                    }
                    continue;
                }

                // Non-FixedUpdate frame maintenance (state sync, cosmetics, respawn persistence)
                if (pcm != null)
                {
                    if (st.NoClip && !pcm.IsNoClipEnabled()) pcm.SetNoClipEnabled(true);
                    if (Math.Abs(pcm.GetSpeedMultiplier() - st.SpeedMult) > 0.01f) pcm.SetSpeedMultiplier(st.SpeedMult);
                    if (Math.Abs(pcm.GetJumpMultiplier() - st.JumpMult) > 0.01f) pcm.SetJumpMultiplier(st.JumpMult);
                    if (st.Fly) ApplyRemoteFlyStep(ch, pcm, hip);
                }

                if (rc != null)
                {
                    if (st.Godmode) rc.ResetKnockoutTime();
                    if (st.NoRagdoll && !rc.IsRagdollStateLocked()) rc.LockRagdollState("TM_RemoteNoRag_" + nid);
                }

                if (body != null)
                {
                    if (st.AntiGrab)
                    {
                        body.SetGrabable(false);
                        if (body.IsBeingGrabbed()) body.ForceUngrab();
                    }
                    if (body.GetHead() != null)
                    {
                        Vector3 ht = st.BigHead ? Vector3.one * 2.5f : Vector3.one;
                        if (body.GetHead().transform.localScale != ht) body.GetHead().transform.localScale = ht;
                    }
                }

                Vector3 ts = Vector3.one * st.Scale;
                if (ch.transform.localScale != ts) ch.transform.localScale = ts;

                if (st.RainbowSkin && Time.time >= st.NextSkinTime)
                {
                    st.NextSkinTime = Time.time + 0.16f;
                    st.RainbowHue = (st.RainbowHue + 0.04f) % 1f;
                    CharacterCustomize cc = ch.GetPlayerCharacterCustomize();
                    if (cc != null) cc.SetCharacterColor(Color.HSVToRGB(st.RainbowHue, 0.92f, 1f), false, 999f);
                }

                if (st.DiscoOutfit && Time.time >= st.NextOutfitTime)
                {
                    st.NextOutfitTime = Time.time + 0.65f;
                    ApplyOutfitAction(p, "mix");
                }

                if (st.MoneyRain && Time.time >= st.NextMoneyTime)
                {
                    st.NextMoneyTime = Time.time + 0.45f;
                    int bagVal;
                    if (!TryParseAmount(_bagAmountInput, out bagVal)) bagVal = 10000;
                    Vector3 rnd = new Vector3(UnityEngine.Random.Range(-1.8f, 1.8f), UnityEngine.Random.Range(4.2f, 6.8f), UnityEngine.Random.Range(-1.8f, 1.8f));
                    SpawnMoneyBagAt(ch.GetPlayerPosition() + rnd, bagVal);
                }

                if (st.ExplosiveAura && pcm != null && Time.time >= st.NextBoomTime)
                {
                    PlayerInput pin = pcm.GetLastInput();
                    if (pin.bLeftArmGrab || pin.bRightArmGrab)
                    {
                        st.NextBoomTime = Time.time + 0.55f;
                        TriggerExplosionAt(ch.GetPlayerPosition() + ch.GetPlayerForward() * 2.2f + Vector3.up * 0.4f, _explosionForce, 6.5f);
                    }
                }

                if (st.MagnetToMe && localChar != null && hip != null)
                {
                    Vector3 myP = localChar.GetPlayerPosition();
                    Vector3 pPos = ch.GetPlayerPosition();
                    float dist = Vector3.Distance(myP, pPos);
                    if (dist > 30f)
                    {
                        TeleportCharacterSafe(p, ch, myP + Vector3.up * 1.2f + Vector3.forward * 2.0f, localChar.GetPlayerRotation());
                    }
                    else if (dist > 4.2f)
                    {
                        hip.velocity = (myP + Vector3.up * 0.8f - pPos).normalized * 16f;
                    }
                }

                if (st.Sleeping && !ch.IsSleeping())
                {
                    ch.SetIsSleeping(true);
                }

                if (st.Caged && !st.Abducted)
                {
                    StepCageContainmentFrame(p, ch, st);
                }
            }
        }

        // ===================== CONFIG PERSISTENCE, SEARCH, ESP, HUD, CROSSHAIR-TROLL, HOTKEYS & LOADOUTS =====================

        private static Camera GetActiveCamera()
        {
            try
            {
                if (Instance != null && Instance._freecamMode && Instance._freecamGameplayCam != null && Instance._freecamGameplayCam.GetCamera() != null)
                {
                    return Instance._freecamGameplayCam.GetCamera();
                }
                if (GameplayCameraManager.InstanceExists)
                {
                    GameplayCamera gcam = GameplayCameraManager.Instance.GetFirstCamera();
                    if (gcam != null && gcam.GetCamera() != null) return gcam.GetCamera();
                }
            }
            catch { }
            return Camera.main;
        }

        private static bool _inputSysInitTried;
        private static bool _inputSysAvailable;
        private static PropertyInfo _piKeyboardCurrent;
        private static MethodInfo _miKeyboardItem;
        private static PropertyInfo _piButtonWasPressed;
        private static Type _inputSysKeyEnumType;
        private static readonly Dictionary<KeyCode, object> _inputSysKeyMap = new Dictionary<KeyCode, object>();

        private static void EnsureInputSystemReflection()
        {
            if (_inputSysInitTried) return;
            _inputSysInitTried = true;
            try
            {
                Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
                Assembly inAsm = null;
                for (int i = 0; i < asms.Length; i++)
                {
                    if (asms[i] != null && string.Equals(asms[i].GetName().Name, "Unity.InputSystem", StringComparison.OrdinalIgnoreCase))
                    {
                        inAsm = asms[i];
                        break;
                    }
                }
                if (inAsm == null) return;
                Type kbType = inAsm.GetType("UnityEngine.InputSystem.Keyboard");
                Type bcType = inAsm.GetType("UnityEngine.InputSystem.Controls.ButtonControl");
                _inputSysKeyEnumType = inAsm.GetType("UnityEngine.InputSystem.Key");
                if (kbType == null || bcType == null || _inputSysKeyEnumType == null) return;

                _piKeyboardCurrent = kbType.GetProperty("current", BindingFlags.Public | BindingFlags.Static);
                _miKeyboardItem = kbType.GetMethod("get_Item", BindingFlags.Public | BindingFlags.Instance, null, new Type[] { _inputSysKeyEnumType }, null);
                _piButtonWasPressed = bcType.GetProperty("wasPressedThisFrame", BindingFlags.Public | BindingFlags.Instance);
                _inputSysAvailable = (_piKeyboardCurrent != null && _miKeyboardItem != null && _piButtonWasPressed != null);
            }
            catch
            {
                _inputSysAvailable = false;
            }
        }

        private static string MapKeyCodeToInputSysName(KeyCode k)
        {
            if (k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9) return "Digit" + ((int)k - (int)KeyCode.Alpha0);
            if (k == KeyCode.LeftControl) return "LeftCtrl";
            if (k == KeyCode.RightControl) return "RightCtrl";
            if (k == KeyCode.Return) return "Enter";
            if (k == KeyCode.KeypadEnter) return "NumpadEnter";
            if (k == KeyCode.BackQuote) return "Backquote";
            return k.ToString();
        }

        private static bool IsInputSystemKeyDown(KeyCode k)
        {
            EnsureInputSystemReflection();
            if (!_inputSysAvailable) return false;
            try
            {
                object kb = _piKeyboardCurrent.GetValue(null, null);
                if (kb == null) return false;
                object boxedKey;
                if (!_inputSysKeyMap.TryGetValue(k, out boxedKey))
                {
                    try { boxedKey = Enum.Parse(_inputSysKeyEnumType, MapKeyCodeToInputSysName(k), true); }
                    catch { boxedKey = null; }
                    _inputSysKeyMap[k] = boxedKey;
                }
                if (boxedKey == null) return false;
                object ctrl = _miKeyboardItem.Invoke(kb, new object[] { boxedKey });
                if (ctrl == null) return false;
                object pressed = _piButtonWasPressed.GetValue(ctrl, null);
                return pressed is bool && (bool)pressed;
            }
            catch
            {
                return false;
            }
        }

        private static bool GetKeyOrMouseDown(KeyCode k)
        {
            if (k == KeyCode.None) return false;
            try
            {
                if (Input.GetKeyDown(k)) return true;
            }
            catch { }
            return IsInputSystemKeyDown(k);
        }

        private static string FormatKeyLabel(KeyCode k)
        {
            if (k == KeyCode.None) return "Aus";
            if (k == KeyCode.Mouse2) return "Maus-Mitte";
            if (k == KeyCode.Mouse3) return "Maus-4";
            if (k == KeyCode.Mouse4) return "Maus-5";
            if (k == KeyCode.Mouse0) return "Linksklick";
            if (k == KeyCode.Mouse1) return "Rechtsklick";
            if (k == KeyCode.LeftControl) return "Strg-L";
            if (k == KeyCode.RightControl) return "Strg-R";
            if (k == KeyCode.LeftShift) return "Shift-L";
            return k.ToString();
        }

        private static KeyCode ParseKeyCodeSafe(string raw, KeyCode fallback)
        {
            if (string.IsNullOrEmpty(raw)) return fallback;
            try
            {
                object parsed = Enum.Parse(typeof(KeyCode), raw.Trim(), true);
                if (parsed is KeyCode) return (KeyCode)parsed;
            }
            catch { }
            return fallback;
        }

        private KeyCode GetHotkeyByIndex(int idx)
        {
            switch (idx)
            {
                case 0: return _hkMenu;
                case 1: return _hkSavePos;
                case 2: return _hkLoadPos;
                case 3: return _hkMoneyCannon;
                case 4: return _hkExplosion;
                case 5: return _hkLightning;
                case 6: return _hkGravGun;
                case 7: return _hkCrosshairTroll;
                case 8: return _hkFreecam;
                case 9: return _hkFreecamSpawner;
                default: return KeyCode.None;
            }
        }

        private void SetHotkeyByIndex(int idx, KeyCode k)
        {
            switch (idx)
            {
                case 0: _hkMenu = k == KeyCode.None ? KeyCode.F2 : k; break;
                case 1: _hkSavePos = k; break;
                case 2: _hkLoadPos = k; break;
                case 3: _hkMoneyCannon = k; break;
                case 4: _hkExplosion = k; break;
                case 5: _hkLightning = k; break;
                case 6: _hkGravGun = k; break;
                case 7: _hkCrosshairTroll = k; break;
                case 8: _hkFreecam = k; break;
                case 9: _hkFreecamSpawner = k; break;
            }
        }

        private void HandleHotkeyCaptureOnGUI()
        {
            if (_listeningHotkeyIndex < 0) return;
            if (Time.unscaledTime < _lastHotkeyCaptureTime + 0.18f) return;

            KeyCode captured = KeyCode.None;
            bool hasCapture = false;

            Event ev = Event.current;
            if (ev != null && ev.type == EventType.KeyDown && ev.keyCode != KeyCode.None)
            {
                if (ev.keyCode == KeyCode.Escape)
                {
                    _listeningHotkeyIndex = -1;
                    ev.Use();
                    SetStatus("Hotkey-Aenderung abgebrochen.");
                    return;
                }
                if (ev.keyCode == KeyCode.Backspace)
                {
                    captured = KeyCode.None;
                    hasCapture = true;
                    ev.Use();
                }
                else
                {
                    captured = ev.keyCode;
                    hasCapture = true;
                    ev.Use();
                }
            }
            else if (Input.GetMouseButtonDown(2)) { captured = KeyCode.Mouse2; hasCapture = true; }
            else if (Input.GetMouseButtonDown(3)) { captured = KeyCode.Mouse3; hasCapture = true; }
            else if (Input.GetMouseButtonDown(4)) { captured = KeyCode.Mouse4; hasCapture = true; }
            else if (Input.GetMouseButtonDown(5)) { captured = KeyCode.Mouse5; hasCapture = true; }

            if (hasCapture)
            {
                int idx = _listeningHotkeyIndex;
                _listeningHotkeyIndex = -1;
                SetHotkeyByIndex(idx, captured);
                MarkConfigDirty();
                SetStatus("Taste fuer '" + HotkeyLabels[idx] + "' gesetzt: " + FormatKeyLabel(GetHotkeyByIndex(idx)));
            }
        }

        private static string EncodeBase64(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            try { return Convert.ToBase64String(Encoding.UTF8.GetBytes(text)); }
            catch { return ""; }
        }

        private static string DecodeBase64(string b64, string fallback)
        {
            if (string.IsNullOrEmpty(b64)) return fallback;
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(b64)); }
            catch { return fallback; }
        }

        private void InitPersistentConfigs()
        {
            _cfgWinX = Config.Bind("UI", "WindowX", 30f, "Fenster X-Position");
            _cfgWinY = Config.Bind("UI", "WindowY", 30f, "Fenster Y-Position");
            _cfgWinW = Config.Bind("UI", "WindowW", 1280f, "Fenster Breite");
            _cfgWinH = Config.Bind("UI", "WindowH", 780f, "Fenster Hoehe");
            _cfgUiScale = Config.Bind("UI", "Scale", 1.0f, "UI Skalierung (0.8 bis 1.4)");
            _cfgUiTheme = Config.Bind("UI", "ThemeIndex", 6, "Farb-Theme (0..7)");
            _cfgChromaMode = Config.Bind("UI", "ChromaMode", false, "Live-RGB / Chroma-Rahmen Modus");
            _cfgUseCustomAccent = Config.Bind("UI", "UseCustomAccent", false, "Eigene Akzentfarbe verwenden");
            _cfgCustomAccentR = Config.Bind("UI", "CustomAccentR", 0.16f, "Akzentfarbe Rot");
            _cfgCustomAccentG = Config.Bind("UI", "CustomAccentG", 0.82f, "Akzentfarbe Gruen");
            _cfgCustomAccentB = Config.Bind("UI", "CustomAccentB", 0.98f, "Akzentfarbe Blau");
            _cfgUseCustomBg = Config.Bind("UI", "UseCustomBg", false, "Eigene Hintergrundfarbe verwenden");
            _cfgCustomBgR = Config.Bind("UI", "CustomBgR", 0.08f, "Hintergrundfarbe Rot");
            _cfgCustomBgG = Config.Bind("UI", "CustomBgG", 0.10f, "Hintergrundfarbe Gruen");
            _cfgCustomBgB = Config.Bind("UI", "CustomBgB", 0.14f, "Hintergrundfarbe Blau");
            _cfgWindowAlpha = Config.Bind("UI", "WindowAlpha", 0.96f, "Fenster-Deckkraft (0.70 bis 1.0)");
            _cfgSidebarCollapsed = Config.Bind("UI", "SidebarCollapsed", false, "Sidebar schmal einklappen");
            _cfgShowToasts = Config.Bind("UI", "ShowToasts", true, "Floating Toast-Popups oben rechts anzeigen");
            _cfgUiAnimations = Config.Bind("UI", "UiAnimations", true, "Hover-, Switch- und Einblend-Animationen aktivieren");
            _cfgHolidaySnow = Config.Bind("UI", "HolidaySnow", false, "Sanfter Schneefall im Menu");
            _cfgHolidayLights = Config.Bind("UI", "HolidayLights", false, "Weihnachtliche Lichterkette am Rand");
            _cfgAutoUpdateCheck = Config.Bind("System", "AutoUpdateCheck", true, "Beim Spielstart auf neue GitHub-Version pruefen");
            _cfgShowMiniHud = Config.Bind("UI", "ShowMiniHud", true, "Kompaktes Mini-HUD anzeigen wenn Menu zu ist");
            _cfgCrosshairTargetHud = Config.Bind("UI", "CrosshairTargetHud", true, "Ziel-Hinweis unter Fadenkreuz anzeigen");
            _cfgCrosshairTrollMode = Config.Bind("Trolling", "CrosshairAction", 0, "Standard-Aktion fuer Fadenkreuz-Quick-Troll");
            _cfgPinnedActions = Config.Bind("UI", "PinnedFavorites", "godmode,fly,unlock_all,cage_all,ufo_all,cleanup_all", "Angepinnte Schnell-Aktionen");

            _cfgHkMenu = Config.Bind("Hotkeys", "Menu", "F2", "Menu oeffnen/schliessen");
            _cfgHkSavePos = Config.Bind("Hotkeys", "SavePos", "F6", "Position speichern");
            _cfgHkLoadPos = Config.Bind("Hotkeys", "LoadPos", "F5", "Position laden");
            _cfgHkMoneyCannon = Config.Bind("Hotkeys", "MoneyCannon", "F7", "Geldsack-Kanone");
            _cfgHkExplosion = Config.Bind("Hotkeys", "Explosion", "F8", "Crosshair-Explosion");
            _cfgHkLightning = Config.Bind("Hotkeys", "Lightning", "F9", "Crosshair-Blitz");
            _cfgHkGravGun = Config.Bind("Hotkeys", "GravityGun", "G", "Gravity Gun Greifen");
            _cfgHkCrosshairTroll = Config.Bind("Hotkeys", "CrosshairTroll", "Mouse2", "Fadenkreuz-Quick-Troll");
            _cfgHkFreecam = Config.Bind("Hotkeys", "Freecam", "V", "Freecam AN/AUS");
            _cfgHkFreecamSpawner = Config.Bind("Hotkeys", "FreecamSpawner", "E", "Freecam Spawner (NPCs & Props)");
            _cfgShowSpawnPreview = Config.Bind("Self", "SpawnPreview", true, "Sichtbare Boden-Vorschau fuer Fahrzeug-/Kamera-Spawns");
            _cfgVehCamAimNoFreecam = Config.Bind("Self", "VehicleCameraAimNoFreecam", false, "Fahrzeuge auch ohne Freecam auf Kamera-Ziel spawnen");

            _cfgEspPlayers = Config.Bind("ESP", "Players", false, "3D-Marker fuer andere Spieler");
            _cfgEspPresents = Config.Bind("ESP", "Presents", false, "3D-Marker fuer ungesammelte Geschenke");
            _cfgEspArtifacts = Config.Bind("ESP", "Artifacts", false, "3D-Marker fuer ungesammelte Artefakte");
            _cfgEspSecrets = Config.Bind("ESP", "Secrets", false, "3D-Marker fuer das naechste Secret");
            _cfgEspMaxRange = Config.Bind("ESP", "MaxRange", 240f, "Maximale ESP-Reichweite in Metern");

            _cfgAutoApplySelfOnStart = Config.Bind("Self", "AutoApplyOnStart", false, "Gespeicherte Self-Cheats beim Welt-Start anwenden");
            _cfgSavedGodmode = Config.Bind("Self", "Godmode", false, "Gespeicherter Godmode");
            _cfgSavedNoRagdoll = Config.Bind("Self", "NoRagdoll", false, "Gespeichertes No-Ragdoll");
            _cfgSavedAntiGrab = Config.Bind("Self", "AntiGrab", false, "Gespeichertes Anti-Grab");
            _cfgSavedFlyMode = Config.Bind("Self", "FlyMode", false, "Gespeicherter Fly Mode");
            _cfgFlySpeed = Config.Bind("Self", "FlySpeed", 28f, "Flug-Tempo");
            _cfgFreecamSpeed = Config.Bind("Self", "FreecamSpeed", 32f, "Freecam Flug-Tempo");
            _cfgFreecamMouseSens = Config.Bind("Self", "FreecamMouseSens", 2.2f, "Freecam Maus-Empfindlichkeit");
            _cfgFreecamTpOnExit = Config.Bind("Self", "FreecamTpOnExit", true, "Beim Beenden von Freecam zur Kamera-Position teleportieren");
            _cfgFreecamSpawnAtCam = Config.Bind("Self", "FreecamSpawnAtCam", true, "Geld, Fahrzeuge und Objekte in Freecam bei Kamera spawnen");
            _cfgSpeedMult = Config.Bind("Self", "SpeedMult", 1f, "Lauf-Tempo Multiplikator");
            _cfgJumpMult = Config.Bind("Self", "JumpMult", 1f, "Sprungkraft Multiplikator");
            _cfgPlayerScale = Config.Bind("Self", "PlayerScale", 1f, "Spielergroesse");
            _cfgMoneyCannonHotkey = Config.Bind("Chaos", "MoneyCannonHotkey", false, "Geldsack-Kanone per Hotkey aktiv");
            _cfgBagAmount = Config.Bind("Money", "BagAmount", "10000", "Standard-Geldsack Betrag");
            _cfgExploForce = Config.Bind("Chaos", "ExplosionForce", 1200f, "Explosions-Staerke");

            _cfgBroadcastWithSender = Config.Bind("Chat", "BroadcastWithSender", true, "Sender-Namen voranstellen");
            _cfgMirrorToolz = Config.Bind("Chat", "MirrorToolzChat", true, "tdToolz-Chat spiegeln");
            _cfgAutoWelcome = Config.Bind("Chat", "AutoWelcome", false, "Auto-Willkommen bei Beitritt");
            _cfgAutoWelcomeTemplate = Config.Bind("Chat", "AutoWelcomeTemplate", "<color=#32ADE6>Willkommen {player}!</color> Viel Spass in der Lobby!", "Willkommens-Vorlage");
            _cfgOverheadName = Config.Bind("Chat", "OverheadName", "", "Gespeicherter Kopf-Name");
            _cfgCustomWaypoints = Config.Bind("Locations", "CustomWaypoints", "", "Gespeicherte eigene Wegpunkte");

            for (int i = 0; i < 5; i++)
            {
                _cfgLoadoutSlots[i] = Config.Bind("Loadouts", "Slot" + i, "", "Gespeichertes 1-Klick-Loadout Slot " + (i + 1));
            }
        }

        private void LoadPersistentSettings()
        {
            _windowRect.x = _cfgWinX.Value;
            _windowRect.y = _cfgWinY.Value;
            _windowRect.width = Mathf.Max(920f, _cfgWinW.Value);
            _windowRect.height = Mathf.Max(560f, _cfgWinH.Value);
            _lastSavedWinX = _windowRect.x;
            _lastSavedWinY = _windowRect.y;

            _uiScale = Mathf.Clamp(_cfgUiScale.Value, 0.80f, 1.40f);
            _uiThemeIdx = Mathf.Clamp(_cfgUiTheme.Value, 0, UiThemeNames.Length - 1);
            _chromaMode = _cfgChromaMode.Value;
            _useCustomAccent = _cfgUseCustomAccent.Value;
            _customAccentR = Mathf.Clamp01(_cfgCustomAccentR.Value);
            _customAccentG = Mathf.Clamp01(_cfgCustomAccentG.Value);
            _customAccentB = Mathf.Clamp01(_cfgCustomAccentB.Value);
            _useCustomBg = _cfgUseCustomBg.Value;
            _customBgR = Mathf.Clamp01(_cfgCustomBgR.Value);
            _customBgG = Mathf.Clamp01(_cfgCustomBgG.Value);
            _customBgB = Mathf.Clamp01(_cfgCustomBgB.Value);
            _windowAlpha = Mathf.Clamp(_cfgWindowAlpha.Value, 0.70f, 1.0f);
            _sidebarCollapsed = _cfgSidebarCollapsed.Value;
            _showToasts = _cfgShowToasts.Value;
            _uiAnimations = _cfgUiAnimations.Value;
            _holidaySnow = _cfgHolidaySnow.Value;
            _holidayLights = _cfgHolidayLights.Value;
            _autoUpdateCheck = _cfgAutoUpdateCheck.Value;
            _showMiniHud = _cfgShowMiniHud.Value;
            _crosshairTargetHud = _cfgCrosshairTargetHud.Value;
            _crosshairTrollAction = Mathf.Clamp(_cfgCrosshairTrollMode.Value, 0, CrosshairTrollActionNames.Length - 1);

            _pinnedActionIds.Clear();
            string pinsRaw = _cfgPinnedActions.Value ?? "";
            string[] pinParts = pinsRaw.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < pinParts.Length; i++)
            {
                string id = pinParts[i].Trim();
                if (id.Length > 0 && !_pinnedActionIds.Contains(id)) _pinnedActionIds.Add(id);
            }

            _hkMenu = ParseKeyCodeSafe(_cfgHkMenu.Value, KeyCode.F2);
            _hkSavePos = ParseKeyCodeSafe(_cfgHkSavePos.Value, KeyCode.F6);
            _hkLoadPos = ParseKeyCodeSafe(_cfgHkLoadPos.Value, KeyCode.F5);
            _hkMoneyCannon = ParseKeyCodeSafe(_cfgHkMoneyCannon.Value, KeyCode.F7);
            _hkExplosion = ParseKeyCodeSafe(_cfgHkExplosion.Value, KeyCode.F8);
            _hkLightning = ParseKeyCodeSafe(_cfgHkLightning.Value, KeyCode.F9);
            _hkGravGun = ParseKeyCodeSafe(_cfgHkGravGun.Value, KeyCode.G);
            _hkCrosshairTroll = ParseKeyCodeSafe(_cfgHkCrosshairTroll.Value, KeyCode.Mouse2);
            _hkFreecam = ParseKeyCodeSafe(_cfgHkFreecam.Value, KeyCode.V);
            _hkFreecamSpawner = ParseKeyCodeSafe(_cfgHkFreecamSpawner.Value, KeyCode.E);
            _showSpawnPreview = _cfgShowSpawnPreview.Value;
            _vehCamAimNoFreecam = _cfgVehCamAimNoFreecam.Value;

            _espPlayers = _cfgEspPlayers.Value;
            _espPresents = _cfgEspPresents.Value;
            _espArtifacts = _cfgEspArtifacts.Value;
            _espSecrets = _cfgEspSecrets.Value;
            _espMaxRange = Mathf.Clamp(_cfgEspMaxRange.Value, 50f, 500f);

            _autoApplySavedSelfOnStart = _cfgAutoApplySelfOnStart.Value;
            _flySpeed = Mathf.Clamp(_cfgFlySpeed.Value, 10f, 120f);
            _freecamSpeed = Mathf.Clamp(_cfgFreecamSpeed.Value, 5f, 160f);
            _freecamMouseSens = Mathf.Clamp(_cfgFreecamMouseSens.Value, 0.5f, 6.0f);
            _freecamTpOnExit = _cfgFreecamTpOnExit.Value;
            _freecamSpawnAtCam = _cfgFreecamSpawnAtCam.Value;
            _speedMultiplier = Mathf.Clamp(_cfgSpeedMult.Value, 1f, 10f);
            _jumpMultiplier = Mathf.Clamp(_cfgJumpMult.Value, 1f, 10f);
            _playerScale = Mathf.Clamp(_cfgPlayerScale.Value, 0.25f, 5f);
            if (_autoApplySavedSelfOnStart)
            {
                _godmode = _cfgSavedGodmode.Value;
                _noRagdoll = _cfgSavedNoRagdoll.Value;
                _antiGrab = _cfgSavedAntiGrab.Value;
                _flyMode = _cfgSavedFlyMode.Value;
            }
            _moneyCannonHotkey = _cfgMoneyCannonHotkey.Value;
            if (!string.IsNullOrEmpty(_cfgBagAmount.Value)) _bagAmountInput = _cfgBagAmount.Value;
            _explosionForce = Mathf.Clamp(_cfgExploForce.Value, 300f, 4000f);

            _broadcastWithSender = _cfgBroadcastWithSender.Value;
            _mirrorToolzChat = _cfgMirrorToolz.Value;
            _autoWelcomePlayers = _cfgAutoWelcome.Value;
            if (!string.IsNullOrEmpty(_cfgAutoWelcomeTemplate.Value)) _autoWelcomeTemplate = _cfgAutoWelcomeTemplate.Value;
            _overheadNameInput = _cfgOverheadName.Value ?? "";

            _customWaypoints.Clear();
            string wpRaw = _cfgCustomWaypoints.Value ?? "";
            if (wpRaw.Length > 0)
            {
                string[] wItems = wpRaw.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < wItems.Length; i++)
                {
                    string[] p = wItems[i].Split('|');
                    if (p.Length != 4) continue;
                    float x, y, z;
                    if (float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) &&
                        float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out y) &&
                        float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
                    {
                        _customWaypoints.Add(new LocationEntry
                        {
                            Title = DecodeBase64(p[0], "Spot " + (i + 1)),
                            Category = "Eigener Spot",
                            Position = new Vector3(x, y, z)
                        });
                    }
                }
            }

            for (int i = 0; i < 5; i++)
            {
                _loadoutSlots[i] = DeserializeLoadoutSlot(_cfgLoadoutSlots[i].Value, "Loadout " + (i + 1));
                _loadoutNameInputs[i] = _loadoutSlots[i].Name;
            }
        }

        private void MarkConfigDirty()
        {
            _configSaveDirty = true;
            _configSaveDueTime = Time.unscaledTime + 0.65f;
        }

        private void FlushPersistentSettings(bool force)
        {
            if (!_configSaveDirty && !force) return;
            _configSaveDirty = false;
            if (_cfgWinX == null) return;

            _cfgWinX.Value = _windowRect.x;
            _cfgWinY.Value = _windowRect.y;
            _cfgWinW.Value = _windowRect.width;
            _cfgWinH.Value = _windowRect.height;
            _lastSavedWinX = _windowRect.x;
            _lastSavedWinY = _windowRect.y;
            _cfgUiScale.Value = _uiScale;
            _cfgUiTheme.Value = _uiThemeIdx;
            _cfgChromaMode.Value = _chromaMode;
            _cfgUseCustomAccent.Value = _useCustomAccent;
            _cfgCustomAccentR.Value = _customAccentR;
            _cfgCustomAccentG.Value = _customAccentG;
            _cfgCustomAccentB.Value = _customAccentB;
            _cfgUseCustomBg.Value = _useCustomBg;
            _cfgCustomBgR.Value = _customBgR;
            _cfgCustomBgG.Value = _customBgG;
            _cfgCustomBgB.Value = _customBgB;
            _cfgWindowAlpha.Value = _windowAlpha;
            _cfgSidebarCollapsed.Value = _sidebarCollapsed;
            _cfgShowToasts.Value = _showToasts;
            _cfgUiAnimations.Value = _uiAnimations;
            _cfgHolidaySnow.Value = _holidaySnow;
            _cfgHolidayLights.Value = _holidayLights;
            _cfgShowMiniHud.Value = _showMiniHud;
            _cfgCrosshairTargetHud.Value = _crosshairTargetHud;
            _cfgCrosshairTrollMode.Value = _crosshairTrollAction;
            _cfgPinnedActions.Value = string.Join(",", _pinnedActionIds.ToArray());

            _cfgHkMenu.Value = _hkMenu.ToString();
            _cfgHkSavePos.Value = _hkSavePos.ToString();
            _cfgHkLoadPos.Value = _hkLoadPos.ToString();
            _cfgHkMoneyCannon.Value = _hkMoneyCannon.ToString();
            _cfgHkExplosion.Value = _hkExplosion.ToString();
            _cfgHkLightning.Value = _hkLightning.ToString();
            _cfgHkGravGun.Value = _hkGravGun.ToString();
            _cfgHkCrosshairTroll.Value = _hkCrosshairTroll.ToString();
            _cfgHkFreecam.Value = _hkFreecam.ToString();
            _cfgHkFreecamSpawner.Value = _hkFreecamSpawner.ToString();
            _cfgShowSpawnPreview.Value = _showSpawnPreview;
            _cfgVehCamAimNoFreecam.Value = _vehCamAimNoFreecam;

            _cfgEspPlayers.Value = _espPlayers;
            _cfgEspPresents.Value = _espPresents;
            _cfgEspArtifacts.Value = _espArtifacts;
            _cfgEspSecrets.Value = _espSecrets;
            _cfgEspMaxRange.Value = _espMaxRange;
            _cfgAutoUpdateCheck.Value = _autoUpdateCheck;

            _cfgAutoApplySelfOnStart.Value = _autoApplySavedSelfOnStart;
            _cfgSavedGodmode.Value = _godmode;
            _cfgSavedNoRagdoll.Value = _noRagdoll;
            _cfgSavedAntiGrab.Value = _antiGrab;
            _cfgSavedFlyMode.Value = _flyMode;
            _cfgFlySpeed.Value = _flySpeed;
            _cfgFreecamSpeed.Value = _freecamSpeed;
            _cfgFreecamMouseSens.Value = _freecamMouseSens;
            _cfgFreecamTpOnExit.Value = _freecamTpOnExit;
            _cfgFreecamSpawnAtCam.Value = _freecamSpawnAtCam;
            _cfgSpeedMult.Value = _speedMultiplier;
            _cfgJumpMult.Value = _jumpMultiplier;
            _cfgPlayerScale.Value = _playerScale;
            _cfgMoneyCannonHotkey.Value = _moneyCannonHotkey;
            _cfgBagAmount.Value = _bagAmountInput ?? "10000";
            _cfgExploForce.Value = _explosionForce;

            _cfgBroadcastWithSender.Value = _broadcastWithSender;
            _cfgMirrorToolz.Value = _mirrorToolzChat;
            _cfgAutoWelcome.Value = _autoWelcomePlayers;
            _cfgAutoWelcomeTemplate.Value = _autoWelcomeTemplate ?? "";
            _cfgOverheadName.Value = _overheadNameInput ?? "";

            StringBuilder wpSb = new StringBuilder();
            for (int i = 0; i < _customWaypoints.Count; i++)
            {
                LocationEntry e = _customWaypoints[i];
                if (e == null) continue;
                if (wpSb.Length > 0) wpSb.Append(';');
                wpSb.Append(EncodeBase64(e.Title));
                wpSb.Append('|');
                wpSb.Append(e.Position.x.ToString("F2", CultureInfo.InvariantCulture));
                wpSb.Append('|');
                wpSb.Append(e.Position.y.ToString("F2", CultureInfo.InvariantCulture));
                wpSb.Append('|');
                wpSb.Append(e.Position.z.ToString("F2", CultureInfo.InvariantCulture));
            }
            _cfgCustomWaypoints.Value = wpSb.ToString();

            for (int i = 0; i < 5; i++)
            {
                _cfgLoadoutSlots[i].Value = SerializeLoadoutSlot(_loadoutSlots[i]);
            }

            try { Config.Save(); } catch { }
        }

        // --- Global Search & Favorites Bar ---

        private void AddFeature(string id, string label, string keywords, int tabIdx, Action exec, Func<bool> isActive = null)
        {
            _featureRegistry.Add(new FeatureAction
            {
                Id = id,
                Label = label,
                Keywords = (label + " " + keywords).ToLowerInvariant(),
                TabIndex = tabIdx,
                Execute = exec,
                IsActive = isActive
            });
        }

        private FeatureAction FindFeatureById(string id)
        {
            EnsureFeatureRegistry();
            for (int i = 0; i < _featureRegistry.Count; i++)
            {
                if (_featureRegistry[i].Id == id) return _featureRegistry[i];
            }
            return null;
        }

        private void EnsureFeatureRegistry()
        {
            if (_featureRegistry.Count > 0) return;

            AddFeature("godmode", "Godmode", "unsterblich schutz self", 0, delegate { _godmode = !_godmode; SetStatus(_godmode ? "Godmode AN!" : "Godmode AUS!"); }, delegate { return _godmode; });
            AddFeature("fly", "Fly Mode", "fliegen self luft", 0, delegate { SetFlyMode(!_flyMode); SetStatus(_flyMode ? "Fly Mode AN!" : "Fly Mode AUS!"); }, delegate { return _flyMode; });
            AddFeature("freecam", "Freecam", "kamera flug freecam spawn geld auto teleport", 0, delegate { SetFreecamMode(!_freecamMode); }, delegate { return _freecamMode; });
            AddFeature("freecam_spawner", "Freecam Spawner [E]", "npc pet prop moebel tnt spawner bilder", 0, delegate { if (!_freecamMode) SetFreecamMode(true); if (_freecamMode) { if (_menuVisible) ToggleMenu("SearchFcSpawner"); ToggleFreecamSpawner(true, "Search"); } }, delegate { return _freecamSpawnerOpen; });
            AddFeature("props_clear", "Props/NPCs loeschen", "spawner aufraeumen entfernen", 0, delegate { ClearSpawnedProps(); });
            AddFeature("noclip", "NoClip", "wand durch fliegen", 0, delegate { SetNoClip(!_noClip); SetStatus(_noClip ? "NoClip AN!" : "NoClip AUS!"); }, delegate { return _noClip; });
            AddFeature("norag", "No Ragdoll", "standfest umfallen", 0, delegate { _noRagdoll = !_noRagdoll; SetStatus(_noRagdoll ? "No Ragdoll AN!" : "No Ragdoll AUS!"); }, delegate { return _noRagdoll; });
            AddFeature("antigrab", "Anti-Grab", "greifen schutz", 0, delegate { _antiGrab = !_antiGrab; SetStatus(_antiGrab ? "Anti-Grab AN!" : "Anti-Grab AUS!"); }, delegate { return _antiGrab; });
            AddFeature("gravgun", "Gravity Gun", "objekte werfen ziehen", 0, delegate { SetGravityGunMode(!_gravityGunMode); }, delegate { return _gravityGunMode; });
            AddFeature("pos_save", "Pos speichern", "waypoint teleport", 0, delegate { SaveWaypoint(); });
            AddFeature("pos_load", "Pos laden", "waypoint teleport", 0, delegate { LoadWaypoint(); });

            AddFeature("cage_all", "Alle in Kaefig", "gefaengnis einsperren troll", 1, delegate { SpawnJailCageForAllRemote(); });
            AddFeature("cages_clear", "Alle Kaefige weg", "gefaengnis befreien entfernen", 1, delegate { RemoveAllJailCages(); });
            AddFeature("ufo_all", "Alle UFO-Entf.", "ufo alien beam entfuehren troll", 1, delegate { StartFakeUfoAbductionForAllRemote(); });
            AddFeature("ufo_stop", "UFO-Entf. STOP", "entfuehrung stoppen abbrechen", 1, delegate { StopAllAbductions(); });
            AddFeature("scrap_all", "Alle Schrott-Auto", "rost auto tausch troll", 1, delegate { SwapAllRemoteVehiclesToScrap(false); });
            AddFeature("threewheel_all", "Alle 3-Wheeler", "tuck klapprad auto tausch", 1, delegate { SwapAllRemoteVehiclesToScrap(true); });
            AddFeature("tp_all_me", "Alle zu mir", "teleport spieler", 1, delegate { TeleportAllToMe(); });
            AddFeature("freeze_all", "Alle Einfrieren", "stoppen eis troll", 1, delegate { SetFreezeAll(true); });
            AddFeature("unfreeze_all", "Alle Auftauen", "frei bewegen", 1, delegate { SetFreezeAll(false); });
            AddFeature("lightning_all", "Alle Blitz", "wetter donner troll", 1, delegate { StrikeAllPlayersWithLightning(); });
            AddFeature("boom_all", "Alle Boom", "explosion schleudern troll", 1, delegate { LaunchAllPlayers(); });

            AddFeature("tp_next_present", "Naechstes Geschenk TP", "geschenk present teleport", 2, delegate { TeleportToNextPresent(false); });
            AddFeature("farm_presents", "Alle Geschenke abfarmen", "tour auto farm", 2, delegate { StartAutoFarmWizardPresents(); });
            AddFeature("unlock_all", "UNLOCK ALL (DU)", "alles freischalten kleidung autos pets space", 3, delegate { StartUnlockAllEverythingLocal(); });
            AddFeature("unlock_all_players", "UNLOCK ALL (ALLE)", "alle spieler freischalten", 3, delegate { StartMassUnlockAllForTargets(GameInstance.InstanceExists ? GameInstance.Instance.GetPlayerControllers() : null, "alle Spieler"); });
            AddFeature("space_unlock", "Space freischalten", "ausbildung lizenz", 3, delegate { UnlockSpaceWithoutTraining(true); });
            AddFeature("disco_world", "Disco-Welt", "licht farbe welt", 3, delegate { _discoWorldMode = !_discoWorldMode; if (!_discoWorldMode) ResetDiscoWorldOverride(); SetStatus(_discoWorldMode ? "Disco-Welt AN!" : "Disco-Welt AUS!"); }, delegate { return _discoWorldMode; });
            AddFeature("complete_job", "Aktiven Job fertig", "mission geld abschliessen", 3, delegate { CompleteCurrentJob(); });
            AddFeature("bring_vehicles", "Alle Autos her", "fahrzeuge teleportieren", 3, delegate { BringAllVehiclesToMe(); });
            AddFeature("map_island", "Map -> Wobbly Island", "map wechsel insel lobby", 3, delegate { SwitchLobbyMap(LoadScene.WobblyIsland, "Wobbly Island"); });
            AddFeature("map_space", "Map -> Space", "map wechsel weltraum lobby", 3, delegate { SwitchLobbyMap(LoadScene.Space, "Space"); });
            AddFeature("map_arcade", "Map -> Arcade Lobby", "map wechsel arcade lobby", 3, delegate { SwitchLobbyMap(LoadScene.Arcade_Lobby, "Arcade Lobby"); });
            AddFeature("puppet_stop", "Puppenspieler STOPP", "steuerung esc kamera freigeben", 1, delegate { if (_puppetTarget != null) StopPuppetMode("Suche"); }, delegate { return _puppetTarget != null; });
            AddFeature("money_100k", "+$100k (DU)", "geld bankkonto money", 4, delegate { GiveMoneyToLocal(100000); });
            AddFeature("museum_unlock", "Museum freischalten", "artefakte sammlung", 5, delegate { UnlockCurrentMuseum(); });
            AddFeature("lobby_reset", "Lobby Reset (Std)", "spielerzahl name reset", 7, delegate { ResetLobbySettings(); });
            AddFeature("spawn_ufo", "UFO spawnen", "fahrzeug ufo", 8, delegate { VehicleEntry ve = FindVehicleEntryByKeyword("Vehicle_UFO"); if (ve != null) SpawnVehicleFromCatalog(ve, 0); });
            AddFeature("cleanup_all", "Alles Aufraeumen", "fahrzeuge artefakte kaefige ufos loeschen", 10, delegate { CleanupSpawnedEverything(); });

            AddFeature("esp_players", "ESP: Spieler", "3d marker overlay namen", 10, delegate { _espPlayers = !_espPlayers; MarkConfigDirty(); }, delegate { return _espPlayers; });
            AddFeature("esp_presents", "ESP: Geschenke", "3d marker overlay presents", 10, delegate { _espPresents = !_espPresents; if (_espPresents) RefreshEspCache(); MarkConfigDirty(); }, delegate { return _espPresents; });
            AddFeature("esp_artifacts", "ESP: Artefakte", "3d marker museum", 10, delegate { _espArtifacts = !_espArtifacts; if (_espArtifacts) RefreshEspCache(); MarkConfigDirty(); }, delegate { return _espArtifacts; });
            AddFeature("esp_secrets", "ESP: Secrets", "3d marker geheimnis", 10, delegate { _espSecrets = !_espSecrets; if (_espSecrets && _secretsList.Count == 0) ScanSecrets(false); MarkConfigDirty(); }, delegate { return _espSecrets; });
            AddFeature("minihud", "Mini-HUD An/Aus", "anzeige overlay status", 11, delegate { _showMiniHud = !_showMiniHud; MarkConfigDirty(); }, delegate { return _showMiniHud; });
            AddFeature("theme_next", "Theme wechseln", "dark neon gold farbe design einstellungen", 11, delegate { _uiThemeIdx = (_uiThemeIdx + 1) % UiThemeNames.Length; _pendingStyleRebuild = true; MarkConfigDirty(); SetStatus("Theme: " + UiThemeNames[_uiThemeIdx]); });
            AddFeature("open_settings", "Einstellungen oeffnen", "farben theme hotkeys zoom transparenz", 11, delegate { _currentTab = 11; _tabSwitchAnim = 0f; });
            AddFeature("loadout_0", "Loadout 1 laden", "profil outfit set", 10, delegate { ApplyLoadoutSlot(0); });
            AddFeature("loadout_1", "Loadout 2 laden", "profil outfit set", 10, delegate { ApplyLoadoutSlot(1); });
            AddFeature("loadout_2", "Loadout 3 laden", "profil outfit set", 10, delegate { ApplyLoadoutSlot(2); });
        }

        private void CleanupSpawnedEverything()
        {
            RemoveAllJailCages();
            StopAllAbductions();
            if (IsServerOrSingleplayer())
            {
                ClearSpawnedVehicles();
                ClearSpawnedArtifacts();
                ClearSpawnedProps();
            }
            SetStatus("Alle gespawnten Objekte, Props, NPCs, Kaefige & UFOs aufgeraeumt!");
        }

        private void DrawGlobalSearchAndFavoritesBar()
        {
            EnsureFeatureRegistry();
            GUILayout.BeginVertical(_subCardStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Suche:", _mutedLabelStyle, GUILayout.Width(44f));
            _globalSearch = GUILayout.TextField(_globalSearch, 40, _inputStyle, GUILayout.Width(210f), GUILayout.Height(22f));
            if (GUILayout.Button("X", _btnStyle, GUILayout.Width(26f), GUILayout.Height(22f))) _globalSearch = "";

            string sq = _globalSearch != null ? _globalSearch.Trim().ToLowerInvariant() : "";
            GUILayout.FlexibleSpace();
            if (sq.Length == 0)
            {
                if (GUILayout.Button(_showFavoritesBar ? "Favoriten [^]" : "Favoriten (" + _pinnedActionIds.Count + ") [v]", _showFavoritesBar ? _accentBtnStyle : _btnStyle, GUILayout.Width(130f), GUILayout.Height(22f)))
                {
                    _showFavoritesBar = !_showFavoritesBar;
                }
            }
            if (GUILayout.Button(_editingPins ? "Pins fertig" : "Pins +/-", _editingPins ? _accentBtnStyle : _btnStyle, GUILayout.Width(82f), GUILayout.Height(22f)))
            {
                _editingPins = !_editingPins;
                if (_editingPins) _showFavoritesBar = true;
            }
            GUILayout.EndHorizontal();

            if (sq.Length == 0 && _showFavoritesBar && _pinnedActionIds.Count > 0)
            {
                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                int shownPins = 0;
                for (int i = 0; i < _pinnedActionIds.Count && shownPins < 6; i++)
                {
                    FeatureAction fa = FindFeatureById(_pinnedActionIds[i]);
                    if (fa == null) continue;
                    bool on = fa.IsActive != null && fa.IsActive();
                    if (GUILayout.Button(on ? (fa.Label + " [AN]") : fa.Label, on ? _successBtnStyle : _btnStyle, GUILayout.Height(24f)))
                    {
                        if (fa.Execute != null) fa.Execute();
                    }
                    DrawHoverEffectsForRect(GUILayoutUtility.GetLastRect(), "pin_" + fa.Id, _themeAccentColor, true);
                    shownPins++;
                }
                GUILayout.EndHorizontal();
            }

            if (sq.Length > 0 || _editingPins)
            {
                _globalSearchScroll = GUILayout.BeginScrollView(_globalSearchScroll, GUILayout.Height(125f));
                for (int i = 0; i < _featureRegistry.Count; i++)
                {
                    FeatureAction fa = _featureRegistry[i];
                    if (sq.Length > 0 && !fa.Keywords.Contains(sq)) continue;
                    GUILayout.BeginHorizontal();
                    GUILayout.Label("[" + TabNames[fa.TabIndex] + "]  " + fa.Label, GUILayout.ExpandWidth(true));
                    if (GUILayout.Button("Start", _accentBtnStyle, GUILayout.Width(58f), GUILayout.Height(20f)))
                    {
                        if (fa.Execute != null) fa.Execute();
                    }
                    bool isPinned = _pinnedActionIds.Contains(fa.Id);
                    if (GUILayout.Button(isPinned ? "Unpin" : "+Pin", isPinned ? _goldBtnStyle : _btnStyle, GUILayout.Width(58f), GUILayout.Height(20f)))
                    {
                        if (isPinned) _pinnedActionIds.Remove(fa.Id);
                        else
                        {
                            if (_pinnedActionIds.Count >= 6) _pinnedActionIds.RemoveAt(0);
                            _pinnedActionIds.Add(fa.Id);
                        }
                        MarkConfigDirty();
                    }
                    if (GUILayout.Button("Tab ->", _btnStyle, GUILayout.Width(56f), GUILayout.Height(20f)))
                    {
                        _currentTab = fa.TabIndex;
                        _globalSearch = "";
                        _editingPins = false;
                    }
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndScrollView();
            }
            GUILayout.EndVertical();
            GUILayout.Space(2f);
        }

        // --- 3D-Marker / ESP-Overlay ---

        private void RefreshEspCache()
        {
            if (_espPresents)
            {
                _espCachedPresents.Clear();
                List<Present> all = CollectAllLoadedPresents();
                PlayerController lpc = GetLocalPlayerController();
                PlayerControllerUnlocker unlocker = lpc != null ? lpc.GetPlayerControllerUnlocker() : null;
                for (int i = 0; i < all.Count; i++)
                {
                    Present p = all[i];
                    if (p == null || !p.gameObject.activeInHierarchy) continue;
                    if (unlocker != null && unlocker.IsPresentUnlocked(p)) continue;
                    _espCachedPresents.Add(p);
                }
            }

            if (_espArtifacts)
            {
                _espCachedArtifacts.Clear();
                try
                {
                    WorldMissionMuseum museum = null;
                    if (WorldMissionManager.InstanceExists)
                    {
                        museum = WorldMissionManager.Instance.GetFirstActiveMissionByType<WorldMissionMuseum>();
                    }
                    MuseumArtifact[] found = UnityEngine.Object.FindObjectsOfType<MuseumArtifact>();
                    if (found != null)
                    {
                        for (int i = 0; i < found.Length; i++)
                        {
                            MuseumArtifact ma = found[i];
                            if (ma == null || !ma.gameObject.activeInHierarchy) continue;
                            Guid g = Guid.Empty;
                            try { g = ma.GetGuid(); } catch { }
                            if (museum != null && g != Guid.Empty && museum.HasFound(g)) continue;
                            string label = StripColorTags(ma.gameObject.name.Replace("_", " ").Replace("(Clone)", "").Trim());
                            if (label.Length > 24) label = label.Substring(0, 24);
                            _espCachedArtifacts.Add(new EspArtifactCacheEntry { Art = ma, GuidVal = g, DisplayName = label });
                        }
                    }
                }
                catch { }
            }

            if (_espSecrets && _secretsList.Count == 0)
            {
                ScanSecrets(false);
            }
        }

        private void DrawScreenLine(Vector2 a, Vector2 b, float thickness, Color col)
        {
            if (_whiteTex == null) return;
            Vector2 delta = b - a;
            float len = delta.magnitude;
            if (len < 1f) return;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            Matrix4x4 prevM = GUI.matrix;
            Color prevC = GUI.color;
            GUIUtility.RotateAroundPivot(angle, a);
            GUI.color = col;
            GUI.DrawTexture(new Rect(a.x, a.y - thickness * 0.5f, len, thickness), _whiteTex);
            GUI.color = prevC;
            GUI.matrix = prevM;
        }

        private static bool ProjectWorldToVirt(Camera cam, Vector3 worldPos, float scale, out Vector2 pt)
        {
            Vector3 sp = cam.WorldToScreenPoint(worldPos);
            if (sp.z <= 0.25f)
            {
                pt = Vector2.zero;
                return false;
            }
            pt = new Vector2(sp.x / scale, (Screen.height - sp.y) / scale);
            return true;
        }

        private void DrawSpawnPreviewOverlay(float scale, float virtW, float virtH)
        {
            if (!_showSpawnPreview || !GameInstance.InstanceExists || _whiteTex == null) return;
            bool showVehicleBox = (_menuVisible && _currentTab == 8) || _vehAlwaysPreview;
            if (!_freecamMode && !showVehicleBox) return;

            Camera cam = GetActiveCamera();
            if (cam == null) return;

            bool forVehicle = showVehicleBox || !_freecamMode;
            Vector3 spawnPos, groundPos, flatFwd, right;
            Quaternion yawRot;
            bool hasGround, blockedWall;
            if (!EvaluateSpawnPose(GetLocalPlayerController(), forVehicle ? 5.0f : 3.2f, forVehicle ? 1.2f : 0.9f, _freecamMode, _vehCamAimNoFreecam, out spawnPos, out groundPos, out hasGround, out blockedWall, out flatFwd, out right, out yawRot))
            {
                return;
            }

            Color markerCol = blockedWall
                ? new Color(0.98f, 0.30f, 0.32f, 0.92f)
                : (hasGround ? new Color(0.24f, 0.92f, 0.48f, 0.92f) : new Color(1f, 0.78f, 0.22f, 0.92f));

            Vector3 ringCenter = groundPos + Vector3.up * 0.08f;
            float ringRadius = forVehicle ? 1.85f : 0.85f;
            const int segs = 18;
            for (int i = 0; i < segs; i++)
            {
                float a0 = (i * Mathf.PI * 2f) / segs;
                float a1 = ((i + 1) * Mathf.PI * 2f) / segs;
                Vector3 w0 = ringCenter + (right * Mathf.Cos(a0) + flatFwd * Mathf.Sin(a0)) * ringRadius;
                Vector3 w1 = ringCenter + (right * Mathf.Cos(a1) + flatFwd * Mathf.Sin(a1)) * ringRadius;
                Vector2 p0, p1;
                if (ProjectWorldToVirt(cam, w0, scale, out p0) && ProjectWorldToVirt(cam, w1, scale, out p1))
                {
                    DrawScreenLine(p0, p1, 2.0f, markerCol);
                }
            }

            if (forVehicle)
            {
                float hw = 1.15f;
                float hl = 2.15f;
                Vector3 c0 = ringCenter + right * -hl + flatFwd * -hw;
                Vector3 c1 = ringCenter + right * hl + flatFwd * -hw;
                Vector3 c2 = ringCenter + right * hl + flatFwd * hw;
                Vector3 c3 = ringCenter + right * -hl + flatFwd * hw;
                Vector2 s0, s1, s2, s3;
                if (ProjectWorldToVirt(cam, c0, scale, out s0) && ProjectWorldToVirt(cam, c1, scale, out s1)
                    && ProjectWorldToVirt(cam, c2, scale, out s2) && ProjectWorldToVirt(cam, c3, scale, out s3))
                {
                    DrawScreenLine(s0, s1, 2.0f, markerCol);
                    DrawScreenLine(s1, s2, 2.0f, markerCol);
                    DrawScreenLine(s2, s3, 2.0f, markerCol);
                    DrawScreenLine(s3, s0, 2.0f, markerCol);
                }

                Vector2 tipStart, tipEnd;
                if (ProjectWorldToVirt(cam, ringCenter, scale, out tipStart) && ProjectWorldToVirt(cam, ringCenter + right * 2.4f, scale, out tipEnd))
                {
                    DrawScreenLine(tipStart, tipEnd, 2.2f, new Color(1f, 1f, 1f, 0.85f));
                }
            }

            Vector2 dropTop, dropBot;
            if (ProjectWorldToVirt(cam, spawnPos, scale, out dropTop) && ProjectWorldToVirt(cam, ringCenter, scale, out dropBot))
            {
                DrawScreenLine(dropTop, dropBot, 1.5f, new Color(markerCol.r, markerCol.g, markerCol.b, 0.72f));
                Color prevC = GUI.color;
                GUI.color = markerCol;
                GUI.DrawTexture(new Rect(dropTop.x - 3f, dropTop.y - 3f, 6f, 6f), _whiteTex);
                GUI.color = prevC;
            }

            float camDist = Vector3.Distance(cam.transform.position, ringCenter);
            string kind = _freecamMode ? (forVehicle ? "Cam Auto-Spawn" : "Cam-Spawn") : "Auto-Vorschau";
            string state = blockedWall ? "Wand/Eng!" : (hasGround ? "Boden OK" : "Luft");
            DrawWorldMarkerTag(cam, ringCenter + Vector3.up * 0.65f, kind + " (" + camDist.ToString("F1") + "m) | " + state, markerCol, scale, virtW, virtH);
        }

        private void DrawWorldMarkerTag(Camera cam, Vector3 worldPos, string text, Color textColor, float scale, float virtW, float virtH)
        {
            Vector3 sp = cam.WorldToScreenPoint(worldPos);
            if (sp.z <= 0.3f) return;
            float sx = sp.x / scale;
            float sy = (Screen.height - sp.y) / scale;
            if (sx < -60f || sx > virtW + 60f || sy < -30f || sy > virtH + 30f) return;

            string hex = ColorUtility.ToHtmlStringRGB(textColor);
            GUIContent content = new GUIContent("<color=#" + hex + ">" + text + "</color>");
            Vector2 sz = _espTagStyle.CalcSize(content);
            float w = Mathf.Max(68f, sz.x + 8f);
            float h = Mathf.Max(18f, sz.y + 2f);
            GUI.Box(new Rect(sx - w * 0.5f, sy - h * 0.5f, w, h), content, _espTagStyle);
        }

        private void DrawEspOverlay(float scale, float virtW, float virtH)
        {
            Camera cam = GetActiveCamera();
            if (cam == null) return;
            PlayerController localPc = GetLocalPlayerController();
            PlayerCharacter localCh = localPc != null ? localPc.GetPlayerCharacter() : null;
            Vector3 origin = localCh != null ? localCh.GetPlayerPosition() : cam.transform.position;

            if (_espPlayers && GameInstance.InstanceExists)
            {
                List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
                if (players != null)
                {
                    for (int i = 0; i < players.Count; i++)
                    {
                        PlayerController p = players[i];
                        if (p == null || p == localPc) continue;
                        PlayerCharacter pch = p.GetPlayerCharacter();
                        if (pch == null) continue;
                        Vector3 pos = pch.GetPlayerPosition() + Vector3.up * 1.45f;
                        float d = Vector3.Distance(origin, pos);
                        if (d > 650f) continue;

                        string extra = "";
                        if (p.networkObject != null)
                        {
                            RemotePlayerModState st = GetRemoteMods(p.networkObject.GetNetworkID(), false);
                            if (st != null)
                            {
                                if (st.Caged) extra = " [KAEFIG]";
                                else if (st.Abducted) extra = " [UFO]";
                                else if (st.HuckepackMode > 0) extra = " [HUCKEPACK]";
                            }
                        }
                        if (extra.Length == 0 && GetCurrentDrivenVehicle(p) != null) extra = " [Auto]";
                        string tag = StripColorTags(SafeGetPlayerName(p)) + extra + " (" + d.ToString("F0") + "m)";
                        DrawWorldMarkerTag(cam, pos, tag, new Color(0.28f, 0.90f, 1f), scale, virtW, virtH);
                    }
                }
            }

            if (_espPresents)
            {
                for (int i = 0; i < _espCachedPresents.Count; i++)
                {
                    Present pr = _espCachedPresents[i];
                    if (pr == null || !pr.gameObject.activeInHierarchy) continue;
                    Vector3 pos = pr.transform.position + Vector3.up * 0.7f;
                    float d = Vector3.Distance(origin, pos);
                    if (d > _espMaxRange) continue;
                    DrawWorldMarkerTag(cam, pos, "Geschenk (" + d.ToString("F0") + "m)", new Color(0.32f, 0.96f, 0.52f), scale, virtW, virtH);
                }
            }

            if (_espArtifacts)
            {
                for (int i = 0; i < _espCachedArtifacts.Count; i++)
                {
                    EspArtifactCacheEntry ae = _espCachedArtifacts[i];
                    if (ae == null || ae.Art == null || !ae.Art.gameObject.activeInHierarchy) continue;
                    Vector3 pos = ae.Art.transform.position + Vector3.up * 0.7f;
                    float d = Vector3.Distance(origin, pos);
                    if (d > _espMaxRange) continue;
                    DrawWorldMarkerTag(cam, pos, "Artefakt: " + ae.DisplayName + " (" + d.ToString("F0") + "m)", new Color(1f, 0.82f, 0.24f), scale, virtW, virtH);
                }
            }

            if (_espSecrets && _secretsList.Count > 0)
            {
                LocationEntry nearest = null;
                float nearestD = float.MaxValue;
                for (int i = 0; i < _secretsList.Count; i++)
                {
                    LocationEntry s = _secretsList[i];
                    if (s == null) continue;
                    float d = Vector3.Distance(origin, s.Position);
                    if (d < nearestD)
                    {
                        nearestD = d;
                        nearest = s;
                    }
                }
                if (nearest != null)
                {
                    DrawWorldMarkerTag(cam, nearest.Position + Vector3.up * 1.4f, "Secret: " + nearest.Title + " (" + nearestD.ToString("F0") + "m)", new Color(0.96f, 0.42f, 0.98f), scale, virtW, virtH);
                }
            }
        }

        // --- Mini-HUD & Crosshair Quick-Troll ---

        private bool ResolveCrosshairTargetPlayer(out PlayerController target, out float dist)
        {
            target = null;
            dist = float.MaxValue;
            if (!GameInstance.InstanceExists) return false;
            Camera cam = GetActiveCamera();
            if (cam == null) return false;

            PlayerController localPc = GetLocalPlayerController();
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            RaycastHit[] hits = Physics.SphereCastAll(ray, 1.35f, 180f);
            if (hits != null && hits.Length > 0)
            {
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider col = hits[i].collider;
                    if (col == null) continue;
                    PlayerController cand = null;
                    PlayerCharacter ch = col.GetComponentInParent<PlayerCharacter>();
                    if (ch != null) cand = ch.GetPlayerController();
                    else
                    {
                        PlayerVehicle pv = col.GetComponentInParent<PlayerVehicle>();
                        if (pv != null) cand = pv.GetDriverPlayerController();
                    }
                    if (cand != null && cand != localPc && hits[i].distance < dist)
                    {
                        dist = hits[i].distance;
                        target = cand;
                    }
                }
            }

            if (target != null) return true;

            List<PlayerController> players = GameInstance.Instance.GetPlayerControllers();
            if (players == null) return false;
            float bestDot = 0.9965f; // ~4.8 degree cone
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p == null || p == localPc) continue;
                PlayerCharacter ch = p.GetPlayerCharacter();
                if (ch == null) continue;
                Vector3 toP = (ch.GetPlayerPosition() + Vector3.up * 0.8f) - ray.origin;
                float d = toP.magnitude;
                if (d < 1.2f || d > 160f) continue;
                float dot = Vector3.Dot(ray.direction, toP / d);
                if (dot > bestDot)
                {
                    bestDot = dot;
                    target = p;
                    dist = d;
                }
            }
            return target != null;
        }

        private void TriggerCrosshairTroll()
        {
            PlayerController target;
            float dist;
            if (!ResolveCrosshairTargetPlayer(out target, out dist) || target == null)
            {
                SetStatus("Kein Spieler im Fadenkreuz!");
                return;
            }
            string pName = SafeGetPlayerName(target);
            if (!IsServerOrSingleplayer() || target.networkObject == null)
            {
                SetStatus("Fadenkreuz-Troll nur als Host moeglich!");
                return;
            }

            uint nid = target.networkObject.GetNetworkID();
            RemotePlayerModState st = GetRemoteMods(nid, true);
            PlayerCharacter ch = target.GetPlayerCharacter();

            switch (_crosshairTrollAction)
            {
                case 0:
                    if (st.Caged) RemoveJailCageForTarget(target, pName);
                    else SpawnJailCageForTarget(target, pName);
                    break;
                case 1:
                    StartFakeUfoAbduction(target, pName);
                    break;
                case 2:
                    SwapVictimVehicleToScrap(target, pName, false);
                    break;
                case 3:
                    SwapVictimVehicleToScrap(target, pName, true);
                    break;
                case 4:
                    SetHuckepackMode(target, st, pName, st.HuckepackMode == 1 ? 0 : 1);
                    break;
                case 5:
                    SetHuckepackMode(target, st, pName, st.HuckepackMode == 2 ? 0 : 2);
                    break;
                case 6:
                    if (ch != null)
                    {
                        TriggerExplosionAt(ch.GetPlayerPosition(), _explosionForce, _explosionRadius);
                        SetStatus("Explosion auf " + pName + "!");
                    }
                    break;
                case 7:
                    if (ch != null)
                    {
                        StrikeLightningAt(ch.GetPlayerPosition());
                        SetStatus("Blitz auf " + pName + "!");
                    }
                    break;
                case 8:
                    bool isF = _frozenPlayerNetIds.Contains(nid);
                    ApplyFreezeToPlayer(target, !isF);
                    SetStatus(pName + (!isF ? " eingefroren!" : " aufgetaut!"));
                    break;
                case 9:
                    EjectPlayerFromVehicle(target, pName);
                    break;
            }
        }

        private void DrawMiniHudAndCrosshairTarget(float virtW, float virtH)
        {
            if (_showMiniHud)
            {
                List<string> chips = new List<string>();
                if (_godmode) chips.Add("<color=#34C759>GOD</color>");
                if (_flyMode) chips.Add("<color=#32ADE6>FLY</color>");
                if (_freecamMode) chips.Add("<color=#64D2FF>FREECAM</color>");
                if (_puppetTarget != null) chips.Add("<color=#FF9F0A>PUPPET:" + _puppetTargetName + "</color>");
                if (_noClip) chips.Add("<color=#5AC8FA>NOCLIP</color>");
                if (_noRagdoll) chips.Add("<color=#FFD60A>NORAG</color>");
                if (_antiGrab) chips.Add("<color=#FFD60A>ANTIGRAB</color>");
                if (_gravityGunMode) chips.Add("<color=#AF52DE>GRAV</color>");
                if (_speedMultiplier > 1.05f) chips.Add("<color=#FF9F0A>" + _speedMultiplier.ToString("F1") + "x</color>");
                if (_espPlayers || _espPresents || _espArtifacts || _espSecrets) chips.Add("<color=#30D158>ESP</color>");
                if (!string.IsNullOrEmpty(_runningBotId)) chips.Add("<color=#FF3B30>BOT:" + _runningBotId + "</color>");

                int curP = HawkNetworkManager.InstanceExists ? HawkNetworkManager.DefaultInstance.GetCurrentPlayerCount() : 0;
                int maxP = HawkNetworkManager.InstanceExists ? HawkNetworkManager.DefaultInstance.GetMaxPlayerCount() : _activeLobbySize;
                string activeStr = chips.Count > 0 ? string.Join("  ", chips.ToArray()) : "<color=#94A3B8>Standard</color>";
                string brandHud = _uiThemeIdx == 0 ? "<color=#E2E8F0>TALENTLESS</color> <color=#C94A4D>FROST</color>" : "<color=#38BDF8>TALENTLESS</color>";
                string keyHint = _hkMenu == KeyCode.F2 ? "F2 / Einfg" : FormatKeyLabel(_hkMenu);
                string camKeyHint = _hkFreecam != KeyCode.None ? (" | Cam:" + FormatKeyLabel(_hkFreecam)) : "";
                string hudText = brandHud + "  [" + curP + "/" + maxP + "]   |   " + activeStr + "   |   [" + keyHint + camKeyHint + "]";
                GUIContent hc = new GUIContent(hudText);
                Vector2 sz = _hudBoxStyle.CalcSize(hc);
                if (GUI.Button(new Rect(14f, 14f, Mathf.Max(290f, sz.x + 14f), 28f), hc, _hudBoxStyle))
                {
                    ToggleMenu("MiniHUD-Click");
                }
                if (_uiAnimations && Event.current.type == EventType.Repaint && _whiteTex != null)
                {
                    Color prevC = GUI.color;
                    float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4.2f);
                    Color pCol = _chromaMode ? GetLiveChromaColor() : _themeAccentColor;
                    GUI.color = new Color(pCol.r, pCol.g, pCol.b, pulse);
                    GUI.DrawTexture(new Rect(18f, 20f, 3f, 16f), _whiteTex);
                    GUI.color = prevC;
                }
            }

            if (_crosshairTargetHud && Event.current.type == EventType.Repaint)
            {
                PlayerController target;
                float dist;
                if (ResolveCrosshairTargetPlayer(out target, out dist) && target != null)
                {
                    string tag = "Ziel: <color=#38BDF8>" + StripColorTags(SafeGetPlayerName(target)) + "</color> (" + dist.ToString("F0") + "m)  |  [" + FormatKeyLabel(_hkCrosshairTroll) + "]: <color=#FFD60A>" + CrosshairTrollActionNames[_crosshairTrollAction] + "</color>";
                    GUIContent tc = new GUIContent(tag);
                    Vector2 sz = _espTagStyle.CalcSize(tc);
                    float w = Mathf.Max(220f, sz.x + 14f);
                    GUI.Box(new Rect(virtW * 0.5f - w * 0.5f, virtH * 0.5f + 26f, w, 24f), tc, _espTagStyle);
                }
            }

            if (_freecamMode && !_freecamSpawnerOpen && Event.current.type == EventType.Repaint)
            {
                if (_whiteTex != null)
                {
                    Color prevC = GUI.color;
                    GUI.color = new Color(0.45f, 0.85f, 1f, 0.90f);
                    GUI.DrawTexture(new Rect(virtW * 0.5f - 2f, virtH * 0.5f - 2f, 4f, 4f), _whiteTex);
                    GUI.color = prevC;
                }
                string fcHint = "<color=#64D2FF>FREECAM AKTIV</color>  |  <color=#FFD60A>[" + FormatKeyLabel(_hkFreecamSpawner) + "]: Spawner (NPCs & Props)</color>  |  Tempo: " + _freecamSpeed.ToString("F0") + " (Mausrad)  |  [" + FormatKeyLabel(_hkFreecam) + "]: Aus";
                GUIContent fcc = new GUIContent(fcHint);
                Vector2 fsz = _espTagStyle.CalcSize(fcc);
                float fw = Mathf.Max(430f, fsz.x + 18f);
                GUI.Box(new Rect(virtW * 0.5f - fw * 0.5f, virtH - 42f, fw, 24f), fcc, _espTagStyle);
            }

            if (_puppetTarget != null && Event.current.type == EventType.Repaint)
            {
                string camTag = _puppetVictimCamMode == 1 ? "Opfer-Cam: Dein Koerper" : "Opfer-Cam: Normal";
                string pHint = "<color=#FFD60A>PUPPENSPIELER: " + _puppetTargetName + "</color>  |  " + camTag + "  |  WASD + Space + Shift + LMB/RMB + R  |  <color=#FF453A>[ESC]: Freigeben</color>";
                GUIContent pcContent = new GUIContent(pHint);
                Vector2 psz = _espTagStyle.CalcSize(pcContent);
                float pw = Mathf.Max(460f, psz.x + 18f);
                GUI.Box(new Rect(virtW * 0.5f - pw * 0.5f, virtH - 44f, pw, 26f), pcContent, _espTagStyle);
            }
        }

        // --- 5 Persistente 1-Klick-Loadouts ---

        private static string ColorToHexRgb(Color c)
        {
            return ColorUtility.ToHtmlStringRGB(c);
        }

        private static Color HexToColorRgb(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex)) return fallback;
            Color parsed;
            if (ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out parsed)) return parsed;
            return fallback;
        }

        private static string SerializeLoadoutSlot(LoadoutSlot s)
        {
            if (s == null || !s.HasData) return "";
            return string.Join("|", new string[]
            {
                "v1",
                EncodeBase64(s.Name ?? "Loadout"),
                s.HatGuid ?? "",
                s.HatColorHex ?? "FFFFFF",
                s.TopGuid ?? "",
                s.TopColorHex ?? "FFFFFF",
                s.BotGuid ?? "",
                s.BotColorHex ?? "FFFFFF",
                s.OutfitGuid ?? "",
                s.OutfitColorHex ?? "FFFFFF",
                s.SkinColorHex ?? "FFD23F",
                s.Scale.ToString("F2", CultureInfo.InvariantCulture),
                s.FlySpeed.ToString("F1", CultureInfo.InvariantCulture),
                s.SpeedMult.ToString("F2", CultureInfo.InvariantCulture),
                s.JumpMult.ToString("F2", CultureInfo.InvariantCulture),
                s.Flags.ToString(CultureInfo.InvariantCulture),
                s.VehicleGuid ?? "",
                s.VehicleColorHex ?? "FFFFFF"
            });
        }

        private static LoadoutSlot DeserializeLoadoutSlot(string raw, string defaultName)
        {
            LoadoutSlot s = new LoadoutSlot();
            s.Name = defaultName;
            if (string.IsNullOrEmpty(raw)) return s;
            string[] p = raw.Split('|');
            if (p.Length < 18 || p[0] != "v1") return s;

            s.HasData = true;
            s.Name = DecodeBase64(p[1], defaultName);
            s.HatGuid = p[2];
            s.HatColorHex = p[3];
            s.TopGuid = p[4];
            s.TopColorHex = p[5];
            s.BotGuid = p[6];
            s.BotColorHex = p[7];
            s.OutfitGuid = p[8];
            s.OutfitColorHex = p[9];
            s.SkinColorHex = p[10];
            float.TryParse(p[11], NumberStyles.Float, CultureInfo.InvariantCulture, out s.Scale);
            float.TryParse(p[12], NumberStyles.Float, CultureInfo.InvariantCulture, out s.FlySpeed);
            float.TryParse(p[13], NumberStyles.Float, CultureInfo.InvariantCulture, out s.SpeedMult);
            float.TryParse(p[14], NumberStyles.Float, CultureInfo.InvariantCulture, out s.JumpMult);
            int.TryParse(p[15], NumberStyles.Integer, CultureInfo.InvariantCulture, out s.Flags);
            s.VehicleGuid = p[16];
            s.VehicleColorHex = p[17];
            if (s.Scale <= 0.1f) s.Scale = 1f;
            if (s.FlySpeed < 10f) s.FlySpeed = 28f;
            if (s.SpeedMult < 1f) s.SpeedMult = 1f;
            if (s.JumpMult < 1f) s.JumpMult = 1f;
            return s;
        }

        private static void ExtractPieceData(ClothingPieceData data, out string guidStr, out string hexCol)
        {
            if (data.clothingPrefabGUID == Guid.Empty)
            {
                guidStr = "";
                hexCol = "FFFFFF";
                return;
            }
            guidStr = data.clothingPrefabGUID.ToString("N");
            hexCol = ColorToHexRgb(data.clothingPrimaryColor.Color);
        }

        private void SaveLoadoutSlot(int idx)
        {
            if (idx < 0 || idx >= _loadoutSlots.Length) return;
            PlayerController lpc = GetLocalPlayerController();
            PlayerCharacter ch = lpc != null ? lpc.GetPlayerCharacter() : null;
            if (ch == null) { SetStatus("Kein Spielercharakter aktiv!"); return; }

            LoadoutSlot s = _loadoutSlots[idx] ?? new LoadoutSlot();
            s.HasData = true;
            s.Name = string.IsNullOrWhiteSpace(_loadoutNameInputs[idx]) ? ("Loadout " + (idx + 1)) : _loadoutNameInputs[idx].Trim();
            _loadoutNameInputs[idx] = s.Name;

            CharacterCustomize cc = ch.GetPlayerCharacterCustomize();
            if (cc != null)
            {
                PlayerClothesData pcd = cc.GetClothesData();
                ExtractPieceData(pcd.ClothingHat, out s.HatGuid, out s.HatColorHex);
                ExtractPieceData(pcd.ClothingTop, out s.TopGuid, out s.TopColorHex);
                ExtractPieceData(pcd.ClothingBottom, out s.BotGuid, out s.BotColorHex);
                ExtractPieceData(pcd.ClothingOutfit, out s.OutfitGuid, out s.OutfitColorHex);
                s.SkinColorHex = ColorToHexRgb(cc.GetCharacterColor());
            }

            s.Scale = _playerScale;
            s.FlySpeed = _flySpeed;
            s.SpeedMult = _speedMultiplier;
            s.JumpMult = _jumpMultiplier;
            int flags = 0;
            if (_godmode) flags |= 1;
            if (_noRagdoll) flags |= 2;
            if (_antiGrab) flags |= 4;
            if (_flyMode) flags |= 8;
            if (_noClip) flags |= 16;
            if (_infiniteJump) flags |= 32;
            if (_bigHead) flags |= 64;
            if (_rainbowSkin) flags |= 128;
            s.Flags = flags;

            PlayerVehicle curVeh = GetCurrentDrivenVehicle(lpc);
            if (curVeh == null)
            {
                PlayerControllerEmployment emp = lpc.GetPlayerControllerEmployment();
                if (emp != null) curVeh = emp.GetPersonalVehicle();
            }
            if (curVeh != null)
            {
                Guid vg = Guid.Empty;
                try { vg = curVeh.GetGuid(); } catch { }
                s.VehicleGuid = vg != Guid.Empty ? vg.ToString("N") : "";
                PlayerVehicleCustomizeColour vc = curVeh.GetVehicleCustomize() as PlayerVehicleCustomizeColour;
                s.VehicleColorHex = vc != null ? ColorToHexRgb(vc.GetPrimaryColour()) : "FFFFFF";
            }
            else
            {
                s.VehicleGuid = "";
                s.VehicleColorHex = "FFFFFF";
            }

            _loadoutSlots[idx] = s;
            FlushPersistentSettings(true);
            SetStatus("Loadout gespeichert: " + s.Name + (string.IsNullOrEmpty(s.VehicleGuid) ? "" : " (+ Auto)"));
        }

        private void ApplyLoadoutSlot(int idx)
        {
            if (idx < 0 || idx >= _loadoutSlots.Length) return;
            LoadoutSlot s = _loadoutSlots[idx];
            if (s == null || !s.HasData) { SetStatus("Loadout Slot " + (idx + 1) + " ist noch leer!"); return; }

            _playerScale = Mathf.Clamp(s.Scale, 0.25f, 5f);
            _flySpeed = Mathf.Clamp(s.FlySpeed, 10f, 120f);
            _speedMultiplier = Mathf.Clamp(s.SpeedMult, 1f, 10f);
            _jumpMultiplier = Mathf.Clamp(s.JumpMult, 1f, 10f);

            _godmode = (s.Flags & 1) != 0;
            _noRagdoll = (s.Flags & 2) != 0;
            _antiGrab = (s.Flags & 4) != 0;
            SetFlyMode((s.Flags & 8) != 0);
            SetNoClip((s.Flags & 16) != 0);
            _infiniteJump = (s.Flags & 32) != 0;
            _bigHead = (s.Flags & 64) != 0;
            _rainbowSkin = (s.Flags & 128) != 0;

            StartCoroutine(ApplyLoadoutAssetsCoroutine(s));
        }

        private IEnumerator EnsureClothingGuidRegistered(string guidStr)
        {
            if (string.IsNullOrEmpty(guidStr)) yield break;
            Guid g;
            if (!TryParseGuidSafe(guidStr, out g)) yield break;
            if (ClothingManager.InstanceExists && ClothingManager.Instance.GetClothingReference(g) != null) yield break;
            yield return StartCoroutine(LoadAndRegisterClothingPiece(guidStr, null));
        }

        private static bool TryParseGuidSafe(string raw, out Guid g)
        {
            g = Guid.Empty;
            if (string.IsNullOrEmpty(raw)) return false;
            try { g = new Guid(raw); return g != Guid.Empty; }
            catch { return false; }
        }

        private static ClothingPieceData BuildLoadoutPieceData(string guidStr, string hexCol)
        {
            ClothingPieceData d = new ClothingPieceData();
            Guid g;
            if (TryParseGuidSafe(guidStr, out g))
            {
                d.clothingPrefabGUID = g;
                d.clothingPrimaryColor = HexToColorRgb(hexCol, Color.white);
            }
            return d;
        }

        private IEnumerator ApplyLoadoutAssetsCoroutine(LoadoutSlot s)
        {
            PlayerController lpc = GetLocalPlayerController();
            PlayerCharacter ch = lpc != null ? lpc.GetPlayerCharacter() : null;
            if (ch == null) { SetStatus("Loadout Stats aktiv (Welt noch nicht geladen)."); yield break; }

            if (!string.IsNullOrEmpty(s.HatGuid)) yield return StartCoroutine(EnsureClothingGuidRegistered(s.HatGuid));
            if (!string.IsNullOrEmpty(s.TopGuid)) yield return StartCoroutine(EnsureClothingGuidRegistered(s.TopGuid));
            if (!string.IsNullOrEmpty(s.BotGuid)) yield return StartCoroutine(EnsureClothingGuidRegistered(s.BotGuid));
            if (!string.IsNullOrEmpty(s.OutfitGuid)) yield return StartCoroutine(EnsureClothingGuidRegistered(s.OutfitGuid));

            CharacterCustomize cc = ch.GetPlayerCharacterCustomize();
            if (cc != null)
            {
                if ((s.Flags & 128) == 0)
                {
                    try { cc.SetCharacterColor(HexToColorRgb(s.SkinColorHex, new Color(1f, 0.82f, 0.25f)), false, 999f); } catch { }
                }

                try { cc.RemoveAllClothes(false); } catch { }
                PlayerClothesData pcd = new PlayerClothesData();
                pcd.Default();
                pcd.ClothingHat = BuildLoadoutPieceData(s.HatGuid, s.HatColorHex);
                pcd.ClothingTop = BuildLoadoutPieceData(s.TopGuid, s.TopColorHex);
                pcd.ClothingBottom = BuildLoadoutPieceData(s.BotGuid, s.BotColorHex);
                pcd.ClothingOutfit = BuildLoadoutPieceData(s.OutfitGuid, s.OutfitColorHex);

                try { cc.SetClothesData(pcd); } catch { }
                if (IsServerOrSingleplayer())
                {
                    try { lpc.ServerUpdateClothes(pcd); } catch { }
                }
            }

            if (_loadoutSpawnVehicle && !string.IsNullOrEmpty(s.VehicleGuid) && IsServerOrSingleplayer())
            {
                Guid vg;
                if (TryParseGuidSafe(s.VehicleGuid, out vg))
                {
                    Vector3 spawnPos = ch.GetPlayerPosition() + ch.GetPlayerForward() * 4.5f + Vector3.up * 1.1f;
                    Quaternion spawnRot = ch.GetPlayerRotation();
                    AssetReference vRef = new AssetReference(s.VehicleGuid);
                    Color vCol = HexToColorRgb(s.VehicleColorHex, Color.white);
                    NetworkPrefab.SpawnNetworkPrefab(
                        vRef,
                        delegate(HawkNetworkBehaviour behaviour)
                        {
                            if (behaviour == null) return;
                            GameObject go = behaviour.gameObject;
                            _spawnedVehicles.Add(go);
                            PlayerVehicle pv = go.GetComponentInChildren<PlayerVehicle>(true);
                            if (pv != null)
                            {
                                UnlockSpawnedVehicleMovement(pv);
                                PlayerVehicleCustomizeColour colComp = pv.GetVehicleCustomize() as PlayerVehicleCustomizeColour;
                                if (colComp != null)
                                {
                                    try { colComp.SetPrimaryColour(vCol, true); } catch { }
                                }
                            }
                        },
                        spawnPos,
                        spawnRot,
                        null,
                        true,
                        true,
                        false,
                        true
                    );
                }
            }

            SetStatus("Loadout geladen: " + s.Name + "!");
        }

        // ======================== TAB 11: SETUP, THEMES, HOTKEYS, ESP & LOADOUTS ========================

        private static string ExtractJsonStringField(string json, string key)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key)) return "";
            Match m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : "";
        }

        private static int CompareSemVer(string versionA, string versionB)
        {
            int[] a = ParseSemVerParts(versionA);
            int[] b = ParseSemVerParts(versionB);
            for (int i = 0; i < 4; i++)
            {
                if (a[i] != b[i]) return a[i] > b[i] ? 1 : -1;
            }
            return 0;
        }

        private static int[] ParseSemVerParts(string raw)
        {
            int[] parts = new int[4];
            if (string.IsNullOrEmpty(raw)) return parts;
            string s = raw.Trim().TrimStart('v', 'V');
            int dash = s.IndexOf('-');
            if (dash >= 0) s = s.Substring(0, dash);
            string[] tokens = s.Split('.');
            for (int i = 0; i < tokens.Length && i < 4; i++)
            {
                int val;
                if (int.TryParse(tokens[i], out val) && val >= 0) parts[i] = val;
            }
            return parts;
        }

        private static bool IsSafeGitHubUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
            if (!string.Equals(u.Scheme, "https", StringComparison.OrdinalIgnoreCase)) return false;
            string h = u.Host.ToLowerInvariant();
            return h == "github.com" || h.EndsWith(".github.com") || h.EndsWith(".githubusercontent.com");
        }

        private void StartUpdateCheck(bool manual)
        {
            if (_updateCheckRunning) return;
            if (manual && (Time.unscaledTime - _lastUpdateCheckTime) < 3f) return;
            _lastUpdateCheckTime = Time.unscaledTime;
            _updateCheckRunning = true;
            _updateCheckDone = true;
            if (manual) _updateStatusText = "Suche nach Updates...";

            Thread t = new Thread(delegate()
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls | SecurityProtocolType.Tls11;
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(ReleasesApiUrl);
                    req.Method = "GET";
                    req.Timeout = 6000;
                    req.ReadWriteTimeout = 6000;
                    req.UserAgent = "TalentlessMenu/" + PluginVersion;
                    req.Accept = "application/vnd.github+json";

                    string body = "";
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream st = resp.GetResponseStream())
                    using (StreamReader sr = new StreamReader(st, Encoding.UTF8))
                    {
                        body = sr.ReadToEnd();
                    }

                    string tag = ExtractJsonStringField(body, "tag_name");
                    string htmlUrl = ExtractJsonStringField(body, "html_url");
                    if (!IsSafeGitHubUrl(htmlUrl)) htmlUrl = ReleasesPageUrl;

                    if (string.IsNullOrEmpty(tag))
                    {
                        _updateAvailable = false;
                        _updateStatusText = "Keine Versions-Info auf GitHub gefunden.";
                    }
                    else if (CompareSemVer(tag, PluginVersion) > 0)
                    {
                        _updateLatestTag = tag;
                        _updateDownloadUrl = htmlUrl;
                        _updateAvailable = true;
                        _updateStatusText = "Neues Update verfuegbar: " + tag + " (aktuell v" + PluginVersion + ")";
                    }
                    else
                    {
                        _updateLatestTag = tag;
                        _updateDownloadUrl = htmlUrl;
                        _updateAvailable = false;
                        _updateStatusText = "Aktuell (v" + PluginVersion + " / GitHub: " + tag + ")";
                    }
                }
                catch (WebException wex)
                {
                    HttpWebResponse hr = wex.Response as HttpWebResponse;
                    if (hr != null && hr.StatusCode == HttpStatusCode.NotFound)
                    {
                        _updateStatusText = "Noch kein GitHub-Release veroeffentlicht (" + GitHubRepoSlug + ")";
                    }
                    else
                    {
                        _updateStatusText = "Update-Check offline/nicht erreichbar.";
                    }
                    _updateAvailable = false;
                }
                catch
                {
                    _updateStatusText = "Update-Check fehlgeschlagen.";
                    _updateAvailable = false;
                }
                finally
                {
                    _updateCheckRunning = false;
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void ResetAllHotkeysToDefaults()
        {
            _listeningHotkeyIndex = -1;
            _hkMenu = KeyCode.F2;
            _hkSavePos = KeyCode.F6;
            _hkLoadPos = KeyCode.F5;
            _hkMoneyCannon = KeyCode.F7;
            _hkExplosion = KeyCode.F8;
            _hkLightning = KeyCode.F9;
            _hkGravGun = KeyCode.G;
            _hkCrosshairTroll = KeyCode.Mouse2;
            _hkFreecam = KeyCode.V;
            _hkFreecamSpawner = KeyCode.E;
            MarkConfigDirty();
            SetStatus("Alle Hotkeys auf Standard gesetzt!");
        }

        private void DrawRgbChannelSliders(string label, ref float r, ref float g, ref float b, float maxVal)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(104f));
            GUILayout.Label("R:" + Mathf.RoundToInt(r * 255f), _mutedLabelStyle, GUILayout.Width(42f));
            float nR = GUILayout.HorizontalSlider(r, 0.02f, maxVal, GUILayout.Width(90f));
            GUILayout.Label("G:" + Mathf.RoundToInt(g * 255f), _mutedLabelStyle, GUILayout.Width(42f));
            float nG = GUILayout.HorizontalSlider(g, 0.02f, maxVal, GUILayout.Width(90f));
            GUILayout.Label("B:" + Mathf.RoundToInt(b * 255f), _mutedLabelStyle, GUILayout.Width(42f));
            float nB = GUILayout.HorizontalSlider(b, 0.02f, maxVal, GUILayout.Width(90f));
            if (Mathf.Abs(nR - r) > 0.01f || Mathf.Abs(nG - g) > 0.01f || Mathf.Abs(nB - b) > 0.01f)
            {
                r = nR;
                g = nG;
                b = nB;
                _pendingStyleRebuild = true;
                MarkConfigDirty();
            }
            if (_whiteTex != null)
            {
                GUILayout.Space(8f);
                Rect swRect = GUILayoutUtility.GetRect(36f, 18f, GUILayout.Width(36f), GUILayout.Height(18f));
                if (Event.current.type == EventType.Repaint)
                {
                    Color pc = GUI.color;
                    GUI.color = new Color(r, g, b, 1f);
                    GUI.DrawTexture(swRect, _whiteTex);
                    GUI.color = pc;
                }
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private void ApplyAccentPreset(float r, float g, float b, string name)
        {
            _useCustomAccent = true;
            _customAccentR = r;
            _customAccentG = g;
            _customAccentB = b;
            _pendingStyleRebuild = true;
            MarkConfigDirty();
            SetStatus("Akzentfarbe: " + name);
        }

        private void ApplyBgPreset(float r, float g, float b, string name)
        {
            _useCustomBg = true;
            _customBgR = r;
            _customBgG = g;
            _customBgB = b;
            _pendingStyleRebuild = true;
            MarkConfigDirty();
            SetStatus("Hintergrundfarbe: " + name);
        }

        private void DrawSetupAndLoadoutsTab()
        {
            if (_setupSubTab > 1) _setupSubTab = 0;

            GUILayout.BeginHorizontal(_cardStyle);
            if (GUILayout.Button("Loadouts (5 Slots)", _setupSubTab == 0 ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f))) _setupSubTab = 0;
            if (GUILayout.Button("ESP & Fadenkreuz", _setupSubTab == 1 ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f))) _setupSubTab = 1;
            if (GUILayout.Button("Themes, Farben & Hotkeys -> Einstellungen", _goldBtnStyle, GUILayout.Height(28f)))
            {
                _currentTab = 11;
                _tabSwitchAnim = 0f;
            }
            GUILayout.EndHorizontal();

            _setupScroll = GUILayout.BeginScrollView(_setupScroll, GUILayout.ExpandHeight(true));

            if (_setupSubTab == 0)
            {
                DrawSectionStart("1-Klick-Loadouts (5 Slots)", "Speichert Outfit, Skinfarbe, Groesse, Self-Cheats & Auto");
                _loadoutSpawnVehicle = DrawSwitchButton(_loadoutSpawnVehicle, "Gespeichertes Auto beim Loadout-Laden direkt spawnen");
                GUILayout.Space(6f);
                for (int i = 0; i < 5; i++)
                {
                    LoadoutSlot sl = _loadoutSlots[i];
                    GUILayout.BeginHorizontal(_subCardStyle);
                    _loadoutNameInputs[i] = GUILayout.TextField(_loadoutNameInputs[i] ?? ("Loadout " + (i + 1)), 24, _inputStyle, GUILayout.Width(160f), GUILayout.Height(24f));
                    string info = (sl != null && sl.HasData)
                        ? string.Format("Groesse {0:F1}x | Speed {1:F1}x{2}", sl.Scale, sl.SpeedMult, string.IsNullOrEmpty(sl.VehicleGuid) ? "" : " | +Auto")
                        : "(Noch leer)";
                    GUILayout.Label(info, _mutedLabelStyle, GUILayout.ExpandWidth(true));
                    if (GUILayout.Button("Speichern", _goldBtnStyle, GUILayout.Width(86f), GUILayout.Height(24f))) SaveLoadoutSlot(i);
                    GUI.enabled = sl != null && sl.HasData;
                    if (GUILayout.Button("Laden", _successBtnStyle, GUILayout.Width(74f), GUILayout.Height(24f))) ApplyLoadoutSlot(i);
                    if (GUILayout.Button("X", _dangerBtnStyle, GUILayout.Width(30f), GUILayout.Height(24f)))
                    {
                        _loadoutSlots[i] = new LoadoutSlot { Name = "Loadout " + (i + 1), HasData = false };
                        _loadoutNameInputs[i] = _loadoutSlots[i].Name;
                        FlushPersistentSettings(true);
                        SetStatus("Loadout " + (i + 1) + " geleert.");
                    }
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
                DrawSectionEnd();
            }
            else
            {
                DrawSectionStart("3D-Marker / ESP-Overlay (Entfernung in Metern)", "Nur aktive/ungesammelte Ziele");
                GUILayout.BeginHorizontal();
                _espPlayers = DrawSwitchButton(_espPlayers, "Spieler-Marker");
                bool newEspPr = DrawSwitchButton(_espPresents, "Geschenke-Marker");
                if (newEspPr != _espPresents) { _espPresents = newEspPr; if (_espPresents) RefreshEspCache(); }
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                bool newEspAr = DrawSwitchButton(_espArtifacts, "Artefakte-Marker");
                if (newEspAr != _espArtifacts) { _espArtifacts = newEspAr; if (_espArtifacts) RefreshEspCache(); }
                bool newEspSc = DrawSwitchButton(_espSecrets, "Naechstes Secret");
                if (newEspSc != _espSecrets) { _espSecrets = newEspSc; if (_espSecrets) RefreshEspCache(); }
                GUILayout.EndHorizontal();

                GUILayout.Space(6f);
                GUILayout.BeginHorizontal();
                GUILayout.Label("ESP Reichweite (Geschenke/Artefakte): " + _espMaxRange.ToString("F0") + "m", GUILayout.Width(285f));
                _espMaxRange = GUILayout.HorizontalSlider(_espMaxRange, 50f, 500f);
                if (GUILayout.Button("Marker neu scannen", _accentBtnStyle, GUILayout.Width(155f), GUILayout.Height(26f))) RefreshEspCache();
                GUILayout.EndHorizontal();
                DrawSectionEnd();

                DrawSectionStart("Fadenkreuz-Quick-Troll (Ohne F2 zielen & ausloesen)", "Taste: " + FormatKeyLabel(_hkCrosshairTroll));
                _crosshairTargetHud = DrawSwitchButton(_crosshairTargetHud, "Ziel-Info unter Fadenkreuz anzeigen");
                GUILayout.Space(6f);
                for (int row = 0; row < 2; row++)
                {
                    GUILayout.BeginHorizontal();
                    for (int col = 0; col < 5; col++)
                    {
                        int idx = row * 5 + col;
                        if (idx >= CrosshairTrollActionNames.Length) break;
                        if (GUILayout.Button(CrosshairTrollActionNames[idx], _crosshairTrollAction == idx ? _accentBtnStyle : _btnStyle, GUILayout.Height(26f)))
                        {
                            _crosshairTrollAction = idx;
                            MarkConfigDirty();
                        }
                    }
                    GUILayout.EndHorizontal();
                }
                DrawSectionEnd();
            }

            GUILayout.EndScrollView();
        }

        private void DrawSettingsTab()
        {
            GUILayout.BeginHorizontal(_cardStyle);
            if (GUILayout.Button("Alles", _settingsSubTab == 0 ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f))) _settingsSubTab = 0;
            if (GUILayout.Button("Themen & Farben", _settingsSubTab == 1 ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f))) _settingsSubTab = 1;
            if (GUILayout.Button("Hotkeys (" + HotkeyLabels.Length + ")", _settingsSubTab == 2 ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f))) _settingsSubTab = 2;
            if (GUILayout.Button("Config speichern", _successBtnStyle, GUILayout.Width(135f), GUILayout.Height(28f)))
            {
                FlushPersistentSettings(true);
                SetStatus("Alle Einstellungen & Hotkeys gespeichert!");
            }
            GUILayout.EndHorizontal();

            _settingsScroll = GUILayout.BeginScrollView(_settingsScroll, GUILayout.ExpandHeight(true));

            if (_settingsSubTab == 0 || _settingsSubTab == 1)
            {
                DrawSectionStart("Themes & Farb-Stil", "Aktiv: " + UiThemeNames[Mathf.Clamp(_uiThemeIdx, 0, UiThemeNames.Length - 1)]);
                for (int row = 0; row < 2; row++)
                {
                    GUILayout.BeginHorizontal();
                    for (int col = 0; col < 4; col++)
                    {
                        int t = row * 4 + col;
                        if (t >= UiThemeNames.Length) break;
                        if (GUILayout.Button(UiThemeNames[t], _uiThemeIdx == t ? _accentBtnStyle : _btnStyle, GUILayout.Height(28f)))
                        {
                            _uiThemeIdx = t;
                            _pendingStyleRebuild = true;
                            MarkConfigDirty();
                            SetStatus("Theme: " + UiThemeNames[t]);
                        }
                    }
                    GUILayout.EndHorizontal();
                }

                GUILayout.Space(6f);
                GUILayout.BeginHorizontal();
                bool newChroma = DrawSwitchButton(_chromaMode, "Chroma / RGB-Rahmen");
                if (newChroma != _chromaMode)
                {
                    _chromaMode = newChroma;
                    if (!_chromaMode) _pendingStyleRebuild = true;
                    MarkConfigDirty();
                }
                bool newCustomAcc = DrawSwitchButton(_useCustomAccent, "Eigene Akzentfarbe");
                if (newCustomAcc != _useCustomAccent)
                {
                    _useCustomAccent = newCustomAcc;
                    _pendingStyleRebuild = true;
                    MarkConfigDirty();
                }
                bool newCustomBg = DrawSwitchButton(_useCustomBg, "Eigener Hintergrund");
                if (newCustomBg != _useCustomBg)
                {
                    _useCustomBg = newCustomBg;
                    _pendingStyleRebuild = true;
                    MarkConfigDirty();
                }
                bool newSbCol = DrawSwitchButton(_sidebarCollapsed, "Sidebar schmal");
                if (newSbCol != _sidebarCollapsed) { _sidebarCollapsed = newSbCol; MarkConfigDirty(); }
                GUILayout.EndHorizontal();

                if (_useCustomAccent)
                {
                    GUILayout.Space(4f);
                    GUILayout.BeginVertical(_subCardStyle);
                    DrawRgbChannelSliders("Akzentfarbe:", ref _customAccentR, ref _customAccentG, ref _customAccentB, 1.0f);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Giftgruen", _successBtnStyle, GUILayout.Height(22f))) ApplyAccentPreset(0.16f, 0.96f, 0.42f, "Giftgruen");
                    if (GUILayout.Button("Blutrot", _dangerBtnStyle, GUILayout.Height(22f))) ApplyAccentPreset(0.98f, 0.18f, 0.24f, "Blutrot");
                    if (GUILayout.Button("Eisblau", _accentBtnStyle, GUILayout.Height(22f))) ApplyAccentPreset(0.22f, 0.84f, 1.00f, "Eisblau");
                    if (GUILayout.Button("Violett", _btnStyle, GUILayout.Height(22f))) ApplyAccentPreset(0.72f, 0.30f, 1.00f, "Violett");
                    if (GUILayout.Button("Orange", _goldBtnStyle, GUILayout.Height(22f))) ApplyAccentPreset(1.00f, 0.54f, 0.12f, "Orange");
                    if (GUILayout.Button("Gold", _goldBtnStyle, GUILayout.Height(22f))) ApplyAccentPreset(0.98f, 0.80f, 0.22f, "Gold");
                    if (GUILayout.Button("Silber", _btnStyle, GUILayout.Height(22f))) ApplyAccentPreset(0.84f, 0.88f, 0.94f, "Silber");
                    GUILayout.EndHorizontal();
                    GUILayout.EndVertical();
                }

                if (_useCustomBg)
                {
                    GUILayout.Space(4f);
                    GUILayout.BeginVertical(_subCardStyle);
                    DrawRgbChannelSliders("Hintergrund:", ref _customBgR, ref _customBgG, ref _customBgB, 0.85f);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Deep Slate", _btnStyle, GUILayout.Height(22f))) ApplyBgPreset(0.08f, 0.10f, 0.14f, "Deep Slate");
                    if (GUILayout.Button("Obsidian", _btnStyle, GUILayout.Height(22f))) ApplyBgPreset(0.05f, 0.05f, 0.07f, "Obsidian");
                    if (GUILayout.Button("Midnight Blau", _accentBtnStyle, GUILayout.Height(22f))) ApplyBgPreset(0.05f, 0.09f, 0.18f, "Midnight Blau");
                    if (GUILayout.Button("Dunkel-Lila", _btnStyle, GUILayout.Height(22f))) ApplyBgPreset(0.11f, 0.05f, 0.16f, "Dunkel-Lila");
                    if (GUILayout.Button("Tannen-Dunkel", _successBtnStyle, GUILayout.Height(22f))) ApplyBgPreset(0.05f, 0.11f, 0.08f, "Tannen-Dunkel");
                    GUILayout.EndHorizontal();
                    GUILayout.EndVertical();
                }

                GUILayout.Space(5f);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Transparenz: " + Mathf.RoundToInt(_windowAlpha * 100f) + "%", GUILayout.Width(135f));
                float nAlpha = GUILayout.HorizontalSlider(_windowAlpha, 0.70f, 1.0f, GUILayout.Width(160f));
                if (Mathf.Abs(nAlpha - _windowAlpha) > 0.01f)
                {
                    _windowAlpha = nAlpha;
                    _pendingStyleRebuild = true;
                    MarkConfigDirty();
                }
                if (GUILayout.Button("80%", _btnStyle, GUILayout.Width(44f), GUILayout.Height(22f))) { _windowAlpha = 0.80f; _pendingStyleRebuild = true; MarkConfigDirty(); }
                if (GUILayout.Button("96%", _accentBtnStyle, GUILayout.Width(44f), GUILayout.Height(22f))) { _windowAlpha = 0.96f; _pendingStyleRebuild = true; MarkConfigDirty(); }
                if (GUILayout.Button("Design-Reset", _dangerBtnStyle, GUILayout.Width(104f), GUILayout.Height(22f)))
                {
                    _uiThemeIdx = 0;
                    _chromaMode = false;
                    _useCustomAccent = false;
                    _useCustomBg = false;
                    _windowAlpha = 0.96f;
                    _pendingStyleRebuild = true;
                    MarkConfigDirty();
                    SetStatus("Farben & Theme auf Standard zurueckgesetzt!");
                }
                GUILayout.EndHorizontal();
                DrawSectionEnd();

                DrawSectionStart("Groesse, Effekte & Komfort", "Fenster, Animationen & Loading-Screen");
                GUILayout.BeginHorizontal();
                GUILayout.Label("UI-Zoom: " + Mathf.RoundToInt(_uiScale * 100f) + "%", GUILayout.Width(105f));
                float newScale = GUILayout.HorizontalSlider(_uiScale, 0.80f, 1.40f, GUILayout.Width(180f));
                if (Mathf.Abs(newScale - _uiScale) > 0.005f) { _uiScale = newScale; MarkConfigDirty(); }
                if (GUILayout.Button("85%", _btnStyle, GUILayout.Width(48f))) { _uiScale = 0.85f; MarkConfigDirty(); }
                if (GUILayout.Button("100%", _btnStyle, GUILayout.Width(52f))) { _uiScale = 1.0f; MarkConfigDirty(); }
                if (GUILayout.Button("120%", _btnStyle, GUILayout.Width(52f))) { _uiScale = 1.20f; MarkConfigDirty(); }
                if (GUILayout.Button("135%", _btnStyle, GUILayout.Width(52f))) { _uiScale = 1.35f; MarkConfigDirty(); }
                GUILayout.EndHorizontal();

                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Fenster: " + Mathf.RoundToInt(_windowRect.width) + "x" + Mathf.RoundToInt(_windowRect.height), GUILayout.Width(145f));
                if (GUILayout.Button("Schmal (1080)", _btnStyle, GUILayout.Height(24f))) { _windowRect.width = 1080f; _windowRect.height = 720f; MarkConfigDirty(); }
                if (GUILayout.Button("Standard (1280)", _accentBtnStyle, GUILayout.Height(24f))) { _windowRect.width = 1280f; _windowRect.height = 780f; MarkConfigDirty(); }
                if (GUILayout.Button("Breit (1480)", _btnStyle, GUILayout.Height(24f))) { _windowRect.width = 1480f; _windowRect.height = 840f; MarkConfigDirty(); }
                if (GUILayout.Button("Max", _goldBtnStyle, GUILayout.Width(58f), GUILayout.Height(24f)))
                {
                    float s = Mathf.Clamp(_uiScale, 0.80f, 1.40f);
                    _windowRect.x = 12f;
                    _windowRect.y = 12f;
                    _windowRect.width = Mathf.Max(960f, (Screen.width / s) - 24f);
                    _windowRect.height = Mathf.Max(580f, (Screen.height / s) - 24f);
                    MarkConfigDirty();
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(6f);
                GUILayout.BeginHorizontal();
                _showMiniHud = DrawSwitchButton(_showMiniHud, "Mini-HUD");
                _showToasts = DrawSwitchButton(_showToasts, "Toast-Popups");
                _uiAnimations = DrawSwitchButton(_uiAnimations, "Hover/UI-Anim.");
                _autoApplySavedSelfOnStart = DrawSwitchButton(_autoApplySavedSelfOnStart, "Self beim Start");
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                _holidaySnow = DrawSwitchButton(_holidaySnow, "Schnee im Menu");
                _holidayLights = DrawSwitchButton(_holidayLights, "Lichterkette");
                if (GUILayout.Button("1x Loading-Screen", _btnStyle, GUILayout.Height(28f)))
                {
                    _introLoadingDone = false;
                    _introLoadingStarted = true;
                    _introLoadingProgress = 0f;
                }
                GUILayout.EndHorizontal();
                DrawSectionEnd();
            }

            if (_settingsSubTab == 0 || _settingsSubTab == 2)
            {
                DrawSectionStart("Hotkeys konfigurieren", "Klick auf Taste -> neue Taste druecken (ESC = Abbruch, Backspace = Aus)");
                for (int i = 0; i < HotkeyLabels.Length; i++)
                {
                    GUILayout.BeginHorizontal(_subCardStyle);
                    GUILayout.Label(HotkeyLabels[i], GUILayout.ExpandWidth(true));
                    bool listening = _listeningHotkeyIndex == i;
                    string btnLbl = listening ? ">> Taste druecken... <<" : FormatKeyLabel(GetHotkeyByIndex(i));
                    if (GUILayout.Button(btnLbl, listening ? _goldBtnStyle : _accentBtnStyle, GUILayout.Width(190f), GUILayout.Height(24f)))
                    {
                        _listeningHotkeyIndex = listening ? -1 : i;
                        _lastHotkeyCaptureTime = Time.unscaledTime;
                    }
                    GUILayout.EndHorizontal();
                }
                GUILayout.Space(6f);
                if (GUILayout.Button("Hotkeys auf Standard zuruecksetzen", _dangerBtnStyle, GUILayout.Height(28f)))
                {
                    ResetAllHotkeysToDefaults();
                }
                DrawSectionEnd();
            }

            if (_settingsSubTab == 0)
            {
                DrawSectionStart("Release, Info & GitHub Update-Check", "Talentless Menu v" + PluginVersion + "  •  by " + CreatorName);
                GUILayout.Label("Repository: https://github.com/" + GitHubRepoSlug + "   |   Status: " + _updateStatusText, _updateAvailable ? _minigameActiveTitleStyle : _mutedLabelStyle);
                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                _autoUpdateCheck = DrawSwitchButton(_autoUpdateCheck, "Auto-Update beim Start");
                GUI.enabled = !_updateCheckRunning;
                if (GUILayout.Button(_updateCheckRunning ? "Pruefe..." : "Auf Updates pruefen", _accentBtnStyle, GUILayout.Width(165f), GUILayout.Height(26f)))
                {
                    StartUpdateCheck(true);
                }
                GUI.enabled = true;
                if (GUILayout.Button(_updateAvailable ? ("Update laden (" + _updateLatestTag + ")") : "GitHub Releases oeffnen", _updateAvailable ? _goldBtnStyle : _btnStyle, GUILayout.Width(190f), GUILayout.Height(26f)))
                {
                    string safeUrl = IsSafeGitHubUrl(_updateDownloadUrl) ? _updateDownloadUrl : ReleasesPageUrl;
                    try { Application.OpenURL(safeUrl); } catch { }
                }
                GUILayout.EndHorizontal();
                DrawSectionEnd();
            }

            GUILayout.EndScrollView();
        }
    }
}
