using System;
using System.Collections.Generic;
using Colyseus;
using Pixelive;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

public sealed class PixeliveWorld : MonoBehaviour
{
    interface IController { Vector2Int Read(); }

    sealed class KeyboardController : IController
    {
        public Vector2Int Read()
        {
            var k = Keyboard.current;
            if (k == null || !Application.isFocused) return Vector2Int.zero;
            int x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0)
                  - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
            int y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0)
                  - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
            return new Vector2Int(Math.Sign(x + y), Math.Sign(y - x));
        }
    }

    private sealed class ActorView
    {
        public string Id;
        public string DisplayName;
        public string RoleId;
        public string ActorKind;
        public int SeatIndex;
        public bool IsSelf;
        public bool IsReadySeated;
        public bool IsMoving => Pose.IsMoving;
        public GameObject Root;
        public SpriteRenderer Body;
        public SpriteRenderer Shadow;
        public SpriteRenderer SelfMarker;
        public PixeliveTownActor Pose;
        public PixeliveAtlasActor Atlas;
        public Vector2 LastLogicalPos => Pose.LastLogicalPos;
        public string Appearance;
        public readonly RemoteSnapshotBuffer Remote = new RemoteSnapshotBuffer();
    }

    // Remote samples are stamped with local monotonic time. The town snapshot
    // itself has no server clock, tick, or sequence.
    sealed class RemoteSnapshotBuffer
    {
        public const int Cap = 8;
        public const double DelaySeconds = 0.100;
        public const double MaxAgeSeconds = 0.500;

        struct Sample
        {
            public double At;
            public Vector2 Pos;
        }

        readonly List<Sample> samples = new List<Sample>(Cap);
        // Arrival times removed by a cap or age drop. A playback window that
        // crosses one of these times is incomplete and must not be interpolated.
        readonly List<double> droppedAt = new List<double>();

        public int Count => samples.Count;

        public void Push(Vector2 pos, double arrivedAt)
        {
            samples.Add(new Sample { At = arrivedAt, Pos = pos });
            Trim(arrivedAt);
        }

        const int MaxDroppedAt = 32;

        void DropAt(int index)
        {
            double at = samples[index].At;
            samples.RemoveAt(index);
            for (int i = 0; i < droppedAt.Count; i++)
            {
                if (Math.Abs(droppedAt[i] - at) <= 0.0000001) return;
            }
            if (droppedAt.Count >= MaxDroppedAt && samples.Count > 0)
            {
                double oldest = samples[0].At;
                double newest = samples[samples.Count - 1].At;
                for (int i = 0; i < droppedAt.Count; i++)
                {
                    if (droppedAt[i] + 0.0000001 < oldest || droppedAt[i] - 0.0000001 > newest)
                    {
                        droppedAt.RemoveAt(i);
                        break;
                    }
                }
            }
            droppedAt.Add(at);
        }

        // Over the cap, drop the sample farthest from the playback time.
        // A distance tie drops the older sample so the samples nearest playback stay.
        // The same arrival time drops the earlier sample, so a same-time burst
        // keeps the latest authority instead of the first packets.
        int FarthestFrom(double playAt)
        {
            int drop = 0;
            double worst = Math.Abs(samples[0].At - playAt);
            for (int i = 1; i < samples.Count; i++)
            {
                double distance = Math.Abs(samples[i].At - playAt);
                bool farther = distance > worst + 0.0000001;
                bool tied = Math.Abs(distance - worst) <= 0.0000001;
                bool older = tied && samples[i].At < samples[drop].At - 0.0000001;
                bool sameTimeEarlier = tied
                    && Math.Abs(samples[i].At - samples[drop].At) <= 0.0000001
                    && i < drop;
                if (farther || older || sameTimeEarlier)
                {
                    worst = distance;
                    drop = i;
                }
            }
            return drop;
        }

        bool DroppedBetween(double fromAt, double toAt)
        {
            for (int i = 0; i < droppedAt.Count; i++)
            {
                if (droppedAt[i] > fromAt + 0.0000001 && droppedAt[i] < toAt - 0.0000001) return true;
            }
            return false;
        }

        Vector2 NearestSample(double playAt)
        {
            int best = 0;
            double bestDistance = Math.Abs(samples[0].At - playAt);
            for (int i = 1; i < samples.Count; i++)
            {
                double distance = Math.Abs(samples[i].At - playAt);
                if (distance + 0.0000001 < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }
            return samples[best].Pos;
        }

        void ForgetPassedDrops(double playAt)
        {
            if (samples.Count == 0) return;
            double oldest = samples[0].At;
            for (int i = droppedAt.Count - 1; i >= 0; i--)
            {
                if (droppedAt[i] + 0.0000001 < oldest && droppedAt[i] + 0.0000001 < playAt)
                    droppedAt.RemoveAt(i);
            }
        }

        public void Trim(double now)
        {
            double playAt = now - DelaySeconds;
            while (samples.Count > Cap) DropAt(FarthestFrom(playAt));
            while (samples.Count >= 2 && samples[1].At <= playAt) samples.RemoveAt(0);
            while (samples.Count > 1 && now - samples[0].At > MaxAgeSeconds) DropAt(0);
            ForgetPassedDrops(playAt);
        }

        public bool TryPresent(double now, out Vector2 pos)
        {
            Trim(now);
            if (samples.Count == 0)
            {
                pos = default;
                return false;
            }
            double playAt = now - DelaySeconds;
            int last = samples.Count - 1;
            // A drop left a hole around the playback time. Hold a sample that
            // is still in the buffer instead of interpolating that broken window.
            if (last >= 1 && playAt > samples[0].At && playAt < samples[last].At)
            {
                for (int i = 1; i < samples.Count; i++)
                {
                    if (samples[i].At < playAt) continue;
                    if (DroppedBetween(samples[i - 1].At, samples[i].At))
                    {
                        pos = NearestSample(playAt);
                        return true;
                    }
                    break;
                }
            }
            else if (playAt >= samples[last].At && DroppedBetween(samples[last].At, playAt + 0.0000001))
            {
                pos = NearestSample(playAt);
                return true;
            }
            if (playAt <= samples[0].At)
            {
                pos = samples[0].Pos;
                return true;
            }
            if (playAt >= samples[last].At)
            {
                pos = samples[last].Pos;
                return true;
            }
            for (int i = 1; i < samples.Count; i++)
            {
                if (samples[i].At < playAt) continue;
                Sample from = samples[i - 1];
                Sample to = samples[i];
                double span = to.At - from.At;
                float u = span <= 0.000001 ? 1f : (float)((playAt - from.At) / span);
                pos = Vector2.Lerp(from.Pos, to.Pos, u);
                return true;
            }
            pos = samples[last].Pos;
            return true;
        }
    }

    private readonly Queue<Vector2> townRoute = new Queue<Vector2>();
    private float routeProgressUntil;
    private float routeDistance;
    private const float SnapshotTimeoutSeconds = 2.5f;
    private const float CameraOrthoSize = 4.21875f; // Exact 2x pixel scale at 1080p with PPU=64
    private const float CameraSnapPpu = 128f;       // Half-texel snap keeps 2:1 isometric edges crisp
    private const float InteractCooldownSeconds = 0.55f;
    private const float InteractAckTimeoutSeconds = 0.85f;
    private const float SnowballActionCooldownSeconds = 0.65f;
    private const float InteractionTargetHighlightSeconds = 3.5f;

    // #11 LIGHTING_WEATHER_SPEC_11.json Global Light 2D
    private static readonly Color GlobalNightLightColor = new Color(169f / 255f, 191f / 255f, 224f / 255f, 1f); // #A9BFE0
    private const float GlobalNightLightIntensity = 0.72f;

    private static readonly Color StreetLampLightColor = new Color(255f / 255f, 198f / 255f, 102f / 255f, 1f);  // #FFC666
    private static readonly Color BrazierLightColor = new Color(255f / 255f, 158f / 255f, 66f / 255f, 1f);      // #FF9E42
    private static readonly Color CentralTreeLightColor = new Color(255f / 255f, 210f / 255f, 128f / 255f, 1f); // #FFD280
    private static readonly Color CabinWindowLightColor = new Color(255f / 255f, 184f / 255f, 77f / 255f, 1f);  // #FFB84D

    private readonly IController controller = new KeyboardController();
    private readonly Dictionary<string, ActorView> actors = new Dictionary<string, ActorView>();
    private readonly List<GameObject> worldProps = new List<GameObject>();
    private readonly List<PixeliveOcclusionFade> occlusionFaders = new List<PixeliveOcclusionFade>();
    private readonly List<PixeliveNicknameInput> nicknameInputsScratch = new List<PixeliveNicknameInput>(8);
    private readonly HashSet<string> aliveActorIdsScratch = new HashSet<string>();
    private readonly List<string> staleActorIdsScratch = new List<string>(8);

    private PixelivePlazaConfig plazaConfig;
    private PixeliveEntryStateMachine stateMachine;
    private PixeliveArtCatalog artCatalog;
    private IPixeliveRoleVisualProvider visualProvider;
    private PixeliveTailorComposer tailorComposer;
    private PixeliveTownQueue townQueue;
    private PixeliveAtlasLibrary atlasLibrary;
    private PixeliveUiController ui;
    private PixeliveAudioManager audioManager;
    private PixeliveSnowfallVfx snowfallVfx;

    private Room<NoState> room;
    private int connectionSeq;
    private float noSnapshotSeconds;
    private bool hasReceivedSnapshot;
    private int lastAppliedStateVersion = -1;
    private string pendingDisconnectReason;
    private WorldSnapshot latestSnapshot;
    private string lastObservedPhase = PixelivePhases.Plaza;
    private bool lastObservedSelfReady;

    // Landmark interaction & anti-double-click state
    private PixeliveLandmarkConfig activeNearestLandmark;
    private string openLandmarkCardId;
    private bool interactPending;
    private string pendingInteractLandmarkId;
    private float interactPendingUntil;
    private float interactCooldownUntil;
    private bool wasInInteractCooldown;
    private int blessingCounter;
    private string interactionHighlightPlayerId;
    private float interactionHighlightUntil;

    // Reserved combat action cooldown (feature-gated off by default)
    private float nextSnowballActionAt;

    private Camera cam;
    private Vector3 camSmoothPos = new Vector3(0f, 0f, -10f);
    private Sprite blockSprite;
    private Sprite markerTriangleSprite;
    private Sprite diamondTileSprite;
    private readonly List<UnityEngine.Object> runtimeDisposableAssets = new List<UnityEngine.Object>();
    private readonly List<UnityEngine.Object> rebuildDisposableAssets = new List<UnityEngine.Object>();
    private Grid isoGrid;
    private Tilemap groundTilemap;
    private Tilemap readyZoneTilemap;
    private GameObject groundUnderfillGo;

    private float nextSend;
    private float nextLog;
    private Vector2Int previousMove;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "SampleScene")
            new GameObject("Pixelive").AddComponent<PixeliveWorld>();
    }

    static Sprite MakeDiamondSprite(int w = 64, int h = 32)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float d = Mathf.Abs(x + 0.5f - w * 0.5f) + 2f * Mathf.Abs(y + 0.5f - h * 0.5f);
            Color c = d > 32f ? Color.clear : (d > 30f ? new Color32(180, 200, 215, 255) : Color.white);
            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect);
    }

    static Sprite MakeActorPlaceholderSprite()
    {
        const int w = 16, h = 32;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            bool border = x == 0 || x == w - 1 || y == 0 || y == h - 1;
            bool eyes = (x == 5 || x == 10) && y >= 21 && y <= 24;
            tex.SetPixel(x, y, border || eyes ? Color.black : Color.white);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 64f, 0, SpriteMeshType.FullRect);
    }

    static Sprite MakeMarkerTriangleSprite()
    {
        const int w = 16, h = 14;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float half = (y / (float)(h - 1)) * (w * 0.45f);
            bool inside = Mathf.Abs(x + 0.5f - w * 0.5f) <= half;
            bool edge = inside && (y == h - 1 || Mathf.Abs(x + 0.5f - w * 0.5f) >= half - 1.2f);
            Color c = !inside ? Color.clear : (edge ? (Color)PixeliveUiController.NightBlue : (Color)PixeliveUiController.Gold);
            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 64f, 0, SpriteMeshType.FullRect);
    }

    private void Start()
    {
        Application.runInBackground = true;
#if !UNITY_WEBGL
        Application.targetFrameRate = 60;
#endif

        plazaConfig = PixelivePlazaConfig.CreateP02Candidate();
        stateMachine = new PixeliveEntryStateMachine();
        stateMachine.SetInitialNickname(string.Empty);

        diamondTileSprite = MakeDiamondSprite();
        blockSprite = MakeActorPlaceholderSprite();
        markerTriangleSprite = MakeMarkerTriangleSprite();
        TrackRuntimeSprite(diamondTileSprite);
        TrackRuntimeSprite(blockSprite);
        TrackRuntimeSprite(markerTriangleSprite);
        artCatalog = Resources.Load<PixeliveArtCatalog>("PixeliveArtCatalog");
        visualProvider = new PixelivePlaceholderVisualProvider(blockSprite, artCatalog);
        tailorComposer = new PixeliveTailorComposer();
        townQueue = new PixeliveTownQueue(tailorComposer);
        atlasLibrary = PixeliveAtlasLibrary.Load();

        cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = CameraOrthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = PixeliveUiController.NightBlue;
            camSmoothPos = cam.transform.position;
        }

        ConfigureGlobalNightLighting();
        BuildPlazaWorld();

        // Three-layer snowfall VFX on WeatherVFX layer (<= 91 active particles)
        var snowGo = new GameObject("PixeliveSnowfallVFX");
        snowfallVfx = snowGo.AddComponent<PixeliveSnowfallVfx>();
        snowfallVfx.Initialize(cam, artCatalog);

        // Multi-channel audio manager (#14)
        var audioGo = new GameObject("PixeliveAudio");
        audioManager = audioGo.AddComponent<PixeliveAudioManager>();
        audioManager.ApplyAppState(stateMachine.State);

        ui = new PixeliveUiController(gameObject, stateMachine);
        ui.OnJoinRequested += HandleJoinRequested;
        ui.OnLeaveRequested += HandleLeaveRequested;
        ui.OnTownClick += HandleTownClick;
        ui.OnNameClick += AddressPlayer;
        ui.OnAgentTalk += (address, text) => {
            if (room != null) SafeSend(room, "agentTalk", new Dictionary<string, object> { ["to"] = "", ["address"] = address, ["text"] = text });
        };
        ui.OnSnow += cmd => { if (room != null) SafeSend(room, "snow", cmd); };
        ui.OnRetryRequested += HandleRetryRequested;
        ui.OnLandmarkInteractRequested += HandleLandmarkInteractRequested;
        ui.OnUserGestureDetected += HandleUserGesture;
        ui.OnUiClickFeedback += HandleUiClickFeedback;
        ui.OnMuteToggleRequested += HandleMuteToggleRequested;

        audioManager.MuteChanged += ui.SetMutedVisual;
        stateMachine.StateChanged += HandleAppStateChangedForAudio;
    }

    private void HandleUserGesture()
    {
        audioManager?.NotifyUserGesture();
    }

    private void HandleUiClickFeedback()
    {
        audioManager?.PlayUiClick();
    }

    private void HandleMuteToggleRequested()
    {
        if (audioManager == null) return;
        bool wasMuted = audioManager.IsMuted;
        audioManager.ToggleMute();
        if (wasMuted && !audioManager.IsMuted)
        {
            audioManager.PlayUiClick();
        }
    }

    private void HandleAppStateChangedForAudio(PixeliveAppState prev, PixeliveAppState next)
    {
        audioManager?.ApplyAppState(next);
    }

    private void ConfigureGlobalNightLighting()
    {
        var allLights = UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int[] allLayerIds = GetAllSortingLayerIds();
        for (int i = 0; i < allLights.Length; i++)
        {
            var light = allLights[i];
            if (light == null || light.lightType != Light2D.LightType.Global) continue;
            light.color = GlobalNightLightColor;
            light.intensity = GlobalNightLightIntensity;
            if (allLayerIds.Length > 0)
            {
                light.targetSortingLayers = allLayerIds;
            }
        }
    }

    private static int[] GetAllSortingLayerIds()
    {
        var layers = SortingLayer.layers;
        if (layers == null || layers.Length == 0) return Array.Empty<int>();
        var ids = new int[layers.Length];
        for (int i = 0; i < layers.Length; i++) ids[i] = layers[i].id;
        return ids;
    }

    private static int[] GetWorldLightingLayerIds()
    {
        var ids = new List<int>(4);
        string[] targetNames =
        {
            "Default",
            PixeliveSorting.LayerGround,
            PixeliveSorting.LayerGroundDecal,
            PixeliveSorting.LayerWorldDynamic,
            PixeliveSorting.LayerOverhead,
        };
        for (int i = 0; i < targetNames.Length; i++)
        {
            int id = SortingLayer.NameToID(targetNames[i]);
            if (id != 0 || targetNames[i] == "Default")
                ids.Add(id);
        }
        return ids.ToArray();
    }

    private void BuildPlazaWorld()
    {
        if (isoGrid == null)
        {
            isoGrid = new GameObject("Isometric").AddComponent<Grid>();
            isoGrid.cellLayout = GridLayout.CellLayout.Isometric;
            isoGrid.cellSize = new Vector3(1f, 0.5f, 1f);

            var groundGo = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer));
            groundGo.transform.SetParent(isoGrid.transform, false);
            groundTilemap = groundGo.GetComponent<Tilemap>();
            groundTilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0f);
            PixeliveSorting.ApplyBand(groundGo.GetComponent<TilemapRenderer>(), PixeliveSorting.LayerGround, PixeliveSorting.GroundOrder);

            var decalGo = new GameObject("ReadyZoneDecal", typeof(Tilemap), typeof(TilemapRenderer));
            decalGo.transform.SetParent(isoGrid.transform, false);
            readyZoneTilemap = decalGo.GetComponent<Tilemap>();
            readyZoneTilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0f);
            PixeliveSorting.ApplyBand(decalGo.GetComponent<TilemapRenderer>(), PixeliveSorting.LayerGroundDecal, PixeliveSorting.GroundDecalOrder);
        }

        RebuildGroundAndGreybox();
    }

    private void RebuildGroundAndGreybox()
    {
        groundTilemap.ClearAllTiles();
        readyZoneTilemap.ClearAllTiles();
        for (int i = 0; i < worldProps.Count; i++)
        {
            if (worldProps[i] != null) Destroy(worldProps[i]);
        }
        worldProps.Clear();
        occlusionFaders.Clear();
        DisposeRebuildAssets();

        var snowA = ScriptableObject.CreateInstance<Tile>();
        snowA.sprite = artCatalog != null && artCatalog.TileSnowFlat != null ? artCatalog.TileSnowFlat : diamondTileSprite;
        snowA.color = Color.white;
        rebuildDisposableAssets.Add(snowA);

        var snowB = ScriptableObject.CreateInstance<Tile>();
        snowB.sprite = artCatalog != null && artCatalog.TileSnowFlat != null ? artCatalog.TileSnowFlat : diamondTileSprite;
        snowB.color = artCatalog != null && artCatalog.TileSnowFlat != null ? new Color32(248, 250, 254, 255) : new Color32(130, 166, 188, 255);
        rebuildDisposableAssets.Add(snowB);

        RebuildGroundUnderfill();

        var cobbleTile = ScriptableObject.CreateInstance<Tile>();
        cobbleTile.sprite = artCatalog != null && artCatalog.TileSnowCobble != null ? artCatalog.TileSnowCobble : diamondTileSprite;
        cobbleTile.color = artCatalog != null && artCatalog.TileSnowCobble != null ? Color.white : new Color32(168, 176, 188, 255);
        rebuildDisposableAssets.Add(cobbleTile);

        var readyTile = ScriptableObject.CreateInstance<Tile>();
        readyTile.sprite = artCatalog != null && artCatalog.TileIcePatch != null ? artCatalog.TileIcePatch : diamondTileSprite;
        readyTile.color = artCatalog != null && artCatalog.TileIcePatch != null ? new Color32(165, 222, 255, 92) : new Color32(149, 224, 255, 85);
        rebuildDisposableAssets.Add(readyTile);

        int minIdx = plazaConfig.TileIndexMin;
        int maxIdx = plazaConfig.TileIndexMax;
        for (int x = minIdx; x <= maxIdx; x++)
        for (int y = minIdx; y <= maxIdx; y++)
        {
            var cell = new Vector3Int(x, y, 0);
            float cx = x + 0.5f;
            float cy = y + 0.5f;
            bool isMainPath = (Mathf.Abs(cx) <= 2f || Mathf.Abs(cy) <= 2f) && Mathf.Abs(cx) <= 13f && Mathf.Abs(cy) <= 13f;
            bool isDiagWalk = Mathf.Abs(cx - cy) <= 1.5f && cx + cy >= -23f && cx + cy <= 25f;
            if (isMainPath || isDiagWalk)
            {
                groundTilemap.SetTile(cell, cobbleTile);
            }
            else
            {
                groundTilemap.SetTile(cell, ((x + y) & 1) == 0 ? snowA : snowB);
            }

            if (plazaConfig.ReadyZone.Contains(cx, cy))
            {
                readyZoneTilemap.SetTile(cell, readyTile);
            }
        }

        bool hasOfficialArt = artCatalog != null;
        bool archPlaced = false;
        int[] worldLightLayers = GetWorldLightingLayerIds();

        // Circular obstacles (central tree trunk + north arch pillars)
        for (int i = 0; i < plazaConfig.CircleObstacles.Length; i++)
        {
            var c = plazaConfig.CircleObstacles[i];
            if (c.Id == "central_tree_trunk")
            {
                Vector3 pos = plazaConfig.Project(c.Center);
                if (hasOfficialArt && artCatalog.TreeTrunkBase != null && artCatalog.TreeCanopyFade != null)
                {
                    var trunkGo = new GameObject("CentralTree_Trunk");
                    var trunkSr = trunkGo.AddComponent<SpriteRenderer>();
                    trunkSr.sprite = artCatalog.TreeTrunkBase;
                    trunkGo.transform.position = pos;
                    PixeliveSorting.ApplyDynamic(trunkSr, pos.y, PixeliveSorting.BiasObstacle);
                    worldProps.Add(trunkGo);

                    var canopyGo = new GameObject("CentralTree_Canopy");
                    var canopySr = canopyGo.AddComponent<SpriteRenderer>();
                    canopySr.sprite = artCatalog.TreeCanopyFade;
                    canopyGo.transform.position = pos;
                    PixeliveSorting.ApplyDynamic(canopySr, pos.y, PixeliveSorting.BiasForegroundProp);
                    var fader = canopyGo.AddComponent<PixeliveOcclusionFade>();
                    fader.Configure(new[] { canopySr }, new Rect(pos.x - 0.85f, pos.y - 0.05f, 1.7f, 1.9f), pos.y, PixeliveOcclusionFade.DefaultFadedAlpha);
                    occlusionFaders.Add(fader);
                    worldProps.Add(canopyGo);
                }
                else
                {
                    PlaceFallbackObstacle(c, pos, isTree: true);
                }

                // #11 Central Christmas Tree warm point light & aura
                CreatePointLight2D("Light_CentralTree", pos + new Vector3(0f, 1.1f, 0f), CentralTreeLightColor, 1.25f, 1.0f, 3.4f, 0.55f, worldLightLayers);
                if (hasOfficialArt && artCatalog.LightHaloTree != null)
                {
                    PlaceGroundDecal("Halo_CentralTree", artCatalog.LightHaloTree, pos + new Vector3(0f, 0.9f, 0f), PixeliveSorting.LayerOverhead, PixeliveSorting.OverheadOrder + 2, 0.42f);
                }
                continue;
            }

            if ((c.Id == "arch_pillar_west" || c.Id == "arch_pillar_east") &&
                hasOfficialArt && artCatalog.ArchPillarsBase != null && artCatalog.ArchOverheadBeam != null)
            {
                if (!archPlaced)
                {
                    archPlaced = true;
                    Vector3 archPos = plazaConfig.Project(plazaConfig.ArchCenter);
                    var pillarsGo = new GameObject("NorthArch_Pillars");
                    var pillarsSr = pillarsGo.AddComponent<SpriteRenderer>();
                    pillarsSr.sprite = artCatalog.ArchPillarsBase;
                    pillarsGo.transform.position = archPos;
                    PixeliveSorting.ApplyDynamic(pillarsSr, archPos.y, PixeliveSorting.BiasObstacle);
                    worldProps.Add(pillarsGo);

                    var beamGo = new GameObject("NorthArch_Overhead");
                    var beamSr = beamGo.AddComponent<SpriteRenderer>();
                    beamSr.sprite = artCatalog.ArchOverheadBeam;
                    beamGo.transform.position = archPos;
                    PixeliveSorting.ApplyBand(beamSr, PixeliveSorting.LayerOverhead, PixeliveSorting.OverheadOrder);
                    worldProps.Add(beamGo);
                }
                continue;
            }

            PlaceFallbackObstacle(c, plazaConfig.Project(c.Center), isTree: false);
        }

        var cabins = new Dictionary<Vector2, (Sprite walls, Sprite roof)>();
        // Buildings aligned to server AABB config
        for (int i = 0; i < plazaConfig.RectObstacles.Length; i++)
        {
            var r = plazaConfig.RectObstacles[i];
            Vector3 pos = plazaConfig.Project(r.Center);
            if (r.Id == "gift_stall" && hasOfficialArt && artCatalog.MarketStall != null)
            {
                var stallGo = new GameObject("Bld_gift_stall");
                var stallSr = stallGo.AddComponent<SpriteRenderer>();
                stallSr.sprite = artCatalog.MarketStall;
                stallGo.transform.position = pos;
                PixeliveSorting.ApplyDynamic(stallSr, pos.y, PixeliveSorting.BiasObstacle);
                worldProps.Add(stallGo);
                continue;
            }

            if (hasOfficialArt && artCatalog.CabinWallsBase != null && artCatalog.CabinRoofFade != null)
            {
                Color tint = r.Id switch
                {
                    "cabin" => Color.white,
                    "post_office" => new Color32(186, 208, 240, 255),
                    "candy_house" => new Color32(250, 204, 214, 255),
                    "coffee_shop" => new Color32(218, 196, 178, 255),
                    _ => Color.white,
                };
                var front = plazaConfig.Project(r.Center - r.Size * 0.5f);
                if (!cabins.TryGetValue(r.Size, out var cabin))
                {
                    cabin = (PixeliveCabin.Project(artCatalog.CabinWallsBase, r.Size, false),
                        PixeliveCabin.Project(artCatalog.CabinRoofFade, r.Size, true));
                    cabins.Add(r.Size, cabin);
                    rebuildDisposableAssets.Add(cabin.walls.texture);
                    rebuildDisposableAssets.Add(cabin.walls);
                    rebuildDisposableAssets.Add(cabin.roof.texture);
                    rebuildDisposableAssets.Add(cabin.roof);
                }
                var wallsGo = new GameObject($"Bld_{r.Id}_Walls");
                var wallsSr = wallsGo.AddComponent<SpriteRenderer>();
                wallsSr.sprite = cabin.walls;
                wallsSr.color = tint;
                wallsGo.transform.position = front;
                PixeliveSorting.ApplyDynamic(wallsSr, pos.y, PixeliveSorting.BiasObstacle);
                worldProps.Add(wallsGo);

                var roofGo = new GameObject($"Bld_{r.Id}_Roof");
                var roofSr = roofGo.AddComponent<SpriteRenderer>();
                roofSr.sprite = cabin.roof;
                roofSr.color = tint;
                roofGo.transform.position = front;
                PixeliveSorting.ApplyDynamic(roofSr, pos.y, PixeliveSorting.BiasForegroundProp);
                if (r.SupportsOcclusionFade)
                {
                    var fader = roofGo.AddComponent<PixeliveOcclusionFade>();
                    float halfWidth = (r.Size.x + r.Size.y) * 0.25f;
                    fader.Configure(new[] { wallsSr, roofSr },
                        new Rect(pos.x - halfWidth - 0.3f, pos.y, 2 * halfWidth + 0.6f, 3.8f),
                        pos.y, PixeliveOcclusionFade.DefaultFadedAlpha);
                    occlusionFaders.Add(fader);
                }
                worldProps.Add(roofGo);

                // #11 Cabin warm window light & spill decal
                Vector3 spillPos = front + new Vector3(r.Size.x * 0.21f, r.Size.x * 0.105f - 0.18f, 0f);
                CreatePointLight2D($"Light_Window_{r.Id}", spillPos + new Vector3(0f, 0.55f, 0f), CabinWindowLightColor, 0.85f, 0.35f, 1.6f, 0.55f, worldLightLayers);
                if (artCatalog.DecalWindowSpill != null)
                {
                    PlaceGroundDecal($"Decal_WindowSpill_{r.Id}", artCatalog.DecalWindowSpill, spillPos, PixeliveSorting.LayerGroundDecal, PixeliveSorting.GroundDecalOrder + 2, 0.85f);
                }
            }
            else
            {
                var go = new GameObject($"Bld_{r.Id}");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = blockSprite;
                sr.color = r.Id switch
                {
                    "cabin" => new Color32(120, 82, 62, 255),
                    "gift_stall" => new Color32(158, 66, 66, 255),
                    "post_office" => new Color32(66, 94, 134, 255),
                    "candy_house" => new Color32(182, 108, 124, 255),
                    "coffee_shop" => new Color32(104, 76, 64, 255),
                    _ => new Color32(82, 102, 118, 255),
                };
                float visualWidth = (r.Size.x + r.Size.y) * 1.4f;
                float visualHeight = Mathf.Max(2.2f, r.Size.y * 0.9f);
                go.transform.position = pos;
                go.transform.localScale = new Vector3(visualWidth, visualHeight, 1f);
                PixeliveSorting.ApplyDynamic(sr, pos.y, PixeliveSorting.BiasObstacle);
                worldProps.Add(go);
                if (r.SupportsOcclusionFade)
                {
                    var fader = go.AddComponent<PixeliveOcclusionFade>();
                    fader.Configure(new[] { sr }, new Rect(pos.x - visualWidth * 0.16f, pos.y, visualWidth * 0.32f, 2.0f), pos.y, PixeliveOcclusionFade.DefaultFadedAlpha);
                    occlusionFaders.Add(fader);
                }
            }
        }

        // Decorative props, lamps, #11 braziers & festive string lights (clear of all 8 spawn seats, around-tree lanes, and ready zone)
        if (hasOfficialArt)
        {
            PlaceDecorProp("Prop_Gifts_W", artCatalog.PropGifts, new Vector2(-1.8f, -1.6f));
            PlaceDecorProp("Prop_Gifts_E", artCatalog.PropGifts, new Vector2(1.8f, -1.6f));
            PlaceDecorProp("Prop_Snowman", artCatalog.PropSnowman, new Vector2(-5.5f, -5.5f));
            PlaceStreetLampWithWarmLight("Prop_Lamp_SW", new Vector2(-8.0f, -6.5f), worldLightLayers);
            PlaceStreetLampWithWarmLight("Prop_Lamp_NW", new Vector2(6.5f, 12.5f), worldLightLayers);
            PlaceStreetLampWithWarmLight("Prop_Lamp_NE", new Vector2(12.5f, 6.5f), worldLightLayers);
            PlaceDecorProp("Prop_Bench_SE", artCatalog.PropBenchSe, new Vector2(4.5f, -4.5f));
            PlaceDecorProp("Prop_Bench_SW", artCatalog.PropBenchSw, new Vector2(-4.5f, 4.5f));
            PlaceDecorProp("Prop_Notice", artCatalog.PropNoticeBoard, new Vector2(-6.5f, -9.0f));
            PlaceDecorProp("Prop_Mailbox", artCatalog.PropMailbox, new Vector2(-0.5f, 7.2f));
            PlaceDecorProp("Prop_WoodStack", artCatalog.PropWoodStack, new Vector2(-12.8f, -0.5f));
            PlaceDecorProp("Prop_CandyCane", artCatalog.PropCandyCanePost, new Vector2(7.5f, -2.5f));
            PlaceDecorProp("Prop_SnowballPile", artCatalog.PropSnowballPile, new Vector2(5.5f, 5.5f));
            PlaceDecorProp("Prop_TargetFlag", artCatalog.PropTargetFlag, new Vector2(14.0f, 13.5f));
            PlaceDecorProp("Prop_Wreath", artCatalog.PropWreath, new Vector2(0f, -2.0f));

            // #11 Warm flickering braziers clear of all 8 spawn seats and ready zone
            PlaceBrazierWithFlicker("Prop_Brazier_SW", new Vector2(-5.5f, -7.0f), worldLightLayers);
            PlaceBrazierWithFlicker("Prop_Brazier_SE", new Vector2(5.8f, -5.2f), worldLightLayers);

            // #11 Overhead bunting & festive string lights
            if (artCatalog.PropBuntingOverhead != null)
            {
                Vector3 buntingPos = plazaConfig.Project(plazaConfig.ArchCenter) + new Vector3(0f, 1.15f, 0f);
                var buntingGo = new GameObject("Overhead_Bunting");
                var buntingSr = buntingGo.AddComponent<SpriteRenderer>();
                buntingSr.sprite = artCatalog.PropBuntingOverhead;
                buntingGo.transform.position = buntingPos;
                PixeliveSorting.ApplyBand(buntingSr, PixeliveSorting.LayerOverhead, PixeliveSorting.OverheadOrder + 1);
                worldProps.Add(buntingGo);
            }

            if (artCatalog.PropStringLightsFrames != null && artCatalog.PropStringLightsFrames.Length > 0)
            {
                Vector3 archStringPos = plazaConfig.Project(plazaConfig.ArchCenter) + new Vector3(0f, 1.35f, 0f);
                var strGo = new GameObject("Overhead_StringLights_Arch");
                var strSr = strGo.AddComponent<SpriteRenderer>();
                strGo.transform.position = archStringPos;
                PixeliveSorting.ApplyBand(strSr, PixeliveSorting.LayerOverhead, PixeliveSorting.OverheadOrder + 3);
                strGo.AddComponent<PixeliveLoopingSpriteAnimator>().Initialize(strSr, artCatalog.PropStringLightsFrames, 1.6f);
                worldProps.Add(strGo);
            }
            if (artCatalog.PropStringLightsIsoNe != null)
            {
                PlaceOverheadSprite("Overhead_StringLights_NE", artCatalog.PropStringLightsIsoNe, new Vector2(7.0f, 11.0f), 1.0f);
            }
            if (artCatalog.PropStringLightsIsoNw != null)
            {
                PlaceOverheadSprite("Overhead_StringLights_NW", artCatalog.PropStringLightsIsoNw, new Vector2(11.0f, 7.0f), 1.0f);
            }
        }
    }

    private void PlaceStreetLampWithWarmLight(string objName, Vector2 logicalPos, int[] lightLayers)
    {
        PlaceDecorProp(objName, artCatalog.PropStreetLamp, logicalPos);
        Vector3 worldPos = plazaConfig.Project(logicalPos);
        CreatePointLight2D($"Light_{objName}", worldPos + new Vector3(0f, 0.85f, 0f), StreetLampLightColor, 1.15f, 0.6f, 2.4f, 0.55f, lightLayers);
        if (artCatalog.DecalLampPoolWarm != null)
        {
            PlaceGroundDecal($"Decal_{objName}", artCatalog.DecalLampPoolWarm, worldPos, PixeliveSorting.LayerGroundDecal, PixeliveSorting.GroundDecalOrder + 3, 0.90f);
        }
        if (artCatalog.LightHaloAmber != null)
        {
            PlaceGroundDecal($"Halo_{objName}", artCatalog.LightHaloAmber, worldPos + new Vector3(0f, 0.85f, 0f), PixeliveSorting.LayerOverhead, PixeliveSorting.OverheadOrder + 2, 0.45f);
        }
    }

    private void PlaceBrazierWithFlicker(string objName, Vector2 logicalPos, int[] lightLayers)
    {
        Vector3 pos = plazaConfig.Project(logicalPos);
        if (artCatalog.PropBrazierFrames != null && artCatalog.PropBrazierFrames.Length > 0)
        {
            var go = new GameObject(objName);
            var sr = go.AddComponent<SpriteRenderer>();
            go.transform.position = pos;
            PixeliveSorting.ApplyDynamic(sr, pos.y, PixeliveSorting.BiasObstacle);
            go.AddComponent<PixeliveLoopingSpriteAnimator>().Initialize(sr, artCatalog.PropBrazierFrames, 6f);
            worldProps.Add(go);
        }

        var light = CreatePointLight2D($"Light_{objName}", pos + new Vector3(0f, 0.45f, 0f), BrazierLightColor, 1.0f, 0.4f, 1.9f, 0.55f, lightLayers);
        if (light != null)
        {
            light.gameObject.AddComponent<PixeliveLightFlicker>().Configure(light, 1.0f, 0.92f, 1.08f, 6f);
        }
        if (artCatalog.DecalLampPoolWarm != null)
        {
            PlaceGroundDecal($"Decal_{objName}", artCatalog.DecalLampPoolWarm, pos, PixeliveSorting.LayerGroundDecal, PixeliveSorting.GroundDecalOrder + 3, 0.72f);
        }
    }

    private Light2D CreatePointLight2D(
        string objName,
        Vector3 worldPos,
        Color color,
        float intensity,
        float innerRadius,
        float outerRadius,
        float falloff,
        int[] targetLayers)
    {
        var go = new GameObject(objName);
        go.transform.position = worldPos;
        var light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.pointLightInnerRadius = innerRadius;
        light.pointLightOuterRadius = outerRadius;
        light.falloffIntensity = falloff;
        if (targetLayers != null && targetLayers.Length > 0)
        {
            light.targetSortingLayers = targetLayers;
        }
        worldProps.Add(go);
        return light;
    }

    private void PlaceGroundDecal(string objName, Sprite sprite, Vector3 worldPos, string sortingLayer, int order, float alpha)
    {
        if (sprite == null) return;
        var go = new GameObject(objName);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(1f, 1f, 1f, alpha);
        go.transform.position = worldPos;
        PixeliveSorting.ApplyBand(sr, sortingLayer, order);
        worldProps.Add(go);
    }

    private void PlaceOverheadSprite(string objName, Sprite sprite, Vector2 logicalPos, float yOffset)
    {
        if (sprite == null) return;
        Vector3 pos = plazaConfig.Project(logicalPos) + new Vector3(0f, yOffset, 0f);
        var go = new GameObject(objName);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        go.transform.position = pos;
        PixeliveSorting.ApplyBand(sr, PixeliveSorting.LayerOverhead, PixeliveSorting.OverheadOrder + 2);
        worldProps.Add(go);
    }

    private void PlaceFallbackObstacle(PixeliveCircleObstacle c, Vector3 pos, bool isTree)
    {
        var go = new GameObject($"Obs_{c.Id}");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = blockSprite;
        sr.color = isTree ? new Color32(36, 98, 72, 255) : new Color32(180, 168, 146, 255);
        go.transform.position = pos;
        go.transform.localScale = isTree
            ? new Vector3(c.Radius * 3.2f, c.Radius * 4.0f, 1f)
            : new Vector3(c.Radius * 3.0f, 2.8f, 1f);
        PixeliveSorting.ApplyDynamic(sr, pos.y, PixeliveSorting.BiasObstacle);
        worldProps.Add(go);
    }

    private void PlaceDecorProp(string objName, Sprite sprite, Vector2 logicalPos)
    {
        if (sprite == null) return;
        Vector3 pos = plazaConfig.Project(logicalPos);
        var go = new GameObject(objName);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        go.transform.position = pos;
        PixeliveSorting.ApplyDynamic(sr, pos.y, PixeliveSorting.BiasObstacle);
        worldProps.Add(go);
    }

    private void RebuildGroundUnderfill()
    {
        if (groundUnderfillGo != null) Destroy(groundUnderfillGo);
        float inset = 0.04f;
        float h = plazaConfig.OuterBounds - inset;
        Vector3 v0 = plazaConfig.Project(-h, -h);
        Vector3 v1 = plazaConfig.Project(h, -h);
        Vector3 v2 = plazaConfig.Project(h, h);
        Vector3 v3 = plazaConfig.Project(-h, h);

        groundUnderfillGo = new GameObject("GroundUnderfill", typeof(MeshFilter), typeof(MeshRenderer));
        groundUnderfillGo.transform.SetParent(isoGrid.transform, false);

        // M5: Use 1x1 sRGB Texture2D matching tile_snow_flat.png edge RGB (219,231,245) + white vertex color
        // so Linear and Gamma color spaces sample identically without washed-out bright seams.
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false, linear: false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        tex.SetPixel(0, 0, new Color32(219, 231, 245, 255));
        tex.Apply();
        rebuildDisposableAssets.Add(tex);

        var mesh = new Mesh
        {
            name = "GroundUnderfillMesh",
            vertices = new[] { v0, v1, v2, v3 },
            uv = new[] { new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f) },
            triangles = new[] { 0, 2, 1, 0, 3, 2 },
            colors32 = new[]
            {
                new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255),
            },
        };
        mesh.RecalculateBounds();
        rebuildDisposableAssets.Add(mesh);
        groundUnderfillGo.GetComponent<MeshFilter>().sharedMesh = mesh;

        var mr = groundUnderfillGo.GetComponent<MeshRenderer>();
        var shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            var mat = new Material(shader) { mainTexture = tex };
            rebuildDisposableAssets.Add(mat);
            mr.sharedMaterial = mat;
        }
        else
        {
            Debug.LogWarning("[Pixelive P02] Shader 'Sprites/Default' not found; GroundUnderfill rendered without custom material.");
        }
        PixeliveSorting.ApplyBand(mr, PixeliveSorting.LayerGround, PixeliveSorting.GroundOrder - 1);
    }

    private void TrackRuntimeSprite(Sprite sp)
    {
        if (sp == null) return;
        if (sp.texture != null) runtimeDisposableAssets.Add(sp.texture);
        runtimeDisposableAssets.Add(sp);
    }

    private void DisposeRebuildAssets()
    {
        for (int i = 0; i < rebuildDisposableAssets.Count; i++)
        {
            if (rebuildDisposableAssets[i] != null) Destroy(rebuildDisposableAssets[i]);
        }
        rebuildDisposableAssets.Clear();
    }

    private void DisposeRuntimeAssets()
    {
        DisposeRebuildAssets();
        for (int i = 0; i < runtimeDisposableAssets.Count; i++)
        {
            if (runtimeDisposableAssets[i] != null) Destroy(runtimeDisposableAssets[i]);
        }
        runtimeDisposableAssets.Clear();
    }

    private async void SafeLeave(Room<NoState> targetRoom)
    {
        if (targetRoom == null) return;
        try
        {
            await targetRoom.Leave();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"SafeLeave ignored error: {e.Message}");
        }
    }

    private async void HandleJoinRequested(string nickname, string roleId)
    {
        if (!stateMachine.BeginConnecting()) return;
        int seq = ++connectionSeq;
        pendingDisconnectReason = null;
        hasReceivedSnapshot = false;
        noSnapshotSeconds = 0f;
        lastAppliedStateVersion = -1;
        lastObservedPhase = PixelivePhases.Plaza;
        lastObservedSelfReady = false;
        ui?.SnowState("{}");
        townRoute.Clear();
        ui?.ResetChat();
        ResetLandmarkState();
        ui.SetBusy(true);
        SendStopMoveIfConnected();

        if (room != null)
        {
            var stale = room;
            room = null;
            // Drop the previous room's presentation queue before the next snapshot.
            ClearActors();
            SafeLeave(stale);
        }

        try
        {
            var options = PixeliveProtocol.BuildJoinOptions(nickname, roleId, PixeliveActorKinds.Human, stateMachine.CompactAppearance);
            var joined = await new Colyseus.Client(PixeliveProtocol.DefaultEndpoint)
                .JoinOrCreate(PixeliveProtocol.RoomName, options);

            // H1: disable Colyseus SDK built-in auto-reconnection so it never races with our state machine.
            if (joined.Reconnection != null)
            {
                joined.Reconnection.Enabled = false;
            }

            if (!this || seq != connectionSeq)
            {
                SafeLeave(joined);
                return;
            }

            room = joined;
            latestSnapshot = null;
            noSnapshotSeconds = 0f;
            hasReceivedSnapshot = false;
            lastAppliedStateVersion = -1;

            joined.OnLeave += code =>
            {
                if (this && seq == connectionSeq && room == joined)
                {
                    pendingDisconnectReason = $"连接已断开（代码 {code}）";
                }
            };
            joined.OnDrop += code =>
            {
                if (this && seq == connectionSeq && room == joined)
                {
                    pendingDisconnectReason = $"连接已中断（网络断开 {code}）";
                }
            };
            joined.OnError += (code, msg) =>
            {
                if (this && seq == connectionSeq && room == joined)
                {
                    pendingDisconnectReason = string.IsNullOrEmpty(msg)
                        ? $"连接异常（代码 {code}）"
                        : $"连接异常：{msg}";
                }
            };
            joined.OnMessage<string>(PixeliveProtocol.MsgWorld, json =>
            {
                if (this && seq == connectionSeq && room == joined)
                {
                    HandleWorldSnapshot(json);
                }
            });
            joined.OnMessage<string>("agentTalk", json =>
            {
                if (this && seq == connectionSeq && room == joined && !PixeliveBattleClient.IsBattleActive)
                    ui.ReceiveAgentTalk(json, joined.SessionId);
            });
            joined.OnMessage<string>("snow", json =>
            {
                if (this && seq == connectionSeq && room == joined) ui.SnowState(json);
            });
            joined.OnMessage<string>("portalSeat", json =>
            {
                if (!this || seq != connectionSeq || room != joined) return;
                SafeSend(joined, PixeliveProtocol.MsgMove, "0,0");
                previousMove = Vector2Int.zero;
                PixeliveBattleClient.EnterPortal(json, message =>
                {
                    if (this && room == joined) ui.ShowToast(message, PixeliveUiController.WarnTint, 4f);
                });
            });
            joined.OnMessage<object>(PixeliveProtocol.MsgReadyNotice, payload =>
            {
                if (this && seq == connectionSeq && room == joined)
                {
                    HandleReadyNotice(payload);
                }
            });
            joined.OnMessage<object>(PixeliveProtocol.MsgLandmarkInteract, payload =>
            {
                if (this && seq == connectionSeq && room == joined)
                {
                    HandleLandmarkInteractMessage(payload);
                }
            });
            joined.OnMessage<object>(PixeliveProtocol.MsgActionAck, payload =>
            {
                if (this && seq == connectionSeq && room == joined)
                {
                    HandleActionAckMessage(payload);
                }
            });

            stateMachine.MarkConnected();
            ui.ApplyReadyHud(PixeliveReadyStateEvaluator.Evaluate(null, joined.SessionId, joined.RoomId, stateMachine.IsBusy));
            Debug.Log($"Joined {joined.RoomId} self={joined.SessionId} role={roleId}");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            if (this && seq == connectionSeq)
            {
                CleanupRoom("连接失败，请确认本地服务端已启动。", goToDisconnected: true);
            }
        }
    }

    private void HandleRetryRequested()
    {
        HandleJoinRequested(stateMachine.Nickname, stateMachine.SelectedRoleId);
    }

    private void HandleLeaveRequested()
    {
        if (room == null || stateMachine.IsBusy) return;
        // H1: synchronously clear local room/actors/UI and fire SafeLeave without awaiting SDK Leave
        // so WebGL (no thread-pool timers for Task.Delay(5000)) can never lock IsBusy forever.
        SendStopMoveIfConnected();
        CleanupRoom(string.Empty, goToDisconnected: false);
    }

    private void HandleReadyToggleRequested(bool targetReady)
    {
        if (room == null || stateMachine.IsBusy || !hasReceivedSnapshot) return;
        SafeSend(room, PixeliveProtocol.MsgSetReady, PixeliveProtocol.BuildSetReadyPayload(targetReady));
    }

    private void HandleLandmarkInteractRequested(string landmarkId)
    {
        if (room == null || stateMachine.IsBusy || !hasReceivedSnapshot || string.IsNullOrEmpty(landmarkId)) return;
        if (interactPending || Time.unscaledTime < interactCooldownUntil) return;

        var lm = plazaConfig.FindLandmark(landmarkId);
        if (lm == null || lm.Shape == PixeliveLandmarkShape.NorthGate) return;

        interactPending = true;
        pendingInteractLandmarkId = landmarkId;
        interactCooldownUntil = Time.unscaledTime + InteractCooldownSeconds;
        wasInInteractCooldown = true;
        interactPendingUntil = Time.unscaledTime + InteractAckTimeoutSeconds;

        SafeSend(room, PixeliveProtocol.MsgInteract, PixeliveProtocol.BuildInteractPayload(landmarkId, lm.ActionKey));
        RefreshLandmarkPromptUi();
    }

    /// <summary>
    /// Reserved snowball throw entry point (C -> S "action" { type: "snowball_throw", dx, dy }).
    /// Strictly feature-gated by snapshot.features.snowballCombat (default false).
    /// Produces no projectile, no HP damage, and no score in P02.
    /// </summary>
    public bool RequestSnowballThrow(Vector2 dir, bool sendDisabledProbe = false)
    {
        if (room == null || stateMachine.State != PixeliveAppState.InTown || !hasReceivedSnapshot)
            return false;
        if (Time.unscaledTime < nextSnowballActionAt)
            return false;

        bool combatEnabled = latestSnapshot != null && latestSnapshot.IsSnowballCombatEnabled;
        if (!combatEnabled && !sendDisabledProbe)
            return false;

        Vector2 norm = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        nextSnowballActionAt = Time.unscaledTime + SnowballActionCooldownSeconds;
        SafeSend(room, PixeliveProtocol.MsgAction, PixeliveProtocol.BuildSnowballThrowPayload(norm.x, norm.y));
        return combatEnabled;
    }

    private void HandleReadyNotice(object raw)
    {
        var notice = PixeliveProtocol.ParseReadyNotice(raw);
        if (notice == null) return;

        if (string.Equals(notice.code, PixeliveNoticeCodes.ReadySeatsFull, StringComparison.OrdinalIgnoreCase))
        {
            ui?.ShowToast("北门队伍已满", PixeliveUiController.WarnTint, 3.0f);
            audioManager?.PlayReadyCancel();
        }
        else if (string.Equals(notice.code, PixeliveNoticeCodes.NotInReadyZone, StringComparison.OrdinalIgnoreCase))
        {
            ui?.ShowToast("请先进入北门准备区后再准备", PixeliveUiController.WarnTint, 2.6f);
            audioManager?.PlayReadyCancel();
        }
        else if (!string.IsNullOrEmpty(notice.message))
        {
            ui?.ShowToast(notice.message, PixeliveUiController.WarnTint, 2.8f);
        }
    }

    private void HandleLandmarkInteractMessage(object raw)
    {
        var msg = PixeliveProtocol.ParseLandmarkInteract(raw);
        if (msg == null || string.IsNullOrEmpty(msg.landmarkId)) return;

        var lm = plazaConfig.FindLandmark(msg.landmarkId);
        string title = lm != null ? lm.DisplayName : msg.landmarkId;
        bool isSelf = room != null && msg.playerId == room.SessionId;

        if (isSelf)
        {
            interactPending = false;
            pendingInteractLandmarkId = null;
            wasInInteractCooldown = Time.unscaledTime < interactCooldownUntil;
            OpenLandmarkCardFor(lm, title, msg.message, isLocalFallback: false);
            RefreshLandmarkPromptUi();
        }
        else
        {
            string who = string.IsNullOrEmpty(msg.name) ? "同伴" : msg.name;
            string verb = msg.landmarkId == "central_tree" ? "查看了圣诞树祝福" : $"查看了{title}";
            ui?.ShowToast($"{who} {verb}", PixeliveUiController.CreamWhite, 2.5f);
            if (!string.IsNullOrEmpty(msg.playerId))
            {
                interactionHighlightPlayerId = msg.playerId;
                interactionHighlightUntil = Time.unscaledTime + InteractionTargetHighlightSeconds;
            }
        }
    }

    private void HandleActionAckMessage(object raw)
    {
        var ack = PixeliveProtocol.ParseActionAck(raw);
        if (ack == null) return;

        if (!string.IsNullOrEmpty(ack.landmarkId) && ack.landmarkId == pendingInteractLandmarkId)
        {
            interactPending = false;
            pendingInteractLandmarkId = null;
            wasInInteractCooldown = Time.unscaledTime < interactCooldownUntil;
            RefreshLandmarkPromptUi();
        }

        if (ack.accepted) return;

        if (string.Equals(ack.code, PixeliveNoticeCodes.CombatDisabled, StringComparison.OrdinalIgnoreCase))
        {
            // Silently ignore or show lightweight notice; never spawn projectiles or modify HP/score.
            ui?.ShowToast("雪球战斗暂未开放", PixeliveUiController.DisabledBorder, 2.0f);
            return;
        }

        string reason = ack.code switch
        {
            PixeliveNoticeCodes.Cooldown => "操作冷却中，请稍候再试",
            PixeliveNoticeCodes.OutOfRange => "距离地标过远，请靠近后再查看",
            PixeliveNoticeCodes.UnknownLandmark => "未找到对应地标",
            PixeliveNoticeCodes.NorthGatePriority => "当前位于北门准备区，优先处理北门席位",
            PixeliveNoticeCodes.UnknownAction => "服务端暂不支持该动作",
            PixeliveNoticeCodes.InvalidPayload => "交互参数无效，请重试",
            _ => !string.IsNullOrEmpty(ack.message) ? ack.message : "当前无法执行该交互",
        };
        ui?.ShowToast(reason, PixeliveUiController.WarnTint, 2.4f);
    }

    private void OpenLandmarkCardFor(PixeliveLandmarkConfig lm, string fallbackTitle, string serverMessage, bool isLocalFallback)
    {
        string id = lm != null ? lm.Id : fallbackTitle;
        string cardTitle = lm != null
            ? (lm.Id == "central_tree" ? $"{lm.DisplayName} · 节日祝福" : lm.DisplayName)
            : fallbackTitle;

        string body;
        if (!string.IsNullOrEmpty(serverMessage))
        {
            body = serverMessage;
        }
        else if (lm != null)
        {
            blessingCounter++;
            body = lm.GetContentText(blessingCounter);
        }
        else
        {
            body = cardTitle;
        }

        string footer = isLocalFallback
            ? "本地预览（等待 8 人服务端同步）· 无额外奖励"
            : "冬夜小镇纪念展示 · 无额外奖励";

        openLandmarkCardId = id;
        ui?.ShowLandmarkCard(cardTitle, body, footer);
        audioManager?.PlayBellChime();
    }

    private void ResetLandmarkState()
    {
        activeNearestLandmark = null;
        openLandmarkCardId = null;
        interactPending = false;
        pendingInteractLandmarkId = null;
        interactPendingUntil = 0f;
        interactCooldownUntil = 0f;
        wasInInteractCooldown = false;
        interactionHighlightPlayerId = null;
        interactionHighlightUntil = 0f;
        ui?.HideLandmarkCard();
        ui?.ApplyLandmarkPrompt(new LandmarkPromptViewModel(false, null, null, false));
    }

    private async void SafeSend(Room<NoState> targetRoom, string type, object payload)
    {
        if (targetRoom == null) return;
        int seq = connectionSeq;
        try
        {
            await targetRoom.Send(type, payload);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Send '{type}' failed: {e.Message}");
            if (this && seq == connectionSeq && room == targetRoom)
            {
                pendingDisconnectReason = "连接已中断（发送失败）";
            }
        }
    }

    private void CleanupRoom(string reason, bool goToDisconnected)
    {
        connectionSeq++;
        pendingDisconnectReason = null;
        hasReceivedSnapshot = false;
        noSnapshotSeconds = 0f;
        lastAppliedStateVersion = -1;
        var old = room;
        room = null;
        latestSnapshot = null;
        previousMove = Vector2Int.zero;
        ResetLandmarkState();
        ClearActors();
        ui?.ClearWorldNicknames();
        SafeLeave(old);
        if (goToDisconnected)
        {
            stateMachine.MarkDisconnected(reason);
        }
        else
        {
            stateMachine.SetBusy(false);
            stateMachine.GoToRoleSelect();
        }
    }

    private void ClearActors()
    {
        foreach (var view in actors.Values)
        {
            view.Atlas?.Dispose();
            view.Pose.Dispose();
            if (view.Root != null) Destroy(view.Root);
        }
        actors.Clear();
        aliveActorIdsScratch.Clear();
        staleActorIdsScratch.Clear();
        for (int i = 0; i < occlusionFaders.Count; i++)
        {
            if (occlusionFaders[i] != null) occlusionFaders[i].SetTrackedPlayer(null);
        }
    }

    private void HandleWorldSnapshot(string json)
    {
        WorldSnapshot snapshot;
        try
        {
            snapshot = JsonUtility.FromJson<WorldSnapshot>(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Invalid world snapshot: {e.Message}");
            ui.ApplyReadyHud(PixeliveReadyStateEvaluator.Evaluate(null, room?.SessionId, room?.RoomId, stateMachine.IsBusy));
            return;
        }

        if (snapshot == null || !snapshot.HasValidPlayers)
        {
            ui.ApplyReadyHud(PixeliveReadyStateEvaluator.Evaluate(null, room?.SessionId, room?.RoomId, stateMachine.IsBusy));
            return;
        }

        noSnapshotSeconds = 0f;
        bool isFirstSnapshot = !hasReceivedSnapshot;
        hasReceivedSnapshot = true;
        latestSnapshot = snapshot;

        // M6: skip redundant map overrides & HUD button refreshes when stateVersion is unchanged
        // so 20Hz idle snapshots never wipe UI Toolkit keyboard focus outlines.
        // Keep stateVersion <= 0 compatible with legacy servers that omit stateVersion.
        bool stateVersionChanged = isFirstSnapshot || snapshot.stateVersion <= 0 || snapshot.stateVersion != lastAppliedStateVersion;
        if (stateVersionChanged)
        {
            lastAppliedStateVersion = snapshot.stateVersion;
            if (plazaConfig.ApplyServerOverrides(snapshot.map, snapshot.readyZone))
            {
                RebuildGroundAndGreybox();
            }
        }

        aliveActorIdsScratch.Clear();
        Transform localTransform = null;
        PlayerState selfPlayer = null;

        for (int i = 0; i < snapshot.players.Length; i++)
        {
            var p = snapshot.players[i];
            if (p == null || string.IsNullOrEmpty(p.id)) continue;
            aliveActorIdsScratch.Add(p.id);

            bool isSelf = room != null && p.id == room.SessionId;
            if (isSelf) selfPlayer = p;

            bool created = !actors.TryGetValue(p.id, out var view);
            if (created)
            {
                view = CreateActorView(p, isSelf);
                actors[p.id] = view;
            }
            view.DisplayName = p.name;
            string previousAppearance = view.Appearance;
            string previousRole = view.RoleId;
            view.RoleId = PixeliveRoles.Normalize(p.roleId);
            view.ActorKind = PixeliveActorKinds.Normalize(p.actorKind);
            view.SeatIndex = p.seatIndex;
            view.IsSelf = isSelf;
            view.IsReadySeated = p.ready && snapshot.ResolveReadySeatIndex(p) >= 0;
            view.Appearance = p.appearance;

            Vector2 logical = new Vector2(p.x, p.y);
            bool remote = room != null && !isSelf;
            if (remote)
            {
                double arrivedAt = Time.unscaledTimeAsDouble;
                view.Remote.Push(logical, arrivedAt);
                if (!view.Remote.TryPresent(arrivedAt, out var shown)) shown = logical;
                bool outfitChanged = previousAppearance != p.appearance || previousRole != view.RoleId;
                bool atlasActive = view.Atlas != null && view.Atlas.Active;
                if (!atlasActive || outfitChanged)
                {
                    if (view.Atlas == null || !view.Atlas.Snapshot(shown, plazaConfig, p.roleId, p.appearance))
                        view.Pose.Snapshot(logical, plazaConfig, p.roleId, p.appearance, visualProvider.Resolve(p.roleId));
                }
                view.Pose.AcceptAuthoritative(logical);
                if (view.Atlas == null || !view.Atlas.Active)
                {
                    // An outfit reload that is not ready keeps the body where it
                    // was shown. Only an actor that has not been placed follows the sample.
                    bool keepPresented = view.Atlas != null && view.Atlas.Placed;
                    Vector3 held = keepPresented ? view.Root.transform.position : plazaConfig.Project(shown);
                    if (!keepPresented) view.Root.transform.position = held;
                    PixeliveSorting.ApplyDynamic(view.Body, held.y, PixeliveSorting.BiasRemoteActor);
                }
            }
            else
            {
                // A reused self actor is a room re-entry. Land on the new spawn
                // and clear the previous room's unfinished travel.
                if (isFirstSnapshot && !created) view.Atlas?.BeginRoomReentry();
                if (view.Atlas == null || !view.Atlas.Snapshot(logical, plazaConfig, p.roleId, p.appearance))
                    view.Pose.Snapshot(logical, plazaConfig, p.roleId, p.appearance, visualProvider.Resolve(p.roleId));

                Vector3 worldPos = plazaConfig.Project(logical);
                // Layers not ready after an outfit change: keep the current body.
                // A first placement or a room re-entry still lands on the logical projection.
                bool keepPresented = view.Atlas != null && view.Atlas.Placed && !view.Atlas.Active;
                if ((view.Atlas == null || !view.Atlas.Active) && !keepPresented)
                    view.Root.transform.position = worldPos;
                float sortY = keepPresented ? view.Root.transform.position.y : worldPos.y;
                PixeliveSorting.ApplyDynamic(view.Body, sortY, isSelf ? PixeliveSorting.BiasLocalActor : PixeliveSorting.BiasRemoteActor);
            }

            if (view.Shadow != null)
            {
                PixeliveSorting.ApplyBand(view.Shadow, PixeliveSorting.LayerGroundDecal, PixeliveSorting.GroundDecalOrder + 5);
            }

            if (view.SelfMarker != null)
            {
                view.SelfMarker.gameObject.SetActive(isSelf);
                PixeliveSorting.ApplyBand(view.SelfMarker, PixeliveSorting.LayerWorldUi, PixeliveSorting.WorldUiOrder);
            }

            if (isSelf) localTransform = view.Root.transform;
        }

        staleActorIdsScratch.Clear();
        foreach (var id in actors.Keys)
        {
            if (!aliveActorIdsScratch.Contains(id)) staleActorIdsScratch.Add(id);
        }
        for (int i = 0; i < staleActorIdsScratch.Count; i++)
        {
            string removedId = staleActorIdsScratch[i];
            if (interactionHighlightPlayerId == removedId)
            {
                interactionHighlightPlayerId = null;
                interactionHighlightUntil = 0f;
            }
            ui.CancelSpeaker(removedId);
            actors[removedId].Atlas?.Dispose();
            actors[removedId].Pose.Dispose();
            Destroy(actors[removedId].Root);
            actors.Remove(removedId);
        }

        for (int i = 0; i < occlusionFaders.Count; i++)
        {
            if (occlusionFaders[i] != null) occlusionFaders[i].SetTrackedPlayer(localTransform);
        }

        if (stateVersionChanged)
        {
            // Audio cues for North-Gate readiness state transitions (skip initial snapshot so
            // spectators joining an already-2/2 room never hear a false completion chime).
            bool selfReadyNow = selfPlayer != null && selfPlayer.ready;
            string phaseNow = string.IsNullOrEmpty(snapshot.phase) ? PixelivePhases.Plaza : snapshot.phase;
            if (!isFirstSnapshot && !PixeliveBattleClient.IsBattleActive)
            {
                if (lastObservedPhase != PixelivePhases.ReadyComplete && phaseNow == PixelivePhases.ReadyComplete)
                {
                    audioManager?.PlayReadyComplete();
                }
                else if (lastObservedSelfReady && !selfReadyNow)
                {
                    audioManager?.PlayReadyCancel();
                }
            }
            lastObservedPhase = phaseNow;
            lastObservedSelfReady = selfReadyNow;

            ui.SnowZone(selfPlayer != null && selfPlayer.inReadyZone);
            ui.ApplyReadyHud(PixeliveReadyStateEvaluator.Evaluate(snapshot, room?.SessionId, room?.RoomId, stateMachine.IsBusy));

            // Evaluate nearest interactable landmark (North Gate priority: returns null inside readyZone)
            if (selfPlayer != null)
            {
                var nextLandmark = plazaConfig.FindNearestInteractableLandmark(
                    new Vector2(selfPlayer.x, selfPlayer.y),
                    selfPlayer.inReadyZone,
                    out _);
                activeNearestLandmark = nextLandmark;

                // Auto-close landmark card when player leaves range ("离开收起")
                if (!string.IsNullOrEmpty(openLandmarkCardId) &&
                    (nextLandmark == null || nextLandmark.Id != openLandmarkCardId))
                {
                    openLandmarkCardId = null;
                    ui.HideLandmarkCard();
                }
                RefreshLandmarkPromptUi();
            }
        }

        if (Debug.isDebugBuild && Time.unscaledTime >= nextLog)
        {
            Debug.Log(json);
            nextLog = Time.unscaledTime + 0.5f;
        }
    }

    private void RefreshLandmarkPromptUi()
    {
        if (ui == null) return;
        if (activeNearestLandmark == null || !hasReceivedSnapshot || stateMachine.State != PixeliveAppState.InTown)
        {
            ui.ApplyLandmarkPrompt(new LandmarkPromptViewModel(false, null, null, false));
            return;
        }

        string label = $"[E] {activeNearestLandmark.ActionLabel}";
        if (interactPending)
        {
            ui.ApplyLandmarkPrompt(new LandmarkPromptViewModel(true, activeNearestLandmark.Id, label, false, "提交中"));
            return;
        }
        if (Time.unscaledTime < interactCooldownUntil)
        {
            ui.ApplyLandmarkPrompt(new LandmarkPromptViewModel(true, activeNearestLandmark.Id, label, false, "冷却中"));
            return;
        }

        ui.ApplyLandmarkPrompt(new LandmarkPromptViewModel(true, activeNearestLandmark.Id, label, true));
    }

    private ActorView CreateActorView(PlayerState player, bool isSelf)
    {
        var visual = visualProvider.Resolve(player.roleId);
        var root = new GameObject($"Actor_{player.name}_{player.id}");
        var body = root.AddComponent<SpriteRenderer>();
        body.sprite = visual.PlaceholderSprite;
        body.color = visual.Tint;

        var animator = root.AddComponent<PixeliveSpriteAnimator>();
        // The creating snapshot binds exactly one renderer owner before the first draw.
        animator.enabled = false;

        // #11 Contact shadow on GroundDecal layer
        SpriteRenderer shadow = null;
        if (artCatalog != null && artCatalog.DecalCharShadow != null)
        {
            var shadowGo = new GameObject("ContactShadow");
            shadowGo.transform.SetParent(root.transform, false);
            shadowGo.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            shadow = shadowGo.AddComponent<SpriteRenderer>();
            shadow.sprite = artCatalog.DecalCharShadow;
            PixeliveSorting.ApplyBand(shadow, PixeliveSorting.LayerGroundDecal, PixeliveSorting.GroundDecalOrder + 5);
        }

        SpriteRenderer marker = null;
        if (isSelf)
        {
            var markerGo = new GameObject("SelfMarker");
            markerGo.transform.SetParent(root.transform, false);
            marker = markerGo.AddComponent<SpriteRenderer>();
            marker.sprite = markerTriangleSprite;
            PixeliveSorting.ApplyBand(marker, PixeliveSorting.LayerWorldUi, PixeliveSorting.WorldUiOrder);
        }

        var pose = new PixeliveTownActor(townQueue, new Vector2(player.x, player.y), body, animator, marker);
        var view = new ActorView
        {
            Id = player.id,
            DisplayName = player.name,
            RoleId = PixeliveRoles.Normalize(player.roleId),
            ActorKind = PixeliveActorKinds.Normalize(player.actorKind),
            SeatIndex = player.seatIndex,
            IsSelf = isSelf,
            Root = root,
            Body = body,
            Shadow = shadow,
            SelfMarker = marker,
            Pose = pose,
            Atlas = atlasLibrary == null ? null : new PixeliveAtlasActor(atlasLibrary, pose, body),
            Appearance = player.appearance,
        };
        if (isSelf) view.Atlas?.EnableSelfPrediction();
        return view;
    }

    private void TickTownPresentation(float elapsed)
    {
        atlasLibrary?.Tick();
        double now = Time.unscaledTimeAsDouble;
        foreach (var actor in actors.Values)
        {
            if (room != null && !actor.IsSelf && actor.Remote.TryPresent(now, out var shown))
            {
                Vector3 worldPos = plazaConfig.Project(shown);
                if (actor.Atlas != null && actor.Atlas.Active)
                    actor.Atlas.PresentBuffered(shown, plazaConfig);
                else if (actor.Atlas == null || !actor.Atlas.Placed)
                    actor.Root.transform.position = worldPos;
                float sortY = actor.Atlas != null && actor.Atlas.Placed && !actor.Atlas.Active
                    ? actor.Root.transform.position.y
                    : worldPos.y;
                PixeliveSorting.ApplyDynamic(actor.Body, sortY, PixeliveSorting.BiasRemoteActor);
            }
            actor.Atlas?.Tick(elapsed);
        }
        townQueue.Tick();
    }

    private void Update()
    {
        ui?.TickVisualTimers();

        if (!string.IsNullOrEmpty(pendingDisconnectReason))
        {
            string reason = pendingDisconnectReason;
            pendingDisconnectReason = null;
            CleanupRoom(reason, goToDisconnected: true);
            return;
        }

        if (room == null || stateMachine.State != PixeliveAppState.InTown) return;

        bool inputBlocked = ui != null && (ui.IsTextInputFocused || ui.IsModalVisible || !Application.isFocused);
        bool battleActive = PixeliveBattleClient.IsBattleActive;
        var kb = Keyboard.current;
        if (kb != null && Application.isFocused && !inputBlocked && !battleActive && kb.escapeKey.wasPressedThisFrame)
        {
            ui?.CancelSpeaker();
            townRoute.Clear();
            ui?.ClosePopupsOnEscape();
            openLandmarkCardId = null;
        }

        Vector2Int move = Vector2Int.zero;
        if (!inputBlocked && !battleActive)
        {
            move = controller != null ? controller.Read() : Vector2Int.zero;
            if (move != Vector2Int.zero)
            {
                townRoute.Clear();
            }
            else if (actors.TryGetValue(room.SessionId, out var routeSelf) && townRoute.Count > 0)
            {
                move = FollowRoute(routeSelf.LastLogicalPos);
            }
        }
        else
        {
            townRoute.Clear();
        }

        // Predict self presentation from the merged keyboard/click-to-move intent before this frame's travel tick.
        // Snapshot handling still writes the authoritative logical position on arrival.
        if (actors.TryGetValue(room.SessionId, out var predictSelf) && predictSelf.Atlas != null)
        {
            predictSelf.Atlas.SetSelfDrive(new Vector2(move.x, move.y), move != Vector2Int.zero);
        }

        TickTownPresentation(Time.unscaledDeltaTime);

        // B1: Heartbeat watchdog using clamped per-frame delta so WebGL background tabs
        // or Win64 window drags (>2.5s) never trigger a false disconnect on the resume frame.
        noSnapshotSeconds += Mathf.Min(Time.unscaledDeltaTime, 0.25f);
        if (noSnapshotSeconds > SnapshotTimeoutSeconds)
        {
            string reason = hasReceivedSnapshot
                ? "连接已中断（服务端无响应）"
                : "连接已中断（未收到服务端快照）";
            CleanupRoom(reason, goToDisconnected: true);
            return;
        }

        if (PixeliveBattleClient.IsBattleActive) { townRoute.Clear(); return; }

        // Graceful fallback if connected to legacy server that doesn't handle "interact"
        if (interactPending && Time.unscaledTime >= interactPendingUntil)
        {
            string pendingId = pendingInteractLandmarkId;
            interactPending = false;
            pendingInteractLandmarkId = null;
            var lm = plazaConfig.FindLandmark(pendingId);
            if (lm != null && activeNearestLandmark != null && activeNearestLandmark.Id == lm.Id)
            {
                OpenLandmarkCardFor(lm, lm.DisplayName, null, isLocalFallback: true);
            }
            wasInInteractCooldown = Time.unscaledTime < interactCooldownUntil;
            RefreshLandmarkPromptUi();
        }
        else if (!interactPending && wasInInteractCooldown && Time.unscaledTime >= interactCooldownUntil)
        {
            wasInInteractCooldown = false;
            if (activeNearestLandmark != null)
            {
                RefreshLandmarkPromptUi();
            }
        }

        ActorView selfView = null;
        if (cam != null && actors.TryGetValue(room.SessionId, out selfView) && selfView.Root != null)
        {
            Vector3 desired = selfView.Root.transform.position + Vector3.back * 10f;
            // Camera follow uses the same unscaled presentation step as the body tick.
            camSmoothPos = Vector3.Lerp(camSmoothPos, desired, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            cam.transform.position = new Vector3(
                Mathf.Round(camSmoothPos.x * CameraSnapPpu) / CameraSnapPpu,
                Mathf.Round(camSmoothPos.y * CameraSnapPpu) / CameraSnapPpu,
                -10f);

            // Local-only footsteps so 8 players never spam snow audio
            audioManager?.TickLocalFootstep(selfView.IsMoving);
        }

        // Update 8-player WorldUI overhead nicknames with HUD avoidance & "+N" overflow clustering
        if (cam != null && ui != null)
        {
            Vector2 selfLogical = selfView != null ? selfView.LastLogicalPos : Vector2.zero;
            bool highlightValid = !string.IsNullOrEmpty(interactionHighlightPlayerId) && Time.unscaledTime < interactionHighlightUntil;
            nicknameInputsScratch.Clear();

            foreach (var view in actors.Values)
            {
                if (view.Root == null) continue;
                if (!view.IsSelf)
                {
                    var feet = cam.WorldToViewportPoint(view.Root.transform.position);
                    if (feet.z <= 0 || feet.x < -0.02f || feet.x > 1.02f || feet.y < -0.05f || feet.y > 1.08f) continue;
                }
                Vector3 headWorld = view.Root.transform.position + new Vector3(0f, view.Pose.NameHeight(view.IsSelf), 0f);
                Vector2 anchorPanel = ui.WorldToPanel(cam, headWorld);
                float distSq = view.IsSelf ? 0f : (view.LastLogicalPos - selfLogical).sqrMagnitude;
                var faceTop = ui.WorldToPanel(cam, view.Root.transform.position + Vector3.up * view.Pose.HeadHeight);
                var faceBottom = ui.WorldToPanel(cam, view.Root.transform.position + Vector3.up * (view.Pose.HeadHeight * 0.48f));
                float faceRadius = Mathf.Abs(faceBottom.y - faceTop.y) * 0.58f;
                nicknameInputsScratch.Add(new PixeliveNicknameInput
                {
                    PlayerId = view.Id,
                    FullName = view.IsReadySeated ? $"[已准备] {view.DisplayName}" : view.DisplayName,
                    ActorKind = view.ActorKind,
                    RoleId = view.RoleId,
                    SeatIndex = view.SeatIndex,
                    IsSelf = view.IsSelf,
                    IsReadySeated = view.IsReadySeated,
                    IsInteractionTarget = highlightValid && view.Id == interactionHighlightPlayerId,
                    DistanceSqToSelf = distSq,
                    AnchorPanelPos = anchorPanel,
                    FaceBounds = new Rect(faceTop.x - faceRadius, faceTop.y, 2 * faceRadius, Mathf.Abs(faceBottom.y - faceTop.y)),
                });
            }
            ui.UpdateWorldNicknames(cam, nicknameInputsScratch);
        }

        // Keyboard shortcuts (strictly blocked during IME composition, text input, modal, or unfocused)
        if (kb != null && Application.isFocused && !inputBlocked)
        {
            if (kb.eKey.wasPressedThisFrame && latestSnapshot?.players != null)
            {
                var self = Array.Find(latestSnapshot.players, player => player.id == room.SessionId);
                if (self != null && self.inReadyZone)
                    ui.SnowZone(true);
                else if (activeNearestLandmark != null)
                {
                    audioManager?.NotifyUserGesture();
                    HandleLandmarkInteractRequested(activeNearestLandmark.Id);
                }
            }
        }

        // M6: send "0,0" once on stop, then stay silent while idle; refresh every 100ms only while moving.
        if (move == Vector2Int.zero)
        {
            if (previousMove == Vector2Int.zero) return;
            previousMove = Vector2Int.zero;
            nextSend = Time.unscaledTime + 0.1f;
            SafeSend(room, PixeliveProtocol.MsgMove, PixeliveProtocol.FormatMove(0, 0));
            return;
        }

        if (move == previousMove && Time.unscaledTime < nextSend) return;
        previousMove = move;
        nextSend = Time.unscaledTime + 0.1f;
        SafeSend(room, PixeliveProtocol.MsgMove, PixeliveProtocol.FormatMove(move.x, move.y));
    }

    private void AddressPlayer(string id)
    {
        if (room == null || PixeliveBattleClient.IsBattleActive ||
            !actors.TryGetValue(id, out var actor) || actor.IsSelf || actor.ActorKind == PixeliveActorKinds.Bot) return;
        townRoute.Clear();
        ui.ChooseSpeaker(id, actor.DisplayName);
    }

    private void HandleTownClick(Vector2 pointer)
    {
        if (room == null || cam == null || PixeliveBattleClient.IsBattleActive ||
            !actors.TryGetValue(room.SessionId, out var self)) return;
        Vector2 origin = ui.WorldToPanel(cam, Vector3.zero);
        float scale = ui.WorldToPanel(cam, Vector3.right).x - origin.x;
        if (scale <= 0) return;
        Vector2 world = (pointer - origin) / scale;
        world.y = -world.y;
        ActorView hit = null;
        foreach (var actor in actors.Values)
        {
            if (actor.Root == null || actor.IsSelf || actor.ActorKind == PixeliveActorKinds.Bot) continue;
            Vector2 offset = world - (Vector2)actor.Root.transform.position;
            if (Mathf.Abs(offset.x) <= .28f && offset.y >= -.06f && offset.y <= .84f &&
                (hit == null || actor.Body.sortingOrder > hit.Body.sortingOrder)) hit = actor;
        }
        if (hit != null) { AddressPlayer(hit.Id); return; }

        Vector2 u = plazaConfig.ProjectionX, v = plazaConfig.ProjectionY;
        float det = u.x*v.y-u.y*v.x;
        if (Mathf.Abs(det) < 0.0001f) return;
        Vector2 target = new Vector2(world.x*v.y-world.y*u.y, world.y*u.x-world.x*v.x) / det;
        if (!CanStand(target)) return;
        ui.BlurChat();
        PlanRoute(self.LastLogicalPos, target);
    }

    private bool CanStand(Vector2 pos)
    {
        float bound = plazaConfig.PlayerCenterBounds, radius = plazaConfig.PlayerRadius;
        if (Mathf.Abs(pos.x)>bound || Mathf.Abs(pos.y)>bound) return false;
        foreach (var circle in plazaConfig.CircleObstacles)
            if (Vector2.Distance(pos,circle.Center)<circle.Radius+radius) return false;
        foreach (var rect in plazaConfig.RectObstacles)
        {
            // Match server resolvePosition: the player's circular footprint rounds AABB corners.
            float dx = pos.x - Mathf.Clamp(pos.x, rect.MinX, rect.MaxX);
            float dy = pos.y - Mathf.Clamp(pos.y, rect.MinY, rect.MaxY);
            if (dx * dx + dy * dy < radius * radius - 0.000001f) return false;
        }
        return true;
    }

    // Plan on half-tile cells. The server still receives only the standard eight-way move input.
    private void PlanRoute(Vector2 start, Vector2 target)
    {
        townRoute.Clear();
        var frontier = new Queue<Vector2Int>();
        var parent = new Dictionary<Vector2Int,Vector2Int>();
        Vector2 At(Vector2Int cell) => start + (Vector2)cell * .5f;
        var best = Vector2Int.zero;
        float distance = Vector2.Distance(start,target);
        frontier.Enqueue(best);
        parent[best] = best;
        while (frontier.Count > 0 && distance > .36f)
        {
            var cell = frontier.Dequeue();
            for (int x=-1; x<=1; x++)
            for (int y=-1; y<=1; y++)
            {
                var next = cell + new Vector2Int(x,y);
                if (parent.ContainsKey(next) || !CanStand(At(next))) continue;
                if (x!=0 && y!=0 && (!CanStand(At(cell+new Vector2Int(x,0))) ||
                                      !CanStand(At(cell+new Vector2Int(0,y))))) continue;
                parent[next] = cell;
                frontier.Enqueue(next);
                float d = Vector2.Distance(At(next),target);
                if (d < distance) { distance=d; best=next; }
            }
        }
        var turns = new Stack<Vector2>();
        var previous = Vector2Int.zero;
        while (best != Vector2Int.zero)
        {
            var direction = best - parent[best];
            if (direction != previous) turns.Push(At(best));
            previous = direction;
            best = parent[best];
        }
        foreach (var turn in turns) townRoute.Enqueue(turn);
        if (distance <= .36f) townRoute.Enqueue(target);
        routeDistance = float.MaxValue;
    }

    private Vector2Int FollowRoute(Vector2 pos)
    {
        while (townRoute.Count > 0)
        {
            var delta = townRoute.Peek()-pos;
            int Axis(float d) => Mathf.Abs(d)<.18f ? 0 : Math.Sign(d);
            var direction = new Vector2Int(Axis(delta.x),Axis(delta.y));
            if (direction != Vector2Int.zero)
            {
                if (delta.magnitude < routeDistance-.02f)
                {
                    routeDistance = delta.magnitude;
                    routeProgressUntil = Time.unscaledTime+1.2f;
                }
                if (Time.unscaledTime < routeProgressUntil) return direction;
                townRoute.Clear();
                break;
            }
            townRoute.Dequeue();
            routeDistance = float.MaxValue;
        }
        return Vector2Int.zero;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus) noSnapshotSeconds = 0f;
        else { ui?.BlurChat(); SendStopMoveIfConnected(); }
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused) noSnapshotSeconds = 0f;
        else { ui?.BlurChat(); SendStopMoveIfConnected(); }
    }

    private void SendStopMoveIfConnected()
    {
        if (room != null && previousMove != Vector2Int.zero)
        {
            previousMove = Vector2Int.zero;
            nextSend = Time.unscaledTime + 0.1f;
            SafeSend(room, PixeliveProtocol.MsgMove, PixeliveProtocol.FormatMove(0, 0));
        }
        else
        {
            previousMove = Vector2Int.zero;
        }
    }

    private void OnDestroy()
    {
        if (stateMachine != null) stateMachine.StateChanged -= HandleAppStateChangedForAudio;
        if (audioManager != null && ui != null) audioManager.MuteChanged -= ui.SetMutedVisual;
        SafeLeave(room);
        room = null;
        ui?.Dispose();
        atlasLibrary?.Dispose();
        townQueue?.Dispose();
        tailorComposer?.Dispose();
        DisposeRuntimeAssets();
    }
}
