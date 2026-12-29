using System;
using System.Collections.Generic;
using Colyseus;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Pixelive
{
    /// <summary>
    /// Self-contained Phase 03 Snowball Battle client manager.
    /// Zero-regression entry button overlaid in town -> connects to Colyseus "battle" room,
    /// renders the authored Snowbell Arena prefab,
    /// handles WASD move + click/space throw + R ready, shows CJK Battle HUD,
    /// live leaderboard, results overlay, and clean return to Christmas Town.
    /// </summary>
    public sealed class PixeliveBattleClient : MonoBehaviour
    {

        private const float SendInterval = 0.08f;
        private static readonly Vector3 ArenaOffset = new Vector3(128f, 0f, 0f);

        private sealed class ActorVisual
        {
            public GameObject Root;
            public SpriteRenderer Body;
            public SpriteRenderer Shadow;
            public SpriteRenderer Shield;
            public Sprite[] Frames;
            public Vector2 LastPos;
            public float WalkTimer;
            public float ThrowFlashUntil;
            public float HitFlashUntil;
            public int FacingRow;
        }

        private sealed class HitBurst
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public float StartedAt;
        }

        private static PixeliveBattleClient instance;
        public static bool IsBattleActive => instance != null && (instance.inBattle || instance.connecting);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;
            var go = new GameObject("PixeliveBattleClient");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PixeliveBattleClient>();
        }

        private PixeliveArtCatalog catalog;
        private PixeliveAudioManager audioManager;
        private Font cjkFont;
        private FontDefinition cjkFontDef;
        private bool hasFont;

        private UIDocument uiDoc;
        private PanelSettings panelSettings;
        private VisualElement root;
        private Button townEntryButton;

        private VisualElement battleHudRoot;
        private Label phaseLabel;
        private Label timerLabel;
        private Label countLabel;
        private Label hpLabel;
        private Label ammoLabel;
        private Label buffLabel;
        private Label toastLabel;
        private Label leaderboardText;
        private VisualElement standings;
        private VisualElement lbPanel;

        private VisualElement centerOverlay;
        private Label overlayTitle;
        private Label overlayBody;
        private Button readyButton;
        private Button returnTownBtn;
        private Button hudReturnBtn;

        private bool inBattle;
        private bool connecting;
        private double returnDeadline;
        private Room<NoState> battleRoom;
        private BattleSnapshotDto latest;
        private string statusToast;
        private float toastUntil;

        private GameObject arenaRoot;
        private readonly Dictionary<string, ActorVisual> actorVisuals = new Dictionary<string, ActorVisual>();
        private readonly Dictionary<string, SpriteRenderer> snowballVisuals = new Dictionary<string, SpriteRenderer>();
        private readonly Dictionary<string, SpriteRenderer> powerupVisuals = new Dictionary<string, SpriteRenderer>();
        private readonly List<HitBurst> hitBursts = new List<HitBurst>();
        private readonly HashSet<string> scratchIds = new HashSet<string>();
        private readonly List<string> staleIds = new List<string>();

        private Sprite fallbackBallSprite;
        private Sprite fallbackShieldSprite;
        private Sprite fallbackPowerupSprite;

        private float nextMoveSendAt;
        private float nextThrowAllowedAt;
        private Vector2 lastFacing = new Vector2(1f, 0f);
        private Vector2Int lastMoveInput;
        private SnowbellArenaLayout sceneArena;
        private SnowbellArenaLayout activeArena;
        private Camera battleCamera;
        private Camera townCamera;
        private VisualElement townUi;
        private StyleEnum<DisplayStyle> townUiDisplay;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            catalog = Resources.Load<PixeliveArtCatalog>("PixeliveArtCatalog");
            cjkFont = Resources.Load<Font>("Fonts/NotoSansSC-Regular");
            if (cjkFont != null)
            {
                cjkFontDef = FontDefinition.FromFont(cjkFont);
                hasFont = true;
            }
            CreateFallbackSprites();
            sceneArena = FindFirstObjectByType<SnowbellArenaLayout>();
            if (sceneArena != null && Camera.main != null) sceneArena.Frame(Camera.main);
            BuildUi();
        }

        private void OnDestroy()
        {
            LeaveBattleInternal(restoreTown: false);
            if (panelSettings != null) Destroy(panelSettings);
            if (fallbackBallSprite != null) Destroy(fallbackBallSprite);
            if (fallbackShieldSprite != null) Destroy(fallbackShieldSprite);
            if (fallbackPowerupSprite != null) Destroy(fallbackPowerupSprite);
        }

        private void CreateFallbackSprites()
        {
            var texBall = new Texture2D(16, 16);
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f));
                texBall.SetPixel(x, y, d <= 6.5f ? Color.white : Color.clear);
            }
            texBall.filterMode = FilterMode.Point;
            texBall.Apply();
            fallbackBallSprite = Sprite.Create(texBall, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 32f);

            var texShield = new Texture2D(32, 32);
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f));
                bool ring = d >= 12.5f && d <= 15f;
                texShield.SetPixel(x, y, ring ? new Color(0.45f, 0.95f, 1f, 0.85f) : Color.clear);
            }
            texShield.filterMode = FilterMode.Point;
            texShield.Apply();
            fallbackShieldSprite = Sprite.Create(texShield, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);

            var texPu = new Texture2D(16, 16);
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                bool border = x == 1 || x == 14 || y == 1 || y == 14;
                bool inner = x > 1 && x < 14 && y > 1 && y < 14;
                texPu.SetPixel(x, y, border ? Color.white : (inner ? new Color(1f, 1f, 1f, 0.65f) : Color.clear));
            }
            texPu.filterMode = FilterMode.Point;
            texPu.Apply();
            fallbackPowerupSprite = Sprite.Create(texPu, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 24f);
        }

        private void ApplyFont(VisualElement el)
        {
            if (hasFont)
            {
                el.style.unityFontDefinition = cjkFontDef;
                el.style.unityFont = cjkFont;
            }
        }

        private void BuildUi()
        {
            panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panelSettings.referenceResolution = new Vector2Int(1920, 1080);
            panelSettings.screenMatchMode = PanelScreenMatchMode.Expand;
            panelSettings.sortingOrder = 200;
            panelSettings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("PixeliveTheme");

            uiDoc = gameObject.AddComponent<UIDocument>();
            uiDoc.panelSettings = panelSettings;
            root = uiDoc.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1f;
            ApplyFont(root);

            // Floating entry button in town (bottom-right safe area)
            townEntryButton = new Button(EnterBattleFromTown) { text = "进入雪球大战" };
            ApplyFont(townEntryButton);
            townEntryButton.style.position = Position.Absolute;
            townEntryButton.style.right = 48f;
            townEntryButton.style.bottom = 48f;
            townEntryButton.style.paddingLeft = 24f;
            townEntryButton.style.paddingRight = 24f;
            townEntryButton.style.paddingTop = 12f;
            townEntryButton.style.paddingBottom = 12f;
            townEntryButton.style.fontSize = 24f;
            townEntryButton.style.color = (Color)new Color32(33, 26, 32, 255);
            townEntryButton.style.backgroundColor = (Color)new Color32(255, 202, 97, 255);
            townEntryButton.style.borderTopLeftRadius = 10f;
            townEntryButton.style.borderTopRightRadius = 10f;
            townEntryButton.style.borderBottomLeftRadius = 10f;
            townEntryButton.style.borderBottomRightRadius = 10f;
            root.Add(townEntryButton);
            townEntryButton.style.display = sceneArena == null ? DisplayStyle.None : DisplayStyle.Flex;

            // Battle HUD Root
            battleHudRoot = new VisualElement();
            battleHudRoot.pickingMode = PickingMode.Ignore;
            battleHudRoot.style.position = Position.Absolute;
            battleHudRoot.style.left = 0;
            battleHudRoot.style.right = 0;
            battleHudRoot.style.top = 0;
            battleHudRoot.style.bottom = 0;
            battleHudRoot.style.display = DisplayStyle.None;
            root.Add(battleHudRoot);

            // Top-center match status bar
            var topBar = new VisualElement();
            topBar.style.position = Position.Absolute;
            topBar.style.top = 24f;
            topBar.style.alignSelf = Align.Center;
            topBar.style.flexDirection = FlexDirection.Row;
            topBar.style.backgroundColor = (Color)new Color32(11, 28, 54, 232);
            topBar.style.paddingLeft = 24f;
            topBar.style.paddingRight = 24f;
            topBar.style.paddingTop = 10f;
            topBar.style.paddingBottom = 10f;
            topBar.style.borderTopLeftRadius = 10f;
            topBar.style.borderTopRightRadius = 10f;
            topBar.style.borderBottomLeftRadius = 10f;
            topBar.style.borderBottomRightRadius = 10f;
            battleHudRoot.Add(topBar);

            phaseLabel = MakeHudLabel("等待中", 26f, new Color32(255, 202, 97, 255));
            timerLabel = MakeHudLabel("--s", 26f, new Color32(255, 240, 203, 255));
            timerLabel.style.marginLeft = 20f;
            countLabel = MakeHudLabel("0/8", 24f, new Color32(148, 235, 186, 255));
            countLabel.style.marginLeft = 20f;
            topBar.Add(phaseLabel);
            topBar.Add(timerLabel);
            topBar.Add(countLabel);

            // Top-right return button + leaderboard
            hudReturnBtn = new Button(() => LeaveBattleInternal(restoreTown: true)) { text = sceneArena == null ? "返回小镇" : "退出房间" };
            ApplyFont(hudReturnBtn);
            hudReturnBtn.style.position = Position.Absolute;
            hudReturnBtn.style.top = 24f;
            hudReturnBtn.style.right = 32f;
            hudReturnBtn.style.fontSize = 20f;
            hudReturnBtn.style.paddingLeft = 16f;
            hudReturnBtn.style.paddingRight = 16f;
            hudReturnBtn.style.paddingTop = 8f;
            hudReturnBtn.style.paddingBottom = 8f;
            hudReturnBtn.style.backgroundColor = (Color)new Color32(42, 59, 84, 240);
            hudReturnBtn.style.color = (Color)new Color32(255, 240, 203, 255);
            battleHudRoot.Add(hudReturnBtn);

            lbPanel = new VisualElement();
            lbPanel.style.position = Position.Absolute;
            lbPanel.style.top = 84f;
            lbPanel.style.right = 32f;
            lbPanel.style.width = 300f;
            lbPanel.style.paddingLeft = 16f;
            lbPanel.style.paddingRight = 16f;
            lbPanel.style.paddingTop = 12f;
            lbPanel.style.paddingBottom = 12f;
            lbPanel.style.backgroundColor = (Color)new Color32(11, 28, 54, 215);
            lbPanel.style.borderTopLeftRadius = 10f;
            lbPanel.style.borderTopRightRadius = 10f;
            lbPanel.style.borderBottomLeftRadius = 10f;
            lbPanel.style.borderBottomRightRadius = 10f;
            battleHudRoot.Add(lbPanel);
            lbPanel.Add(MakeHudLabel("实时排行榜", 20f, new Color32(255, 202, 97, 255)));
            leaderboardText = MakeHudLabel("等待玩家加入...", 18f, new Color32(255, 240, 203, 255));
            leaderboardText.style.marginTop = 6f;
            leaderboardText.style.whiteSpace = WhiteSpace.Normal;
            lbPanel.Add(leaderboardText);

            // Bottom-left combat status
            var statusPanel = new VisualElement();
            statusPanel.style.position = Position.Absolute;
            statusPanel.style.left = 32f;
            statusPanel.style.bottom = 32f;
            statusPanel.style.paddingLeft = 20f;
            statusPanel.style.paddingRight = 20f;
            statusPanel.style.paddingTop = 14f;
            statusPanel.style.paddingBottom = 14f;
            statusPanel.style.backgroundColor = (Color)new Color32(11, 28, 54, 230);
            statusPanel.style.borderTopLeftRadius = 10f;
            statusPanel.style.borderTopRightRadius = 10f;
            statusPanel.style.borderBottomLeftRadius = 10f;
            statusPanel.style.borderBottomRightRadius = 10f;
            battleHudRoot.Add(statusPanel);

            hpLabel = MakeHudLabel("生命: 3/3", 24f, new Color32(255, 138, 128, 255));
            ammoLabel = MakeHudLabel("雪球: 5/5", 24f, new Color32(138, 226, 255, 255));
            buffLabel = MakeHudLabel("WASD 移动 / 左键或空格 投掷", 18f, new Color32(200, 215, 235, 255));
            buffLabel.style.marginTop = 4f;
            statusPanel.Add(hpLabel);
            statusPanel.Add(ammoLabel);
            statusPanel.Add(buffLabel);

            toastLabel = MakeHudLabel(string.Empty, 22f, new Color32(255, 214, 122, 255));
            toastLabel.style.position = Position.Absolute;
            toastLabel.style.top = 92f;
            toastLabel.style.alignSelf = Align.Center;
            battleHudRoot.Add(toastLabel);

            // Center overlay (waiting / results)
            centerOverlay = new VisualElement();
            centerOverlay.style.position = Position.Absolute;
            centerOverlay.style.alignSelf = Align.Center;
            centerOverlay.style.top = 240f;
            centerOverlay.style.width = 560f;
            centerOverlay.style.paddingLeft = 32f;
            centerOverlay.style.paddingRight = 32f;
            centerOverlay.style.paddingTop = 28f;
            centerOverlay.style.paddingBottom = 28f;
            centerOverlay.style.backgroundColor = (Color)new Color32(11, 28, 54, 240);
            centerOverlay.style.borderTopLeftRadius = 14f;
            centerOverlay.style.borderTopRightRadius = 14f;
            centerOverlay.style.borderBottomLeftRadius = 14f;
            centerOverlay.style.borderBottomRightRadius = 14f;
            centerOverlay.style.display = DisplayStyle.None;
            battleHudRoot.Add(centerOverlay);

            overlayTitle = MakeHudLabel("雪球竞技场", 34f, new Color32(255, 202, 97, 255));
            overlayBody = MakeHudLabel(string.Empty, 20f, new Color32(255, 240, 203, 255));
            overlayBody.style.marginTop = 12f;
            overlayBody.style.marginBottom = 20f;
            overlayBody.style.whiteSpace = WhiteSpace.Normal;

            var btnRow = new VisualElement();
            btnRow.style.flexDirection = FlexDirection.Row;
            btnRow.style.justifyContent = Justify.Center;
            readyButton = new Button(OnReadyClicked) { text = "准备" };
            ApplyFont(readyButton);
            readyButton.style.fontSize = 24f;
            readyButton.style.paddingLeft = 24f;
            readyButton.style.paddingRight = 24f;
            readyButton.style.paddingTop = 10f;
            readyButton.style.paddingBottom = 10f;
            readyButton.style.backgroundColor = (Color)new Color32(255, 202, 97, 255);
            readyButton.style.color = (Color)new Color32(33, 26, 32, 255);

            returnTownBtn = new Button(() => LeaveBattleInternal(restoreTown: true)) { text = sceneArena == null ? "返回小镇" : "退出房间" };
            ApplyFont(returnTownBtn);
            returnTownBtn.style.fontSize = 24f;
            returnTownBtn.style.marginLeft = 16f;
            returnTownBtn.style.paddingLeft = 24f;
            returnTownBtn.style.paddingRight = 24f;
            returnTownBtn.style.paddingTop = 10f;
            returnTownBtn.style.paddingBottom = 10f;
            returnTownBtn.style.backgroundColor = (Color)new Color32(42, 59, 84, 255);
            returnTownBtn.style.color = (Color)new Color32(255, 240, 203, 255);

            btnRow.Add(readyButton);
            btnRow.Add(returnTownBtn);
            centerOverlay.Add(overlayTitle);
            centerOverlay.Add(overlayBody);
            standings = new VisualElement();
            standings.style.marginBottom = 20f;
            centerOverlay.Add(standings);
            centerOverlay.Add(btnRow);
        }

        private Label MakeHudLabel(string text, float size, Color color)
        {
            var l = new Label(text);
            ApplyFont(l);
            l.style.fontSize = size;
            l.style.color = color;
            return l;
        }

        private bool fromPortal;
        private Action<string> portalNotice;

        public static void EnterPortal(string json, Action<string> notice)
        {
            if (instance == null) return;
            var seat = JsonUtility.FromJson<SeatReservation>(json);
            if (string.IsNullOrEmpty(seat?.sessionId)) { notice("传送失败，请重新准备"); return; }
            instance.JoinBattle(seat, notice);
        }

        private void EnterBattleFromTown() => JoinBattle(null, null);

        private async void JoinBattle(SeatReservation seat, Action<string> notice)
        {
            if (inBattle || connecting) return;
            connecting = true;
            fromPortal = seat != null;
            portalNotice = notice;
            townEntryButton.SetEnabled(false);
            townEntryButton.text = "匹配中...";

            try
            {
                var client = new Colyseus.Client(PixeliveProtocol.DefaultEndpoint);
                var opts = new Dictionary<string, object>
                {
                    { "name", $"Player_{UnityEngine.Random.Range(100, 999)}" },
                    { "roleId", UnityEngine.Random.value > 0.5f ? PixeliveRoles.Boy : PixeliveRoles.Girl },
                    { "actorKind", PixeliveActorKinds.Human },
                };

                var joined = fromPortal ? await client.ConsumeSeatReservation<NoState>(seat) : await client.JoinOrCreate("battle", opts);
                if (this == null)
                {
                    await joined.Leave(true);
                    return;
                }
                battleRoom = joined;
                BuildArenaScene();
                inBattle = true;
                connecting = false;
                townEntryButton.style.display = DisplayStyle.None;
                battleHudRoot.style.display = DisplayStyle.Flex;
                joined.OnMessage<string>("battle", OnBattleSnapshot);
                joined.OnMessage<BattleEventDto>("battleEvent", OnBattleEvent);
                joined.OnLeave += OnBattleLeave;

                ShowToast(fromPortal ? "传送成功，等待队友入场" : "已进入雪球竞技场，点击「准备」开赛");
            }
            catch (Exception ex)
            {
                if (this == null) return;
                LeaveBattleInternal(restoreTown: true);
                townEntryButton.text = "连接失败 · 重试";
                notice?.Invoke("传送失败，请在北门重新准备");
                Debug.LogError($"[PixeliveBattle] Failed to join battle room: {ex.Message}");
            }
        }

        private void LeaveBattleInternal(bool restoreTown)
        {
            if (battleRoom != null)
            {
                var r = battleRoom;
                battleRoom = null;
                r.OnLeave -= OnBattleLeave;
                _ = r.Leave(true);
            }
            inBattle = false;
            connecting = false;
            returnDeadline = 0;
            latest = null;
            DestroyArenaScene();

            if (battleHudRoot != null) battleHudRoot.style.display = DisplayStyle.None;
            if (centerOverlay != null) centerOverlay.style.display = DisplayStyle.None;
            if (townEntryButton != null)
            {
                townEntryButton.style.display = sceneArena == null ? DisplayStyle.None : DisplayStyle.Flex;
                townEntryButton.SetEnabled(true);
                townEntryButton.text = "进入雪球大战";
            }

            if (restoreTown && townCamera != null) townCamera.enabled = true;
            if (townUi != null) townUi.style.display = townUiDisplay;
            townCamera = null;
            townUi = null;
        }

        private void OnBattleLeave(int code)
        {
            if (!inBattle) return;
            bool finished = returnDeadline > 0;
            LeaveBattleInternal(restoreTown: true);
            if (!finished) portalNotice?.Invoke("竞技场连接已结束，可在北门重新准备");
        }

        private void OnBattleSnapshot(string raw)
        {
            if (!inBattle) return;
            try
            {
                var snapshot = JsonUtility.FromJson<BattleSnapshotDto>(raw);
                if (activeArena == null || snapshot?.config?.mapRevision != activeArena.MapRevision)
                {
                    Debug.LogWarning($"[PixeliveBattle] Map revision mismatch. Client: {activeArena?.MapRevision}, server: {snapshot?.config?.mapRevision}.");
                    LeaveBattleInternal(restoreTown: true);
                    townEntryButton.text = "地图版本不一致 · 重试";
                    portalNotice?.Invoke("竞技场地图版本不一致");
                    return;
                }
                latest = snapshot;
                if (snapshot.phase == PixeliveBattlePhases.Results)
                {
                    // Later packets may shorten the countdown but cannot extend it.
                    double deadline = Time.realtimeSinceStartupAsDouble + snapshot.timeRemainingMs / 1000.0;
                    returnDeadline = returnDeadline > 0 ? Math.Min(returnDeadline, deadline) : deadline;
                }
                else if (returnDeadline > 0)
                {
                    LeaveBattleInternal(restoreTown: true);
                    return;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PixeliveBattle] Bad snapshot JSON: {ex.Message}");
            }
        }

        private void OnBattleEvent(BattleEventDto ev)
        {
            if (ev == null) return;
            if (audioManager == null) audioManager = FindFirstObjectByType<PixeliveAudioManager>();

            switch (ev.type)
            {
                case "hit":
                    SpawnHitBurst(ev.x, ev.y);
                    if (actorVisuals.TryGetValue(ev.targetId ?? string.Empty, out var tv))
                        tv.HitFlashUntil = Time.time + 0.25f;
                    audioManager?.PlayUiClick();
                    break;
                case "shieldBreak":
                    SpawnHitBurst(ev.x, ev.y);
                    ShowToast("冰晶护盾挡下了一发雪球！");
                    audioManager?.PlayBellChime();
                    break;
                case "ko":
                    SpawnHitBurst(ev.x, ev.y);
                    ShowToast("击倒！+50 分");
                    audioManager?.PlayReadyComplete();
                    break;
                case "powerupPickup":
                    ShowToast($"拾取补给：{PixeliveBattleProtocol.PowerupDisplayName(ev.kind)} +5");
                    audioManager?.PlayBellChime();
                    break;
                case "matchStart":
                    ShowToast("雪球大战开始！");
                    audioManager?.PlayReadyComplete();
                    break;
                case "matchEnd":
                    ShowToast(ev.reason == "insufficient_players" ? "对手离场，比赛提前结算" : "时间到！比赛结算");
                    audioManager?.PlayReadyComplete();
                    break;
            }
        }

        private void OnReadyClicked()
        {
            if (fromPortal || battleRoom == null || latest?.phase != PixeliveBattlePhases.Waiting) return;
            var self = FindSelf();
            bool nextReady = self == null || !self.ready;
            _ = battleRoom.Send("setReady", new Dictionary<string, object> { { "ready", nextReady } });
        }

        private void ShowToast(string msg)
        {
            statusToast = msg;
            toastUntil = Time.time + 2.6f;
        }

        private BattlePlayerDto FindSelf()
        {
            if (latest?.players == null || battleRoom == null) return null;
            for (int i = 0; i < latest.players.Length; i++)
            {
                if (latest.players[i].id == battleRoom.SessionId) return latest.players[i];
            }
            return null;
        }

        private void BuildArenaScene()
        {
            if (sceneArena != null)
            {
                activeArena = sceneArena;
                battleCamera = Camera.main;
            }
            else
            {
                var prefab = Resources.Load<GameObject>(SnowbellArenaLayout.ResourcePath);
                if (prefab == null) throw new InvalidOperationException("Snowbell Arena prefab is missing.");
                activeArena = Instantiate(prefab, ArenaOffset, Quaternion.identity).GetComponent<SnowbellArenaLayout>();
                townCamera = Camera.main;
                if (townCamera != null) townCamera.enabled = false;
                battleCamera = new GameObject("Snowbell Arena Camera").AddComponent<Camera>();
                var town = FindFirstObjectByType<PixeliveWorld>();
                townUi = town != null ? town.GetComponent<UIDocument>()?.rootVisualElement : null;
                if (townUi != null)
                {
                    townUiDisplay = townUi.style.display;
                    townUi.style.display = DisplayStyle.None;
                }
            }

            if (battleCamera == null) throw new InvalidOperationException("Snowbell Arena needs a camera.");
            activeArena.Frame(battleCamera);
            arenaRoot = new GameObject("Battle actors and pickups");
            arenaRoot.transform.SetParent(activeArena.transform, false);
        }

        private void DestroyArenaScene()
        {
            standings?.Clear();
            actorVisuals.Clear();
            snowballVisuals.Clear();
            powerupVisuals.Clear();
            hitBursts.Clear();
            if (arenaRoot != null) Destroy(arenaRoot);
            arenaRoot = null;
            if (activeArena != null && activeArena != sceneArena)
            {
                if (battleCamera != null)
                {
                    battleCamera.enabled = false;
                    Destroy(battleCamera.gameObject);
                }
                Destroy(activeArena.gameObject);
            }
            activeArena = null;
            battleCamera = null;
        }

        private void SpawnHitBurst(float lx, float ly)
        {
            if (arenaRoot == null) return;
            var pos = PixeliveBattleProtocol.IsoProject(lx, ly);
            var go = new GameObject("HitBurst");
            go.transform.SetParent(arenaRoot.transform, false);
            go.transform.localPosition = new Vector3(pos.x, pos.y + 0.25f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5000;
            sr.sprite = (catalog != null && catalog.SnowHitFrames != null && catalog.SnowHitFrames.Length > 0)
                ? catalog.SnowHitFrames[0]
                : fallbackBallSprite;
            hitBursts.Add(new HitBurst { Go = go, Sr = sr, StartedAt = Time.time });
        }

        private void Update()
        {
            if (!inBattle) return;
            activeArena.Frame(battleCamera);
            HandleInput();
            SyncVisuals();
            UpdateHud();
            UpdateHitBursts();
        }

        private void HandleInput()
        {
            if (battleRoom == null) return;
            var kb = Keyboard.current;
            if (kb != null)
            {
                int ix = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0)
                       - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0);
                int iy = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0)
                       - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0);
                var move = new Vector2Int(Math.Sign(ix + iy), Math.Sign(iy - ix));
                if (move != Vector2Int.zero) lastFacing = new Vector2(move.x, move.y).normalized;

                if (Time.time >= nextMoveSendAt || move != lastMoveInput)
                {
                    lastMoveInput = move;
                    nextMoveSendAt = Time.time + SendInterval;
                    _ = battleRoom.Send("move", $"{move.x},{move.y}");
                }

                if (kb.rKey.wasPressedThisFrame) OnReadyClicked();
                if (kb.spaceKey.wasPressedThisFrame) TryThrow(lastFacing);
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && latest != null && latest.phase == PixeliveBattlePhases.Playing)
            {
                var self = FindSelf();
                if (self != null && self.alive && battleCamera != null)
                {
                    var mp = mouse.position.ReadValue();
                    var wp = battleCamera.ScreenToWorldPoint(new Vector3(mp.x, mp.y, -battleCamera.transform.position.z));
                    var local = activeArena.transform.InverseTransformPoint(wp);
                    var logicalTarget = PixeliveBattleProtocol.IsoUnproject(local);
                    var dir = logicalTarget - new Vector2(self.x, self.y);
                    if (dir.sqrMagnitude > 0.01f) TryThrow(dir.normalized);
                }
            }
        }

        private void TryThrow(Vector2 dir)
        {
            if (battleRoom == null || latest == null || latest.phase != PixeliveBattlePhases.Playing) return;
            if (Time.time < nextThrowAllowedAt) return;
            var self = FindSelf();
            if (self == null || !self.alive || self.ammo <= 0) return;

            nextThrowAllowedAt = Time.time + (self.rapidActive ? 0.22f : 0.45f);
            _ = battleRoom.Send("throw", new Dictionary<string, object> { { "dx", dir.x }, { "dy", dir.y } });
            if (actorVisuals.TryGetValue(self.id, out var av)) av.ThrowFlashUntil = Time.time + 0.2f;
        }

        private void SyncVisuals()
        {
            if (latest == null || arenaRoot == null) return;

            // Sync players
            scratchIds.Clear();
            if (latest.players != null)
            {
                foreach (var p in latest.players)
                {
                    scratchIds.Add(p.id);
                    if (!actorVisuals.TryGetValue(p.id, out var av))
                    {
                        av = CreateActorVisual(p);
                        actorVisuals[p.id] = av;
                    }
                    var pos = PixeliveBattleProtocol.IsoProject(p.x, p.y);
                    av.Root.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                    av.Body.sortingOrder = Mathf.RoundToInt(-pos.y * 100f) + 10;
                    av.Shadow.sortingOrder = av.Body.sortingOrder - 1;
                    av.Shield.sortingOrder = av.Body.sortingOrder + 1;
                    av.Shield.enabled = p.shieldActive && p.alive;
                    av.Body.enabled = p.alive;
                    av.Shadow.enabled = p.alive;
                    if (p.side != 0) av.Shadow.color = p.side == 1 ? new Color32(45,147,255,255) : new Color32(255,70,75,255);

                    var delta = new Vector2(p.x, p.y) - av.LastPos;
                    bool moving = delta.sqrMagnitude > 0.0004f;
                    av.LastPos = new Vector2(p.x, p.y);
                    if (moving) av.WalkTimer += Time.deltaTime * 8f;

                    if (av.Frames != null && av.Frames.Length >= 40)
                    {
                        int col = Time.time < av.HitFlashUntil ? 8 : (Time.time < av.ThrowFlashUntil ? 6 : (moving ? 1 + (Mathf.FloorToInt(av.WalkTimer) % 4) : 0));
                        av.Body.sprite = av.Frames[av.FacingRow * 10 + col];
                    }
                    av.Body.color = p.invulnActive ? new Color(1f, 1f, 1f, 0.55f) : (Time.time < av.HitFlashUntil ? new Color(1f, 0.5f, 0.5f, 1f) : Color.white);


                }
            }
            CleanupDict(actorVisuals, scratchIds, av => Destroy(av.Root));

            // Sync snowballs
            scratchIds.Clear();
            if (latest.snowballs != null)
            {
                Sprite ballSprite = (catalog != null && catalog.SnowballFlyFrames != null && catalog.SnowballFlyFrames.Length > 0)
                    ? catalog.SnowballFlyFrames[0]
                    : fallbackBallSprite;
                foreach (var b in latest.snowballs)
                {
                    scratchIds.Add(b.id);
                    if (!snowballVisuals.TryGetValue(b.id, out var sr))
                    {
                        var go = new GameObject($"SB_{b.id}");
                        go.transform.SetParent(arenaRoot.transform, false);
                        sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = ballSprite;
                        snowballVisuals[b.id] = sr;
                    }
                    var pos = PixeliveBattleProtocol.IsoProject(b.x, b.y);
                    sr.transform.localPosition = new Vector3(pos.x, pos.y + 0.35f, 0f);
                    sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f) + 20;
                }
            }
            CleanupDict(snowballVisuals, scratchIds, sr => Destroy(sr.gameObject));

            // Sync powerups
            scratchIds.Clear();
            if (latest.powerups != null)
            {
                foreach (var pu in latest.powerups)
                {
                    scratchIds.Add(pu.id);
                    if (!powerupVisuals.TryGetValue(pu.id, out var sr))
                    {
                        var go = new GameObject($"PU_{pu.id}");
                        go.transform.SetParent(arenaRoot.transform, false);
                        sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = catalog != null && catalog.PropGifts != null ? catalog.PropGifts : fallbackPowerupSprite;
                        powerupVisuals[pu.id] = sr;
                    }
                    var pos = PixeliveBattleProtocol.IsoProject(pu.x, pu.y);
                    float bob = Mathf.Sin(Time.time * 4f) * 0.08f;
                    sr.transform.localPosition = new Vector3(pos.x, pos.y + 0.2f + bob, 0f);
                    sr.color = PixeliveBattleProtocol.PowerupTint(pu.kind);
                    sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f) + 5;
                }
            }
            CleanupDict(powerupVisuals, scratchIds, sr => Destroy(sr.gameObject));
        }

        private ActorVisual CreateActorVisual(BattlePlayerDto p)
        {
            var rootGo = new GameObject($"BP_{p.id}");
            rootGo.transform.SetParent(arenaRoot.transform, false);

            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(rootGo.transform, false);
            var shadow = shadowGo.AddComponent<SpriteRenderer>();
            shadow.sprite = catalog != null && catalog.DecalCharShadow != null ? catalog.DecalCharShadow : fallbackBallSprite;
            shadow.color = new Color(0f, 0f, 0f, 0.35f);

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(rootGo.transform, false);
            var body = bodyGo.AddComponent<SpriteRenderer>();
            var frames = catalog != null ? catalog.GetCharacterFrames(p.roleId) : null;
            body.sprite = frames != null && frames.Length > 0 ? frames[0] : fallbackBallSprite;

            var shieldGo = new GameObject("Shield");
            shieldGo.transform.SetParent(rootGo.transform, false);
            shieldGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            var shield = shieldGo.AddComponent<SpriteRenderer>();
            shield.sprite = fallbackShieldSprite;
            shield.enabled = false;

            return new ActorVisual
            {
                Root = rootGo,
                Body = body,
                Shadow = shadow,
                Shield = shield,
                Frames = frames,
                LastPos = new Vector2(p.x, p.y),
            };
        }

        private void UpdateHitBursts()
        {
            for (int i = hitBursts.Count - 1; i >= 0; i--)
            {
                var hb = hitBursts[i];
                float age = Time.time - hb.StartedAt;
                if (age >= 0.32f)
                {
                    Destroy(hb.Go);
                    hitBursts.RemoveAt(i);
                    continue;
                }
                if (catalog != null && catalog.SnowHitFrames != null && catalog.SnowHitFrames.Length > 0)
                {
                    int idx = Mathf.Min(catalog.SnowHitFrames.Length - 1, Mathf.FloorToInt((age / 0.32f) * catalog.SnowHitFrames.Length));
                    hb.Sr.sprite = catalog.SnowHitFrames[idx];
                }
            }
        }

        private void AddStandingRow(bool highlight, bool header, params string[] columns)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.height = header ? 36f : 44f;
            row.style.backgroundColor = highlight ? (Color)new Color32(45, 85, 111, 255)
                : (Color)new Color32(27, 46, 72, 255);
            row.style.marginBottom = 2f;
            var color = highlight ? new Color32(255, 214, 127, 255)
                : header ? new Color32(165, 200, 228, 255) : new Color32(235, 245, 255, 255);
            for (int i = 0; i < columns.Length; i++)
            {
                var label = MakeHudLabel(columns[i], header ? 17f : 20f, color);
                label.enableRichText = false;
                label.style.width = i == 1 ? 324f : 84f;
                label.style.unityTextAlign = i == 1 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                label.style.overflow = Overflow.Hidden;
                row.Add(label);
            }
            standings.Add(row);
        }

        private void ShowFinalStandings()
        {
            // The server freezes this order at match end, including its tie-breaks.
            if (standings.childCount != 0 || latest.leaderboard == null || battleRoom == null) return;
            var mine = Array.Find(latest.leaderboard, entry => entry.id == battleRoom.SessionId);
            if (mine == null)
            {
                overlayTitle.text = "比赛结束";
                overlayBody.text = "本局战绩";
            }
            else
            {
                bool won = mine.side == 0 ? mine.rank == 1 : mine.side == 1 ? latest.blue > latest.red : latest.red > latest.blue;
                overlayTitle.text = mine.side != 0 && latest.red == latest.blue ? "平局" : won ? "胜利" : "失败";
                overlayTitle.style.color = won ? (Color)new Color32(255, 206, 104, 255) : (Color)new Color32(255, 154, 149, 255);
                overlayBody.text = $"第 {mine.rank} 名 / 共 {latest.leaderboard.Length} 人    {mine.score} 分    命中 {mine.hits}    击倒 {mine.kos}    阵亡 {mine.deaths}";
            }
            if (mine != null && mine.side != 0) overlayBody.text = $"蓝队 {latest.blue}  ·  红队 {latest.red}     个人 {mine.score} 分";
            AddStandingRow(false, true, "排名", "玩家", "积分", "命中", "击倒", "阵亡");
            foreach (var entry in latest.leaderboard)
            {
                bool local = entry.id == battleRoom.SessionId;
                AddStandingRow(local, false, entry.rank.ToString(), (entry.side == 1 ? "蓝 " : entry.side == 2 ? "红 " : "") + (local ? "我 " : entry.id.StartsWith("cpu-") ? "AI " : "") + entry.name,
                    entry.score.ToString(), entry.hits.ToString(), entry.kos.ToString(), entry.deaths.ToString());
            }
        }

        private void UpdateHud()
        {
            if (latest == null) return;
            phaseLabel.text = PixeliveBattlePhases.DisplayLabel(latest.phase);
            bool results = latest.phase == PixeliveBattlePhases.Results;
            int seconds = results
                ? (int)Math.Ceiling(returnDeadline - Time.realtimeSinceStartupAsDouble)
                : Mathf.CeilToInt(latest.timeRemainingMs / 1000f);
            if (results && seconds <= 0)
            {
                LeaveBattleInternal(restoreTown: true);
                return;
            }
            timerLabel.text = $"{seconds}s";
            hudReturnBtn.style.display = results ? DisplayStyle.None : DisplayStyle.Flex;
            countLabel.text = $"{latest.playerCount}/{latest.maxPlayers}";
            toastLabel.text = Time.time < toastUntil ? statusToast : string.Empty;

            var self = FindSelf();
            if (self != null)
            {
                hpLabel.text = self.alive ? $"生命: {self.hp}/{self.maxHp}" : $"复活中: {Mathf.CeilToInt(self.respawnInMs / 1000f)}s";
                ammoLabel.text = $"雪球: {self.ammo}/{self.maxAmmo}";
                string buffs = string.Empty;
                if (self.shieldActive) buffs += "[护盾] ";
                if (self.rapidActive) buffs += "[疾速] ";
                buffLabel.text = string.IsNullOrEmpty(buffs) ? "WASD 移动 / 左键或空格 投掷" : $"增益: {buffs}";
            }

            lbPanel.style.display = results ? DisplayStyle.None : DisplayStyle.Flex;
            if (!results && standings.childCount > 0) standings.Clear();
            centerOverlay.style.width = results ? 808f : 560f;
            centerOverlay.style.top = results ? 155f : 240f;
            if (!results && latest.leaderboard != null && latest.leaderboard.Length > 0)
            {
                var lines = new List<string>(latest.leaderboard.Length);
                foreach (var e in latest.leaderboard)
                {
                    lines.Add($"#{e.rank} {(e.side == 1 ? "蓝 " : e.side == 2 ? "红 " : "")}{e.name}  {e.score}分 ({e.kos}/{e.deaths})");
                }
                leaderboardText.text = (self != null && self.side != 0 ? $"蓝 {latest.blue}  :  {latest.red} 红   我方{(self.side == 1 ? "蓝" : "红")}\n" : "") + string.Join("\n", lines);
            }

            bool hideActionBtn = results || (fromPortal && latest.phase == PixeliveBattlePhases.Waiting);
            readyButton.style.display = hideActionBtn ? DisplayStyle.None : DisplayStyle.Flex;
            returnTownBtn.style.marginLeft = hideActionBtn ? 0f : 16f;
            if (latest.phase == PixeliveBattlePhases.Waiting)
            {
                centerOverlay.style.display = DisplayStyle.Flex;
                overlayTitle.style.color = (Color)new Color32(255, 202, 97, 255);
                overlayTitle.text = "雪球竞技场 — 等待开始";
                overlayBody.text = fromPortal ? $"等待队友入场 · {latest.playerCount}/{latest.maxPlayers}" : $"当前 {latest.playerCount}/{latest.maxPlayers} 人（至少 {latest.minPlayers} 人可开赛）。点击准备或按 [R] 立即准备。";
                readyButton.text = (self != null && self.ready) ? "取消准备" : "准备";
                returnTownBtn.text = sceneArena == null ? "返回小镇" : "退出房间";
            }
            else if (results)
            {
                centerOverlay.style.display = DisplayStyle.Flex;
                ShowFinalStandings();
                returnTownBtn.text = sceneArena == null ? $"返回小镇（{seconds} 秒后自动返回）" : $"退出房间（{seconds} 秒）";
            }
            else
            {
                centerOverlay.style.display = DisplayStyle.None;
                returnTownBtn.text = sceneArena == null ? "返回小镇" : "退出房间";
            }
        }

        private void CleanupDict<T>(Dictionary<string, T> dict, HashSet<string> keep, Action<T> destroy)
        {
            staleIds.Clear();
            foreach (var k in dict.Keys)
            {
                if (!keep.Contains(k)) staleIds.Add(k);
            }
            foreach (var id in staleIds)
            {
                destroy(dict[id]);
                dict.Remove(id);
            }
        }
    }
}
