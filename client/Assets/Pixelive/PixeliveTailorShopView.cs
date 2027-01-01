using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Pixelive
{
    /// <summary>
    /// Native UI Toolkit tailor shop matching Tailor46 V3: fullscreen stage, nameless avatar cards,
    /// four-direction preview, compare/undo/reset, and nickname confirmation.
    /// </summary>
    public sealed class PixeliveTailorShopView
    {
        public VisualElement Root { get; }
        public TextField NicknameField { get; private set; }
        public Label HintLabel { get; private set; }
        public Button JoinButton { get; private set; }
        public Button BackButton { get; private set; }
        public Button RandomNameButton { get; private set; }

        private static readonly Color GlassBg = new Color(16f / 255f, 20f / 255f, 44f / 255f, 0.80f);
        private static readonly Color DeepBg = new Color(16f / 255f, 19f / 255f, 41f / 255f, 1f);
        private static readonly Color GlassSurface = new Color(26f / 255f, 32f / 255f, 66f / 255f, 0.92f);
        private static readonly Color GoldBright = new Color(255f / 255f, 230f / 255f, 153f / 255f, 1f);
        private static readonly Color GoldMid = new Color(245f / 255f, 190f / 255f, 78f / 255f, 1f);
        private static readonly Color TextMain = new Color(255f / 255f, 247f / 255f, 232f / 255f, 1f);
        private static readonly Color TextSub = new Color(198f / 255f, 205f / 255f, 230f / 255f, 1f);
        private static readonly Color TextMuted = new Color(139f / 255f, 148f / 255f, 186f / 255f, 1f);
        private static readonly Color BrownInk = new Color(44f / 255f, 24f / 255f, 11f / 255f, 1f);
        private static readonly Color NavyCard = new Color(22f / 255f, 27f / 255f, 61f / 255f, 1f);

        private readonly PixeliveTailorComposer composer;
        private readonly System.Collections.Generic.Queue<(Image image, int body, int slot, int style, int color)> pendingThumbs
            = new System.Collections.Generic.Queue<(Image, int, int, int, int)>();
        private readonly Action<VisualElement> applyFont;
        private readonly Action clickFeedback;
        private readonly Texture2D backdropTex;
        private readonly Texture2D avatarMale;
        private readonly Texture2D avatarFemale;
        private readonly Texture2D rotLeftTex;
        private readonly Texture2D rotRightTex;

        private PixeliveTailorCard card;
        private PixeliveOutfitLoadout[] baselines = { new PixeliveOutfitLoadout(), new PixeliveOutfitLoadout() };
        private readonly List<PixeliveOutfitLoadout>[] history =
        {
            new List<PixeliveOutfitLoadout>(),
            new List<PixeliveOutfitLoadout>(),
        };

        private int activeCat;
        private int facingDir;
        private bool compareMode;
        private bool previewOpen;
        private bool previewSideMode;
        private bool savedOnce;

        private VisualElement stage;
        private VisualElement topbar;
        private Image bgImage;
        private Image charImage;
        private Image compareBeforeImage;
        private Image compareAfterImage;
        private VisualElement compareDivider;
        private Label dirLabel;
        private readonly VisualElement[] dirDots = new VisualElement[4];
        private Button genderBoy;
        private Button genderGirl;
        private VisualElement boyCheck;
        private VisualElement girlCheck;
        private VisualElement wardrobe;
        private VisualElement wardrobeBody;
        private readonly Button[] catTabs = new Button[4];
        private readonly Label[] catDots = new Label[4];
        private Label nickCounter;
        private Button nickClear;
        private Label diffText;
        private Button diffCompareBtn;
        private Button stageCompareBtn;
        private Button undoBtn;
        private Label undoCount;
        private Button resetBtn;
        private Button confirmBtn;
        private Label toastLabel;
        private VisualElement modal;
        private Image previewFront;
        private Image previewBack;
        private Label previewLabelA;
        private Label previewLabelB;
        private Button previewToggleBtn;
        private Label previewGender;
        private Label previewNick;
        private VisualElement previewList;
        private Label compareTagBefore;
        private Label compareTagAfter;
        private Label brandPill;
        private VisualElement nickBar;
        private VisualElement tabBar;
        private VisualElement diffBar;
        private VisualElement actionBar;
        private float toastUntil;
        private IVisualElementScheduledItem toastHideJob;

        public event Action BackRequested;
        public event Action JoinRequested;
        public event Action CardChanged;

        public PixeliveTailorShopView(
            PixeliveTailorComposer composer,
            Action<VisualElement> applyFont,
            Action<VisualElement, Color, Color, float, float> applyBorder,
            Action clickFeedback)
        {
            this.composer = composer;
            this.applyFont = applyFont;
            this.clickFeedback = clickFeedback;
            backdropTex = Resources.Load<Texture2D>("Tailor/Ui/ui_backdrop");
            avatarMale = Resources.Load<Texture2D>("Tailor/Ui/avatar_male");
            avatarFemale = Resources.Load<Texture2D>("Tailor/Ui/avatar_female");
            rotLeftTex = Resources.Load<Texture2D>("Tailor/Ui/rot_left");
            rotRightTex = Resources.Load<Texture2D>("Tailor/Ui/rot_right");
            Root = new VisualElement();
            Root.style.flexGrow = 1;
            Root.style.width = Length.Percent(100);
            Root.style.height = Length.Percent(100);
            Root.style.overflow = Overflow.Hidden;
            Root.style.backgroundColor = DeepBg;
            Root.pickingMode = PickingMode.Position;
            Root.focusable = true;
            Build();
            Root.RegisterCallback<GeometryChangedEvent>(_ => ApplyLayout());
            Root.RegisterCallback<KeyDownEvent>(OnKeyDown);
        }

        public PixeliveTailorCard CurrentCard => card;

        public void Bind(PixeliveTailorCard loaded, bool openCardIfSaved)
        {
            card = PixeliveAppearanceCatalog.SanitizeCard(loaded);
            savedOnce = openCardIfSaved && (PlayerPrefs.HasKey(PixeliveAppearanceCatalog.SaveKey) || PlayerPrefs.HasKey(PixeliveAppearanceCatalog.LegacySaveKey));
            activeCat = 0;
            facingDir = 0;
            compareMode = false;
            previewOpen = false;
            previewSideMode = false;
            history[0].Clear();
            history[1].Clear();
            baselines[0] = card.Boy.Outfit.Clone();
            baselines[1] = card.Girl.Outfit.Clone();
            if (NicknameField != null)
                NicknameField.SetValueWithoutNotify(card.Nickname ?? string.Empty);
            if (savedOnce) ShowToast("已恢复上次保存的造型，可随时编辑");
            Refresh();
        }

        public void SetBusy(bool busy)
        {
            Root.SetEnabled(!busy);
            if (JoinButton != null)
                JoinButton.text = busy ? "连接中..." : "确认造型";
        }

        public void Refresh()
        {
            if (card == null) card = PixeliveAppearanceCatalog.DefaultCard();
            ApplyGenderVisuals();
            RefreshDirection();
            RebuildWardrobe();
            RefreshDiffUi();
            RefreshStage();
            SyncNicknameUi();
            if (modal != null) modal.style.display = previewOpen ? DisplayStyle.Flex : DisplayStyle.None;
            ApplyLayout();
        }

        public void ShowMessage(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                if (HintLabel != null) HintLabel.style.display = DisplayStyle.None;
                return;
            }
            ShowToast(text);
            if (HintLabel != null)
            {
                HintLabel.text = text;
                HintLabel.style.display = DisplayStyle.None;
            }
        }

        public void Persist()
        {
            if (card == null) card = PixeliveAppearanceCatalog.DefaultCard();
            if (NicknameField != null)
                card.Nickname = PixeliveAppearanceCatalog.TruncateName((NicknameField.value ?? string.Empty).Trim());
            PixeliveTailorSave.Save(card);
            CardChanged?.Invoke();
        }

        public string ActiveRoleId => PixeliveAppearanceCatalog.RoleIdFromIndex(card != null ? card.Active : 0);

        public PixeliveOutfitLoadout ActiveOutfit => ActiveProfile().Outfit;

        public string CompactAppearance => PixeliveAppearanceCatalog.EncodeCompact(ActiveRoleId, ActiveOutfit);

        public void TickToast()
        {
            // Thumbnails are independent. Keep the first wardrobe layout off the bulk composition path.
            if (pendingThumbs.Count > 0)
            {
                var next = pendingThumbs.Dequeue();
                next.image.image = composer.ComposeItemThumbnail(next.body, next.slot, next.style, next.color);
            }
            if (toastLabel == null) return;
            if (toastLabel.style.display == DisplayStyle.Flex && Time.unscaledTime >= toastUntil)
                toastLabel.style.display = DisplayStyle.None;
        }

        private PixeliveCharacterProfile ActiveProfile()
        {
            return card.Active == 1 ? card.Girl : card.Boy;
        }

        private PixeliveOutfitLoadout ActiveBaseline()
        {
            return card.Active == 1 ? baselines[1] : baselines[0];
        }

        private void Build()
        {
            stage = new VisualElement();
            stage.style.position = Position.Absolute;
            stage.style.left = 0;
            stage.style.top = 0;
            stage.style.right = 0;
            stage.style.bottom = 0;
            stage.style.overflow = Overflow.Hidden;
            Root.Add(stage);

            bgImage = new Image { image = backdropTex, scaleMode = ScaleMode.StretchToFill };
            bgImage.style.position = Position.Absolute;
            stage.Add(bgImage);

            charImage = MakeCharImage();
            compareBeforeImage = MakeCharImage();
            compareAfterImage = MakeCharImage();
            stage.Add(charImage);
            stage.Add(compareBeforeImage);
            stage.Add(compareAfterImage);

            compareDivider = new VisualElement();
            compareDivider.style.position = Position.Absolute;
            compareDivider.style.width = 2f;
            compareDivider.style.backgroundColor = new Color(247f / 255f, 201f / 255f, 107f / 255f, 0.55f);
            compareDivider.pickingMode = PickingMode.Ignore;
            stage.Add(compareDivider);

            compareTagBefore = MakePill("修改前", false);
            compareTagAfter = MakePill("当前试穿", true);
            stage.Add(compareTagBefore);
            stage.Add(compareTagAfter);

            topbar = new VisualElement();
            topbar.style.position = Position.Absolute;
            topbar.style.left = 18f;
            topbar.style.top = 16f;
            topbar.style.right = 18f;
            topbar.style.flexDirection = FlexDirection.Row;
            topbar.style.justifyContent = Justify.SpaceBetween;
            topbar.pickingMode = PickingMode.Ignore;
            stage.Add(topbar);

            var brandRow = new VisualElement();
            brandRow.style.flexDirection = FlexDirection.Row;
            brandRow.style.alignItems = Align.Center;
            brandRow.pickingMode = PickingMode.Position;
            topbar.Add(brandRow);

            BackButton = MakeRoundButton("返回", false, 72f, 36f, () =>
            {
                clickFeedback?.Invoke();
                if (previewOpen)
                {
                    previewOpen = false;
                    Refresh();
                    return;
                }
                if (compareMode)
                {
                    compareMode = false;
                    Refresh();
                    return;
                }
                BackRequested?.Invoke();
            });
            brandRow.Add(BackButton);

            brandPill = MakePill("❄  冬夜裁缝铺", false);
            brandPill.style.marginLeft = 8f;
            brandRow.Add(brandPill);

            var topRight = new VisualElement();
            topRight.style.flexDirection = FlexDirection.Row;
            topRight.style.alignItems = Align.Center;
            topRight.pickingMode = PickingMode.Position;
            topbar.Add(topRight);

            var dirBadge = MakePill(string.Empty, false);
            dirBadge.style.flexDirection = FlexDirection.Row;
            dirBadge.style.alignItems = Align.Center;
            dirLabel = MakeLabel("正面", 14, GoldBright, true);
            dirBadge.Add(dirLabel);
            var dots = new VisualElement();
            dots.style.flexDirection = FlexDirection.Row;
            dots.style.marginLeft = 8f;
            for (int i = 0; i < 4; i++)
            {
                dirDots[i] = new VisualElement();
                dirDots[i].style.width = 7f;
                dirDots[i].style.height = 7f;
                dirDots[i].style.borderTopLeftRadius = 4f;
                dirDots[i].style.borderTopRightRadius = 4f;
                dirDots[i].style.borderBottomLeftRadius = 4f;
                dirDots[i].style.borderBottomRightRadius = 4f;
                dirDots[i].style.marginLeft = 3f;
                dots.Add(dirDots[i]);
            }
            dirBadge.Add(dots);
            topRight.Add(dirBadge);

            stageCompareBtn = MakeRoundButton("前后对比", false, 108f, 34f, ToggleCompare);
            stageCompareBtn.style.marginLeft = 8f;
            topRight.Add(stageCompareBtn);

            rotateLeft = MakeArrowButton(rotLeftTex, () => SetDirection(facingDir - 1));
            rotateRight = MakeArrowButton(rotRightTex, () => SetDirection(facingDir + 1));
            stage.Add(rotateLeft);
            stage.Add(rotateRight);

            genderDock = new VisualElement();
            genderDock.style.position = Position.Absolute;
            genderDock.style.flexDirection = FlexDirection.Row;
            genderDock.style.alignItems = Align.Center;
            stage.Add(genderDock);
            genderBoy = MakeGenderCard(0, avatarMale, "♂", out boyCheck);
            genderGirl = MakeGenderCard(1, avatarFemale, "♀", out girlCheck);
            genderBoy.style.marginRight = 16f;
            genderDock.Add(genderBoy);
            genderDock.Add(genderGirl);

            toastLabel = MakeLabel(string.Empty, 14, GoldBright, true);
            toastLabel.style.position = Position.Absolute;
            toastLabel.style.paddingLeft = 16f;
            toastLabel.style.paddingRight = 16f;
            toastLabel.style.paddingTop = 8f;
            toastLabel.style.paddingBottom = 8f;
            toastLabel.style.backgroundColor = new Color(16f / 255f, 20f / 255f, 44f / 255f, 0.90f);
            toastLabel.style.borderTopLeftRadius = 16f;
            toastLabel.style.borderTopRightRadius = 16f;
            toastLabel.style.borderBottomLeftRadius = 16f;
            toastLabel.style.borderBottomRightRadius = 16f;
            toastLabel.style.display = DisplayStyle.None;
            toastLabel.pickingMode = PickingMode.Ignore;
            stage.Add(toastLabel);

            wardrobe = new VisualElement();
            wardrobe.style.position = Position.Absolute;
            wardrobe.style.flexDirection = FlexDirection.Column;
            wardrobe.style.backgroundColor = GlassBg;
            wardrobe.style.unityBackgroundImageTintColor = Color.white;
            wardrobe.style.borderTopLeftRadius = 18f;
            wardrobe.style.borderTopRightRadius = 18f;
            wardrobe.style.borderBottomLeftRadius = 18f;
            wardrobe.style.borderBottomRightRadius = 18f;
            wardrobe.style.borderTopWidth = 1f;
            wardrobe.style.borderRightWidth = 1f;
            wardrobe.style.borderBottomWidth = 1f;
            wardrobe.style.borderLeftWidth = 1f;
            wardrobe.style.borderTopColor = new Color(242f / 255f, 204f / 255f, 128f / 255f, 0.36f);
            wardrobe.style.borderRightColor = wardrobe.style.borderTopColor;
            wardrobe.style.borderBottomColor = wardrobe.style.borderTopColor;
            wardrobe.style.borderLeftColor = wardrobe.style.borderTopColor;
            wardrobe.style.overflow = Overflow.Hidden;
            Root.Add(wardrobe);

            nickBar = new VisualElement();
            nickBar.style.flexDirection = FlexDirection.Row;
            nickBar.style.flexShrink = 0;
            nickBar.style.alignItems = Align.Center;
            nickBar.style.paddingLeft = 16f;
            nickBar.style.paddingRight = 16f;
            nickBar.style.paddingTop = 12f;
            nickBar.style.paddingBottom = 10f;
            wardrobe.Add(nickBar);
            nickBar.Add(MakeLabel("昵称", 14, GoldBright, true));

            NicknameField = new TextField();
            NicknameField.style.flexGrow = 1;
            NicknameField.style.height = 36f;
            NicknameField.style.marginLeft = 10f;
            NicknameField.style.marginRight = 8f;
            NicknameField.style.fontSize = 15f;
            NicknameField.textEdition.placeholder = "输入角色昵称（最多 12 字）";
            applyFont?.Invoke(NicknameField);
            NicknameField.RegisterValueChangedCallback(_ =>
            {
                if (card == null) return;
                card.Nickname = PixeliveAppearanceCatalog.TruncateName(NicknameField.value ?? string.Empty);
                SyncNicknameUi();
            });
            nickBar.Add(NicknameField);

            nickCounter = MakeLabel("0/12", 12, TextMuted, false);
            nickBar.Add(nickCounter);
            nickClear = MakeRoundButton("清空", false, 52f, 28f, () =>
            {
                NicknameField.value = string.Empty;
                if (card != null) card.Nickname = string.Empty;
                SyncNicknameUi();
            });
            nickClear.style.marginLeft = 6f;
            nickBar.Add(nickClear);

            tabBar = new VisualElement();
            tabBar.style.flexDirection = FlexDirection.Row;
            tabBar.style.flexShrink = 0;
            tabBar.style.paddingLeft = 16f;
            tabBar.style.paddingRight = 16f;
            tabBar.style.paddingBottom = 8f;
            wardrobe.Add(tabBar);
            var tabs = tabBar;
            for (int i = 0; i < 4; i++)
            {
                int cat = i;
                catTabs[i] = MakeRoundButton(PixeliveAppearanceCatalog.CategoryLabels[i], false, 0f, 36f, () =>
                {
                    clickFeedback?.Invoke();
                    activeCat = cat;
                    if (activeCat == 3) facingDir = 2;
                    RebuildWardrobe();
                    RefreshStage();
                    ApplyLayout();
                });
                catTabs[i].style.flexGrow = 1;
                catTabs[i].style.flexShrink = 0;
                catTabs[i].style.minHeight = 40f;
                catTabs[i].style.marginRight = i < 3 ? 6f : 0f;
                catTabs[i].pickingMode = PickingMode.Position;
                catDots[i] = MakeLabel("•", 12, GoldMid, true);
                catDots[i].style.display = DisplayStyle.None;
                catTabs[i].Add(catDots[i]);
                tabs.Add(catTabs[i]);
            }

            wardrobeBody = new ScrollView(ScrollViewMode.Vertical);
            if (wardrobeBody is ScrollView wardrobeScroll)
            {
                wardrobeScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
                wardrobeScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            }
            wardrobeBody.style.flexGrow = 1;
            wardrobeBody.style.flexShrink = 1;
            wardrobeBody.style.minHeight = 80f;
            wardrobeBody.style.paddingLeft = 16f;
            wardrobeBody.style.paddingRight = 16f;
            wardrobeBody.style.paddingTop = 8f;
            wardrobeBody.style.paddingBottom = 8f;
            wardrobe.Add(wardrobeBody);

            diffBar = new VisualElement();
            diffBar.style.flexDirection = FlexDirection.Row;
            diffBar.style.flexShrink = 0;
            diffBar.style.alignItems = Align.Center;
            diffBar.style.justifyContent = Justify.SpaceBetween;
            diffBar.style.paddingLeft = 16f;
            diffBar.style.paddingRight = 16f;
            diffBar.style.paddingTop = 8f;
            diffBar.style.paddingBottom = 8f;
            wardrobe.Add(diffBar);
            diffText = MakeLabel("当前与基准造型一致", 13, TextMuted, false);
            diffText.style.flexGrow = 1;
            diffBar.Add(diffText);
            diffCompareBtn = MakeRoundButton("前后对比", false, 96f, 30f, ToggleCompare);
            diffBar.Add(diffCompareBtn);

            actionBar = new VisualElement();
            actionBar.style.flexDirection = FlexDirection.Row;
            actionBar.style.flexShrink = 0;
            var actions = actionBar;
            actions.style.paddingLeft = 16f;
            actions.style.paddingRight = 16f;
            actions.style.paddingTop = 10f;
            actions.style.paddingBottom = 14f;
            wardrobe.Add(actions);
            undoBtn = MakeRoundButton("撤销", false, 0f, 42f, DoUndo);
            undoBtn.style.flexGrow = 1;
            undoBtn.style.marginRight = 8f;
            undoCount = MakeLabel("0", 12, GoldBright, true);
            undoCount.style.display = DisplayStyle.None;
            undoBtn.Add(undoCount);
            resetBtn = MakeRoundButton("重置", false, 0f, 42f, DoReset);
            resetBtn.style.flexGrow = 1;
            resetBtn.style.marginRight = 8f;
            confirmBtn = MakeRoundButton("确认造型", true, 0f, 42f, OpenPreview);
            confirmBtn.style.flexGrow = 2;
            JoinButton = confirmBtn;
            actions.Add(undoBtn);
            actions.Add(resetBtn);
            actions.Add(confirmBtn);

            HintLabel = MakeLabel(string.Empty, 13, PixeliveUiController.WarnTint, false);
            HintLabel.style.display = DisplayStyle.None;
            HintLabel.style.position = Position.Absolute;
            HintLabel.pickingMode = PickingMode.Ignore;
            wardrobe.Add(HintLabel);

            RandomNameButton = new Button { text = string.Empty };
            RandomNameButton.style.display = DisplayStyle.None;
            wardrobe.Add(RandomNameButton);

            BuildModal();
        }

        private Button rotateLeft;
        private Button rotateRight;
        private VisualElement genderDock;
        private Image boyAvatarImage;
        private Image girlAvatarImage;
        private VisualElement modalCard;
        private VisualElement modalBody;
        private VisualElement modalVisual;
        private bool layoutNarrow;
        private bool layoutCompact;

        private void BuildModal()
        {
            modal = new VisualElement();
            modal.style.position = Position.Absolute;
            modal.style.left = 0;
            modal.style.top = 0;
            modal.style.right = 0;
            modal.style.bottom = 0;
            modal.style.backgroundColor = new Color(8f / 255f, 10f / 255f, 24f / 255f, 0.72f);
            modal.style.alignItems = Align.Center;
            modal.style.justifyContent = Justify.Center;
            modal.style.display = DisplayStyle.None;
            Root.Add(modal);

            modalCard = new VisualElement();
            var cardEl = modalCard;
            cardEl.style.width = Length.Percent(72);
            cardEl.style.maxWidth = 760f;
            cardEl.style.maxHeight = Length.Percent(92);
            cardEl.style.backgroundColor = new Color(18f / 255f, 22f / 255f, 48f / 255f, 0.96f);
            cardEl.style.borderTopLeftRadius = 20f;
            cardEl.style.borderTopRightRadius = 20f;
            cardEl.style.borderBottomLeftRadius = 20f;
            cardEl.style.borderBottomRightRadius = 20f;
            cardEl.style.borderTopWidth = 1f;
            cardEl.style.borderRightWidth = 1f;
            cardEl.style.borderBottomWidth = 1f;
            cardEl.style.borderLeftWidth = 1f;
            cardEl.style.borderTopColor = new Color(245f / 255f, 202f / 255f, 122f / 255f, 0.50f);
            cardEl.style.borderRightColor = cardEl.style.borderTopColor;
            cardEl.style.borderBottomColor = cardEl.style.borderTopColor;
            cardEl.style.borderLeftColor = cardEl.style.borderTopColor;
            modal.Add(cardEl);

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.alignItems = Align.Center;
            header.style.paddingLeft = 20f;
            header.style.paddingRight = 16f;
            header.style.paddingTop = 14f;
            header.style.paddingBottom = 12f;
            cardEl.Add(header);
            header.Add(MakeLabel("❄  造型确认预览", 18, GoldBright, true));
            header.Add(MakeRoundButton("×", false, 32f, 32f, ClosePreview));

            modalBody = new VisualElement();
            var body = modalBody;
            body.style.flexDirection = FlexDirection.Row;
            body.style.paddingLeft = 18f;
            body.style.paddingRight = 18f;
            body.style.paddingBottom = 12f;
            cardEl.Add(body);

            modalVisual = new VisualElement();
            var visual = modalVisual;
            visual.style.flexGrow = 1.15f;
            visual.style.marginRight = 16f;
            body.Add(visual);
            var shots = new VisualElement();
            shots.style.flexDirection = FlexDirection.Row;
            visual.Add(shots);
            previewFront = MakeCharImage();
            previewBack = MakeCharImage();
            previewFront.style.position = Position.Relative;
            previewBack.style.position = Position.Relative;
            previewFront.style.width = 180f;
            previewFront.style.height = 220f;
            previewBack.style.width = 180f;
            previewBack.style.height = 220f;
            previewFront.style.marginRight = 10f;
            var shotA = WrapShot(previewFront, out previewLabelA);
            var shotB = WrapShot(previewBack, out previewLabelB);
            shots.Add(shotA);
            shots.Add(shotB);
            previewToggleBtn = MakeRoundButton("切换左右侧视图", false, 160f, 30f, () =>
            {
                previewSideMode = !previewSideMode;
                RefreshPreviewModal();
            });
            previewToggleBtn.style.alignSelf = Align.Center;
            previewToggleBtn.style.marginTop = 10f;
            visual.Add(previewToggleBtn);

            var info = new VisualElement();
            info.style.flexGrow = 1;
            body.Add(info);
            var identity = new VisualElement();
            identity.style.flexDirection = FlexDirection.Row;
            identity.style.alignItems = Align.Center;
            identity.style.marginBottom = 10f;
            info.Add(identity);
            previewGender = MakeLabel("♂", 20, BrownInk, true);
            previewGender.style.width = 36f;
            previewGender.style.height = 36f;
            previewGender.style.unityTextAlign = TextAnchor.MiddleCenter;
            previewGender.style.backgroundColor = GoldMid;
            previewGender.style.borderTopLeftRadius = 10f;
            previewGender.style.borderTopRightRadius = 10f;
            previewGender.style.borderBottomLeftRadius = 10f;
            previewGender.style.borderBottomRightRadius = 10f;
            previewGender.style.marginRight = 10f;
            identity.Add(previewGender);
            previewNick = MakeLabel("未填写昵称", 18, GoldBright, true);
            identity.Add(previewNick);
            info.Add(MakeLabel("当前穿戴清单", 13, TextSub, true));
            previewList = new VisualElement();
            previewList.style.marginTop = 8f;
            info.Add(previewList);

            var footer = new VisualElement();
            footer.style.flexDirection = FlexDirection.Row;
            footer.style.justifyContent = Justify.FlexEnd;
            footer.style.paddingLeft = 18f;
            footer.style.paddingRight = 18f;
            footer.style.paddingTop = 12f;
            footer.style.paddingBottom = 14f;
            cardEl.Add(footer);
            var back = MakeRoundButton("返回修改", false, 124f, 40f, ClosePreview);
            back.style.marginRight = 10f;
            footer.Add(back);
            footer.Add(MakeRoundButton("保存造型", true, 124f, 40f, SaveAndJoin));
        }

        private VisualElement WrapShot(Image image, out Label tag)
        {
            var wrap = new VisualElement();
            wrap.style.flexGrow = 1;
            wrap.style.alignItems = Align.Center;
            wrap.style.backgroundColor = new Color(15f / 255f, 18f / 255f, 38f / 255f, 0.92f);
            wrap.style.borderTopLeftRadius = 14f;
            wrap.style.borderTopRightRadius = 14f;
            wrap.style.borderBottomLeftRadius = 14f;
            wrap.style.borderBottomRightRadius = 14f;
            wrap.style.paddingTop = 8f;
            wrap.style.paddingBottom = 8f;
            wrap.Add(image);
            tag = MakePill("正面", false);
            wrap.Add(tag);
            return wrap;
        }

        private void ApplyLayout()
        {
            float w = Root.resolvedStyle.width;
            float h = Root.resolvedStyle.height;
            if (w < 8f || h < 8f) return;
            bool narrow = Screen.width <= 900 || w / h < 0.72f;
            bool compact = !narrow && h <= 760f;
            bool breakpointChanged = narrow != layoutNarrow || compact != layoutCompact;
            layoutNarrow = narrow;
            layoutCompact = compact;
            ApplyChromeSizes();
            if (breakpointChanged && card != null) RebuildWardrobe();

            if (narrow)
            {
                float stageH = Mathf.Clamp(h * 0.43f, 332f, 390f);
                stage.style.bottom = StyleKeyword.Null;
                stage.style.height = stageH;
                wardrobe.style.left = 0f;
                wardrobe.style.right = 0f;
                wardrobe.style.top = stageH;
                wardrobe.style.bottom = 0f;
                wardrobe.style.width = StyleKeyword.Null;
                wardrobe.style.borderBottomLeftRadius = 0f;
                wardrobe.style.borderBottomRightRadius = 0f;
                wardrobe.style.backgroundColor = DeepBg;
                if (topbar != null) topbar.style.right = 18f;
            }
            else
            {
                stage.style.height = StyleKeyword.Null;
                stage.style.bottom = 0f;
                float panelW = Mathf.Clamp(w * 0.405f, 430f, 568f);
                wardrobe.style.top = 16f;
                wardrobe.style.right = 16f;
                wardrobe.style.bottom = 16f;
                wardrobe.style.left = StyleKeyword.Null;
                wardrobe.style.width = panelW;
                wardrobe.style.borderBottomLeftRadius = 18f;
                wardrobe.style.borderBottomRightRadius = 18f;
                wardrobe.style.backgroundColor = GlassBg;
                if (topbar != null) topbar.style.right = panelW + 34f;
            }

            LayoutStage(w, narrow ? Mathf.Clamp(h * 0.43f, 332f, 390f) : h, narrow, compact);
        }

        private void ApplyChromeSizes()
        {
            float cardW = layoutNarrow ? 146f : (layoutCompact ? 168f : 186f);
            float cardH = layoutNarrow ? 56f : (layoutCompact ? 68f : 76f);
            float avatar = layoutNarrow ? 46f : (layoutCompact ? 58f : 64f);
            if (genderBoy != null)
            {
                genderBoy.style.width = cardW;
                genderBoy.style.height = cardH;
                genderBoy.style.marginRight = layoutNarrow ? 10f : (layoutCompact ? 12f : 16f);
            }
            if (genderGirl != null)
            {
                genderGirl.style.width = cardW;
                genderGirl.style.height = cardH;
            }
            if (boyAvatarImage != null)
            {
                boyAvatarImage.style.width = avatar;
                boyAvatarImage.style.height = avatar;
            }
            if (girlAvatarImage != null)
            {
                girlAvatarImage.style.width = avatar;
                girlAvatarImage.style.height = avatar;
            }
            float actionH = layoutNarrow || layoutCompact ? 38f : 42f;
            if (undoBtn != null) undoBtn.style.height = actionH;
            if (resetBtn != null) resetBtn.style.height = actionH;
            if (confirmBtn != null) confirmBtn.style.height = actionH;
            if (topbar != null)
            {
                topbar.style.left = layoutNarrow ? 10f : 18f;
                topbar.style.top = layoutNarrow ? 10f : 16f;
            }
            if (brandPill != null)
                brandPill.style.display = layoutNarrow ? DisplayStyle.None : DisplayStyle.Flex;
            if (stageCompareBtn != null && layoutNarrow)
                stageCompareBtn.style.display = DisplayStyle.None;
            if (actionBar != null)
                actionBar.style.paddingBottom = layoutNarrow ? 18f : 14f;
            if (modalCard != null)
            {
                modalCard.style.width = layoutNarrow ? Length.Percent(94) : Length.Percent(72);
            }
            if (modalBody != null)
            {
                modalBody.style.flexDirection = layoutNarrow ? FlexDirection.Column : FlexDirection.Row;
            }
            if (modalVisual != null)
            {
                modalVisual.style.marginRight = layoutNarrow ? 0f : 16f;
                modalVisual.style.marginBottom = layoutNarrow ? 12f : 0f;
            }
            float preview = layoutNarrow ? 140f : 180f;
            float previewH = layoutNarrow ? 185f : 220f;
            if (previewFront != null)
            {
                previewFront.style.width = preview;
                previewFront.style.height = previewH;
            }
            if (previewBack != null)
            {
                previewBack.style.width = preview;
                previewBack.style.height = previewH;
            }
        }

        private void LayoutStage(float cssW, float cssH, bool isMobile, bool compact)
        {
            const float bgW = 1672f;
            const float bgH = 941f;
            const float rugX = 468f;
            const float rugY = 615f;
            float panelW = isMobile ? 0f : wardrobe.resolvedStyle.width;
            if (panelW < 1f) panelW = isMobile ? 0f : Mathf.Clamp(cssW * 0.405f, 430f, 568f);
            float stageVisibleW = isMobile ? cssW : Mathf.Max(320f, cssW - panelW - 32f);

            float bgScale, bgX, bgY, feetX, feetY, charScale;
            if (!isMobile)
            {
                bgScale = Mathf.Max(cssW / bgW, cssH / bgH);
                float drawW = bgW * bgScale;
                float drawH = bgH * bgScale;
                if (drawW < cssW || drawH < cssH)
                {
                    bgScale = Mathf.Max(bgScale, cssW / bgW, cssH / bgH);
                    drawW = bgW * bgScale;
                    drawH = bgH * bgScale;
                }
                float dockReserve = compact ? 102f : 122f;
                float desiredRugY = Mathf.Min(cssH - dockReserve - 42f, cssH * 0.69f);
                bgX = stageVisibleW * 0.5f - rugX * bgScale;
                bgY = desiredRugY - rugY * bgScale;
                if (drawW >= cssW)
                    bgX = Mathf.Clamp(bgX, cssW - drawW, 0f);
                else
                    bgX = (cssW - drawW) * 0.5f;
                if (drawH >= cssH)
                    bgY = Mathf.Clamp(bgY, cssH - drawH, 0f);
                else
                    bgY = (cssH - drawH) * 0.5f;
                feetX = Mathf.Clamp(stageVisibleW * 0.5f, 96f, Mathf.Max(96f, stageVisibleW - 96f));
                feetY = Mathf.Clamp(bgY + rugY * bgScale, 180f, cssH - (compact ? 108f : 128f));
                charScale = bgScale * 0.98f;
            }
            else
            {
                bgScale = Mathf.Max(cssW / 760f, cssH / 640f, cssH / bgH);
                float drawW = bgW * bgScale;
                float drawH = bgH * bgScale;
                bgX = cssW * 0.5f - rugX * bgScale;
                bgX = Mathf.Min(0f, Mathf.Max(cssW - drawW, bgX));
                bgY = (cssH - 86f) - rugY * bgScale;
                bgY = Mathf.Min(0f, Mathf.Max(cssH - drawH, bgY));
                feetX = bgX + rugX * bgScale;
                feetY = bgY + rugY * bgScale;
                charScale = Mathf.Min(bgScale * 0.90f, (cssH - 120f) / 500f);
            }

            bgImage.style.left = bgX;
            bgImage.style.top = bgY;
            bgImage.style.width = bgW * bgScale;
            bgImage.style.height = bgH * bgScale;

            float dockW = isMobile ? 312f : (compact ? 360f : 388f);
            if (isMobile) dockW = 146f * 2f + 10f;
            genderDock.style.left = (isMobile ? cssW * 0.5f : stageVisibleW * 0.5f) - dockW * 0.5f;
            genderDock.style.bottom = isMobile ? 8f : (compact ? 14f : 24f);
            toastLabel.style.left = (isMobile ? cssW * 0.5f : stageVisibleW * 0.5f) - 140f;
            toastLabel.style.bottom = isMobile ? 72f : 116f;

            if (!compareMode)
            {
                PlaceCharacter(charImage, ActiveOutfit, facingDir, feetX, feetY, charScale, false);
                compareBeforeImage.style.display = DisplayStyle.None;
                compareAfterImage.style.display = DisplayStyle.None;
                compareDivider.style.display = DisplayStyle.None;
                compareTagBefore.style.display = DisplayStyle.None;
                compareTagAfter.style.display = DisplayStyle.None;
                charImage.style.display = DisplayStyle.Flex;
                float dx = Mathf.Max(isMobile ? 92f : 128f, 196f * charScale);
                float arrowY = feetY - 125f * charScale;
                float stageRight = (isMobile ? cssW : stageVisibleW) - 36f;
                PlaceArrow(rotateLeft, Mathf.Clamp(feetX - dx, 36f, stageRight), arrowY);
                PlaceArrow(rotateRight, Mathf.Clamp(feetX + dx, 36f, stageRight), arrowY);
            }
            else
            {
                charImage.style.display = DisplayStyle.None;
                float midX = stageVisibleW * 0.5f;
                float spread = Mathf.Min(stageVisibleW * 0.25f, isMobile ? 92f : 185f);
                float cmpScale = charScale * (isMobile ? 0.78f : 0.84f);
                float cmpFeetY = feetY + (isMobile ? 6f : 8f);
                PlaceCharacter(compareBeforeImage, ActiveBaseline(), facingDir, midX - spread, cmpFeetY, cmpScale, true);
                PlaceCharacter(compareAfterImage, ActiveOutfit, facingDir, midX + spread, cmpFeetY, cmpScale, true);
                compareDivider.style.display = DisplayStyle.Flex;
                compareDivider.style.left = midX;
                compareDivider.style.top = cmpFeetY - 460f * cmpScale;
                compareDivider.style.height = 480f * cmpScale;
                float tagY = Mathf.Max(isMobile ? 54f : 68f, cmpFeetY - 532f * cmpScale);
                PlaceTag(compareTagBefore, midX - spread, tagY);
                PlaceTag(compareTagAfter, midX + spread, tagY);
                float arrowY = cmpFeetY - 110f * cmpScale;
                PlaceArrow(rotateLeft, Mathf.Max(28f, midX - spread - 108f * cmpScale), arrowY);
                PlaceArrow(rotateRight, Mathf.Min(stageVisibleW - 28f, midX + spread + 108f * cmpScale), arrowY);
            }
        }

        private void PlaceCharacter(Image image, PixeliveOutfitLoadout outfit, int dir, float feetX, float feetY, float scale, bool show)
        {
            image.style.display = show || image == charImage ? DisplayStyle.Flex : DisplayStyle.None;
            var facing = DirToFacing(dir);
            var look = composer.Compose(ActiveRoleId, outfit, facing, 64f);
            if (look == null || look.Texture == null)
            {
                image.image = null;
                return;
            }
            image.image = look.Texture;
            float dw = look.Width * scale;
            float dh = look.Height * scale;
            image.style.width = dw;
            image.style.height = dh;
            image.style.left = feetX - look.Pivot.x * dw;
            image.style.top = feetY - (1f - look.Pivot.y) * dh;
        }

        private static PixeliveFacing DirToFacing(int dir)
        {
            return dir switch
            {
                1 => PixeliveFacing.SW,
                2 => PixeliveFacing.NE,
                3 => PixeliveFacing.NW,
                _ => PixeliveFacing.SE,
            };
        }

        private void PlaceArrow(Button btn, float x, float y)
        {
            btn.style.left = x - 28f;
            btn.style.top = y - 24f;
        }

        private void PlaceTag(Label tag, float x, float y)
        {
            tag.style.display = DisplayStyle.Flex;
            tag.style.left = x - 48f;
            tag.style.top = y - 12f;
        }

        private void RefreshStage()
        {
            ApplyLayout();
        }

        private void RebuildWardrobe()
        {
            pendingThumbs.Clear();
            if (wardrobeBody == null) return;
            if (wardrobeBody is ScrollView scroll) scroll.contentContainer.Clear();
            else wardrobeBody.Clear();
            var outfit = ActiveProfile().Outfit;
            int body = card.Active;

            for (int i = 0; i < 4; i++)
            {
                bool on = i == activeCat;
                StyleTab(catTabs[i], on);
            }

            if (activeCat == 0)
            {
                var colorSec = MakeSection();
                var head = MakeSectionHead("发色", "通用", true, PixeliveAppearanceCatalog.ColorNames[Mathf.Clamp(outfit.Color, 0, 6)]);
                colorSec.Add(head);
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.justifyContent = Justify.SpaceBetween;
                for (int i = 0; i < PixeliveAppearanceCatalog.ColorCount; i++)
                {
                    int color = i;
                    var swatch = new Button(() =>
                    {
                        if (ActiveProfile().Outfit.Color == color) return;
                        clickFeedback?.Invoke();
                        PushUndo();
                        ActiveProfile().Outfit.Color = color;
                        Refresh();
                    });
                    swatch.text = outfit.Color == color ? "✓" : string.Empty;
                    float swatchSize = layoutNarrow ? 30f : 36f;
                    swatch.style.width = swatchSize;
                    swatch.style.height = swatchSize;
                    swatch.style.borderTopLeftRadius = swatchSize * 0.5f;
                    swatch.style.borderTopRightRadius = swatchSize * 0.5f;
                    swatch.style.borderBottomLeftRadius = swatchSize * 0.5f;
                    swatch.style.borderBottomRightRadius = swatchSize * 0.5f;
                    swatch.style.backgroundColor = (Color)PixeliveAppearanceCatalog.HairPalette[i];
                    swatch.style.color = Color.white;
                    swatch.style.unityFontStyleAndWeight = FontStyle.Bold;
                    applyFont?.Invoke(swatch);
                    float border = outfit.Color == color ? 3f : 2f;
                    swatch.style.borderTopWidth = border;
                    swatch.style.borderRightWidth = border;
                    swatch.style.borderBottomWidth = border;
                    swatch.style.borderLeftWidth = border;
                    swatch.style.borderTopColor = outfit.Color == color ? Color.white : GoldMid;
                    swatch.style.borderRightColor = swatch.style.borderTopColor;
                    swatch.style.borderBottomColor = swatch.style.borderTopColor;
                    swatch.style.borderLeftColor = swatch.style.borderTopColor;
                    row.Add(swatch);
                }
                colorSec.Add(row);
                wardrobeBody.Add(colorSec);
            }

            int[] slots = PixeliveAppearanceCatalog.CategorySlots[activeCat];
            for (int s = 0; s < slots.Length; s++)
            {
                int slot = slots[s];
                var block = new VisualElement();
                block.style.marginBottom = 10f;
                string title = slot == 0 ? "发型款式" : PixeliveAppearanceCatalog.SlotLabels[slot];
                string hint;
                int equipped = outfit.GetSlot(slot);
                bool fallback = PixeliveAppearanceCatalog.SlotUsesFallback(slot) && equipped < 0;
                if (slot == 0) hint = "当前：" + PixeliveAppearanceCatalog.ItemDisplayName(body, 0, outfit.Hair);
                else if (PixeliveAppearanceCatalog.SlotUsesFallback(slot))
                    hint = fallback ? "已卸下 · 显示基础打底" : "点击已穿回落打底";
                else hint = equipped >= 0 ? "点击已戴摘除" : "未佩戴";
                block.Add(MakeSectionHead(title, PixeliveAppearanceCatalog.FitLabel(body, slot), PixeliveAppearanceCatalog.SlotFit(body, slot) == PixeliveItemFit.Universal, hint));

                var grid = new VisualElement();
                grid.style.flexDirection = FlexDirection.Row;
                grid.style.flexWrap = Wrap.Wrap;
                for (int style = 0; style < PixeliveAppearanceCatalog.StyleCount; style++)
                {
                    int chosen = style;
                    bool on = equipped == style;
                    bool fallbackTarget = fallback && style == PixeliveAppearanceCatalog.FallbackStyle(slot);
                    var cardBtn = new Button(() => SelectItem(slot, chosen));
                    cardBtn.style.width = Length.Percent(31.5f);
                    cardBtn.style.marginRight = Length.Percent(1.5f);
                    cardBtn.style.marginBottom = 8f;
                    cardBtn.style.minHeight = layoutNarrow ? 90f : (layoutCompact ? 98f : 112f);
                    cardBtn.pickingMode = PickingMode.Position;
                    cardBtn.style.minWidth = 0f;
                    cardBtn.style.alignItems = Align.Center;
                    cardBtn.style.backgroundColor = on ? new Color(84f / 255f, 62f / 255f, 74f / 255f, 0.86f) : GlassSurface;
                    cardBtn.style.borderTopLeftRadius = 12f;
                    cardBtn.style.borderTopRightRadius = 12f;
                    cardBtn.style.borderBottomLeftRadius = 12f;
                    cardBtn.style.borderBottomRightRadius = 12f;
                    float bw = on ? 2f : 1f;
                    cardBtn.style.borderTopWidth = bw;
                    cardBtn.style.borderRightWidth = bw;
                    cardBtn.style.borderBottomWidth = bw;
                    cardBtn.style.borderLeftWidth = bw;
                    Color bc = on || fallbackTarget ? GoldMid : new Color(242f / 255f, 204f / 255f, 128f / 255f, 0.18f);
                    cardBtn.style.borderTopColor = bc;
                    cardBtn.style.borderRightColor = bc;
                    cardBtn.style.borderBottomColor = bc;
                    cardBtn.style.borderLeftColor = bc;
                    applyFont?.Invoke(cardBtn);

                    if (on || fallbackTarget)
                    {
                        var badge = MakeLabel(on ? "✓ 已穿" : "基础打底", 11, on ? BrownInk : GoldBright, true);
                        badge.style.alignSelf = Align.FlexEnd;
                        badge.style.backgroundColor = on ? GoldMid : new Color(1f, 1f, 1f, 0.08f);
                        badge.style.paddingLeft = 6f;
                        badge.style.paddingRight = 6f;
                        badge.style.borderTopLeftRadius = 8f;
                        badge.style.borderTopRightRadius = 8f;
                        badge.style.borderBottomLeftRadius = 8f;
                        badge.style.borderBottomRightRadius = 8f;
                        cardBtn.Add(badge);
                    }

                    var thumb = new Image();
                    thumb.image = composer.CachedThumbnail(body, slot, style, outfit.Color);
                    if (thumb.image == null) pendingThumbs.Enqueue((thumb, body, slot, style, outfit.Color));
                    thumb.scaleMode = ScaleMode.ScaleToFit;
                    thumb.style.width = layoutNarrow ? 50f : (layoutCompact ? 64f : 76f);
                    thumb.style.height = layoutNarrow ? 44f : (layoutCompact ? 56f : 68f);
                    thumb.pickingMode = PickingMode.Ignore;
                    cardBtn.Add(thumb);
                    var name = MakeLabel(PixeliveAppearanceCatalog.ItemDisplayName(body, slot, style), layoutNarrow ? 11 : 13, on ? GoldBright : TextMain, true);
                    name.style.unityTextAlign = TextAnchor.MiddleCenter;
                    name.style.whiteSpace = layoutNarrow ? WhiteSpace.Normal : WhiteSpace.NoWrap;
                    name.style.overflow = Overflow.Hidden;
                    cardBtn.Add(name);
                    grid.Add(cardBtn);
                }
                block.Add(grid);
                wardrobeBody.Add(block);
            }
        }

        private void SelectItem(int slot, int style)
        {
            clickFeedback?.Invoke();
            var outfit = ActiveProfile().Outfit;
            int current = outfit.GetSlot(slot);
            int next = style;
            if (slot == 0)
            {
                if (current == style) return;
            }
            else if (current == style && PixeliveAppearanceCatalog.SlotAllowsUnequip(slot))
            {
                next = -1;
            }
            PushUndo();
            outfit.SetSlot(slot, next);
            ActiveProfile().Outfit = PixeliveAppearanceCatalog.SanitizeOutfit(card.Active, outfit);
            if (next < 0 && PixeliveAppearanceCatalog.SlotUsesFallback(slot))
                ShowToast(slot == 4 ? "已卸下外套，回落基础打底" : "已卸下鞋靴，回落基础打底");
            Refresh();
        }

        private void SelectCharacter(int index)
        {
            clickFeedback?.Invoke();
            if (card.Active == index) return;
            if (NicknameField != null) card.Nickname = NicknameField.value ?? string.Empty;
            card.Active = index == 1 ? 1 : 0;
            ActiveProfile().Outfit = PixeliveAppearanceCatalog.SanitizeOutfit(card.Active, ActiveProfile().Outfit);
            if (compareMode && DiffCount() == 0) compareMode = false;
            Refresh();
            CardChanged?.Invoke();
        }

        private void PushUndo()
        {
            var stack = history[card.Active];
            stack.Add(ActiveProfile().Outfit.Clone());
            if (stack.Count > 50) stack.RemoveAt(0);
        }

        private void DoUndo()
        {
            var stack = history[card.Active];
            if (stack.Count == 0) return;
            clickFeedback?.Invoke();
            ActiveProfile().Outfit = stack[stack.Count - 1];
            stack.RemoveAt(stack.Count - 1);
            ShowToast("已撤销上一步搭配");
            Refresh();
        }

        private void DoReset()
        {
            clickFeedback?.Invoke();
            var def = PixeliveAppearanceCatalog.DefaultOutfit(card.Active);
            var cur = ActiveProfile().Outfit;
            if (OutfitEquals(cur, def))
            {
                ShowToast("当前已是默认搭配");
                return;
            }
            PushUndo();
            ActiveProfile().Outfit = def;
            ShowToast("已重置当前角色为默认搭配");
            Refresh();
        }

        private void ToggleCompare()
        {
            if (DiffCount() == 0) return;
            clickFeedback?.Invoke();
            compareMode = !compareMode;
            Refresh();
        }

        private void SetDirection(int next)
        {
            facingDir = ((next % 4) + 4) % 4;
            RefreshDirection();
            RefreshStage();
        }

        private void RefreshDirection()
        {
            if (dirLabel != null) dirLabel.text = PixeliveAppearanceCatalog.DirNames[facingDir];
            for (int i = 0; i < 4; i++)
            {
                if (dirDots[i] == null) continue;
                dirDots[i].style.backgroundColor = i == facingDir ? GoldBright : new Color(1f, 232f / 255f, 175f / 255f, 0.28f);
            }
        }

        private void ApplyGenderVisuals()
        {
            StyleGender(genderBoy, boyCheck, card.Active == 0);
            StyleGender(genderGirl, girlCheck, card.Active == 1);
        }

        private void StyleGender(Button btn, VisualElement check, bool on)
        {
            if (btn == null) return;
            btn.style.backgroundColor = on ? (Color)GoldMid : (Color)NavyCard;
            btn.style.borderTopColor = on ? Color.white : new Color(213f / 255f, 169f / 255f, 94f / 255f, 1f);
            btn.style.borderRightColor = btn.style.borderTopColor;
            btn.style.borderBottomColor = btn.style.borderTopColor;
            btn.style.borderLeftColor = btn.style.borderTopColor;
            if (check != null) check.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            var symbol = btn.Q<Label>("gender-symbol");
            if (symbol != null) symbol.style.color = on ? BrownInk : TextMain;
        }

        private void RefreshDiffUi()
        {
            int count = DiffCount();
            var labels = DiffLabels();
            var cats = DiffCats();
            for (int i = 0; i < 4; i++)
                catDots[i].style.display = cats.Contains(i) ? DisplayStyle.Flex : DisplayStyle.None;

            if (count > 0)
            {
                diffText.text = "已调整 " + count + " 处：" + string.Join("、", labels);
                diffText.style.color = GoldBright;
                diffCompareBtn.SetEnabled(true);
                stageCompareBtn.style.display = layoutNarrow ? DisplayStyle.None : DisplayStyle.Flex;
            }
            else
            {
                diffText.text = "当前与基准造型一致";
                diffText.style.color = TextMuted;
                diffCompareBtn.SetEnabled(false);
                stageCompareBtn.style.display = DisplayStyle.None;
                compareMode = false;
            }
            diffCompareBtn.text = compareMode ? "退出对比" : "前后对比";
            stageCompareBtn.text = compareMode ? "退出对比" : "前后对比";

            int undo = history[card.Active].Count;
            undoBtn.SetEnabled(undo > 0);
            undoCount.text = undo.ToString();
            undoCount.style.display = undo > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private int DiffCount() => DiffLabels().Count;

        private List<string> DiffLabels()
        {
            var labels = new List<string>();
            var cur = ActiveProfile().Outfit;
            var bas = ActiveBaseline();
            if (cur.Color != bas.Color) labels.Add("发色");
            int[] order = { 0, 4, 6, 1, 2, 3, 7, 5 };
            for (int i = 0; i < order.Length; i++)
            {
                int slot = order[i];
                if (cur.GetSlot(slot) != bas.GetSlot(slot))
                    labels.Add(slot == 4 ? "上装" : PixeliveAppearanceCatalog.SlotLabels[slot]);
            }
            return labels;
        }

        private HashSet<int> DiffCats()
        {
            var set = new HashSet<int>();
            var cur = ActiveProfile().Outfit;
            var bas = ActiveBaseline();
            if (cur.Color != bas.Color) set.Add(0);
            for (int cat = 0; cat < 4; cat++)
            {
                int[] slots = PixeliveAppearanceCatalog.CategorySlots[cat];
                for (int i = 0; i < slots.Length; i++)
                {
                    if (cur.GetSlot(slots[i]) != bas.GetSlot(slots[i])) set.Add(cat);
                }
            }
            return set;
        }

        private static bool OutfitEquals(PixeliveOutfitLoadout a, PixeliveOutfitLoadout b)
        {
            if (a.Color != b.Color) return false;
            for (int i = 0; i < 8; i++)
                if (a.GetSlot(i) != b.GetSlot(i)) return false;
            return true;
        }

        private void SyncNicknameUi()
        {
            string value = NicknameField != null ? NicknameField.value ?? string.Empty : string.Empty;
            var info = new System.Globalization.StringInfo(value);
            int len = info.LengthInTextElements;
            if (nickCounter != null)
            {
                nickCounter.text = len + "/12";
                nickCounter.style.color = len >= 12 ? GoldMid : TextMuted;
            }
            if (nickClear != null) nickClear.style.display = len > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void OpenPreview()
        {
            clickFeedback?.Invoke();
            if (NicknameField != null) card.Nickname = NicknameField.value ?? string.Empty;
            previewOpen = true;
            previewSideMode = false;
            RefreshPreviewModal();
            modal.style.display = DisplayStyle.Flex;
        }

        private void ClosePreview()
        {
            clickFeedback?.Invoke();
            previewOpen = false;
            modal.style.display = DisplayStyle.None;
        }

        private void RefreshPreviewModal()
        {
            int dirA = previewSideMode ? 1 : 0;
            int dirB = previewSideMode ? 3 : 2;
            previewLabelA.text = PixeliveAppearanceCatalog.DirNames[dirA];
            previewLabelB.text = PixeliveAppearanceCatalog.DirNames[dirB];
            previewToggleBtn.text = previewSideMode ? "切换正/背面视图" : "切换左右侧视图";
            previewGender.text = card.Active == 0 ? "♂" : "♀";
            string nick = (card.Nickname ?? string.Empty).Trim();
            previewNick.text = string.IsNullOrEmpty(nick) ? "未填写昵称" : nick;
            previewNick.style.color = string.IsNullOrEmpty(nick) ? TextMuted : GoldBright;

            PlacePreview(previewFront, dirA);
            PlacePreview(previewBack, dirB);

            previewList.Clear();
            var outfit = ActiveOutfit;
            AddPreviewRow("发型", PixeliveAppearanceCatalog.ItemDisplayName(card.Active, 0, outfit.Hair), false);
            AddPreviewRow("发色", PixeliveAppearanceCatalog.ColorNames[Mathf.Clamp(outfit.Color, 0, 6)], false);
            AddPreviewRow("上装外套", SlotPreview(4), outfit.Coat < 0);
            AddPreviewRow("鞋靴", SlotPreview(6), outfit.Shoe < 0);
            AddPreviewRow("帽子", SlotPreview(1), outfit.Hat < 0);
            AddPreviewRow("发饰", SlotPreview(2), outfit.Pin < 0);
            AddPreviewRow("眼镜", SlotPreview(3), outfit.Glass < 0);
            AddPreviewRow("围巾", SlotPreview(7), outfit.Scarf < 0);
            AddPreviewRow("背包", SlotPreview(5), outfit.Bag < 0);
        }

        private string SlotPreview(int slot)
        {
            int value = ActiveOutfit.GetSlot(slot);
            if (value >= 0) return PixeliveAppearanceCatalog.ItemDisplayName(card.Active, slot, value);
            if (PixeliveAppearanceCatalog.SlotUsesFallback(slot))
                return PixeliveAppearanceCatalog.ItemDisplayName(card.Active, slot, PixeliveAppearanceCatalog.FallbackStyle(slot)) + "（基础打底）";
            return "未佩戴";
        }

        private void AddPreviewRow(string label, string value, bool muted)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.marginBottom = 4f;
            row.Add(MakeLabel(label, 13, TextMuted, false));
            row.Add(MakeLabel(value, 13, muted ? TextMuted : TextMain, true));
            previewList.Add(row);
        }

        private void PlacePreview(Image image, int dir)
        {
            var look = composer.Compose(ActiveRoleId, ActiveOutfit, DirToFacing(dir), 64f);
            image.image = look != null ? look.Texture : null;
            image.scaleMode = ScaleMode.ScaleToFit;
        }

        private void SaveAndJoin()
        {
            clickFeedback?.Invoke();
            var check = PixeliveNicknameValidator.Validate(NicknameField != null ? NicknameField.value : card.Nickname);
            if (!check.IsValid)
            {
                ShowMessage(check.ErrorMessage);
                previewOpen = false;
                modal.style.display = DisplayStyle.None;
                return;
            }
            card.Nickname = check.Trimmed;
            Persist();
            baselines[0] = card.Boy.Outfit.Clone();
            baselines[1] = card.Girl.Outfit.Clone();
            previewOpen = false;
            modal.style.display = DisplayStyle.None;
            ShowToast("造型已保存");
            JoinRequested?.Invoke();
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (previewOpen && evt.keyCode == KeyCode.Escape)
            {
                ClosePreview();
                evt.StopPropagation();
                return;
            }
            if (compareMode && evt.keyCode == KeyCode.Escape)
            {
                compareMode = false;
                Refresh();
                evt.StopPropagation();
                return;
            }
            if (NicknameField != null && NicknameField.focusController?.focusedElement == NicknameField)
                return;
            if (evt.keyCode == KeyCode.LeftArrow)
            {
                SetDirection(facingDir - 1);
                evt.StopPropagation();
            }
            else if (evt.keyCode == KeyCode.RightArrow)
            {
                SetDirection(facingDir + 1);
                evt.StopPropagation();
            }
        }

        private void ShowToast(string text)
        {
            if (toastLabel == null) return;
            toastLabel.text = text ?? string.Empty;
            toastLabel.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
            toastUntil = Time.unscaledTime + 2.2f;
            toastHideJob?.Pause();
            if (!string.IsNullOrEmpty(text))
            {
                toastHideJob = toastLabel.schedule.Execute(() =>
                {
                    if (toastLabel != null && Time.unscaledTime >= toastUntil)
                        toastLabel.style.display = DisplayStyle.None;
                }).StartingIn(2200);
            }
        }

        private Image MakeCharImage()
        {
            var image = new Image();
            image.style.position = Position.Absolute;
            image.scaleMode = ScaleMode.StretchToFill;
            image.pickingMode = PickingMode.Ignore;
            return image;
        }

        private Button MakeGenderCard(int index, Texture2D avatar, string symbol, out VisualElement check)
        {
            var btn = new Button(() => SelectCharacter(index));
            btn.style.width = 186f;
            btn.style.height = 76f;
            btn.name = index == 0 ? "gender-boy" : "gender-girl";
            btn.style.flexDirection = FlexDirection.Row;
            btn.style.alignItems = Align.Center;
            btn.style.justifyContent = Justify.SpaceBetween;
            btn.style.paddingLeft = 10f;
            btn.style.paddingRight = 14f;
            btn.style.borderTopLeftRadius = 13f;
            btn.style.borderTopRightRadius = 13f;
            btn.style.borderBottomLeftRadius = 13f;
            btn.style.borderBottomRightRadius = 13f;
            btn.style.borderTopWidth = 2f;
            btn.style.borderRightWidth = 2f;
            btn.style.borderBottomWidth = 2f;
            btn.style.borderLeftWidth = 2f;
            btn.style.overflow = Overflow.Visible;
            applyFont?.Invoke(btn);

            var img = new Image { image = avatar, scaleMode = ScaleMode.ScaleToFit };
            img.style.width = 64f;
            img.style.height = 64f;
            img.pickingMode = PickingMode.Ignore;
            if (index == 0) boyAvatarImage = img;
            else girlAvatarImage = img;
            btn.Add(img);
            var label = MakeLabel(symbol, 26, TextMain, true);
            label.name = "gender-symbol";
            btn.Add(label);
            check = new VisualElement();
            check.style.position = Position.Absolute;
            check.style.right = -6f;
            check.style.bottom = -6f;
            check.style.width = 26f;
            check.style.height = 26f;
            check.style.borderTopLeftRadius = 13f;
            check.style.borderTopRightRadius = 13f;
            check.style.borderBottomLeftRadius = 13f;
            check.style.borderBottomRightRadius = 13f;
            check.style.backgroundColor = new Color(59f / 255f, 34f / 255f, 19f / 255f, 1f);
            check.style.borderTopWidth = 2f;
            check.style.borderRightWidth = 2f;
            check.style.borderBottomWidth = 2f;
            check.style.borderLeftWidth = 2f;
            check.style.borderTopColor = GoldBright;
            check.style.borderRightColor = GoldBright;
            check.style.borderBottomColor = GoldBright;
            check.style.borderLeftColor = GoldBright;
            check.style.alignItems = Align.Center;
            check.style.justifyContent = Justify.Center;
            var mark = MakeLabel("✓", 14, GoldBright, true);
            check.Add(mark);
            btn.Add(check);
            return btn;
        }

        private Button MakeArrowButton(Texture2D tex, Action onClick)
        {
            var btn = new Button(() =>
            {
                clickFeedback?.Invoke();
                onClick();
            });
            btn.text = string.Empty;
            btn.style.position = Position.Absolute;
            btn.style.width = 56f;
            btn.style.height = 48f;
            btn.style.backgroundColor = Color.clear;
            btn.style.borderTopWidth = 0f;
            btn.style.borderRightWidth = 0f;
            btn.style.borderBottomWidth = 0f;
            btn.style.borderLeftWidth = 0f;
            btn.style.backgroundImage = tex != null ? new StyleBackground(tex) : StyleKeyword.None;
            btn.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            return btn;
        }

        private Button MakeRoundButton(string text, bool primary, float width, float height, Action onClick)
        {
            var btn = new Button(() => onClick()) { text = text };
            if (width > 0f) btn.style.width = width;
            btn.style.height = height;
            btn.style.fontSize = 14f;
            btn.style.unityFontStyleAndWeight = FontStyle.Bold;
            btn.style.unityTextAlign = TextAnchor.MiddleCenter;
            btn.style.borderTopLeftRadius = 11f;
            btn.style.borderTopRightRadius = 11f;
            btn.style.borderBottomLeftRadius = 11f;
            btn.style.borderBottomRightRadius = 11f;
            btn.style.borderTopWidth = 1f;
            btn.style.borderRightWidth = 1f;
            btn.style.borderBottomWidth = 1f;
            btn.style.borderLeftWidth = 1f;
            applyFont?.Invoke(btn);
            if (primary)
            {
                btn.style.backgroundColor = GoldMid;
                btn.style.color = BrownInk;
                btn.style.borderTopColor = Color.white;
            }
            else
            {
                btn.style.backgroundColor = new Color(1f, 1f, 1f, 0.06f);
                btn.style.color = TextMain;
                btn.style.borderTopColor = new Color(242f / 255f, 204f / 255f, 128f / 255f, 0.30f);
            }
            btn.style.borderRightColor = btn.style.borderTopColor;
            btn.style.borderBottomColor = btn.style.borderTopColor;
            btn.style.borderLeftColor = btn.style.borderTopColor;
            return btn;
        }

        private Label MakePill(string text, bool gold)
        {
            var label = MakeLabel(text, 13, gold ? BrownInk : GoldBright, true);
            label.style.paddingLeft = 12f;
            label.style.paddingRight = 12f;
            label.style.paddingTop = 6f;
            label.style.paddingBottom = 6f;
            label.style.backgroundColor = gold ? GoldMid : new Color(16f / 255f, 20f / 255f, 44f / 255f, 0.68f);
            label.style.borderTopLeftRadius = 16f;
            label.style.borderTopRightRadius = 16f;
            label.style.borderBottomLeftRadius = 16f;
            label.style.borderBottomRightRadius = 16f;
            label.style.position = text == "修改前" || text == "当前试穿" ? Position.Absolute : Position.Relative;
            return label;
        }

        private VisualElement MakeSection()
        {
            var sec = new VisualElement();
            sec.style.backgroundColor = new Color(12f / 255f, 16f / 255f, 36f / 255f, 0.50f);
            sec.style.borderTopLeftRadius = 12f;
            sec.style.borderTopRightRadius = 12f;
            sec.style.borderBottomLeftRadius = 12f;
            sec.style.borderBottomRightRadius = 12f;
            sec.style.paddingLeft = 12f;
            sec.style.paddingRight = 12f;
            sec.style.paddingTop = 10f;
            sec.style.paddingBottom = 10f;
            sec.style.marginBottom = 10f;
            return sec;
        }

        private VisualElement MakeSectionHead(string title, string tag, bool universal, string hint)
        {
            var head = new VisualElement();
            head.style.flexDirection = FlexDirection.Row;
            head.style.justifyContent = Justify.SpaceBetween;
            head.style.alignItems = Align.Center;
            head.style.marginBottom = 8f;
            var left = new VisualElement();
            left.style.flexDirection = FlexDirection.Row;
            left.style.alignItems = Align.Center;
            left.Add(MakeLabel(title, 14, TextMain, true));
            var tagLabel = MakeLabel(tag, 12, universal ? new Color(188f / 255f, 238f / 255f, 255f / 255f, 1f) : GoldBright, true);
            tagLabel.style.marginLeft = 6f;
            left.Add(tagLabel);
            head.Add(left);
            head.Add(MakeLabel(hint, 12, TextMuted, false));
            return head;
        }

        private void StyleTab(Button tab, bool on)
        {
            tab.style.backgroundColor = on ? new Color(255f / 255f, 224f / 255f, 138f / 255f, 0.24f) : new Color(1f, 1f, 1f, 0.04f);
            tab.style.color = on ? GoldBright : TextSub;
            tab.style.borderTopColor = on ? GoldMid : new Color(242f / 255f, 204f / 255f, 128f / 255f, 0.16f);
            tab.style.borderRightColor = tab.style.borderTopColor;
            tab.style.borderBottomColor = tab.style.borderTopColor;
            tab.style.borderLeftColor = tab.style.borderTopColor;
        }

        private Label MakeLabel(string text, float size, Color color, bool bold)
        {
            var label = new Label(text);
            label.style.fontSize = size;
            label.style.color = color;
            if (bold) label.style.unityFontStyleAndWeight = FontStyle.Bold;
            applyFont?.Invoke(label);
            return label;
        }
    }
}
