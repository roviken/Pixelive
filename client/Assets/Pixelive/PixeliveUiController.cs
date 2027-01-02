using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Pixelive
{
    public readonly struct LandmarkPromptViewModel
    {
        public readonly bool Visible;
        public readonly string LandmarkId;
        public readonly string PromptText;
        public readonly bool Enabled;
        public readonly string DisabledReason;

        public LandmarkPromptViewModel(bool visible, string landmarkId, string promptText, bool enabled, string disabledReason = null)
        {
            Visible = visible;
            LandmarkId = landmarkId;
            PromptText = promptText;
            Enabled = enabled;
            DisabledReason = disabledReason ?? string.Empty;
        }
    }

    /// <summary>
    /// 8-player Pixelive P02 UI built on UI Toolkit matching #12 UI spec:
    /// - 1920x1080 proportional scaling (Expand) with 48px safe area inset.
    /// - Independent dual counters: Top-left "小镇 {n}/8" and bottom-center "雪球竞技场 {r}/8" (unsynced "—").
    /// - 8-player overhead nickname avoidance (Self > Interaction > Distance > StableId), 3 rows + left/right leader lines + "+N" expandable list.
    /// - Top-right audio mute button with vector icon + text (zero emoji tofu) and WebGL first-gesture capture.
    /// - Landmark interaction prompt (nearest target, actual key [E], anti-double-click, auto-hide on leave) & dismissible card.
    /// - Bundled SIL OFL 1.1 Noto Sans SC Regular font on every element; strict Chinese IME composition guard.
    /// </summary>
    public sealed class PixeliveUiController : IDisposable
    {
        public const int RefWidth = 1920;
        public const int RefHeight = 1080;
        public const float SafeInset = 48f;
        public const float SafeContentWidth = RefWidth - SafeInset * 2f;

        // Palette
        public static readonly Color NightBlue = new Color32(11, 28, 54, 255);        // #0B1C36
        public static readonly Color NightBluePanel = new Color32(11, 28, 54, 238);
        public static readonly Color CreamWhite = new Color32(255, 240, 203, 255);    // #FFF0CB
        public static readonly Color Gold = new Color32(255, 202, 97, 255);           // #FFCA61
        public static readonly Color DarkButtonText = new Color32(33, 26, 32, 255);   // #211A20
        public static readonly Color DisabledBg = new Color32(42, 59, 84, 255);       // #2A3B54 (opaque)
        public static readonly Color DisabledText = new Color32(255, 240, 203, 255);  // #FFF0CB
        public static readonly Color DisabledBorder = new Color32(143, 163, 190, 255);// #8FA3BE
        public static readonly Color ErrorTint = new Color32(255, 138, 128, 255);
        public static readonly Color WarnTint = new Color32(255, 214, 122, 255);
        public static readonly Color SuccessTint = new Color32(148, 235, 186, 255);
        public static readonly Color BotTint = new Color32(138, 226, 255, 255);
        public static readonly Color AgentTint = new Color32(204, 174, 255, 255);

        public const float BodyFontSize = 26f;
        public const float TitleFontSize = 44f;
        public const float ButtonFontSize = 30f;
        public const float WorldNicknameFontSize = 19f;
        public const string RareHanHintText = "可用（生僻字框显□，头顶显?，原名保留）";

        private readonly UIDocument document;
        private readonly PanelSettings panelSettings;
        private readonly PixeliveEntryStateMachine stateMachine;
        private readonly Font cjkFont;
        private readonly FontDefinition cjkFontDef;
        private readonly bool hasCjkFont;
        private readonly Func<int, bool> fontGlyphChecker;

        private VisualElement root;
        private VisualElement worldUiLayer;
        private VisualElement worldLeaderLayer;
        private VisualElement worldLabelLayer;
        private VisualElement worldBadgeLayer;
        private VisualElement worldPopoverLayer;
        private VisualElement titleBackdrop;
        private VisualElement roleSelectBackdrop;
        private VisualElement safeFrame;
        private VisualElement modalBackdrop;

        private struct OverflowMemberSnapshot
        {
            public string PlayerId;
            public string FullName;
            public string ActorKind;
            public string RoleId;
            public bool IsReadySeated;
        }

        // 8-player WorldUI nickname avoidance cache
        private readonly PixeliveNicknameLayoutSolver nicknameSolver = new PixeliveNicknameLayoutSolver();
        private readonly Dictionary<string, Label> nicknameLabels = new Dictionary<string, Label>();
        private readonly List<VisualElement> leaderLines = new List<VisualElement>();
        private readonly List<Button> overflowBadges = new List<Button>();
        private readonly List<int> overflowBadgeCounts = new List<int>();
        private readonly HashSet<string> activeNicknameIds = new HashSet<string>();
        private readonly List<string> staleNicknameIds = new List<string>();
        private readonly List<Rect> hudExclusionScratch = new List<Rect>(8);
        private readonly List<PixeliveNicknameInput> nicknameInputsBuffer = new List<PixeliveNicknameInput>(8);
        private readonly List<Label> centeredNicknameScratch = new List<Label>(8);
        private readonly List<float> centeredAnchorXScratch = new List<float>(8);
        private string expandedNicknamePlayerId;
        private string openOverflowClusterKey;
        private bool hasOverflowPopoverContent;
        private string lastOverflowPopoverKey;
        private readonly List<OverflowMemberSnapshot> lastOverflowPopoverMembers = new List<OverflowMemberSnapshot>(8);
        private VisualElement overflowPopover;
        private Label overflowPopoverTitle;
        private VisualElement overflowPopoverList;

        // Global top-right sound button (Title + RoleSelect + InTown)
        private Button soundButton;
        private VisualElement soundIconSlash;
        private VisualElement soundIconWave1;
        private VisualElement soundIconWave2;
        private Label soundButtonText;
        private bool currentMuted;

        // Title screen
        private VisualElement titleScreen;
        private Button startButton;

        // RoleSelect screen
        private VisualElement roleSelectScreen;
        private VisualElement rolePanel;
        private Button backButton;
        private Button boyCard;
        private Label boyCheck;
        private Button girlCard;
        private Label girlCheck;
        private TextField nicknameField;
        private Label nicknameHintLabel;
        private Button joinButton;
        private PixeliveTailorShopView tailorShop;
        private PixeliveTailorComposer tailorComposer;
        private PixeliveTailorCard tailorCard;

        // InTown HUD
        private VisualElement townScreen;
        private VisualElement roomBar;
        private Label roomBarLabel;
        private Button returnRoleSelectButton;
        private VisualElement statusRow;
        private Label statusLineLabel;
        private Button readyButton;

        // Landmark prompt & info card (local, dismissible, no rewards)
        private Button landmarkPromptButton;
        private VisualElement landmarkCard;
        private Label landmarkCardTitle;
        private Label landmarkCardBody;
        private Label landmarkCardFooter;
        private Button landmarkCardCloseButton;
        private string currentPromptLandmarkId;
        private bool isLandmarkCardOpen;

        // Toast banner
        private VisualElement toastBanner;
        private Label toastLabel;
        private float toastHideAt;

        // Modal (Disconnect / Error)
        private Label modalTitleLabel;
        private Label modalMessageLabel;
        private Button modalRetryButton;
        private Button modalBackButton;

        // IME & input guard state
        private Keyboard subscribedKeyboard;
        private bool isImeComposing;
        private float imeCommitCooldownUntil;
        private bool isNicknameFocused;
        private bool isModalVisible;
        private bool lastTargetReadyOnClick;

        public bool IsImeComposing => isImeComposing || Time.unscaledTime < imeCommitCooldownUntil;
        public bool IsTextInputFocused => isNicknameFocused || talking || IsImeComposing;
        public bool IsModalVisible => isModalVisible;
        public bool IsLandmarkCardOpen => isLandmarkCardOpen;
        public bool HasBundledCjkFont => hasCjkFont;

        public event Action<string, string> OnJoinRequested;
        public event Action OnLeaveRequested;
        public event Action<bool> OnReadyToggleRequested;
        public event Action OnRetryRequested;
        public event Action<string> OnLandmarkInteractRequested;
        public event Action OnMuteToggleRequested;
        public event Action OnUserGestureDetected;
        public event Action OnUiClickFeedback;

        public PixeliveUiController(GameObject host, PixeliveEntryStateMachine stateMachine)
        {
            this.stateMachine = stateMachine;

            cjkFont = Resources.Load<Font>("Fonts/NotoSansSC-Regular");
            hasCjkFont = cjkFont != null;
            if (hasCjkFont)
            {
                cjkFontDef = FontDefinition.FromFont(cjkFont);
            }
            else
            {
                Debug.LogWarning("[Pixelive P02] Resources/Fonts/NotoSansSC-Regular not found; falling back to default theme font.");
            }
            fontGlyphChecker = HasRenderableGlyph;

            panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            panelSettings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("PixeliveTheme");
            panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panelSettings.referenceResolution = new Vector2Int(RefWidth, RefHeight);
            panelSettings.screenMatchMode = PanelScreenMatchMode.Expand;

            document = host.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;

            root = document.rootVisualElement;
            root.style.flexGrow = 1;
            root.style.width = Length.Percent(100);
            root.style.height = Length.Percent(100);
            root.style.justifyContent = Justify.Center;
            root.style.alignItems = Align.Center;
            root.pickingMode = PickingMode.Ignore;
            ApplyFont(root);

            // Global first-gesture detection for WebGL audio unlock
            root.RegisterCallback<PointerDownEvent>(_ => OnUserGestureDetected?.Invoke(), TrickleDown.TrickleDown);
            root.RegisterCallback<KeyDownEvent>(_ => OnUserGestureDetected?.Invoke(), TrickleDown.TrickleDown);

            // 1. WorldUI layers (strict z-order: leader lines -> nickname labels -> +N badges)
            worldUiLayer = CreateFullLayer(PickingMode.Position);
            worldUiLayer.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button == 0 && e.target == worldUiLayer && !isModalVisible)
                    OnTownClick?.Invoke(e.position);
            });
            ApplyFont(worldUiLayer);
            worldLeaderLayer = CreateFullLayer(PickingMode.Ignore);
            worldLabelLayer = CreateFullLayer(PickingMode.Ignore);
            worldBadgeLayer = CreateFullLayer(PickingMode.Ignore);
            worldUiLayer.Add(worldLeaderLayer);
            worldUiLayer.Add(worldLabelLayer);
            worldUiLayer.Add(worldBadgeLayer);
            root.Add(worldUiLayer);

            // 2. Full-viewport backdrops directly on root (no seams on ultrawide)
            titleBackdrop = CreateFullLayer(PickingMode.Position);
            titleBackdrop.style.backgroundColor = new Color(11f / 255f, 28f / 255f, 54f / 255f, 168f / 255f);
            root.Add(titleBackdrop);

            roleSelectBackdrop = CreateFullLayer(PickingMode.Position);
            roleSelectBackdrop.style.backgroundColor = new Color(11f / 255f, 28f / 255f, 54f / 255f, 192f / 255f);
            root.Add(roleSelectBackdrop);

            // 3. Logical 1920x1080 safe-area frame (48px inset)
            safeFrame = new VisualElement();
            safeFrame.style.width = RefWidth;
            safeFrame.style.height = RefHeight;
            safeFrame.style.paddingLeft = SafeInset;
            safeFrame.style.paddingRight = SafeInset;
            safeFrame.style.paddingTop = SafeInset;
            safeFrame.style.paddingBottom = SafeInset;
            safeFrame.style.position = Position.Relative;
            safeFrame.pickingMode = PickingMode.Ignore;
            ApplyFont(safeFrame);
            root.Add(safeFrame);

            BuildTitleScreen();
            BuildRoleSelectScreen();
            BuildTownHud();
            BuildGlobalSoundButton();

            // 4. L-03 / P2-POPOVER-Z: World popover overlay placed strictly ABOVE worldUiLayer & safeFrame HUD
            // and strictly BELOW modalBackdrop (disconnect/error modal).
            worldPopoverLayer = CreateFullLayer(PickingMode.Ignore);
            worldPopoverLayer.style.opacity = 1f;
            ApplyFont(worldPopoverLayer);
            BuildOverflowPopover();
            root.Add(worldPopoverLayer);

            // 5. Full-viewport disconnect modal backdrop directly on root blocking all underlying input
            BuildDisconnectModal();
            EnsureOverflowPopoverZOrder();

            AttachImeTracking();
            this.stateMachine.StateChanged += HandleStateChanged;
            RefreshRoleCards();
            HandleStateChanged(this.stateMachine.State, this.stateMachine.State);
        }

        public void ApplyFont(VisualElement el)
        {
            if (el == null || !hasCjkFont) return;
            el.style.unityFontDefinition = cjkFontDef;
            el.style.unityFont = cjkFont;
        }

        private void BuildGlobalSoundButton()
        {
            soundButton = new Button(() =>
            {
                OnUserGestureDetected?.Invoke();
                OnMuteToggleRequested?.Invoke();
            });
            soundButton.style.position = Position.Absolute;
            soundButton.style.right = SafeInset;
            soundButton.style.top = SafeInset;
            soundButton.style.width = 176f;
            soundButton.style.height = 68f;
            soundButton.style.flexDirection = FlexDirection.Row;
            soundButton.style.justifyContent = Justify.Center;
            soundButton.style.alignItems = Align.Center;
            soundButton.style.paddingLeft = 14f;
            soundButton.style.paddingRight = 14f;
            ApplyPanelBorder(soundButton, NightBluePanel, Gold, 3f, 12f);
            ApplyFont(soundButton);
            AttachPressOffset(soundButton);

            // Geometric speaker icon (pure VisualElement shapes -> zero emoji missing-glyph risk in NotoSansSC)
            var iconBox = new VisualElement();
            iconBox.style.width = 30f;
            iconBox.style.height = 24f;
            iconBox.style.position = Position.Relative;
            iconBox.style.marginRight = 10f;
            iconBox.pickingMode = PickingMode.Ignore;

            var speakerBody = new VisualElement();
            speakerBody.style.position = Position.Absolute;
            speakerBody.style.left = 2f;
            speakerBody.style.top = 7f;
            speakerBody.style.width = 7f;
            speakerBody.style.height = 10f;
            speakerBody.style.backgroundColor = CreamWhite;
            speakerBody.pickingMode = PickingMode.Ignore;
            iconBox.Add(speakerBody);

            var speakerCone = new VisualElement();
            speakerCone.style.position = Position.Absolute;
            speakerCone.style.left = 8f;
            speakerCone.style.top = 3f;
            speakerCone.style.width = 7f;
            speakerCone.style.height = 18f;
            speakerCone.style.backgroundColor = CreamWhite;
            speakerCone.style.borderTopLeftRadius = 2f;
            speakerCone.style.borderBottomLeftRadius = 2f;
            speakerCone.pickingMode = PickingMode.Ignore;
            iconBox.Add(speakerCone);

            soundIconWave1 = new VisualElement();
            soundIconWave1.style.position = Position.Absolute;
            soundIconWave1.style.left = 19f;
            soundIconWave1.style.top = 6f;
            soundIconWave1.style.width = 3f;
            soundIconWave1.style.height = 12f;
            soundIconWave1.style.backgroundColor = Gold;
            soundIconWave1.pickingMode = PickingMode.Ignore;
            iconBox.Add(soundIconWave1);

            soundIconWave2 = new VisualElement();
            soundIconWave2.style.position = Position.Absolute;
            soundIconWave2.style.left = 24f;
            soundIconWave2.style.top = 3f;
            soundIconWave2.style.width = 3f;
            soundIconWave2.style.height = 18f;
            soundIconWave2.style.backgroundColor = Gold;
            soundIconWave2.pickingMode = PickingMode.Ignore;
            iconBox.Add(soundIconWave2);

            soundIconSlash = new VisualElement();
            soundIconSlash.style.position = Position.Absolute;
            soundIconSlash.style.left = 1f;
            soundIconSlash.style.top = 10f;
            soundIconSlash.style.width = 28f;
            soundIconSlash.style.height = 3f;
            soundIconSlash.style.backgroundColor = ErrorTint;
            soundIconSlash.style.rotate = new Rotate(new Angle(-36f, AngleUnit.Degree));
            soundIconSlash.style.display = DisplayStyle.None;
            soundIconSlash.pickingMode = PickingMode.Ignore;
            iconBox.Add(soundIconSlash);

            soundButtonText = new Label("声音 开");
            soundButtonText.style.fontSize = 24f;
            soundButtonText.style.color = CreamWhite;
            soundButtonText.style.unityFontStyleAndWeight = FontStyle.Bold;
            soundButtonText.pickingMode = PickingMode.Ignore;
            ApplyFont(soundButtonText);

            soundButton.Add(iconBox);
            soundButton.Add(soundButtonText);
            safeFrame.Add(soundButton);
            SetMutedVisual(false);
        }

        public void SetMutedVisual(bool muted)
        {
            currentMuted = muted;
            if (soundButton == null) return;
            soundButtonText.text = muted ? "静音" : "声音 开";
            soundButtonText.style.color = muted ? ErrorTint : CreamWhite;
            soundIconWave1.style.display = muted ? DisplayStyle.None : DisplayStyle.Flex;
            soundIconWave2.style.display = muted ? DisplayStyle.None : DisplayStyle.Flex;
            soundIconSlash.style.display = muted ? DisplayStyle.Flex : DisplayStyle.None;
            ApplyPanelBorder(soundButton, NightBluePanel, muted ? DisabledBorder : Gold, 3f, 12f);
        }

        private void BuildTitleScreen()
        {
            titleScreen = CreateSafeLayer(PickingMode.Ignore);
            titleScreen.style.backgroundColor = Color.clear;

            var titleBox = new VisualElement();
            titleBox.style.position = Position.Absolute;
            titleBox.style.left = (SafeContentWidth - 720f) * 0.5f;
            titleBox.style.top = 300f - 120f - SafeInset;
            titleBox.style.width = 720f;
            titleBox.style.height = 240f;
            titleBox.style.justifyContent = Justify.Center;
            titleBox.style.alignItems = Align.Center;
            ApplyPanelBorder(titleBox, NightBluePanel, Gold, 4f, 16f);

            var titleLabel = new Label("PIXELIVE");
            titleLabel.style.fontSize = TitleFontSize;
            titleLabel.style.color = CreamWhite;
            titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            titleLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            ApplyFont(titleLabel);

            var subtitleLabel = new Label("冬夜小镇 · 8 人广场与北门准备");
            subtitleLabel.style.fontSize = BodyFontSize;
            subtitleLabel.style.color = Gold;
            subtitleLabel.style.marginTop = 16f;
            subtitleLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            ApplyFont(subtitleLabel);

            titleBox.Add(titleLabel);
            titleBox.Add(subtitleLabel);
            titleScreen.Add(titleBox);

            startButton = CreateStyledButton("开始游戏", primary: true, 440f, 96f, () =>
            {
                OnUserGestureDetected?.Invoke();
                OnUiClickFeedback?.Invoke();
                stateMachine.GoToRoleSelect();
            });
            startButton.style.position = Position.Absolute;
            startButton.style.left = (SafeContentWidth - 440f) * 0.5f;
            startButton.style.bottom = 96f - SafeInset;
            titleScreen.Add(startButton);

            safeFrame.Add(titleScreen);
        }

        private void BuildRoleSelectScreen()
        {
            tailorComposer = new PixeliveTailorComposer();
            tailorCard = PixeliveTailorSave.Load();
            stateMachine.ApplyTailorCard(tailorCard);

            roleSelectScreen = CreateFullLayer(PickingMode.Position);
            roleSelectScreen.style.backgroundColor = new Color(16f / 255f, 19f / 255f, 41f / 255f, 1f);
            roleSelectBackdrop.style.backgroundColor = new Color(16f / 255f, 19f / 255f, 41f / 255f, 1f);
            roleSelectBackdrop.pickingMode = PickingMode.Ignore;

            tailorShop = new PixeliveTailorShopView(
                tailorComposer,
                ApplyFont,
                ApplyPanelBorder,
                () => OnUiClickFeedback?.Invoke());
            tailorShop.Root.style.position = Position.Absolute;
            tailorShop.Root.style.left = 0f;
            tailorShop.Root.style.top = 0f;
            tailorShop.Root.style.right = 0f;
            tailorShop.Root.style.bottom = 0f;
            tailorShop.Bind(tailorCard, openCardIfSaved: true);
            tailorShop.BackRequested += () =>
            {
                if (stateMachine.IsBusy) return;
                OnUiClickFeedback?.Invoke();
                stateMachine.GoToTitle();
            };
            tailorShop.JoinRequested += () =>
            {
                OnUserGestureDetected?.Invoke();
                TrySubmitJoin();
            };
            tailorShop.CardChanged += SyncTailorCardToState;
            roleSelectScreen.Add(tailorShop.Root);

            nicknameField = tailorShop.NicknameField;
            nicknameHintLabel = tailorShop.HintLabel;
            joinButton = tailorShop.JoinButton;
            backButton = tailorShop.BackButton;
            WireNicknameField();
            RestyleTailorNicknameField();
            root.Add(roleSelectScreen);
        }

        private void WireNicknameField()
        {
            if (nicknameField == null) return;
            nicknameField.value = stateMachine.Nickname;
            nicknameField.style.fontSize = BodyFontSize;
            nicknameField.style.color = DarkButtonText;
            ApplyFont(nicknameField);
            var textInput = nicknameField.Q(className: TextField.inputUssClassName);
            if (textInput != null)
            {
                ApplyFont(textInput);
                textInput.style.backgroundColor = CreamWhite;
                textInput.style.color = DarkButtonText;
                textInput.style.fontSize = BodyFontSize;
            }
            var textElem = nicknameField.Q<TextElement>();
            if (textElem != null) ApplyFont(textElem);

            nicknameField.RegisterCallback<FocusInEvent>(_ => isNicknameFocused = true);
            nicknameField.RegisterCallback<FocusOutEvent>(_ =>
            {
                isNicknameFocused = false;
                if (!isImeComposing) UpdateNicknameHint(nicknameField.value, forceShowError: false);
            });
            nicknameField.RegisterValueChangedCallback(evt =>
            {
                stateMachine.SetNickname(evt.newValue);
                if (tailorCard != null) tailorCard.Nickname = evt.newValue;
                if (!isImeComposing)
                {
                    UpdateNicknameHint(evt.newValue, forceShowError: false);
                }
            });
            nicknameField.RegisterCallback<KeyDownEvent>(OnNicknameKeyDown, TrickleDown.TrickleDown);
        }

        private void RestyleTailorNicknameField()
        {
            if (nicknameField == null) return;
            nicknameField.style.fontSize = 15f;
            nicknameField.style.color = CreamWhite;
            var textInput = nicknameField.Q(className: TextField.inputUssClassName);
            if (textInput != null)
            {
                ApplyFont(textInput);
                textInput.style.backgroundColor = new Color(11f / 255f, 14f / 255f, 33f / 255f, 0.72f);
                textInput.style.color = CreamWhite;
                textInput.style.fontSize = 15f;
            }
        }

        private void SyncTailorCardToState()
        {
            if (tailorShop == null) return;
            tailorCard = PixeliveAppearanceCatalog.SanitizeCard(tailorShop.CurrentCard);
            stateMachine.ApplyTailorCard(tailorCard);
        }

        private Button BuildRoleCard(
            string roleId,
            Color32 accent,
            string title,
            string tag,
            float left,
            float top,
            out Label checkBadge)
        {
            var card = new Button(() =>
            {
                if (stateMachine.IsBusy) return;
                OnUserGestureDetected?.Invoke();
                OnUiClickFeedback?.Invoke();
                stateMachine.SelectRole(roleId);
                RefreshRoleCards();
            });
            card.style.position = Position.Absolute;
            card.style.left = left;
            card.style.top = top;
            card.style.width = 320f;
            card.style.height = 352f;
            card.style.paddingTop = 20f;
            card.style.paddingBottom = 20f;
            card.style.paddingLeft = 16f;
            card.style.paddingRight = 16f;
            card.style.justifyContent = Justify.SpaceBetween;
            card.style.alignItems = Align.Center;
            ApplyPanelBorder(card, NightBlue, CreamWhite, 3f, 14f);
            ApplyFont(card);
            AttachPressOffset(card);

            var badge = new Label("✓");
            badge.style.position = Position.Absolute;
            badge.style.right = 14f;
            badge.style.top = 10f;
            badge.style.fontSize = ButtonFontSize;
            badge.style.color = Gold;
            badge.style.unityFontStyleAndWeight = FontStyle.Bold;
            ApplyFont(badge);
            card.Add(badge);
            checkBadge = badge;

            var swatch = new VisualElement();
            swatch.style.width = 160f;
            swatch.style.height = 180f;
            swatch.style.marginTop = 24f;
            swatch.style.backgroundColor = (Color)accent;
            swatch.style.borderTopWidth = 3f;
            swatch.style.borderRightWidth = 3f;
            swatch.style.borderBottomWidth = 3f;
            swatch.style.borderLeftWidth = 3f;
            swatch.style.borderTopColor = CreamWhite;
            swatch.style.borderRightColor = CreamWhite;
            swatch.style.borderBottomColor = CreamWhite;
            swatch.style.borderLeftColor = CreamWhite;
            swatch.style.borderTopLeftRadius = 12f;
            swatch.style.borderTopRightRadius = 12f;
            swatch.style.borderBottomLeftRadius = 12f;
            swatch.style.borderBottomRightRadius = 12f;
            swatch.style.justifyContent = Justify.Center;
            swatch.style.alignItems = Align.Center;

            var tagLabel = new Label(tag);
            tagLabel.style.fontSize = ButtonFontSize;
            tagLabel.style.color = NightBlue;
            tagLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            ApplyFont(tagLabel);
            swatch.Add(tagLabel);
            card.Add(swatch);

            var nameLabel = new Label(title);
            nameLabel.style.fontSize = BodyFontSize;
            nameLabel.style.color = CreamWhite;
            nameLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            nameLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            ApplyFont(nameLabel);
            card.Add(nameLabel);

            return card;
        }

        private void BuildTownHud()
        {
            townScreen = CreateSafeLayer(PickingMode.Ignore);

            // Top-left room bar: "小镇 {n}/8 · {roomId}" + clean "返回选角" exit
            roomBar = new VisualElement();
            roomBar.style.position = Position.Absolute;
            roomBar.style.left = 0f;
            roomBar.style.top = 0f;
            roomBar.style.width = 560f;
            roomBar.style.height = 84f;
            roomBar.style.flexDirection = FlexDirection.Row;
            roomBar.style.alignItems = Align.Center;
            roomBar.style.justifyContent = Justify.SpaceBetween;
            roomBar.style.paddingLeft = 20f;
            roomBar.style.paddingRight = 12f;
            ApplyPanelBorder(roomBar, NightBluePanel, Gold, 3f, 12f);

            roomBarLabel = new Label("小镇 —/8");
            roomBarLabel.style.fontSize = BodyFontSize;
            roomBarLabel.style.color = CreamWhite;
            roomBarLabel.style.flexShrink = 1;
            ApplyFont(roomBarLabel);
            roomBar.Add(roomBarLabel);

            returnRoleSelectButton = CreateStyledButton("返回选角", primary: false, 148f, 58f, () =>
            {
                if (!stateMachine.IsBusy)
                {
                    OnUiClickFeedback?.Invoke();
                    OnLeaveRequested?.Invoke();
                }
            });
            returnRoleSelectButton.style.fontSize = 23f;
            roomBar.Add(returnRoleSelectButton);
            townScreen.Add(roomBar);

            // Top-center subtle toast banner (ready notices / landmark broadcasts / ack errors)
            toastBanner = new VisualElement();
            toastBanner.style.position = Position.Absolute;
            toastBanner.style.left = (SafeContentWidth - 620f) * 0.5f;
            toastBanner.style.top = 10f;
            toastBanner.style.width = 620f;
            toastBanner.style.minHeight = 56f;
            toastBanner.style.paddingLeft = 20f;
            toastBanner.style.paddingRight = 20f;
            toastBanner.style.paddingTop = 10f;
            toastBanner.style.paddingBottom = 10f;
            toastBanner.style.justifyContent = Justify.Center;
            toastBanner.style.alignItems = Align.Center;
            toastBanner.style.display = DisplayStyle.None;
            toastBanner.pickingMode = PickingMode.Ignore;
            ApplyPanelBorder(toastBanner, NightBluePanel, Gold, 2f, 10f);

            toastLabel = new Label();
            toastLabel.style.fontSize = 23f;
            toastLabel.style.color = CreamWhite;
            toastLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            toastLabel.style.whiteSpace = WhiteSpace.Normal;
            toastLabel.pickingMode = PickingMode.Ignore;
            ApplyFont(toastLabel);
            toastBanner.Add(toastLabel);
            townScreen.Add(toastBanner);

            // Landmark proximity prompt chip (above bottom-center ready HUD; hidden inside ready zone)
            landmarkPromptButton = CreateStyledButton("[E] 查看地标", primary: false, 480f, 64f, () =>
            {
                if (!string.IsNullOrEmpty(currentPromptLandmarkId) && !stateMachine.IsBusy && !isModalVisible)
                {
                    OnUserGestureDetected?.Invoke();
                    OnUiClickFeedback?.Invoke();
                    OnLandmarkInteractRequested?.Invoke(currentPromptLandmarkId);
                }
            });
            landmarkPromptButton.style.position = Position.Absolute;
            landmarkPromptButton.style.left = (SafeContentWidth - 480f) * 0.5f;
            landmarkPromptButton.style.bottom = 224f - SafeInset;
            landmarkPromptButton.style.fontSize = 24f;
            landmarkPromptButton.style.display = DisplayStyle.None;
            townScreen.Add(landmarkPromptButton);

            // Dismissible Landmark / Blessing info card (no rewards)
            landmarkCard = new VisualElement();
            landmarkCard.style.position = Position.Absolute;
            landmarkCard.style.left = (SafeContentWidth - 660f) * 0.5f;
            landmarkCard.style.top = 156f - SafeInset;
            landmarkCard.style.width = 660f;
            landmarkCard.style.minHeight = 250f;
            landmarkCard.style.paddingLeft = 28f;
            landmarkCard.style.paddingRight = 28f;
            landmarkCard.style.paddingTop = 24f;
            landmarkCard.style.paddingBottom = 22f;
            landmarkCard.style.justifyContent = Justify.SpaceBetween;
            landmarkCard.style.alignItems = Align.Center;
            landmarkCard.style.display = DisplayStyle.None;
            landmarkCard.pickingMode = PickingMode.Position;
            ApplyPanelBorder(landmarkCard, NightBluePanel, Gold, 3f, 14f);

            landmarkCardTitle = new Label("地标");
            landmarkCardTitle.style.fontSize = 32f;
            landmarkCardTitle.style.color = Gold;
            landmarkCardTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            landmarkCardTitle.style.unityTextAlign = TextAnchor.MiddleCenter;
            ApplyFont(landmarkCardTitle);
            landmarkCard.Add(landmarkCardTitle);

            landmarkCardBody = new Label();
            landmarkCardBody.style.fontSize = BodyFontSize;
            landmarkCardBody.style.color = CreamWhite;
            landmarkCardBody.style.unityTextAlign = TextAnchor.MiddleCenter;
            landmarkCardBody.style.whiteSpace = WhiteSpace.Normal;
            landmarkCardBody.style.marginTop = 14f;
            landmarkCardBody.style.marginBottom = 14f;
            ApplyFont(landmarkCardBody);
            landmarkCard.Add(landmarkCardBody);

            landmarkCardFooter = new Label("冬夜小镇纪念展示 · 无额外奖励");
            landmarkCardFooter.style.fontSize = 20f;
            landmarkCardFooter.style.color = DisabledBorder;
            landmarkCardFooter.style.marginBottom = 14f;
            ApplyFont(landmarkCardFooter);
            landmarkCard.Add(landmarkCardFooter);

            landmarkCardCloseButton = CreateStyledButton("关闭 (Esc)", primary: false, 200f, 56f, () =>
            {
                OnUiClickFeedback?.Invoke();
                HideLandmarkCard();
            });
            landmarkCardCloseButton.style.fontSize = 22f;
            landmarkCard.Add(landmarkCardCloseButton);
            townScreen.Add(landmarkCard);

            // Bottom-center North-Gate status row: strict 3-state seat count copy + independent self status
            statusRow = new VisualElement();
            statusRow.style.position = Position.Absolute;
            statusRow.style.left = (SafeContentWidth - 780f) * 0.5f;
            statusRow.style.bottom = 148f - SafeInset;
            statusRow.style.width = 780f;
            statusRow.style.height = 56f;
            statusRow.style.justifyContent = Justify.Center;
            statusRow.style.alignItems = Align.Center;
            statusRow.style.paddingLeft = 16f;
            statusRow.style.paddingRight = 16f;
            ApplyPanelBorder(statusRow, NightBluePanel, CreamWhite, 2f, 10f);

            statusLineLabel = new Label("雪球竞技场 —/8 · 状态同步中");
            statusLineLabel.style.fontSize = BodyFontSize;
            statusLineLabel.style.color = CreamWhite;
            statusLineLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            ApplyFont(statusLineLabel);
            statusRow.Add(statusLineLabel);
            townScreen.Add(statusRow);

            // Bottom-center ready button 380x84, bottom margin 48
            readyButton = CreateStyledButton("状态同步中", primary: true, 380f, 84f, () =>
            {
                if (stateMachine.IsBusy || isModalVisible) return;
                OnUserGestureDetected?.Invoke();
                OnUiClickFeedback?.Invoke();
                OnReadyToggleRequested?.Invoke(lastTargetReadyOnClick);
            });
            readyButton.style.position = Position.Absolute;
            readyButton.style.left = (SafeContentWidth - 380f) * 0.5f;
            readyButton.style.bottom = 48f - SafeInset;
            readyButton.style.display = DisplayStyle.None;
            statusRow.style.display = DisplayStyle.None;
            townScreen.Add(snowPanel);
            BuildAgentTalk();
            DrawSnow();

            safeFrame.Add(townScreen);
        }

        private void BuildOverflowPopover()
        {
            overflowPopover = new VisualElement();
            overflowPopover.style.position = Position.Absolute;
            overflowPopover.style.minWidth = 260f;
            overflowPopover.style.maxWidth = 380f;
            overflowPopover.style.paddingLeft = 16f;
            overflowPopover.style.paddingRight = 16f;
            overflowPopover.style.paddingTop = 12f;
            overflowPopover.style.paddingBottom = 12f;
            overflowPopover.style.display = DisplayStyle.None;
            overflowPopover.style.opacity = 1f;
            overflowPopover.pickingMode = PickingMode.Position;
            // P2-POPOVER-Z: Use strictly opaque NightBlue (alpha = 1) so underlying bright labels/snow
            // never bleed through in Linear color space (alpha 238/255 transmits ~29% sRGB brightness).
            ApplyPanelBorder(overflowPopover, NightBlue, Gold, 2f, 10f);

            var headerRow = new VisualElement();
            headerRow.style.flexDirection = FlexDirection.Row;
            headerRow.style.justifyContent = Justify.SpaceBetween;
            headerRow.style.alignItems = Align.Center;
            headerRow.style.marginBottom = 8f;

            overflowPopoverTitle = new Label("更多在场玩家");
            overflowPopoverTitle.style.fontSize = 20f;
            overflowPopoverTitle.style.color = Gold;
            overflowPopoverTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            ApplyFont(overflowPopoverTitle);
            headerRow.Add(overflowPopoverTitle);

            var closeBtn = CreateStyledButton("关闭", primary: false, 68f, 34f, HideOverflowPopover);
            closeBtn.style.fontSize = 18f;
            headerRow.Add(closeBtn);
            overflowPopover.Add(headerRow);

            overflowPopoverList = new VisualElement();
            overflowPopoverList.style.flexDirection = FlexDirection.Column;
            overflowPopover.Add(overflowPopoverList);

            worldPopoverLayer.Add(overflowPopover);
        }

        private void BuildDisconnectModal()
        {
            modalBackdrop = CreateFullLayer(PickingMode.Position);
            modalBackdrop.style.backgroundColor = new Color(5f / 255f, 12f / 255f, 24f / 255f, 214f / 255f);
            modalBackdrop.style.justifyContent = Justify.Center;
            modalBackdrop.style.alignItems = Align.Center;
            ApplyFont(modalBackdrop);

            var modal = new VisualElement();
            modal.style.width = 720f;
            modal.style.height = 384f;
            modal.style.paddingTop = 36f;
            modal.style.paddingBottom = 32f;
            modal.style.paddingLeft = 36f;
            modal.style.paddingRight = 36f;
            modal.style.justifyContent = Justify.SpaceBetween;
            modal.style.alignItems = Align.Center;
            ApplyPanelBorder(modal, NightBlue, Gold, 4f, 16f);
            modalBackdrop.Add(modal);

            modalTitleLabel = new Label("连接已中断");
            modalTitleLabel.style.fontSize = TitleFontSize;
            modalTitleLabel.style.color = CreamWhite;
            modalTitleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            ApplyFont(modalTitleLabel);
            modal.Add(modalTitleLabel);

            modalMessageLabel = new Label("请检查本地服务后重试，已保留角色与昵称。");
            modalMessageLabel.style.fontSize = BodyFontSize;
            modalMessageLabel.style.color = CreamWhite;
            modalMessageLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            modalMessageLabel.style.whiteSpace = WhiteSpace.Normal;
            ApplyFont(modalMessageLabel);
            modal.Add(modalMessageLabel);

            var btnRow = new VisualElement();
            btnRow.style.flexDirection = FlexDirection.Row;
            btnRow.style.justifyContent = Justify.SpaceBetween;
            btnRow.style.width = 620f;

            modalBackButton = CreateStyledButton("返回选角", primary: false, 290f, 84f, () =>
            {
                if (stateMachine.IsBusy) return;
                OnUiClickFeedback?.Invoke();
                stateMachine.GoToRoleSelect();
            });
            modalRetryButton = CreateStyledButton("重试连接", primary: true, 290f, 84f, () =>
            {
                if (!stateMachine.IsBusy)
                {
                    OnUserGestureDetected?.Invoke();
                    OnUiClickFeedback?.Invoke();
                    OnRetryRequested?.Invoke();
                }
            });
            btnRow.Add(modalBackButton);
            btnRow.Add(modalRetryButton);
            modal.Add(btnRow);

            root.Add(modalBackdrop);
        }

        public void ShowToast(string message, Color? accent = null, float durationSeconds = 3.0f)
        {
            if (toastBanner == null || string.IsNullOrEmpty(message)) return;
            toastLabel.text = PixeliveNicknameValidator.SanitizeForFontDisplay(message, fontGlyphChecker, out _);
            toastLabel.style.color = accent ?? CreamWhite;
            toastBanner.style.display = DisplayStyle.Flex;
            toastHideAt = Time.unscaledTime + Mathf.Max(0.8f, durationSeconds);
        }

        public void TickVisualTimers()
        {
            if (toastBanner != null && toastBanner.style.display == DisplayStyle.Flex && Time.unscaledTime >= toastHideAt)
            {
                toastBanner.style.display = DisplayStyle.None;
            }
            tailorShop?.TickToast();
        }

        public void ApplyLandmarkPrompt(LandmarkPromptViewModel vm)
        {
            if (landmarkPromptButton == null) return;
            if (!vm.Visible || isModalVisible)
            {
                currentPromptLandmarkId = null;
                landmarkPromptButton.style.display = DisplayStyle.None;
                return;
            }

            currentPromptLandmarkId = vm.LandmarkId;
            landmarkPromptButton.style.display = DisplayStyle.Flex;
            landmarkPromptButton.text = vm.Enabled || string.IsNullOrEmpty(vm.DisabledReason)
                ? vm.PromptText
                : $"{vm.PromptText}（{vm.DisabledReason}）";
            landmarkPromptButton.SetEnabled(vm.Enabled);
            ApplyButtonStateColors(landmarkPromptButton, primary: false, enabled: vm.Enabled);
        }

        public void ShowLandmarkCard(string title, string body, string footer = null)
        {
            if (landmarkCard == null) return;
            landmarkCardTitle.text = string.IsNullOrEmpty(title) ? "地标" : title;
            landmarkCardBody.text = body ?? string.Empty;
            landmarkCardFooter.text = string.IsNullOrEmpty(footer) ? "冬夜小镇纪念展示 · 无额外奖励" : footer;
            landmarkCard.style.display = DisplayStyle.Flex;
            isLandmarkCardOpen = true;
            landmarkCardCloseButton?.Focus();
        }

        public void HideLandmarkCard()
        {
            if (landmarkCard == null) return;
            landmarkCard.style.display = DisplayStyle.None;
            isLandmarkCardOpen = false;
        }

        public void ClosePopupsOnEscape()
        {
            if (isLandmarkCardOpen)
            {
                HideLandmarkCard();
            }
            if (!string.IsNullOrEmpty(openOverflowClusterKey))
            {
                HideOverflowPopover();
            }
        }

        private void HideOverflowPopover()
        {
            openOverflowClusterKey = null;
            hasOverflowPopoverContent = false;
            lastOverflowPopoverKey = null;
            lastOverflowPopoverMembers.Clear();
            if (overflowPopover != null) overflowPopover.style.display = DisplayStyle.None;
        }

        public void ClearWorldNicknames()
        {
            foreach (var bubble in speech.Values) bubble.label.style.display = DisplayStyle.None;
            foreach (var lbl in nicknameLabels.Values)
            {
                lbl.RemoveFromHierarchy();
            }
            nicknameLabels.Clear();
            activeNicknameIds.Clear();
            staleNicknameIds.Clear();
            nicknameInputsBuffer.Clear();

            for (int i = 0; i < leaderLines.Count; i++)
            {
                leaderLines[i].RemoveFromHierarchy();
            }
            leaderLines.Clear();

            for (int i = 0; i < overflowBadges.Count; i++)
            {
                overflowBadges[i].RemoveFromHierarchy();
            }
            overflowBadges.Clear();
            overflowBadgeCounts.Clear();

            expandedNicknamePlayerId = null;
            HideOverflowPopover();
        }

        /// <summary>
        /// Renders up to 8 overhead nicknames with HUD avoidance, 3 stacked rows, left/right callout leader lines,
        /// grapheme truncation (hover/focus to see full name), and clickable/focusable "+N" overflow clusters.
        /// </summary>
        public void UpdateWorldNicknames(Camera cam, IReadOnlyList<PixeliveNicknameInput> rawInputs)
        {
            if (cam == null || worldUiLayer == null || worldUiLayer.panel == null)
                return;

            if (rawInputs == null || rawInputs.Count == 0)
            {
                ClearWorldNicknames();
                return;
            }

            // Cull before the layout solver clamps anchors into the HUD safe area.
            Rect safeBounds = ComputeWorldUiSafeBounds();
            nicknameInputsBuffer.Clear();
            for (int i = 0; i < rawInputs.Count; i++)
            {
                var item = rawInputs[i];
                if (!item.IsSelf && (!safeBounds.Contains(item.AnchorPanelPos) ||
                    item.AnchorPanelPos.y < safeBounds.yMin + PixeliveNicknameLayoutSolver.LabelHeight)) continue;
                if (item.PlayerId == expandedNicknamePlayerId)
                {
                    item.IsExpandedByUser = true;
                }
                nicknameInputsBuffer.Add(item);
            }

            // Build HUD exclusion rects in panel space
            hudExclusionScratch.Clear();
            AddExclusionIfVisible(roomBar);
            AddExclusionIfVisible(soundButton);
            AddExclusionIfVisible(chatBox);
            AddExclusionIfVisible(statusRow);
            AddExclusionIfVisible(readyButton);
            AddExclusionIfVisible(landmarkPromptButton);
            AddExclusionIfVisible(landmarkCard);
            AddExclusionIfVisible(toastBanner);

            nicknameSolver.Solve(nicknameInputsBuffer, hudExclusionScratch, safeBounds, fontGlyphChecker);

            PositionSpeech(safeBounds);
            // 1. Place visible labels
            activeNicknameIds.Clear();
            centeredNicknameScratch.Clear();
            centeredAnchorXScratch.Clear();
            int leaderIndex = 0;
            for (int i = 0; i < nicknameSolver.Placed.Count; i++)
            {
                var placed = nicknameSolver.Placed[i];
                string id = placed.Input.PlayerId;
                if (string.IsNullOrEmpty(id)) continue;
                activeNicknameIds.Add(id);

                if (!nicknameLabels.TryGetValue(id, out var lbl))
                {
                    lbl = CreateNicknameLabel(id);
                    worldLabelLayer.Add(lbl);
                    nicknameLabels[id] = lbl;
                }

                lbl.text = placed.DisplayText;
                lbl.tooltip = placed.Input.FullName ?? string.Empty;
                if (id == speechTarget) lbl.style.backgroundColor = (Color)new Color32(35, 88, 102, 255);
                else lbl.style.backgroundColor = (Color)new Color32(11, 28, 54, 222);
                // A centered label keeps its rendered center on the body anchor,
                // even when the resolved box is wider than the estimated width.
                // Layout is validated once after every label is placed.
                bool centered = !placed.HasLeaderLine
                    && Mathf.Abs(placed.PanelRect.center.x - placed.Input.AnchorPanelPos.x) <= 0.5f;
                if (centered)
                {
                    lbl.style.left = placed.Input.AnchorPanelPos.x;
                    lbl.style.top = placed.PanelRect.y;
                    lbl.style.translate = new Translate(Length.Percent(-50), 0, 0);
                    centeredNicknameScratch.Add(lbl);
                    centeredAnchorXScratch.Add(placed.Input.AnchorPanelPos.x);
                }
                else
                {
                    lbl.style.left = 0;
                    lbl.style.top = 0;
                    lbl.style.translate = new Translate(placed.PanelRect.x, placed.PanelRect.y, 0);
                }
                lbl.style.width = placed.PanelRect.width;
                lbl.style.height = placed.PanelRect.height;

                Color textColor = placed.Input.IsSelf
                    ? Gold
                    : (placed.Input.ActorKind == PixeliveActorKinds.Bot
                        ? BotTint
                        : (placed.Input.ActorKind == PixeliveActorKinds.Agent ? AgentTint : CreamWhite));
                Color borderColor = placed.Input.IsReadySeated ? SuccessTint
                    : placed.Input.IsSelf ? Gold : new Color(255f / 255f, 240f / 255f, 203f / 255f, 0.35f);

                lbl.style.color = textColor;
                if (id == speechTarget) borderColor = Gold;
                lbl.style.borderTopColor = borderColor;
                lbl.style.borderRightColor = borderColor;
                lbl.style.borderBottomColor = borderColor;
                lbl.style.borderLeftColor = borderColor;

                // Self nametag never intercepts ground clicks; other players can be addressed or expanded.
                bool interactiveExpand = !placed.Input.IsSelf && (placed.IsTruncated || placed.Input.PlayerId == expandedNicknamePlayerId);
                lbl.pickingMode = placed.Input.IsSelf ? PickingMode.Ignore : PickingMode.Position;
                lbl.focusable = interactiveExpand;

                if (placed.HasLeaderLine)
                {
                    Color leaderColor = placed.Input.IsSelf
                        ? Gold
                        : (placed.Input.IsReadySeated ? SuccessTint : new Color(11f / 255f, 28f / 255f, 54f / 255f, 0.88f));
                    RenderLeaderLine(leaderIndex++, placed.LeaderStart, placed.LeaderEnd, leaderColor);
                }
            }

            // Hide unused leader lines
            for (int i = leaderIndex; i < leaderLines.Count; i++)
            {
                leaderLines[i].style.display = DisplayStyle.None;
            }

            // Prune stale labels and clear departed/inactive expanded hover state (L-01)
            staleNicknameIds.Clear();
            foreach (var id in nicknameLabels.Keys)
            {
                if (!activeNicknameIds.Contains(id)) staleNicknameIds.Add(id);
            }
            for (int i = 0; i < staleNicknameIds.Count; i++)
            {
                string id = staleNicknameIds[i];
                if (expandedNicknamePlayerId == id) expandedNicknamePlayerId = null;
                nicknameLabels[id].RemoveFromHierarchy();
                nicknameLabels.Remove(id);
            }
            expandedNicknamePlayerId = PruneStaleExpandedId(expandedNicknamePlayerId, activeNicknameIds);

            // 2. Render "+N" overflow cluster badges
            PixeliveOverflowCluster activeOpenCluster = null;
            int clusterCount = nicknameSolver.OverflowClusters.Count;
            EnsureOverflowBadgePool(clusterCount);

            for (int i = 0; i < clusterCount; i++)
            {
                var cluster = nicknameSolver.OverflowClusters[i];
                var btn = overflowBadges[i];
                btn.style.display = DisplayStyle.Flex;
                int count = cluster.Members.Count;
                if (overflowBadgeCounts[i] != count)
                {
                    overflowBadgeCounts[i] = count;
                    btn.text = $"+{count}";
                }
                btn.style.left = cluster.BadgeRect.x;
                btn.style.top = cluster.BadgeRect.y;
                btn.style.width = cluster.BadgeRect.width;
                btn.style.height = cluster.BadgeRect.height;
                btn.userData = cluster;

                if (cluster.ClusterKey == openOverflowClusterKey)
                {
                    activeOpenCluster = cluster;
                }
            }
            for (int i = clusterCount; i < overflowBadges.Count; i++)
            {
                overflowBadges[i].style.display = DisplayStyle.None;
                overflowBadges[i].userData = null;
                overflowBadgeCounts[i] = -1;
            }

            if (activeOpenCluster != null)
            {
                RefreshOverflowPopover(activeOpenCluster, safeBounds);
            }
            else if (overflowPopover != null && overflowPopover.style.display == DisplayStyle.Flex)
            {
                HideOverflowPopover();
            }

            AlignCenteredNicknames(safeBounds);
        }

        // worldBound stays on the previous layout until the panel validates.
        // IPanel.Pick runs that validation, so the label box can be read and
        // shifted onto the body anchor in the same frame. Clamped labels keep
        // the solver rect, and a centered shift is reduced if it would leave
        // the safe area.
        private void AlignCenteredNicknames(Rect safeBounds)
        {
            var panel = worldLabelLayer != null ? worldLabelLayer.panel : null;
            if (panel == null) return;

            panel.Pick(Vector2.zero);
            bool moved = false;
            for (int i = 0; i < centeredNicknameScratch.Count; i++)
            {
                Label lbl = centeredNicknameScratch[i];
                if (lbl == null || lbl.panel == null) continue;
                Rect box = lbl.worldBound;
                if (float.IsNaN(box.x) || float.IsNaN(box.width) || box.width <= 1f) continue;
                if (box.width > safeBounds.width) continue;

                float anchorX = centeredAnchorXScratch[i];
                float dx = anchorX - box.center.x;
                if (Mathf.Abs(dx) <= 0.01f) continue;

                float shiftedMin = box.xMin + dx;
                float shiftedMax = box.xMax + dx;
                if (shiftedMin < safeBounds.xMin) dx += safeBounds.xMin - shiftedMin;
                shiftedMax = box.xMax + dx;
                if (shiftedMax > safeBounds.xMax) dx -= shiftedMax - safeBounds.xMax;
                if (Mathf.Abs(dx) <= 0.01f) continue;

                lbl.style.left = anchorX + dx;
                moved = true;
            }

            if (moved) panel.Pick(Vector2.zero);
        }

        private Label CreateNicknameLabel(string playerId)
        {
            var lbl = new Label();
            lbl.pickingMode = PickingMode.Ignore;
            lbl.style.position = Position.Absolute;
            lbl.style.left = 0;
            lbl.style.top = 0;
            lbl.style.marginLeft = 0;
            lbl.style.marginRight = 0;
            lbl.style.marginTop = 0;
            lbl.style.marginBottom = 0;
            lbl.style.fontSize = WorldNicknameFontSize;
            lbl.style.unityFontStyleAndWeight = FontStyle.Bold;
            lbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            // M-02: strict clipping, ellipsis, single-line no-wrap so wide names never bleed over leader endpoints.
            lbl.style.overflow = Overflow.Hidden;
            lbl.style.textOverflow = TextOverflow.Ellipsis;
            lbl.style.unityTextOverflowPosition = TextOverflowPosition.End;
            lbl.style.whiteSpace = WhiteSpace.NoWrap;
            lbl.style.paddingLeft = 8f;
            lbl.style.paddingRight = 8f;
            lbl.style.paddingTop = 2f;
            lbl.style.paddingBottom = 2f;
            lbl.style.backgroundColor = new Color(11f / 255f, 28f / 255f, 54f / 255f, 222f / 255f);
            lbl.style.borderTopWidth = 1.5f;
            lbl.style.borderRightWidth = 1.5f;
            lbl.style.borderBottomWidth = 1.5f;
            lbl.style.borderLeftWidth = 1.5f;
            lbl.style.borderTopLeftRadius = 6f;
            lbl.style.borderTopRightRadius = 6f;
            lbl.style.borderBottomLeftRadius = 6f;
            lbl.style.borderBottomRightRadius = 6f;
            ApplyFont(lbl);

            lbl.RegisterCallback<PointerDownEvent>(e => {
                if (e.button == 0 && !isModalVisible) OnNameClick?.Invoke(playerId);
            });
            lbl.RegisterCallback<PointerEnterEvent>(_ => expandedNicknamePlayerId = playerId);
            lbl.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                if (expandedNicknamePlayerId == playerId) expandedNicknamePlayerId = null;
            });
            lbl.RegisterCallback<FocusInEvent>(_ => expandedNicknamePlayerId = playerId);
            lbl.RegisterCallback<FocusOutEvent>(_ =>
            {
                if (expandedNicknamePlayerId == playerId) expandedNicknamePlayerId = null;
            });

            return lbl;
        }

        private void RenderLeaderLine(int index, Vector2 start, Vector2 end, Color color)
        {
            while (leaderLines.Count <= index)
            {
                var line = new VisualElement();
                line.pickingMode = PickingMode.Ignore;
                line.style.position = Position.Absolute;
                line.style.height = 2.5f;
                line.style.borderTopWidth = 0.5f;
                line.style.borderBottomWidth = 0.5f;
                line.style.borderTopColor = new Color(255f / 255f, 240f / 255f, 203f / 255f, 0.85f);
                line.style.borderBottomColor = new Color(255f / 255f, 240f / 255f, 203f / 255f, 0.85f);
                line.style.transformOrigin = new TransformOrigin(0f, Length.Percent(50));
                worldLeaderLayer.Add(line);
                leaderLines.Add(line);
            }

            var el = leaderLines[index];
            Vector2 delta = end - start;
            float len = delta.magnitude;
            if (len < 2f)
            {
                el.style.display = DisplayStyle.None;
                return;
            }
            float angleDeg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            el.style.display = DisplayStyle.Flex;
            el.style.left = start.x;
            el.style.top = start.y - 1.25f;
            el.style.width = len;
            el.style.backgroundColor = color;
            el.style.rotate = new Rotate(new Angle(angleDeg, AngleUnit.Degree));
        }

        private void EnsureOverflowBadgePool(int required)
        {
            while (overflowBadges.Count < required)
            {
                Button btn = null;
                btn = new Button(() =>
                {
                    if (btn.userData is PixeliveOverflowCluster cluster)
                    {
                        OnUserGestureDetected?.Invoke();
                        OnUiClickFeedback?.Invoke();
                        if (openOverflowClusterKey == cluster.ClusterKey)
                        {
                            HideOverflowPopover();
                        }
                        else
                        {
                            openOverflowClusterKey = cluster.ClusterKey;
                            RefreshOverflowPopover(cluster, ComputeWorldUiSafeBounds());
                        }
                    }
                });
                btn.pickingMode = PickingMode.Position;
                btn.focusable = true;
                btn.style.position = Position.Absolute;
                btn.style.fontSize = 18f;
                btn.style.unityFontStyleAndWeight = FontStyle.Bold;
                btn.style.unityTextAlign = TextAnchor.MiddleCenter;
                btn.style.color = DarkButtonText;
                ApplyPanelBorder(btn, Gold, NightBlue, 2f, 8f);
                ApplyFont(btn);
                worldBadgeLayer.Add(btn);
                overflowBadges.Add(btn);
                overflowBadgeCounts.Add(-1);
            }
        }

        private void RefreshOverflowPopover(PixeliveOverflowCluster cluster, Rect safeBounds)
        {
            if (overflowPopover == null || cluster == null) return;

            if (HasOverflowPopoverChanged(cluster))
            {
                hasOverflowPopoverContent = true;
                lastOverflowPopoverKey = cluster.ClusterKey;
                lastOverflowPopoverMembers.Clear();

                overflowPopoverTitle.text = $"同区域折叠玩家（{cluster.Members.Count}）";
                overflowPopoverList.Clear();

                for (int i = 0; i < cluster.Members.Count; i++)
                {
                    var m = cluster.Members[i];
                    lastOverflowPopoverMembers.Add(new OverflowMemberSnapshot
                    {
                        PlayerId = m.PlayerId,
                        FullName = m.FullName,
                        ActorKind = m.ActorKind,
                        RoleId = m.RoleId,
                        IsReadySeated = m.IsReadySeated,
                    });

                    string prefix = PixeliveActorKinds.BadgePrefix(m.ActorKind);
                    string displayName = PixeliveNicknameValidator.SanitizeForFontDisplay(m.FullName, fontGlyphChecker, out bool hadRareFallback);
                    string rareTag = hadRareFallback ? " · 含生僻字" : string.Empty;
                    string seatInfo = m.IsReadySeated ? " · 北门已准备" : string.Empty;
                    var row = new Label($"{prefix}{displayName}（{PixeliveRoles.DisplayName(m.RoleId)}{seatInfo}{rareTag}）");
                    row.tooltip = m.FullName ?? string.Empty;
                    row.style.fontSize = 19f;
                    row.style.color = m.IsReadySeated ? SuccessTint : CreamWhite;
                    row.style.marginTop = 3f;
                    row.style.marginBottom = 3f;
                    row.style.whiteSpace = WhiteSpace.Normal;
                    ApplyFont(row);
                    overflowPopoverList.Add(row);
                }
            }

            float popW = 300f;
            float popH = 60f + cluster.Members.Count * 30f;
            float left = Mathf.Clamp(cluster.BadgeRect.x, safeBounds.xMin, Mathf.Max(safeBounds.xMin, safeBounds.xMax - popW));
            float top = Mathf.Clamp(cluster.BadgeRect.yMax + 8f, safeBounds.yMin, Mathf.Max(safeBounds.yMin, safeBounds.yMax - popH));
            overflowPopover.style.left = left;
            overflowPopover.style.top = top;
            overflowPopover.style.display = DisplayStyle.Flex;
            EnsureOverflowPopoverZOrder();
        }

        /// <summary>
        /// Validates the strict z-order contract (P2-POPOVER-Z):
        /// worldUiLayer (labels/badges) &lt; safeFrame (HUD) &lt; worldPopoverLayer &lt; modalBackdrop.
        /// </summary>
        public static bool IsPopoverLayerOrderValid(int worldUiIndex, int safeFrameIndex, int popoverLayerIndex, int modalBackdropIndex)
        {
            return worldUiIndex >= 0
                && safeFrameIndex > worldUiIndex
                && popoverLayerIndex > safeFrameIndex
                && modalBackdropIndex > popoverLayerIndex;
        }

        private void EnsureOverflowPopoverZOrder()
        {
            if (root == null || worldPopoverLayer == null || modalBackdrop == null) return;
            int worldUiIdx = worldUiLayer != null ? root.IndexOf(worldUiLayer) : 0;
            int safeIdx = safeFrame != null ? root.IndexOf(safeFrame) : worldUiIdx + 1;
            int popIdx = root.IndexOf(worldPopoverLayer);
            int modalIdx = root.IndexOf(modalBackdrop);
            if (!IsPopoverLayerOrderValid(worldUiIdx, safeIdx, popIdx, modalIdx))
            {
                worldPopoverLayer.PlaceBehind(modalBackdrop);
            }
            if (overflowPopover != null && overflowPopover.parent == worldPopoverLayer)
            {
                overflowPopover.BringToFront();
            }
        }

        private bool HasOverflowPopoverChanged(PixeliveOverflowCluster cluster)
        {
            if (!hasOverflowPopoverContent ||
                !string.Equals(lastOverflowPopoverKey, cluster.ClusterKey, StringComparison.Ordinal) ||
                lastOverflowPopoverMembers.Count != cluster.Members.Count)
            {
                return true;
            }

            for (int i = 0; i < cluster.Members.Count; i++)
            {
                var current = cluster.Members[i];
                var cached = lastOverflowPopoverMembers[i];
                if (cached.IsReadySeated != current.IsReadySeated ||
                    !string.Equals(cached.PlayerId, current.PlayerId, StringComparison.Ordinal) ||
                    !string.Equals(cached.FullName, current.FullName, StringComparison.Ordinal) ||
                    !string.Equals(cached.ActorKind, current.ActorKind, StringComparison.Ordinal) ||
                    !string.Equals(cached.RoleId, current.RoleId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private void AddExclusionIfVisible(VisualElement el)
        {
            if (el == null || el.resolvedStyle.display == DisplayStyle.None) return;
            Rect r = el.worldBound;
            if (r.width > 1f && r.height > 1f)
            {
                hudExclusionScratch.Add(r);
            }
        }

        public Vector2 WorldToPanel(Camera cam, Vector3 worldPos)
        {
            if (cam == null || worldUiLayer == null || worldUiLayer.panel == null)
                return Vector2.zero;
            return RuntimePanelUtils.CameraTransformWorldToPanel(worldUiLayer.panel, worldPos, cam);
        }

        public void ResetTownHudDisconnected()
        {
            roomBarLabel.text = "小镇 —/8 · 连接已中断";
            statusLineLabel.text = "雪球竞技场 —/8 · 连接已中断";
            statusLineLabel.style.color = ErrorTint;
            lastTargetReadyOnClick = false;
            readyButton.text = "连接已中断";
            readyButton.SetEnabled(false);
            ApplyButtonStateColors(readyButton, primary: true, enabled: false);
            readyButton.style.fontSize = 26f;
            ApplyLandmarkPrompt(new LandmarkPromptViewModel(false, null, null, false));
            HideLandmarkCard();
            ClearWorldNicknames();
        }

        private void AttachImeTracking()
        {
            InputSystem.onDeviceChange += OnDeviceChange;
            SubscribeKeyboard(Keyboard.current);
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Keyboard)
            {
                SubscribeKeyboard(Keyboard.current);
            }
        }

        private void SubscribeKeyboard(Keyboard kb)
        {
            if (subscribedKeyboard == kb) return;
            if (subscribedKeyboard != null)
            {
                subscribedKeyboard.onIMECompositionChange -= OnImeCompositionChange;
            }
            subscribedKeyboard = kb;
            if (subscribedKeyboard != null)
            {
                subscribedKeyboard.onIMECompositionChange += OnImeCompositionChange;
            }
        }

        private void OnImeCompositionChange(IMECompositionString composition)
        {
            bool active = composition.Count > 0;
            if (isImeComposing && !active)
            {
                // Guard window so candidate-selection Enter never submits form or triggers shortcuts.
                imeCommitCooldownUntil = Time.unscaledTime + 0.14f;
            }
            isImeComposing = active;
        }

        private void OnNicknameKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) return;
            if (IsImeComposing)
            {
                evt.StopPropagation();
                return;
            }
            evt.StopPropagation();
            TrySubmitJoin();
        }

        private void TrySubmitJoin()
        {
            if (stateMachine.IsBusy || IsImeComposing) return;
            var check = PixeliveNicknameValidator.Validate(nicknameField.value);
            if (!check.IsValid)
            {
                UpdateNicknameHint(nicknameField.value, forceShowError: true);
                return;
            }
            stateMachine.SetNickname(check.Trimmed);
            SyncTailorCardToState();
            if (tailorCard != null)
            {
                tailorCard.Nickname = check.Trimmed;
                PixeliveTailorSave.Save(tailorCard);
                stateMachine.ApplyTailorCard(tailorCard);
            }
            OnJoinRequested?.Invoke(check.Trimmed, stateMachine.SelectedRoleId);
        }

        private void UpdateNicknameHint(string raw, bool forceShowError)
        {
            var check = PixeliveNicknameValidator.Validate(raw);
            if (!check.IsValid)
            {
                nicknameHintLabel.text = forceShowError || (raw ?? string.Empty).Trim().Length > 0
                    ? check.ErrorMessage
                    : "输入昵称（支持中文、英文、数字、_、-，最多 12 个字符）";
                nicknameHintLabel.style.color = forceShowError ? ErrorTint : CreamWhite;
                return;
            }

            if (!string.IsNullOrEmpty(check.WarningMessage))
            {
                nicknameHintLabel.text = PixeliveNicknameValidator.SanitizeForFontDisplay(check.WarningMessage, fontGlyphChecker, out _);
                nicknameHintLabel.style.color = WarnTint;
            }
            else
            {
                PixeliveNicknameValidator.SanitizeForFontDisplay(check.Trimmed, fontGlyphChecker, out bool hadRareFallback);
                if (hadRareFallback)
                {
                    nicknameHintLabel.text = RareHanHintText;
                    nicknameHintLabel.style.color = WarnTint;
                }
                else
                {
                    nicknameHintLabel.text = "昵称可用";
                    nicknameHintLabel.style.color = SuccessTint;
                }
            }
        }

        /// <summary>
        /// Single source of truth for WorldUI safe area bounds across all resolutions, aspect ratios, and DPI scales (L-03).
        /// Shared by UpdateWorldNicknames and EnsureOverflowBadgePool click handlers.
        /// </summary>
        public static Rect ComputeSafeBounds(Rect panelRect)
        {
            if (float.IsNaN(panelRect.width) || float.IsInfinity(panelRect.width) || panelRect.width <= 1f ||
                float.IsNaN(panelRect.height) || float.IsInfinity(panelRect.height) || panelRect.height <= 1f)
            {
                panelRect = new Rect(0f, 0f, RefWidth, RefHeight);
            }
            float margin = Mathf.Min(SafeInset, panelRect.width * 0.08f, panelRect.height * 0.08f);
            return new Rect(
                panelRect.xMin + margin,
                panelRect.yMin + margin,
                Mathf.Max(64f, panelRect.width - margin * 2f),
                Mathf.Max(64f, panelRect.height - margin * 2f));
        }

        public static string PruneStaleExpandedId(string expandedId, ISet<string> activeIds)
        {
            if (string.IsNullOrEmpty(expandedId) || activeIds == null) return null;
            return activeIds.Contains(expandedId) ? expandedId : null;
        }

        private Rect ComputeWorldUiSafeBounds()
        {
            return ComputeSafeBounds(worldUiLayer != null ? worldUiLayer.worldBound : default);
        }

        private bool HasRenderableGlyph(int codePoint)
        {
            // Printable ASCII and bundled UI punctuation are always renderable.
            if ((codePoint >= 0x20 && codePoint <= 0x7E) ||
                codePoint == 0x2026 || codePoint == 0x00B7 || codePoint == 0x2713 ||
                codePoint == 0x2190 || codePoint == 0x2014)
            {
                return true;
            }
            // Unity's Font / Font.HasCharacter(char) only guarantees BMP (16-bit) glyphs;
            // supplementary plane (Ext-B..I, U+16FE2..16FF1) falls back cleanly to '?' on display while preserving raw data.
            if (codePoint < 0 || codePoint > 0xFFFF || (codePoint >= 0xD800 && codePoint <= 0xDFFF))
            {
                return false;
            }
            if (!hasCjkFont)
            {
                return true;
            }
            return cjkFont.HasCharacter((char)codePoint);
        }

        private void RefreshRoleCards()
        {
            tailorShop?.Refresh();
            if (boyCard == null || girlCard == null || boyCheck == null || girlCheck == null) return;
            bool boySelected = stateMachine.SelectedRoleId == PixeliveRoles.Boy;
            ApplyCardSelection(boyCard, boyCheck, boySelected);
            ApplyCardSelection(girlCard, girlCheck, !boySelected);
        }

        private static void ApplyCardSelection(Button card, Label checkBadge, bool selected)
        {
            Color border = selected ? Gold : CreamWhite;
            float width = selected ? 6f : 3f;
            card.style.borderTopColor = border;
            card.style.borderRightColor = border;
            card.style.borderBottomColor = border;
            card.style.borderLeftColor = border;
            card.style.borderTopWidth = width;
            card.style.borderRightWidth = width;
            card.style.borderBottomWidth = width;
            card.style.borderLeftWidth = width;
            card.style.backgroundColor = selected ? new Color(23f / 255f, 50f / 255f, 88f / 255f, 1f) : NightBlue;
            checkBadge.style.display = selected ? DisplayStyle.Flex : DisplayStyle.None;
        }

        [Serializable] private class AgentLine { public string from, text, name, channel, target; }
        public event Action<string, string> OnAgentTalk;
        public event Action<string> OnNameClick;
        public event Action<Vector2> OnTownClick;
        private string speechTarget = "";
        private Button clearTarget;
        private Label chatHeading;
        public void ChooseSpeaker(string id, string name)
        {
            speechTarget = id;
            chatHeading.text = "大厅   ·   对 " + name + " 说";
            clearTarget.style.display = DisplayStyle.Flex;
            BlurChat();
        }
        public void CancelSpeaker(string departed = null)
        {
            if (departed != null && departed != speechTarget) return;
            speechTarget = "";
            chatHeading.text = "大厅";
            clearTarget.style.display = DisplayStyle.None;
            if (departed != null)
            {
                ClearChatDraft();
                ShowToast("对方已离开小镇");
            }
        }
        private void ClearChatDraft()
        {
            // A focused TextField can retain a caret beyond the cleared string.
            chatInput.SelectRange(0, 0);
            chatInput.SetValueWithoutNotify("");
        }

        public void BlurChat()
        {
            if (chatInput == null || !talking) return;
            talking = false;
            chatInput.Blur();
        }

        private const int HallHistoryLimit = 200;
        private bool talking;
        private VisualElement chatBox;
        private ScrollView hallHistory;
        private TextField chatInput;
        private readonly Dictionary<string, (Label label, float until)> speech = new Dictionary<string, (Label, float)>();
        private readonly List<string> expiredSpeech = new List<string>();
        private readonly List<Rect> bubbles = new List<Rect>();

        public void ResetChat()
        {
            if (chatInput == null) return;
            CancelSpeaker();
            hallHistory.Clear();
            hallHistory.scrollOffset = Vector2.zero;
            foreach (var bubble in speech.Values) bubble.label.RemoveFromHierarchy();
            speech.Clear();
            BlurChat();
            ClearChatDraft();
        }

        private void AddHallLine(string text)
        {
            var bar = hallHistory.verticalScroller;
            bool follow = bar.highValue - bar.value <= 6f;
            var line = new Label(text) { enableRichText = false };
            line.style.whiteSpace = WhiteSpace.Normal;
            line.style.fontSize = 21;
            line.style.color = CreamWhite;
            line.style.flexShrink = 0;
            line.style.marginTop = line.style.marginBottom = 0;
            line.style.paddingTop = line.style.paddingBottom = 0;
            ApplyFont(line);
            if (hallHistory.childCount >= HallHistoryLimit)
            {
                var first = hallHistory[0];
                float height = first.resolvedStyle.height + first.resolvedStyle.marginTop + first.resolvedStyle.marginBottom;
                first.RemoveFromHierarchy();
                if (!follow && !float.IsNaN(height)) bar.value = Mathf.Max(0, bar.value - height);
            }
            hallHistory.Add(line);
            // Scroll only after layout knows the height of wrapped messages.
            if (follow) hallHistory.schedule.Execute(() => {
                if (line.parent != null) bar.value = bar.highValue;
            }).StartingIn(50);
        }

        private void BuildAgentTalk()
        {
            chatBox = new VisualElement();
            chatBox.style.position = Position.Absolute;
            chatBox.style.left = 0;
            chatBox.style.bottom = 8;
            chatBox.style.width = 486;
            chatBox.style.paddingLeft = chatBox.style.paddingRight = 12;
            chatBox.style.paddingTop = chatBox.style.paddingBottom = 12;
            ApplyPanelBorder(chatBox, NightBluePanel, Gold, 2, 10);
            chatBox.style.height = 280;
            var heading = new VisualElement();
            heading.style.flexDirection = FlexDirection.Row;
            heading.style.height = 38;
            var header = chatHeading = new Label("大厅") { enableRichText = false };
            header.style.flexGrow = 1;
            header.style.overflow = Overflow.Hidden;
            header.style.textOverflow = TextOverflow.Ellipsis;
            header.style.fontSize = 23;
            header.style.color = Gold;
            ApplyFont(header);
            heading.Add(header);
            clearTarget = CreateStyledButton("取消", false, 76, 36, () => CancelSpeaker());
            clearTarget.style.fontSize = 19;
            clearTarget.style.display = DisplayStyle.None;
            heading.Add(clearTarget);
            chatBox.Add(heading);
            hallHistory = new ScrollView(ScrollViewMode.Vertical);
            hallHistory.verticalScrollerVisibility = ScrollerVisibility.Auto;
            hallHistory.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            hallHistory.style.flexGrow = 1;
            hallHistory.style.flexBasis = 0;
            hallHistory.style.minHeight = 0;
            hallHistory.style.marginTop = hallHistory.style.marginBottom = 6;
            chatBox.Add(hallHistory);
            var row = new VisualElement();
            row.style.flexShrink = 0;
            row.style.flexDirection = FlexDirection.Row;
            chatInput = new TextField { maxLength = 60, tabIndex = -1 };
            chatInput.style.width = 344;
            chatInput.style.fontSize = 23;
            ApplyFont(chatInput);
            var input = chatInput.Q(className: TextField.inputUssClassName);
            if (input != null) { ApplyFont(input); input.style.color = NightBlue; input.style.backgroundColor = CreamWhite; }
            // Let the native text editor handle caret placement, typing and IME.
            var editor = chatInput.Q<TextElement>();
            if (editor != null) ApplyFont(editor);
            root.RegisterCallback<PointerDownEvent>(e => {
                if (e.target is VisualElement target && target != chatInput && !chatInput.Contains(target))
                    BlurChat();
            }, TrickleDown.TrickleDown);
            chatInput.RegisterCallback<FocusInEvent>(_ => talking = true);
            chatInput.RegisterCallback<FocusOutEvent>(e => {
                var next = e.relatedTarget as VisualElement;
                if (next != chatInput && (next == null || !chatInput.Contains(next))) talking = false;
            });
            void SendLine()
            {
                var text = chatInput.value?.Trim();
                if (string.IsNullOrEmpty(text) || IsImeComposing) return;
                OnAgentTalk?.Invoke(speechTarget, text);
                ClearChatDraft();
            }
            // Handle Return before the single-line TextField can finish editing.
            row.RegisterCallback<NavigationSubmitEvent>(e => {
                if (talking) e.StopPropagation();
            }, TrickleDown.TrickleDown);
            row.RegisterCallback<KeyDownEvent>(e => {
                if (!talking) return;
                if (e.keyCode == KeyCode.Escape && !IsImeComposing)
                {
                    CancelSpeaker();
                    BlurChat();
                    e.StopPropagation();
                }
                if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter) return;
                e.StopPropagation();
                if (!IsImeComposing) SendLine();
            }, TrickleDown.TrickleDown);
            row.Add(chatInput);
            var send = CreateStyledButton("发送", true, 106, 54, SendLine);
            send.style.fontSize = 22;
            row.Add(send);
            chatBox.Add(row);
            townScreen.Add(chatBox);
        }

        public void ReceiveAgentTalk(string json, string self)
        {
            var line = JsonUtility.FromJson<AgentLine>(json);
            if (line == null || string.IsNullOrEmpty(line.text)) return;
            if (line.channel == "system") { ShowToast(line.text); return; }
            if (line.channel != "hall" || string.IsNullOrEmpty(line.from)) return;
            string prefix = string.IsNullOrEmpty(line.target) ? (line.from == self ? "我" : line.name)
                : $"{line.name} 对 {line.target} 说";
            AddHallLine(prefix + "：" + line.text);
            if (!speech.TryGetValue(line.from, out var old))
            {
                var label = new Label { enableRichText = false, pickingMode = PickingMode.Ignore };
                label.style.position = Position.Absolute;
                label.style.fontSize = 22;
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
                label.style.paddingLeft = label.style.paddingRight = 10;
                label.style.whiteSpace = WhiteSpace.NoWrap;
                label.style.overflow = Overflow.Hidden;
                label.style.textOverflow = TextOverflow.Ellipsis;
                ApplyFont(label);
                worldUiLayer.Add(label);
                old = (label,0);
            }
            old.label.text = line.text;
            old.label.style.color = NightBlue;
            ApplyPanelBorder(old.label, CreamWhite, Gold, 3, 12);
            speech[line.from] = (old.label,Time.unscaledTime+5f);
        }

        private void PositionSpeech(Rect bounds)
        {
            if (speech.Count == 0) return;
            expiredSpeech.Clear();
            bubbles.Clear();
            foreach (var pair in speech)
            {
                pair.Value.label.style.display = DisplayStyle.None;
                if (pair.Value.until <= Time.unscaledTime) expiredSpeech.Add(pair.Key);
            }
            foreach (var key in expiredSpeech)
            {
                speech[key].label.RemoveFromHierarchy();
                speech.Remove(key);
            }
            foreach (var placed in nicknameSolver.Placed)
            {
                if (!speech.TryGetValue(placed.Input.PlayerId, out var item)) continue;
                var label = item.label;
                float width = Mathf.Clamp(label.text.Length * 23 + 34, 90, 440);
                var box = new Rect(Mathf.Clamp(placed.PanelRect.center.x-width/2, bounds.xMin, bounds.xMax-width),
                    placed.PanelRect.yMin-56, width, 48);
                for (int i=0; i<6; ++i)
                {
                    bool blocked = false;
                    foreach (var r in bubbles) if (r.Overlaps(box)) blocked=true;
                    foreach (var r in hudExclusionScratch) if (r.Overlaps(box)) blocked=true;
                    foreach (var other in nicknameSolver.Placed) if (other.PanelRect.Overlaps(box)) blocked=true;
                    if (!blocked) break;
                    box.y -= 54;
                }
                if (box.y < bounds.yMin) continue;
                bubbles.Add(box);
                label.style.left = box.x;
                label.style.top = box.y;
                label.style.width = width;
                label.style.height = box.height;
                label.style.display = DisplayStyle.Flex;
            }
        }

        [Serializable] private class SnowGuest { public string id, name; }
        [Serializable] private class SnowInfo
        {
            public string state, inviter;
            public bool leader;
            public string[] members;
            public SnowGuest[] available;
        }
        public event Action<string> OnSnow;
        private readonly VisualElement snowPanel = new VisualElement();
        private SnowInfo snow = new SnowInfo();
        private bool atGate;
        private int guestIndex;
        private string snowJson;

        public void SnowZone(bool inside)
        {
            if (inside == atGate) return;
            atGate = inside;
            DrawSnow();
        }

        public void SnowState(string json)
        {
            if (snowJson == json) return;
            snowJson = json;
            snow = JsonUtility.FromJson<SnowInfo>(json);
            guestIndex = 0;
            DrawSnow();
        }

        private void DrawSnow()
        {
            var panel = snowPanel;
            panel.Clear();
            bool select = string.IsNullOrEmpty(snow.state);
            panel.style.display = select && !atGate ? DisplayStyle.None : DisplayStyle.Flex;
            panel.style.position = Position.Absolute;
            panel.style.bottom = 36 - SafeInset;
            panel.style.width = 800;
            panel.style.left = (SafeContentWidth - 800) / 2;
            panel.style.alignItems = Align.Center;
            panel.style.paddingTop = 14;
            panel.style.paddingBottom = 20;
            ApplyPanelBorder(panel, NightBluePanel, Gold, 4, 14);
            void Caption(string text, int size, Color color)
            {
                var label = new Label(text);
                label.enableRichText = false;
                label.style.fontSize = size;
                label.style.color = color;
                label.style.maxWidth = 750;
                label.style.overflow = Overflow.Hidden;
                label.style.marginBottom = 8;
                ApplyFont(label);
                panel.Add(label);
            }
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            void Add(string text, string command, bool primary = false, int width = 212)
            {
                var button = CreateStyledButton(text, primary, width, 68, () =>
                {
                    OnUiClickFeedback?.Invoke();
                    if (command == "next") { guestIndex++; DrawSnow(); }
                    else OnSnow?.Invoke(command);
                });
                button.style.fontSize = 26;
                button.style.marginLeft = button.style.marginRight = 8;
                row.Add(button);
            }
            var names = snow.members ?? Array.Empty<string>();
            if (select)
            {
                Caption("雪球竞技场", 34, Gold);
                Caption("自由混战  ·  6 人个人赛          好友组队  ·  3 对 3", 24, CreamWhite);
                Add("立即匹配", "ffa", true, 340);
                Add("创建队伍", "create", false, 340);
            }
            else if (snow.state == "invite")
            {
                Caption(snow.inviter + " 邀请你参加雪球组队赛", 28, Gold);
                Add("拒绝", "decline");
                Add("接受邀请", "accept", true);
            }
            else if (snow.state == "party")
            {
                Caption($"组队竞技    {names.Length}/3    队长 · {names[0]}", 28, Gold);
                Caption(string.Join("   /   ", names), 23, CreamWhite);
                Add("退出队伍", "leave", false, 160);
                if (snow.leader)
                {
                    if (snow.available != null && snow.available.Length > 0)
                    {
                        var guest = snow.available[guestIndex % snow.available.Length];
                        Add("邀请 " + (guest.name.Length > 6 ? guest.name.Substring(0,6) + "…" : guest.name), "invite:" + guest.id, false, 270);
                        if (snow.available.Length > 1) Add("换人", "next", false, 110);
                    }
                    else if (names.Length < 2) Caption("等待其他玩家进入小镇，至少 2 人可匹配", 22, CreamWhite);
                    if (names.Length >= 2) Add("开始匹配", "start", true, 180);
                }
                else Caption("等待队长开始匹配", 22, CreamWhite);
            }
            else if (snow.state == "queue")
            {
                Caption((names.Length > 1 ? "组队竞技" : "随机混战") + "   ·   正在寻找对手", 28, Gold);
                Caption("可在小镇自由活动，人数不足时由 AI 补位", 22, CreamWhite);
                Add("取消匹配", "cancel");
            }
            else Caption("匹配成功，正在进入竞技场…", 28, Gold);
            panel.Add(row);
        }

        public void ApplyReadyHud(ReadyHudViewModel vm)
        {
            roomBarLabel.text = vm.RoomBarText;
            statusLineLabel.text = vm.StatusLineText;
            statusLineLabel.style.color = vm.ShowReadyComplete ? SuccessTint : (vm.IsSyncing ? WarnTint : CreamWhite);

            lastTargetReadyOnClick = vm.TargetReadyOnClick;
            readyButton.style.display = DisplayStyle.None;
            readyButton.text = vm.ReadyButtonText;
            readyButton.SetEnabled(vm.ReadyButtonEnabled && !isModalVisible);
            ApplyButtonStateColors(readyButton, primary: true, enabled: vm.ReadyButtonEnabled && !isModalVisible);
            readyButton.style.fontSize = vm.ReadyButtonText.Length > 6 ? 23f : ButtonFontSize;
        }

        public void SetBusy(bool busy)
        {
            joinButton.SetEnabled(!busy);
            ApplyButtonStateColors(joinButton, primary: true, enabled: !busy);
            joinButton.text = busy && stateMachine.State == PixeliveAppState.Connecting ? "连接中..." : "确认造型";
            tailorShop?.SetBusy(busy);

            // M3: disable RoleSelect navigation/role/nickname controls while connecting
            backButton.SetEnabled(!busy);
            ApplyButtonStateColors(backButton, primary: false, enabled: !busy);
            boyCard?.SetEnabled(!busy);
            girlCard?.SetEnabled(!busy);
            nicknameField.SetEnabled(!busy);

            returnRoleSelectButton.SetEnabled(!busy && !isModalVisible);
            ApplyButtonStateColors(returnRoleSelectButton, primary: false, enabled: !busy && !isModalVisible);

            modalRetryButton.SetEnabled(!busy);
            ApplyButtonStateColors(modalRetryButton, primary: true, enabled: !busy);

            modalBackButton.SetEnabled(!busy);
            ApplyButtonStateColors(modalBackButton, primary: false, enabled: !busy);

            if (busy)
            {
                isNicknameFocused = false;
                backButton.style.translate = new Translate(0, 0);
                if (boyCard != null) boyCard.style.translate = new Translate(0, 0);
                if (girlCard != null) girlCard.style.translate = new Translate(0, 0);
                joinButton.style.translate = new Translate(0, 0);
                returnRoleSelectButton.style.translate = new Translate(0, 0);
                modalRetryButton.style.translate = new Translate(0, 0);
                modalBackButton.style.translate = new Translate(0, 0);
            }
        }

        // Disable only keyboard movement bindings in town, before UI Toolkit
        // turns them into repeated focus changes. Keep native text and gamepad input.
        private readonly List<int> townNavigationBindings = new List<int>();
        private InputAction townNavigation;

        private void SetTownKeyboardMode(bool inTown)
        {
            if (!inTown)
            {
                if (townNavigation == null) return;
                foreach (int index in townNavigationBindings)
                    townNavigation.RemoveBindingOverride(index);
                townNavigationBindings.Clear();
                townNavigation = null;
                return;
            }
            if (townNavigation != null) return;
            townNavigation = InputSystem.actions?.FindAction("UI/Navigate");
            if (townNavigation == null) return;
            for (int i = 0; i < townNavigation.bindings.Count; i++)
            {
                var binding = townNavigation.bindings[i];
                if (binding.hasOverrides || binding.path == null ||
                    !binding.path.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase)) continue;
                townNavigationBindings.Add(i);
                townNavigation.ApplyBindingOverride(i, "");
            }
        }

        private void HandleStateChanged(PixeliveAppState prev, PixeliveAppState next)
        {
            bool showTitle = next == PixeliveAppState.Title;
            bool showRole = next == PixeliveAppState.RoleSelect || next == PixeliveAppState.Connecting;
            bool showTown = next == PixeliveAppState.InTown;
            ApplyPanelScaleForState(showRole);
            SetTownKeyboardMode(showTown);

            titleBackdrop.style.display = showTitle ? DisplayStyle.Flex : DisplayStyle.None;
            titleScreen.style.display = showTitle ? DisplayStyle.Flex : DisplayStyle.None;

            roleSelectBackdrop.style.display = DisplayStyle.None;
            roleSelectScreen.style.display = showRole ? DisplayStyle.Flex : DisplayStyle.None;
            if (soundButton != null)
                soundButton.style.display = showRole ? DisplayStyle.None : DisplayStyle.Flex;
            if (safeFrame != null)
                safeFrame.style.display = showRole ? DisplayStyle.None : DisplayStyle.Flex;

            if (!showTown) ResetChat();
            townScreen.style.display = showTown ? DisplayStyle.Flex : DisplayStyle.None;
            worldUiLayer.style.display = showTown ? DisplayStyle.Flex : DisplayStyle.None;
            if (worldPopoverLayer != null) worldPopoverLayer.style.display = showTown ? DisplayStyle.Flex : DisplayStyle.None;

            isModalVisible = next == PixeliveAppState.Disconnected;
            modalBackdrop.style.display = isModalVisible ? DisplayStyle.Flex : DisplayStyle.None;
            if (isModalVisible)
            {
                ResetTownHudDisconnected();
                modalTitleLabel.text = "连接已中断";
                modalMessageLabel.text = string.IsNullOrEmpty(stateMachine.DisconnectReason)
                    ? "请检查服务状态后重试（已保留角色与昵称）。"
                    : $"{stateMachine.DisconnectReason}\n已保留所选角色与昵称，可直接重试。";
                modalRetryButton?.Focus();
            }

            if (next == PixeliveAppState.RoleSelect)
            {
                ClearWorldNicknames();
                HideLandmarkCard();
                ApplyLandmarkPrompt(new LandmarkPromptViewModel(false, null, null, false));
                if (toastBanner != null) toastBanner.style.display = DisplayStyle.None;
                nicknameField.SetValueWithoutNotify(stateMachine.Nickname);
                tailorCard = PixeliveTailorSave.Load();
                tailorShop?.Bind(tailorCard, openCardIfSaved: PlayerPrefs.HasKey(PixeliveAppearanceCatalog.SaveKey));
                RefreshRoleCards();
                UpdateNicknameHint(stateMachine.Nickname, forceShowError: false);
            }

            if (next != PixeliveAppState.RoleSelect && next != PixeliveAppState.Connecting)
            {
                isNicknameFocused = false;
            }

            SetMutedVisual(currentMuted);
            SetBusy(stateMachine.IsBusy);
        }

        private void ApplyPanelScaleForState(bool tailorFullscreen)
        {
            if (panelSettings == null) return;
            if (tailorFullscreen)
            {
                // Tailor V3 layout is authored in CSS pixels; keep 1 panel unit = 1 screen pixel.
                panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
                panelSettings.scale = 1f;
            }
            else
            {
                panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panelSettings.referenceResolution = new Vector2Int(RefWidth, RefHeight);
                panelSettings.screenMatchMode = PanelScreenMatchMode.Expand;
            }
        }

        private static VisualElement CreateFullLayer(PickingMode pickingMode)
        {
            var el = new VisualElement();
            el.style.position = Position.Absolute;
            el.style.left = 0f;
            el.style.right = 0f;
            el.style.top = 0f;
            el.style.bottom = 0f;
            el.pickingMode = pickingMode;
            return el;
        }

        private static VisualElement CreateSafeLayer(PickingMode pickingMode)
        {
            var el = new VisualElement();
            el.style.position = Position.Absolute;
            el.style.left = SafeInset;
            el.style.right = SafeInset;
            el.style.top = SafeInset;
            el.style.bottom = SafeInset;
            el.pickingMode = pickingMode;
            return el;
        }

        private Button CreateStyledButton(string text, bool primary, float width, float height, Action onClick)
        {
            var btn = new Button(onClick) { text = text };
            btn.style.width = width;
            btn.style.height = height;
            btn.style.fontSize = ButtonFontSize;
            btn.style.unityFontStyleAndWeight = FontStyle.Bold;
            btn.style.unityTextAlign = TextAnchor.MiddleCenter;
            btn.style.borderTopLeftRadius = 12f;
            btn.style.borderTopRightRadius = 12f;
            btn.style.borderBottomLeftRadius = 12f;
            btn.style.borderBottomRightRadius = 12f;
            ApplyFont(btn);
            ApplyButtonStateColors(btn, primary, enabled: true);

            btn.RegisterCallback<FocusInEvent>(_ =>
            {
                btn.style.borderTopColor = CreamWhite;
                btn.style.borderRightColor = CreamWhite;
                btn.style.borderBottomColor = CreamWhite;
                btn.style.borderLeftColor = CreamWhite;
                btn.style.borderTopWidth = 5f;
                btn.style.borderRightWidth = 5f;
                btn.style.borderBottomWidth = 5f;
                btn.style.borderLeftWidth = 5f;
            });
            btn.RegisterCallback<FocusOutEvent>(_ => ApplyButtonStateColors(btn, primary, btn.enabledSelf));
            AttachPressOffset(btn);
            return btn;
        }

        private static void ApplyButtonStateColors(Button btn, bool primary, bool enabled)
        {
            btn.style.opacity = 1f;
            Color bg = !enabled ? DisabledBg : (primary ? Gold : NightBlue);
            Color fg = !enabled ? DisabledText : (primary ? DarkButtonText : CreamWhite);
            Color baseBorder = !enabled ? DisabledBorder : (primary ? DarkButtonText : Gold);
            bool focused = enabled && btn.panel != null && btn.focusController?.focusedElement == btn;
            Color border = focused ? CreamWhite : baseBorder;
            float borderWidth = focused ? 5f : 3f;
            btn.style.backgroundColor = bg;
            btn.style.color = fg;
            btn.style.borderTopWidth = borderWidth;
            btn.style.borderRightWidth = borderWidth;
            btn.style.borderBottomWidth = borderWidth;
            btn.style.borderLeftWidth = borderWidth;
            btn.style.borderTopColor = border;
            btn.style.borderRightColor = border;
            btn.style.borderBottomColor = border;
            btn.style.borderLeftColor = border;
        }

        public static void ApplyPanelBorder(VisualElement el, Color bg, Color border, float borderWidth, float radius)
        {
            el.style.backgroundColor = bg;
            el.style.borderTopWidth = borderWidth;
            el.style.borderRightWidth = borderWidth;
            el.style.borderBottomWidth = borderWidth;
            el.style.borderLeftWidth = borderWidth;
            el.style.borderTopColor = border;
            el.style.borderRightColor = border;
            el.style.borderBottomColor = border;
            el.style.borderLeftColor = border;
            el.style.borderTopLeftRadius = radius;
            el.style.borderTopRightRadius = radius;
            el.style.borderBottomLeftRadius = radius;
            el.style.borderBottomRightRadius = radius;
        }

        private static void AttachPressOffset(VisualElement el)
        {
            el.RegisterCallback<PointerDownEvent>(_ =>
            {
                if (el.enabledInHierarchy) el.style.translate = new Translate(0, 2);
            });
            el.RegisterCallback<PointerUpEvent>(_ => el.style.translate = new Translate(0, 0));
            el.RegisterCallback<PointerLeaveEvent>(_ => el.style.translate = new Translate(0, 0));
            el.RegisterCallback<PointerCancelEvent>(_ => el.style.translate = new Translate(0, 0));
        }

        public void Dispose()
        {
            SetTownKeyboardMode(false);
            ClearWorldNicknames();
            stateMachine.StateChanged -= HandleStateChanged;
            InputSystem.onDeviceChange -= OnDeviceChange;
            SubscribeKeyboard(null);
            tailorComposer?.Dispose();
            if (panelSettings != null)
            {
                UnityEngine.Object.Destroy(panelSettings);
            }
        }
    }
}
