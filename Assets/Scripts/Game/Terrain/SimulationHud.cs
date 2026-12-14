using System;
using System.Collections.Generic;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Tech;
using PvpRts.Core.Terrain;
using PvpRts.Core.Visibility;
using UnityEngine;
using UnityEngine.UIElements;

namespace PvpRts.Game.Terrain
{
    /// Основной HUD песочницы: ресурсы, таймер, миникарта и панель выбранной сущности.
    [RequireComponent(typeof(UIDocument))]
    public sealed class SimulationHud : MonoBehaviour
    {
        [SerializeField] private SimulationSandboxController _controller;
        [SerializeField] private SimulationInputRouter _inputRouter;

        private static SimulationHud _instance;

        private VisualElement _topBar;
        private Label _goldLabel;
        private Label _metalLabel;
        private Label _energyLabel;
        private Label _unitsLabel;
        private Label _timerLabel;
        private VisualElement _minimap;
        private VisualElement _detailsPanel;
        private VisualElement _modePanel;
        private Label _modeTitle;
        private Label _modeOptions;
        private Label _modeHint;
        private Label _detailsTitle;
        private Label _detailsRole;
        private Label _detailsHp;
        private Label _detailsExtra;
        private VisualElement _hpFill;
        private Button _trainButton;
        private Button _trainButton2;
        private Button _trainButton3;
        private Button _trainButton4;
        private VisualElement _techContainer;
        private VisualElement _techBranchBar;
        private Label _researchLabel;
        private readonly List<Button> _techButtons = new List<Button>();
        private readonly List<Button> _techBranchButtons = new List<Button>();
        private TechBranch _techBranchFilter = TechBranch.Drilling;
        private BuildingType _actionBuildingType;
        private VisualElement _matchPanel;
        private Label _matchTitle;
        private Label _matchSubtitle;
        private Label _matchHint;
        private Button _startButton;
        private Button _restartButton;
        private bool _matchStarted;
        private bool _resultShown;
        private bool _restarting;
        private VisualElement _commandBar;
        private readonly List<Button> _buildButtons = new List<Button>();
        private Button _pipeButton;
        private Button _flareButton;
        private Button _collapseButton;

        private Texture2D _minimapTexture;
        private Color32[] _minimapPixels;
        private float _minimapTimer;
        private float _detailsTimer;
        private EntityView _lastSelection;
        private int _lastCellX = -1;
        private int _lastCellY = -1;
        private int _lastGold = -1;
        private int _lastMetal = -1;
        private int _lastEnergyProduction = -1;
        private int _lastEnergyConsumption = -1;
        private int _lastUnits = -1;
        private int _lastCap = -1;
        private int _lastSecond = -1;
        private int _lastMode = -1;
        private int _lastBuildIndex = -2;
        private int _lastFlareSeconds = -2;
        private int _lastPipeCount = -1;
        private Font _font;

        public void Configure(SimulationSandboxController controller)
        {
            _controller = controller;
        }

        public void SetInputRouter(SimulationInputRouter inputRouter)
        {
            _inputRouter = inputRouter;
        }

        private void Awake()
        {
            _instance = this;
        }

        private void Start()
        {
            if (_controller == null)
            {
                return;
            }

            BuildUi();
            InitializeMinimap();
            UpdateResources();
            UpdateTimer();
            UpdateHudVisibility();
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }

            if (_minimapTexture != null)
            {
                Destroy(_minimapTexture);
            }

        }

        private void Update()
        {
            if (_controller == null || _controller.World == null)
            {
                return;
            }

            UpdateResources();
            UpdateTimer();
            UpdateMatchUi();
            UpdateCommandBar();
            UpdateHudVisibility();

            _minimapTimer -= Time.deltaTime;
            if (_minimapTimer <= 0f)
            {
                _minimapTimer = 0.2f;
                UpdateMinimap();
            }

            _detailsTimer -= Time.deltaTime;
            if (_detailsTimer <= 0f
                || _lastSelection != _controller.SelectedView
                || _lastCellX != _controller.SelectedCellX
                || _lastCellY != _controller.SelectedCellY)
            {
                _detailsTimer = 0.1f;
                UpdateDetails();
            }

            UpdateModeUi();
        }

        private void BuildUi()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.style.flexGrow = 1f;
            root.pickingMode = PickingMode.Ignore;

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ApplyFont(root);

            _topBar = new VisualElement();
            _topBar.pickingMode = PickingMode.Ignore;
            var topBar = _topBar;
            topBar.style.position = Position.Absolute;
            topBar.style.left = 0f;
            topBar.style.right = 0f;
            topBar.style.top = 0f;
            topBar.style.height = 56f;
            topBar.style.flexDirection = FlexDirection.Row;
            topBar.style.alignItems = Align.Center;
            topBar.style.paddingLeft = 16f;
            topBar.style.paddingRight = 16f;
            topBar.style.backgroundColor = new Color(0.09f, 0.086f, 0.078f, 0.92f);
            topBar.style.borderBottomWidth = 1f;
            topBar.style.borderBottomColor = new Color(0.35f, 0.3f, 0.22f, 1f);
            root.Add(topBar);

            _goldLabel = CreateTopLabel(topBar, "Gold: 0", new Color32(232, 198, 95, 255));
            _metalLabel = CreateTopLabel(topBar, "Metal: 0", new Color32(178, 195, 205, 255));
            _energyLabel = CreateTopLabel(topBar, "Energy: 0/0", new Color32(255, 185, 90, 255));
            _unitsLabel = CreateTopLabel(topBar, "Units: 0/100", new Color32(225, 210, 180, 255));
            if (_controller != null && _controller.HasAi)
            {
                CreateTopLabel(topBar, "1v1 · Dwarf AI", new Color32(168, 158, 140, 255));
            }

            var spacer = new VisualElement();
            spacer.pickingMode = PickingMode.Ignore;
            spacer.style.flexGrow = 1f;
            topBar.Add(spacer);

            _timerLabel = new Label("00:00");
            _timerLabel.pickingMode = PickingMode.Ignore;
            _timerLabel.style.fontSize = 24f;
            _timerLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            _timerLabel.style.color = new StyleColor(new Color32(235, 225, 205, 255));
            ApplyFont(_timerLabel);
            topBar.Add(_timerLabel);

            _modePanel = new VisualElement();
            _modePanel.pickingMode = PickingMode.Ignore;
            _modePanel.style.position = Position.Absolute;
            _modePanel.style.left = 0f;
            _modePanel.style.right = 0f;
            _modePanel.style.top = 66f;
            _modePanel.style.alignItems = Align.Center;
            _modePanel.style.display = DisplayStyle.None;

            var modeBox = new VisualElement();
            modeBox.pickingMode = PickingMode.Ignore;
            modeBox.style.width = 540f;
            modeBox.style.paddingLeft = 16f;
            modeBox.style.paddingRight = 16f;
            modeBox.style.paddingTop = 10f;
            modeBox.style.paddingBottom = 10f;
            modeBox.style.backgroundColor = new Color(0.09f, 0.086f, 0.078f, 0.96f);
            modeBox.style.borderLeftWidth = 2f;
            modeBox.style.borderRightWidth = 2f;
            modeBox.style.borderTopWidth = 2f;
            modeBox.style.borderBottomWidth = 2f;
            modeBox.style.borderLeftColor = new StyleColor(new Color32(255, 185, 90, 255));
            modeBox.style.borderRightColor = new StyleColor(new Color32(255, 185, 90, 255));
            modeBox.style.borderTopColor = new StyleColor(new Color32(255, 185, 90, 255));
            modeBox.style.borderBottomColor = new StyleColor(new Color32(255, 185, 90, 255));
            _modePanel.Add(modeBox);

            _modeTitle = new Label();
            _modeTitle.pickingMode = PickingMode.Ignore;
            _modeTitle.style.fontSize = 18f;
            _modeTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            _modeTitle.style.color = new StyleColor(new Color32(255, 185, 90, 255));
            _modeTitle.style.marginBottom = 6f;
            ApplyFont(_modeTitle);
            modeBox.Add(_modeTitle);

            _modeOptions = new Label();
            _modeOptions.pickingMode = PickingMode.Ignore;
            _modeOptions.style.fontSize = 15f;
            _modeOptions.style.whiteSpace = WhiteSpace.Normal;
            _modeOptions.style.color = new StyleColor(new Color32(235, 225, 205, 255));
            _modeOptions.style.marginBottom = 6f;
            ApplyFont(_modeOptions);
            modeBox.Add(_modeOptions);

            _modeHint = new Label();
            _modeHint.pickingMode = PickingMode.Ignore;
            _modeHint.style.fontSize = 13f;
            _modeHint.style.whiteSpace = WhiteSpace.Normal;
            _modeHint.style.color = new StyleColor(new Color32(170, 165, 155, 255));
            ApplyFont(_modeHint);
            modeBox.Add(_modeHint);

            root.Add(_modePanel);

            _minimap = new VisualElement();
            _minimap.pickingMode = PickingMode.Ignore;
            _minimap.style.position = Position.Absolute;
            _minimap.style.left = 16f;
            _minimap.style.bottom = 16f;
            _minimap.style.width = 200f;
            _minimap.style.height = 200f;
            _minimap.style.backgroundColor = new Color(0.05f, 0.05f, 0.06f, 0.95f);
            _minimap.style.borderLeftWidth = 2f;
            _minimap.style.borderRightWidth = 2f;
            _minimap.style.borderTopWidth = 2f;
            _minimap.style.borderBottomWidth = 2f;
            _minimap.style.borderLeftColor = new StyleColor(new Color32(176, 141, 87, 255));
            _minimap.style.borderRightColor = new StyleColor(new Color32(176, 141, 87, 255));
            _minimap.style.borderTopColor = new StyleColor(new Color32(176, 141, 87, 255));
            _minimap.style.borderBottomColor = new StyleColor(new Color32(176, 141, 87, 255));
            root.Add(_minimap);

            var mapTitle = new Label("TACTICAL MAP");
            mapTitle.pickingMode = PickingMode.Ignore;
            mapTitle.style.position = Position.Absolute;
            mapTitle.style.left = 6f;
            mapTitle.style.top = 2f;
            mapTitle.style.fontSize = 10f;
            mapTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            mapTitle.style.color = new StyleColor(new Color32(176, 141, 87, 220));
            ApplyFont(mapTitle);
            _minimap.Add(mapTitle);

            _detailsPanel = new VisualElement();
            _detailsPanel.pickingMode = PickingMode.Position;
            _detailsPanel.style.position = Position.Absolute;
            _detailsPanel.style.right = 16f;
            _detailsPanel.style.bottom = 16f;
            _detailsPanel.style.width = 340f;
            _detailsPanel.style.paddingLeft = 14f;
            _detailsPanel.style.paddingRight = 14f;
            _detailsPanel.style.paddingTop = 12f;
            _detailsPanel.style.paddingBottom = 14f;
            _detailsPanel.style.backgroundColor = new Color(0.09f, 0.086f, 0.078f, 0.95f);
            _detailsPanel.style.borderLeftWidth = 2f;
            _detailsPanel.style.borderRightWidth = 2f;
            _detailsPanel.style.borderTopWidth = 2f;
            _detailsPanel.style.borderBottomWidth = 2f;
            _detailsPanel.style.borderLeftColor = new StyleColor(new Color32(176, 141, 87, 255));
            _detailsPanel.style.borderRightColor = new StyleColor(new Color32(176, 141, 87, 255));
            _detailsPanel.style.borderTopColor = new StyleColor(new Color32(176, 141, 87, 255));
            _detailsPanel.style.borderBottomColor = new StyleColor(new Color32(176, 141, 87, 255));
            _detailsPanel.style.display = DisplayStyle.None;
            root.Add(_detailsPanel);

            _detailsTitle = new Label();
            _detailsTitle.pickingMode = PickingMode.Ignore;
            _detailsTitle.style.fontSize = 22f;
            _detailsTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            _detailsTitle.style.color = new StyleColor(new Color32(235, 220, 190, 255));
            ApplyFont(_detailsTitle);
            _detailsPanel.Add(_detailsTitle);

            _detailsRole = new Label();
            _detailsRole.pickingMode = PickingMode.Ignore;
            _detailsRole.style.fontSize = 14f;
            _detailsRole.style.color = new StyleColor(new Color32(176, 141, 87, 255));
            ApplyFont(_detailsRole);
            _detailsRole.style.marginBottom = 8f;
            _detailsPanel.Add(_detailsRole);

            _detailsHp = new Label();
            _detailsHp.pickingMode = PickingMode.Ignore;
            _detailsHp.style.fontSize = 14f;
            _detailsHp.style.color = new StyleColor(new Color32(220, 220, 220, 255));
            ApplyFont(_detailsHp);
            _detailsPanel.Add(_detailsHp);

            var hpBackground = new VisualElement();
            hpBackground.pickingMode = PickingMode.Ignore;
            hpBackground.style.height = 12f;
            hpBackground.style.marginTop = 4f;
            hpBackground.style.marginBottom = 10f;
            hpBackground.style.backgroundColor = new Color(0.18f, 0.17f, 0.15f, 1f);
            _detailsPanel.Add(hpBackground);

            _hpFill = new VisualElement();
            _hpFill.pickingMode = PickingMode.Ignore;
            _hpFill.style.height = 12f;
            _hpFill.style.width = Length.Percent(100f);
            _hpFill.style.backgroundColor = new StyleColor(new Color32(90, 190, 90, 255));
            hpBackground.Add(_hpFill);

            _detailsExtra = new Label();
            _detailsExtra.pickingMode = PickingMode.Ignore;
            _detailsExtra.style.fontSize = 14f;
            _detailsExtra.style.whiteSpace = WhiteSpace.Normal;
            _detailsExtra.style.color = new StyleColor(new Color32(205, 205, 205, 255));
            ApplyFont(_detailsExtra);
            _detailsPanel.Add(_detailsExtra);

            _trainButton = new Button(OnTrainClicked);
            _trainButton.text = "Train Worker [1]";
            _trainButton.pickingMode = PickingMode.Position;
            _trainButton.style.height = 34f;
            _trainButton.style.marginTop = 14f;
            _trainButton.style.backgroundColor = new StyleColor(
                new Color32(120, 86, 42, 255));
            _trainButton.style.color = new StyleColor(
                new Color32(255, 225, 175, 255));
            _trainButton.style.borderLeftWidth = 1f;
            _trainButton.style.borderRightWidth = 1f;
            _trainButton.style.borderTopWidth = 1f;
            _trainButton.style.borderBottomWidth = 1f;
            _trainButton.style.borderLeftColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton.style.borderRightColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton.style.borderTopColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton.style.borderBottomColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton.style.display = DisplayStyle.None;
            ApplyFont(_trainButton);
            _detailsPanel.Add(_trainButton);

            _trainButton2 = new Button(OnSecondaryClicked);
            _trainButton2.text = "Produce Steam Walker [4]";
            _trainButton2.pickingMode = PickingMode.Position;
            _trainButton2.style.height = 34f;
            _trainButton2.style.marginTop = 6f;
            _trainButton2.style.backgroundColor = new StyleColor(
                new Color32(110, 70, 42, 255));
            _trainButton2.style.color = new StyleColor(
                new Color32(255, 225, 175, 255));
            _trainButton2.style.borderLeftWidth = 1f;
            _trainButton2.style.borderRightWidth = 1f;
            _trainButton2.style.borderTopWidth = 1f;
            _trainButton2.style.borderBottomWidth = 1f;
            _trainButton2.style.borderLeftColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton2.style.borderRightColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton2.style.borderTopColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton2.style.borderBottomColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton2.style.display = DisplayStyle.None;
            ApplyFont(_trainButton2);
            _detailsPanel.Add(_trainButton2);

            _trainButton3 = new Button(OnThirdClicked);
            _trainButton3.text = "Produce Steam Ironclad [6]";
            _trainButton3.pickingMode = PickingMode.Position;
            _trainButton3.style.height = 34f;
            _trainButton3.style.marginTop = 6f;
            _trainButton3.style.backgroundColor = new StyleColor(
                new Color32(96, 58, 38, 255));
            _trainButton3.style.color = new StyleColor(
                new Color32(255, 225, 175, 255));
            _trainButton3.style.borderLeftWidth = 1f;
            _trainButton3.style.borderRightWidth = 1f;
            _trainButton3.style.borderTopWidth = 1f;
            _trainButton3.style.borderBottomWidth = 1f;
            _trainButton3.style.borderLeftColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton3.style.borderRightColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton3.style.borderTopColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton3.style.borderBottomColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton3.style.display = DisplayStyle.None;
            ApplyFont(_trainButton3);
            _detailsPanel.Add(_trainButton3);

            _trainButton4 = new Button(OnFourthClicked);
            _trainButton4.text = "Produce Steam Borer [8]";
            _trainButton4.pickingMode = PickingMode.Position;
            _trainButton4.style.height = 34f;
            _trainButton4.style.marginTop = 6f;
            _trainButton4.style.backgroundColor = new StyleColor(
                new Color32(88, 56, 40, 255));
            _trainButton4.style.color = new StyleColor(
                new Color32(255, 225, 175, 255));
            _trainButton4.style.borderLeftWidth = 1f;
            _trainButton4.style.borderRightWidth = 1f;
            _trainButton4.style.borderTopWidth = 1f;
            _trainButton4.style.borderBottomWidth = 1f;
            _trainButton4.style.borderLeftColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton4.style.borderRightColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton4.style.borderTopColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton4.style.borderBottomColor = new StyleColor(
                new Color32(176, 141, 87, 255));
            _trainButton4.style.display = DisplayStyle.None;
            ApplyFont(_trainButton4);
            _detailsPanel.Add(_trainButton4);

            _techContainer = new VisualElement();
            _techContainer.pickingMode = PickingMode.Ignore;
            _techContainer.style.display = DisplayStyle.None;
            _techContainer.style.flexDirection = FlexDirection.Row;
            _techContainer.style.flexWrap = Wrap.Wrap;
            _detailsPanel.Add(_techContainer);

            _researchLabel = new Label();
            _researchLabel.pickingMode = PickingMode.Ignore;
            _researchLabel.style.fontSize = 13f;
            _researchLabel.style.color = new StyleColor(new Color32(220, 200, 160, 255));
            _researchLabel.style.marginTop = 10f;
            _researchLabel.style.marginBottom = 6f;
            _researchLabel.style.width = Length.Percent(100f);
            ApplyFont(_researchLabel);
            _techContainer.Add(_researchLabel);

            BuildCommandBar(root);
            BuildMatchPanel(root);
        }

        private void BuildCommandBar(VisualElement root)
        {
            if (_controller == null)
            {
                return;
            }

            _commandBar = new VisualElement();
            _commandBar.pickingMode = PickingMode.Position;
            _commandBar.style.position = Position.Absolute;
            _commandBar.style.left = 232f;
            _commandBar.style.right = 380f;
            _commandBar.style.bottom = 16f;
            _commandBar.style.height = 118f;
            _commandBar.style.flexDirection = FlexDirection.Column;
            _commandBar.style.paddingLeft = 4f;
            _commandBar.style.paddingRight = 4f;
            _commandBar.style.paddingTop = 4f;
            _commandBar.style.paddingBottom = 4f;
            _commandBar.style.backgroundColor = new Color(0.09f, 0.086f, 0.078f, 0.95f);
            _commandBar.style.borderLeftWidth = 2f;
            _commandBar.style.borderRightWidth = 2f;
            _commandBar.style.borderTopWidth = 2f;
            _commandBar.style.borderBottomWidth = 2f;
            _commandBar.style.borderLeftColor = new StyleColor(new Color32(176, 141, 87, 255));
            _commandBar.style.borderRightColor = new StyleColor(new Color32(176, 141, 87, 255));
            _commandBar.style.borderTopColor = new StyleColor(new Color32(176, 141, 87, 255));
            _commandBar.style.borderBottomColor = new StyleColor(new Color32(176, 141, 87, 255));
            root.Add(_commandBar);

            var rows = new List<VisualElement>();
            for (int rowIndex = 0; rowIndex < 3; rowIndex++)
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.flexGrow = 1f;
                row.style.marginBottom = 2f;
                _commandBar.Add(row);
                rows.Add(row);
            }

            int count = _controller.BuildableCount;
            for (int i = 0; i < count; i++)
            {
                int index = i;
                var button = new Button(() => OnBuildPaletteClicked(index));
                button.text =
                    $"{_controller.GetBuildableShortName(i)}\n[{i + 1}]";
                button.tooltip = _controller.GetBuildableDescription(i);
                button.pickingMode = PickingMode.Position;
                button.style.flexGrow = 1f;
                button.style.flexBasis = 0f;
                button.style.marginLeft = 1f;
                button.style.marginRight = 1f;
                button.style.paddingLeft = 0f;
                button.style.paddingRight = 0f;
                button.style.fontSize = 10f;
                button.style.unityTextAlign = TextAnchor.MiddleCenter;
                button.style.unityFontStyleAndWeight = FontStyle.Bold;
                button.style.backgroundColor = new StyleColor(
                    new Color32(78, 66, 46, 255));
                button.style.color = new StyleColor(
                    new Color32(235, 220, 190, 255));
                ApplyFont(button);
                rows[i / 4].Add(button);
                _buildButtons.Add(button);
            }

            _pipeButton = CreateActionButton(
                OnPipePaletteClicked,
                "Pipes\n[P]",
                $"Lay pipe from the base or refinery. {_controller.PipeCostGold}g per segment.",
                new Color32(52, 88, 80, 255),
                new Color32(190, 240, 220, 255));
            rows[2].Add(_pipeButton);

            _flareButton = CreateActionButton(
                OnFlarePaletteClicked,
                "Flare\n[F]",
                "Signal flare reveals an area of fog for a short time.",
                new Color32(86, 74, 44, 255),
                new Color32(255, 228, 160, 255));
            rows[2].Add(_flareButton);

            _collapseButton = CreateActionButton(
                OnCollapsePaletteClicked,
                "Collapse\n[C]",
                "Collapse an empty tunnel cell back into earth.",
                new Color32(84, 56, 48, 255),
                new Color32(245, 205, 185, 255));
            rows[2].Add(_collapseButton);
        }

        private Button CreateActionButton(
            System.Action onClick,
            string text,
            string tooltip,
            Color32 background,
            Color32 foreground)
        {
            var button = new Button(onClick);
            button.text = text;
            button.tooltip = tooltip;
            button.pickingMode = PickingMode.Position;
            button.style.flexGrow = 1f;
            button.style.flexBasis = 0f;
            button.style.marginLeft = 1f;
            button.style.marginRight = 1f;
            button.style.paddingLeft = 0f;
            button.style.paddingRight = 0f;
            button.style.fontSize = 10f;
            button.style.unityTextAlign = TextAnchor.MiddleCenter;
            button.style.unityFontStyleAndWeight = FontStyle.Bold;
            button.style.backgroundColor = new StyleColor(background);
            button.style.color = new StyleColor(foreground);
            ApplyFont(button);
            return button;
        }

        private void OnBuildPaletteClicked(int index)
        {
            if (_controller == null || _inputRouter == null)
            {
                return;
            }

            _inputRouter.BeginBuildMode(_controller.GetBuildableType(index));
        }

        private void OnPipePaletteClicked()
        {
            if (_inputRouter != null)
            {
                _inputRouter.BeginPipeMode();
            }
        }

        private void OnFlarePaletteClicked()
        {
            if (_inputRouter != null)
            {
                _inputRouter.BeginFlareMode();
            }
        }

        private void OnCollapsePaletteClicked()
        {
            if (_inputRouter != null)
            {
                _inputRouter.BeginCollapseMode();
            }
        }

        private void UpdateCommandBar()
        {
            if (_inputRouter == null || _commandBar == null)
            {
                return;
            }

            bool building = _inputRouter.IsBuildMode;
            int selected = _inputRouter.SelectedBuildIndex;
            for (int i = 0; i < _buildButtons.Count; i++)
            {
                bool locked = !_controller.IsBuildableUnlocked(i);
                bool active = building && selected == i && !locked;
                _buildButtons[i].style.backgroundColor = new StyleColor(
                    active
                        ? new Color32(145, 105, 52, 255)
                        : locked
                            ? new Color32(46, 43, 38, 255)
                            : new Color32(78, 66, 46, 255));
                _buildButtons[i].style.color = new StyleColor(
                    locked
                        ? new Color32(125, 120, 110, 255)
                        : new Color32(235, 220, 190, 255));
            }

            if (_pipeButton != null)
            {
                _pipeButton.style.backgroundColor = new StyleColor(
                    _inputRouter.IsPipeMode
                        ? new Color32(65, 125, 112, 255)
                        : new Color32(52, 88, 80, 255));
            }

            if (_flareButton != null)
            {
                bool available = _controller.CanUseSignalFlare;
                _flareButton.style.backgroundColor = new StyleColor(
                    _inputRouter.IsFlareMode
                        ? new Color32(130, 104, 52, 255)
                        : available
                            ? new Color32(86, 74, 44, 255)
                            : new Color32(48, 46, 42, 255));
                _flareButton.style.color = new StyleColor(
                    available
                        ? new Color32(255, 228, 160, 255)
                        : new Color32(120, 115, 105, 255));
            }

            if (_collapseButton != null)
            {
                bool available = _controller.CanUseCollapse;
                _collapseButton.style.backgroundColor = new StyleColor(
                    _inputRouter.IsCollapseMode
                        ? new Color32(130, 74, 58, 255)
                        : available
                            ? new Color32(84, 56, 48, 255)
                            : new Color32(48, 44, 42, 255));
                _collapseButton.style.color = new StyleColor(
                    available
                        ? new Color32(245, 205, 185, 255)
                        : new Color32(120, 110, 105, 255));
            }
        }

        private void BuildMatchPanel(VisualElement root)
        {
            _matchPanel = new VisualElement();
            _matchPanel.pickingMode = PickingMode.Position;
            _matchPanel.style.position = Position.Absolute;
            _matchPanel.style.left = 0f;
            _matchPanel.style.right = 0f;
            _matchPanel.style.top = 0f;
            _matchPanel.style.bottom = 0f;
            _matchPanel.style.backgroundColor = new Color(0.04f, 0.038f, 0.034f, 0.78f);
            _matchPanel.style.alignItems = Align.Center;
            _matchPanel.style.justifyContent = Justify.Center;
            root.Add(_matchPanel);

            var box = new VisualElement();
            box.pickingMode = PickingMode.Position;
            box.style.width = 560f;
            box.style.paddingLeft = 34f;
            box.style.paddingRight = 34f;
            box.style.paddingTop = 30f;
            box.style.paddingBottom = 30f;
            box.style.backgroundColor = new Color(0.08f, 0.075f, 0.068f, 0.98f);
            box.style.borderLeftWidth = 2f;
            box.style.borderRightWidth = 2f;
            box.style.borderTopWidth = 2f;
            box.style.borderBottomWidth = 2f;
            box.style.borderLeftColor = new StyleColor(new Color32(176, 141, 87, 255));
            box.style.borderRightColor = new StyleColor(new Color32(176, 141, 87, 255));
            box.style.borderTopColor = new StyleColor(new Color32(176, 141, 87, 255));
            box.style.borderBottomColor = new StyleColor(new Color32(176, 141, 87, 255));
            _matchPanel.Add(box);

            _matchTitle = new Label("DigWars");
            _matchTitle.pickingMode = PickingMode.Ignore;
            _matchTitle.style.fontSize = 46f;
            _matchTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            _matchTitle.style.color = new StyleColor(new Color32(255, 185, 90, 255));
            _matchTitle.style.unityTextAlign = TextAnchor.MiddleCenter;
            ApplyFont(_matchTitle);
            box.Add(_matchTitle);

            _matchSubtitle = new Label("1v1 · Dwarves vs Dwarves");
            _matchSubtitle.pickingMode = PickingMode.Ignore;
            _matchSubtitle.style.fontSize = 20f;
            _matchSubtitle.style.color = new StyleColor(new Color32(225, 210, 180, 255));
            _matchSubtitle.style.unityTextAlign = TextAnchor.MiddleCenter;
            _matchSubtitle.style.marginTop = 8f;
            ApplyFont(_matchSubtitle);
            box.Add(_matchSubtitle);

            var description = new Label(
                "Mine, build, tunnel through the earth and destroy the enemy main base.");
            description.pickingMode = PickingMode.Ignore;
            description.style.fontSize = 15f;
            description.style.whiteSpace = WhiteSpace.Normal;
            description.style.color = new StyleColor(new Color32(190, 182, 165, 255));
            description.style.unityTextAlign = TextAnchor.MiddleCenter;
            description.style.marginTop = 18f;
            description.style.marginBottom = 24f;
            ApplyFont(description);
            box.Add(description);

            _startButton = new Button(OnStartClicked);
            _startButton.text = "Start Match";
            _startButton.pickingMode = PickingMode.Position;
            _startButton.style.height = 48f;
            _startButton.style.fontSize = 20f;
            _startButton.style.backgroundColor = new StyleColor(
                new Color32(120, 86, 42, 255));
            _startButton.style.color = new StyleColor(
                new Color32(255, 235, 190, 255));
            _startButton.style.borderLeftWidth = 1f;
            _startButton.style.borderRightWidth = 1f;
            _startButton.style.borderTopWidth = 1f;
            _startButton.style.borderBottomWidth = 1f;
            _startButton.style.borderLeftColor = new StyleColor(
                new Color32(210, 170, 105, 255));
            _startButton.style.borderRightColor = new StyleColor(
                new Color32(210, 170, 105, 255));
            _startButton.style.borderTopColor = new StyleColor(
                new Color32(210, 170, 105, 255));
            _startButton.style.borderBottomColor = new StyleColor(
                new Color32(210, 170, 105, 255));
            ApplyFont(_startButton);
            box.Add(_startButton);

            _restartButton = new Button(OnRestartClicked);
            _restartButton.text = "Restart Match";
            _restartButton.pickingMode = PickingMode.Position;
            _restartButton.style.height = 48f;
            _restartButton.style.fontSize = 20f;
            _restartButton.style.backgroundColor = new StyleColor(
                new Color32(120, 86, 42, 255));
            _restartButton.style.color = new StyleColor(
                new Color32(255, 235, 190, 255));
            _restartButton.style.borderLeftWidth = 1f;
            _restartButton.style.borderRightWidth = 1f;
            _restartButton.style.borderTopWidth = 1f;
            _restartButton.style.borderBottomWidth = 1f;
            _restartButton.style.borderLeftColor = new StyleColor(
                new Color32(210, 170, 105, 255));
            _restartButton.style.borderRightColor = new StyleColor(
                new Color32(210, 170, 105, 255));
            _restartButton.style.borderTopColor = new StyleColor(
                new Color32(210, 170, 105, 255));
            _restartButton.style.borderBottomColor = new StyleColor(
                new Color32(210, 170, 105, 255));
            _restartButton.style.display = DisplayStyle.None;
            ApplyFont(_restartButton);
            box.Add(_restartButton);

            _matchHint = new Label();
            _matchHint.pickingMode = PickingMode.Ignore;
            _matchHint.style.fontSize = 13f;
            _matchHint.style.whiteSpace = WhiteSpace.Normal;
            _matchHint.style.color = new StyleColor(new Color32(160, 154, 142, 255));
            _matchHint.style.unityTextAlign = TextAnchor.MiddleCenter;
            _matchHint.style.marginTop = 16f;
            _matchHint.text =
                "Destroy the enemy base. LMB select · RMB order · X dig · B build · P pipes · 1-6 produce.";
            ApplyFont(_matchHint);
            box.Add(_matchHint);
        }

        private void UpdateMatchUi()
        {
            if (_matchPanel == null
                || _controller == null
                || _controller.World == null
                || !_matchStarted
                || _resultShown
                || !_controller.World.IsMatchOver)
            {
                return;
            }

            _resultShown = true;
            int winner = _controller.World.WinnerPlayer;
            bool victory = winner == _controller.ActiveOwnerPlayer;
            _matchTitle.text = victory ? "Victory" : "Defeat";
            _matchTitle.style.color = new StyleColor(
                victory
                    ? new Color32(150, 220, 140, 255)
                    : new Color32(235, 100, 80, 255));
            _matchSubtitle.text = victory
                ? "The enemy main base is destroyed."
                : "Your main base has fallen.";
            int seconds = Mathf.FloorToInt(
                _controller.World.Tick * SimulationTime.TickSeconds);
            _matchHint.text =
                $"Match time {seconds / 60:00}:{seconds % 60:00}";
            _startButton.style.display = DisplayStyle.None;
            _restartButton.style.display = DisplayStyle.Flex;
            _matchPanel.style.display = DisplayStyle.Flex;
        }

        private void OnStartClicked()
        {
            if (_controller == null)
            {
                return;
            }

            _matchStarted = true;
            _controller.StartMatch();
            _matchPanel.style.display = DisplayStyle.None;
            UpdateHudVisibility();
            UpdateDetails();
        }

        private void UpdateHudVisibility()
        {
            bool show = _matchStarted;
            if (_commandBar != null)
            {
                _commandBar.style.display = show
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            }

            if (_minimap != null)
            {
                _minimap.style.display = show
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            }

            if (!show && _detailsPanel != null)
            {
                _detailsPanel.style.display = DisplayStyle.None;
            }
        }

        private void OnRestartClicked()
        {
            if (_restarting || _controller == null)
            {
                return;
            }

            _restarting = true;
            _controller.RestartMatch();
        }

        private void OnTrainClicked()
        {
            if (_actionBuildingType == BuildingType.MainBase)
            {
                _controller.TryQueueWorker();
            }
            else if (_actionBuildingType == BuildingType.Barracks)
            {
                _controller.TryQueueInfantry();
            }
            else if (_actionBuildingType == BuildingType.Hangar)
            {
                _controller.TryQueueDrillingMachine();
            }
        }

        private void OnSecondaryClicked()
        {
            if (_actionBuildingType == BuildingType.Hangar)
            {
                _controller.TryQueueSteamWalker();
            }
            else if (_actionBuildingType == BuildingType.Barracks)
            {
                _controller.TryQueueSteamLance();
            }
        }

        private void OnThirdClicked()
        {
            if (_actionBuildingType == BuildingType.Hangar)
            {
                _controller.TryQueueSteamTank();
            }
            else if (_actionBuildingType == BuildingType.Barracks)
            {
                _controller.TryQueueShieldbearer();
            }
        }

        private void OnFourthClicked()
        {
            if (_actionBuildingType == BuildingType.Hangar)
            {
                _controller.TryQueueSteamBorer();
            }
        }

        private void OnTechBranchClicked(TechBranch branch)
        {
            _techBranchFilter = branch;
            UpdateResearchUi();
        }

        private void EnsureTechButtons()
        {
            int count = _controller.TechCatalog != null
                ? _controller.TechCatalog.Count
                : 0;
            if (_techButtons.Count == count)
            {
                return;
            }

            _techContainer.Clear();
            _techButtons.Clear();
            _techBranchButtons.Clear();

            _techBranchBar = new VisualElement();
            _techBranchBar.style.width = Length.Percent(100f);
            _techBranchBar.style.flexDirection = FlexDirection.Row;
            _techBranchBar.style.marginBottom = 4f;
            _techContainer.Add(_techBranchBar);

            TechBranch[] branches =
            {
                TechBranch.Drilling,
                TechBranch.Siege,
                TechBranch.Industry,
                TechBranch.Tunneling,
                TechBranch.Command
            };
            string[] branchLabels = { "Drill", "Siege", "Ind", "Tunnel", "Cmd" };
            for (int i = 0; i < branches.Length; i++)
            {
                TechBranch branch = branches[i];
                var branchButton = new Button(() => OnTechBranchClicked(branch));
                branchButton.text = branchLabels[i];
                branchButton.pickingMode = PickingMode.Position;
                branchButton.style.width = Length.Percent(18f);
                branchButton.style.height = 22f;
                branchButton.style.marginLeft = Length.Percent(1f);
                branchButton.style.marginRight = Length.Percent(1f);
                branchButton.style.fontSize = 9f;
                branchButton.style.backgroundColor = new StyleColor(
                    new Color32(60, 55, 44, 255));
                branchButton.style.color = new StyleColor(
                    new Color32(220, 205, 175, 255));
                ApplyFont(branchButton);
                _techBranchBar.Add(branchButton);
                _techBranchButtons.Add(branchButton);
            }

            _researchLabel = new Label();
            _researchLabel.pickingMode = PickingMode.Ignore;
            _researchLabel.style.fontSize = 13f;
            _researchLabel.style.color = new StyleColor(new Color32(220, 200, 160, 255));
            _researchLabel.style.marginBottom = 6f;
            ApplyFont(_researchLabel);
            _techContainer.Add(_researchLabel);

            for (int i = 0; i < count; i++)
            {
                var button = new Button();
                button.pickingMode = PickingMode.Position;
                button.style.width = Length.Percent(48f);
                button.style.height = 26f;
                button.style.marginLeft = Length.Percent(1f);
                button.style.marginRight = Length.Percent(1f);
                button.style.marginTop = 1f;
                button.style.fontSize = 9f;
                button.style.whiteSpace = WhiteSpace.Normal;
                button.style.backgroundColor = new StyleColor(
                    new Color32(70, 62, 48, 255));
                button.style.color = new StyleColor(
                    new Color32(235, 225, 200, 255));
                button.style.borderLeftWidth = 1f;
                button.style.borderRightWidth = 1f;
                button.style.borderTopWidth = 1f;
                button.style.borderBottomWidth = 1f;
                button.style.borderLeftColor = new StyleColor(
                    new Color32(176, 141, 87, 255));
                button.style.borderRightColor = new StyleColor(
                    new Color32(176, 141, 87, 255));
                button.style.borderTopColor = new StyleColor(
                    new Color32(176, 141, 87, 255));
                button.style.borderBottomColor = new StyleColor(
                    new Color32(176, 141, 87, 255));
                ApplyFont(button);
                _techContainer.Add(button);
                _techButtons.Add(button);
            }
        }

        private void UpdateResearchUi()
        {
            EnsureTechButtons();
            int player = _controller.ActiveOwnerPlayer;
            int current = _controller.Research.GetCurrentTechIndex(player);
            int count = _controller.TechCatalog.Count;

            if (current >= 0)
            {
                TechDefinition active = _controller.TechCatalog.Get(current);
                _researchLabel.text =
                    $"Researching: {active.DisplayName} "
                    + $"{_controller.Research.GetProgress(player) * 100f:0}%";
            }
            else
            {
                _researchLabel.text = "Research: choose a technology";
            }

            for (int i = 0; i < count; i++)
            {
                TechDefinition tech = _controller.TechCatalog.Get(i);
                bool researched = _controller.Research.IsResearched(player, i);
                bool prerequisites = _controller.Research.ArePrerequisitesResearched(
                    player,
                    i);
                bool available = _controller.Research.CanStartResearch(
                    _controller.World,
                    player,
                    i);

                string status;
                if (researched)
                {
                    status = "done";
                }
                else if (!prerequisites)
                {
                    status = "locked";
                }
                else if (current == i)
                {
                    status = $"{_controller.Research.GetProgress(player) * 100f:0}%";
                }
                else
                {
                    status = $"{tech.GoldCost}g / {tech.MetalCost}m";
                }

                Button button = _techButtons[i];
                button.tooltip = $"{tech.Branch}: {tech.Description}";
                button.text = $"{tech.DisplayName}\n{status}";
                button.style.display = tech.Branch == _techBranchFilter
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
                button.style.color = new StyleColor(
                    researched
                        ? new Color32(130, 200, 130, 255)
                        : available
                            ? new Color32(240, 220, 170, 255)
                            : new Color32(150, 150, 150, 255));
            }

            for (int i = 0; i < _techBranchButtons.Count; i++)
            {
                bool active = i < 5
                    && (TechBranch)(i + 1) == _techBranchFilter;
                _techBranchButtons[i].style.backgroundColor = new StyleColor(
                    active
                        ? new Color32(110, 82, 44, 255)
                        : new Color32(60, 55, 44, 255));
            }
        }

        private Label CreateTopLabel(
            VisualElement parent,
            string text,
            Color32 color)
        {
            var label = new Label(text);
            label.pickingMode = PickingMode.Ignore;
            label.style.fontSize = 20f;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.color = new StyleColor(color);
            ApplyFont(label);
            label.style.marginRight = 24f;
            parent.Add(label);
            return label;
        }

        private void ApplyFont(VisualElement element)
        {
            if (_font != null)
            {
                element.style.unityFont = _font;
            }
        }

        private void UpdateModeUi()
        {
            if (_inputRouter == null)
            {
                _modePanel.style.display = DisplayStyle.None;
                _lastMode = 0;
                return;
            }

            int mode = _inputRouter.IsBuildMode
                ? 1
                : _inputRouter.IsDigMode
                    ? 2
                    : _inputRouter.IsPipeMode
                        ? 3
                        : _inputRouter.IsCollapseMode
                            ? 4
                            : _inputRouter.IsFlareMode
                                ? 5
                                : 0;

            if (mode == 0)
            {
                _modePanel.style.display = DisplayStyle.None;
                _lastMode = 0;
                return;
            }

            int buildIndex = _inputRouter.SelectedBuildIndex;
            int pipeCount = mode == 3 ? _controller.OwnPipeCount : -1;
            int flareSeconds = mode == 5
                ? Mathf.CeilToInt(_controller.SignalFlareCooldownRemaining)
                : -1;
            if (mode == _lastMode
                && buildIndex == _lastBuildIndex
                && pipeCount == _lastPipeCount
                && flareSeconds == _lastFlareSeconds)
            {
                return;
            }

            _lastMode = mode;
            _lastBuildIndex = buildIndex;
            _lastPipeCount = pipeCount;
            _lastFlareSeconds = flareSeconds;
            _modePanel.style.display = DisplayStyle.Flex;

            if (mode == 1)
            {
                _modeTitle.text = "BUILD MODE";
                string options = "";
                for (int i = 0; i < _controller.BuildableCount; i++)
                {
                    if (i > 0)
                    {
                        options += "\n";
                    }

                    options += (i == buildIndex ? "▶ " : "   ")
                        + (i + 1) + ". "
                        + _controller.GetBuildableDescription(i);
                }

                _modeOptions.text = options;
                _modeHint.text = buildIndex < 0
                    ? $"Choose a building type: 1-{_controller.BuildableCount}."
                    : "LMB place · B/Esc cancel";
            }
            else if (mode == 3)
            {
                _modeTitle.text = "PIPE MODE";
                _modeOptions.text =
                    $"Segments: {_controller.OwnPipeCount} · {_controller.PipeCostGold}g per tile";
                _modeHint.text =
                    "LMB place · RMB remove · pipes must touch a base, refinery or another pipe · P/Esc exit.";
            }
            else if (mode == 4)
            {
                _modeTitle.text = "COLLAPSE MODE";
                _modeOptions.text =
                    $"{SimulationSandboxController.CollapseCostGold}g per cell · turns an empty tunnel cell into earth";
                _modeHint.text =
                    "Needs a worker within 8 cells. LMB collapse · C/Esc exit.";
            }
            else if (mode == 5)
            {
                int radius = _controller.World.Modifiers.GetSignalFlareRadius(
                    _controller.ActiveOwnerPlayer);
                float cooldown = _controller.SignalFlareCooldownRemaining;
                _modeTitle.text = "FLARE MODE";
                _modeOptions.text =
                    $"{SimulationSandboxController.SignalFlareCostGold}g · radius {radius} · "
                    + (cooldown > 0f
                        ? $"cooldown {cooldown:0.0}s"
                        : "ready");
                _modeHint.text =
                    "LMB target within support range of your units or buildings · F/Esc exit.";
            }
            else
            {
                _modeTitle.text = "DIG MODE";
                _modeOptions.text = "";
                _modeHint.text =
                    "Start on empty cells to mark, on marked cells to erase. Drag to paint. X/Esc exit.";
            }
        }

        private void InitializeMinimap()
        {
            TerrainGrid grid = _controller.Grid;
            if (grid == null)
            {
                return;
            }

            _minimapTexture = new Texture2D(
                grid.Width,
                grid.Height,
                TextureFormat.RGBA32,
                false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            _minimapPixels = new Color32[grid.Width * grid.Height];
            _minimap.style.backgroundImage = new StyleBackground(_minimapTexture);
            UpdateMinimap();
        }

        private void UpdateResources()
        {
            World world = _controller.World;
            if (world == null)
            {
                return;
            }

            int gold = world.GetResource(_controller.ActiveOwnerPlayer, ResourceType.Gold);
            int metal = world.GetResource(_controller.ActiveOwnerPlayer, ResourceType.Metal);
            int units = world.CountUnits(_controller.ActiveOwnerPlayer);
            int cap = 100;

            if (gold != _lastGold)
            {
                _lastGold = gold;
                _goldLabel.text = $"Gold: {gold}";
            }

            if (metal != _lastMetal)
            {
                _lastMetal = metal;
                _metalLabel.text = $"Metal: {metal}";
            }

            int energyProduction = _controller.GetEnergyProduction(
                _controller.ActiveOwnerPlayer);
            int energyConsumption = _controller.GetEnergyConsumption(
                _controller.ActiveOwnerPlayer);
            if (energyProduction != _lastEnergyProduction
                || energyConsumption != _lastEnergyConsumption)
            {
                _lastEnergyProduction = energyProduction;
                _lastEnergyConsumption = energyConsumption;
                _energyLabel.text =
                    $"Energy: {energyProduction}/{energyConsumption}";
                _energyLabel.style.color = energyProduction >= energyConsumption
                    ? new StyleColor(new Color32(255, 185, 90, 255))
                    : new StyleColor(new Color32(235, 85, 70, 255));
            }

            if (units != _lastUnits || cap != _lastCap)
            {
                _lastUnits = units;
                _lastCap = cap;
                _unitsLabel.text = $"Units: {units}/{cap}";
            }
        }

        private void UpdateTimer()
        {
            World world = _controller.World;
            if (world == null)
            {
                return;
            }

            int second = Mathf.FloorToInt(world.Tick * SimulationTime.TickSeconds);
            if (second == _lastSecond)
            {
                return;
            }

            _lastSecond = second;
            int minutes = second / 60;
            int seconds = second % 60;
            _timerLabel.text = $"{minutes:00}:{seconds:00}";
        }

        private void UpdateMinimap()
        {
            TerrainGrid grid = _controller.Grid;
            World world = _controller.World;
            if (grid == null
                || world == null
                || _minimapTexture == null
                || _minimapPixels == null)
            {
                return;
            }

            FogOfWar fog = _controller.Fog;
            int player = _controller.ActiveOwnerPlayer;

            for (int y = 0; y < grid.Height; y++)
            {
                int row = y * grid.Width;
                for (int x = 0; x < grid.Width; x++)
                {
                    int cell = row + x;
                    Color32 color = GetTerrainColor(grid.GetCell(x, y));
                    if (fog != null)
                    {
                        FogState state = fog.GetStateAt(player, cell);
                        if (state == FogState.Unexplored)
                        {
                            color = new Color32(20, 23, 30, 255);
                        }
                        else if (state == FogState.Explored)
                        {
                            color = Dim(color, 0.45f);
                        }
                    }

                    if (world.Pipes != null
                        && world.Pipes.HasPipe(player, x, y))
                    {
                        color = world.Pipes.IsConnected(player, x, y)
                            ? new Color32(205, 160, 75, 255)
                            : new Color32(150, 60, 50, 255);
                    }

                    _minimapPixels[cell] = color;
                }
            }

            ReadOnlySpan<BuildingState> buildings = world.Buildings;
            for (int i = 0; i < buildings.Length; i++)
            {
                BuildingState building = buildings[i];
                if (!building.IsAlive)
                {
                    continue;
                }

                if (fog != null
                    && building.OwnerPlayer != player
                    && !fog.IsExplored(player, building.CellX, building.CellY))
                {
                    continue;
                }

                Color32 color = GetOwnerColor(building.OwnerPlayer);
                DrawMinimapRect(
                    grid,
                    building.CellX - 1,
                    building.CellY - 1,
                    3,
                    3,
                    color);
            }

            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive)
                {
                    continue;
                }

                if (fog != null
                    && unit.OwnerPlayer != player
                    && !fog.IsVisible(player, unit.CellX, unit.CellY))
                {
                    continue;
                }

                DrawMinimapRect(
                    grid,
                    unit.CellX,
                    unit.CellY,
                    2,
                    2,
                    GetOwnerColor(unit.OwnerPlayer));
            }

            _minimapTexture.SetPixels32(_minimapPixels);
            _minimapTexture.Apply(false);
        }

        private static Color32 Dim(Color32 color, float factor)
        {
            return new Color32(
                (byte)(color.r * factor),
                (byte)(color.g * factor),
                (byte)(color.b * factor),
                color.a);
        }

        private void DrawMinimapRect(
            TerrainGrid grid,
            int cellX,
            int cellY,
            int width,
            int height,
            Color32 color)
        {
            for (int y = 0; y < height; y++)
            {
                int py = cellY + y;
                if (py < 0 || py >= grid.Height)
                {
                    continue;
                }

                for (int x = 0; x < width; x++)
                {
                    int px = cellX + x;
                    if (px < 0 || px >= grid.Width)
                    {
                        continue;
                    }

                    _minimapPixels[py * grid.Width + px] = color;
                }
            }
        }

        private static Color32 GetOwnerColor(int player)
        {
            Color color = TerrainPreviewPalette.GetSpawnColor(player);
            return color;
        }

        private static Color32 GetTerrainColor(TerrainCellType type)
        {
            switch (type)
            {
                case TerrainCellType.Earth:
                    return new Color32(82, 65, 48, 255);
                case TerrainCellType.GoldVein:
                    return new Color32(201, 162, 39, 255);
                case TerrainCellType.MetalVein:
                    return new Color32(138, 153, 165, 255);
                case TerrainCellType.Bedrock:
                    return new Color32(23, 22, 20, 255);
                default:
                    return new Color32(45, 43, 39, 255);
            }
        }

        private void UpdateDetails()
        {
            EntityView view = _controller.SelectedView;
            _lastSelection = view;
            _lastCellX = _controller.SelectedCellX;
            _lastCellY = _controller.SelectedCellY;
            if (_techContainer != null)
            {
                _techContainer.style.display = DisplayStyle.None;
            }

            if (_trainButton2 != null)
            {
                _trainButton2.style.display = DisplayStyle.None;
            }

            if (_trainButton3 != null)
            {
                _trainButton3.style.display = DisplayStyle.None;
            }

            if (_trainButton4 != null)
            {
                _trainButton4.style.display = DisplayStyle.None;
            }

            if (view == null)
            {
                if (_controller.HasSelectedCell)
                {
                    UpdateCellDetails();
                }
                else
                {
                    _detailsPanel.style.display = DisplayStyle.None;
                    _trainButton.style.display = DisplayStyle.None;
                    _trainButton2.style.display = DisplayStyle.None;
                    _trainButton3.style.display = DisplayStyle.None;
                    _trainButton4.style.display = DisplayStyle.None;
                    _techContainer.style.display = DisplayStyle.None;
                }

                return;
            }

            _detailsPanel.style.display = DisplayStyle.Flex;
            _trainButton.style.display = DisplayStyle.None;
            _detailsTitle.text = view.DisplayName;
            _detailsRole.text = view.RoleLabel;

            if (view is UnitView unitView)
            {
                UpdateUnitDetails(unitView);
            }
            else if (view is BuildingView buildingView)
            {
                UpdateBuildingDetails(buildingView);
            }
        }

        private void UpdateCellDetails()
        {
            TerrainCellType type = _controller.SelectedCellType;
            _detailsPanel.style.display = DisplayStyle.Flex;
            _trainButton.style.display = DisplayStyle.None;
            _detailsTitle.text = GetCellName(type);
            _detailsRole.text = "Terrain";

            int maxHealth = _controller.SelectedCellMaxHealth;
            if (type == TerrainCellType.Bedrock)
            {
                _detailsHp.text = "HP: ∞";
                _hpFill.style.width = Length.Percent(100f);
                _hpFill.style.backgroundColor = new StyleColor(
                    new Color32(120, 120, 120, 255));
            }
            else if (maxHealth <= 0)
            {
                _detailsHp.text = "HP: —";
                _hpFill.style.width = Length.Percent(0f);
            }
            else
            {
                SetHealth(_controller.SelectedCellHealth, maxHealth);
            }

            ResourceType resource = _controller.SelectedCellResource;
            string resourceText = resource == ResourceType.None
                ? "Resource: none"
                : $"Resource: {resource} {_controller.SelectedCellResourceAmount}/{maxHealth}";
            _detailsExtra.text =
                $"{resourceText}\nDiggable: {(_controller.SelectedCellIsDiggable ? "yes" : "no")}";
        }

        private static string GetCellName(TerrainCellType type)
        {
            switch (type)
            {
                case TerrainCellType.Earth:
                    return "Earth";
                case TerrainCellType.GoldVein:
                    return "Gold Vein";
                case TerrainCellType.MetalVein:
                    return "Metal Vein";
                case TerrainCellType.Bedrock:
                    return "Bedrock";
                default:
                    return "Empty";
            }
        }

        private void UpdateUnitDetails(UnitView view)
        {
            _trainButton.style.display = DisplayStyle.None;
            if (!_controller.World.TryGetUnit(view.UnitId, out UnitState unit))
            {
                _detailsPanel.style.display = DisplayStyle.None;
                return;
            }

            SetHealth(unit.Health, unit.MaxHealth);
            UnitDefinition definition = _controller.GetUnitDefinition(view.UnitId);
            int queued = _controller.World.Orders.Count(view.UnitId);
            string extra;
            if (view is WorkerUnitView)
            {
                extra =
                    $"Activity: {unit.Activity}\n"
                    + $"Cargo: {unit.CargoAmount}/{definition.CargoCapacity} {unit.CargoType}\n"
                    + $"Size: {definition.Size}  Queue: {queued}";
            }
            else
            {
                extra =
                    $"Damage: {definition.AttackDamage}  Range: {definition.AttackRangeCells}\n"
                    + $"Cooldown: {definition.AttackCooldownSeconds:0.0}s  Size: {definition.Size}\n"
                    + $"Queue: {queued}";
            }

            _detailsExtra.text = extra;
        }

        private void UpdateBuildingDetails(BuildingView view)
        {
            if (!_controller.World.TryGetBuilding(
                    view.BuildingId,
                    out BuildingState building))
            {
                _detailsPanel.style.display = DisplayStyle.None;
                return;
            }

            SetHealth(building.Health, building.MaxHealth);
            string extra = building.IsConstructed
                ? "Constructed"
                : $"Building: {building.ConstructionProgress * 100f:0}%";

            if (building.ProductionUnitDefinitionIndex >= 0)
            {
                extra +=
                    $"\nProduction: {building.ProductionProgress * 100f:0}%"
                    + $" ({building.ProductionQueued} queued)";
            }

            if (building.Type == BuildingType.Refinery)
            {
                extra +=
                    $"\nBuffer: {building.BufferGold} gold, {building.BufferMetal} metal";
                extra += _controller.IsRefineryConnected(building)
                    ? "\nPipe: connected to base"
                    : "\nPipe: disconnected — build pipes with P";
            }
            else if (building.Type == BuildingType.SupplyDepot)
            {
                extra +=
                    $"\nBuffer: {building.BufferGold} gold, {building.BufferMetal} metal"
                    + "\nForward drop-off: no pipe required";
            }

            if (building.Type == BuildingType.MainBase
                || building.Type == BuildingType.Barracks
                || building.Type == BuildingType.Hangar)
            {
                extra += building.HasRallyPoint
                    ? $"\nRally: ({building.RallyCellX}, {building.RallyCellY})"
                    : "\nRally: right-click ground to set";
            }

            _detailsExtra.text = extra;
            _trainButton2.style.display = DisplayStyle.None;
            _trainButton3.style.display = DisplayStyle.None;
            _trainButton4.style.display = DisplayStyle.None;

            if (!building.IsConstructed)
            {
                _trainButton.style.display = DisplayStyle.None;
                return;
            }

            if (building.Type == BuildingType.MainBase)
            {
                _actionBuildingType = BuildingType.MainBase;
                _trainButton.text = "Train Worker (50g) [1]";
                _trainButton.style.display = DisplayStyle.Flex;
            }
            else if (building.Type == BuildingType.Barracks)
            {
                _actionBuildingType = BuildingType.Barracks;
                _trainButton.text = "Train Infantry (35g / 25m) [2]";
                _trainButton.style.display = DisplayStyle.Flex;

                bool lanceUnlocked = _controller.Research != null
                    && _controller.Research.IsResearched(
                        _controller.ActiveOwnerPlayer,
                        SteamLanceTechIndex());
                _trainButton2.text = lanceUnlocked
                    ? "Train Steam Lance (60g / 45m) [5]"
                    : "Steam Lance (locked: research)";
                _trainButton2.style.color = new StyleColor(
                    lanceUnlocked
                        ? new Color32(255, 225, 175, 255)
                        : new Color32(150, 150, 150, 255));
                _trainButton2.style.display = DisplayStyle.Flex;

                bool shieldbearerUnlocked = _controller.IsTechResearchedByPlayer(
                    _controller.ActiveOwnerPlayer,
                    "tech.dwarf_shieldbearer_doctrine");
                _trainButton3.text = shieldbearerUnlocked
                    ? "Train Shieldbearer (75g / 60m) [7]"
                    : "Shieldbearer (locked: research)";
                _trainButton3.style.color = new StyleColor(
                    shieldbearerUnlocked
                        ? new Color32(255, 225, 175, 255)
                        : new Color32(150, 150, 150, 255));
                _trainButton3.style.display = DisplayStyle.Flex;
            }
            else if (building.Type == BuildingType.Hangar)
            {
                _actionBuildingType = BuildingType.Hangar;
                _trainButton.text = "Produce Drilling Machine (120g / 80m) [3]";
                _trainButton.style.display = DisplayStyle.Flex;

                bool walkerUnlocked = _controller.Research != null
                    && _controller.Research.IsResearched(
                        _controller.ActiveOwnerPlayer,
                        WalkerTechIndex());
                _trainButton2.text = walkerUnlocked
                    ? "Produce Steam Walker (220g / 160m) [4]"
                    : "Steam Walker (locked: research)";
                _trainButton2.style.color = new StyleColor(
                    walkerUnlocked
                        ? new Color32(255, 225, 175, 255)
                        : new Color32(150, 150, 150, 255));
                _trainButton2.style.display = DisplayStyle.Flex;

                bool tankUnlocked = _controller.Research != null
                    && _controller.Research.IsResearched(
                        _controller.ActiveOwnerPlayer,
                        SteamTankTechIndex());
                _trainButton3.text = tankUnlocked
                    ? "Produce Steam Ironclad (300g / 220m) [6]"
                    : "Steam Ironclad (locked: research)";
                _trainButton3.style.color = new StyleColor(
                    tankUnlocked
                        ? new Color32(255, 225, 175, 255)
                        : new Color32(150, 150, 150, 255));
                _trainButton3.style.display = DisplayStyle.Flex;

                bool borerUnlocked = _controller.IsTechResearchedByPlayer(
                    _controller.ActiveOwnerPlayer,
                    "tech.dwarf_steam_borer");
                _trainButton4.text = borerUnlocked
                    ? "Produce Steam Borer (180g / 140m) [8]"
                    : "Steam Borer (locked: research)";
                _trainButton4.style.color = new StyleColor(
                    borerUnlocked
                        ? new Color32(255, 225, 175, 255)
                        : new Color32(150, 150, 150, 255));
                _trainButton4.style.display = DisplayStyle.Flex;
            }
            else if (building.Type == BuildingType.ScienceCenter)
            {
                _trainButton.style.display = DisplayStyle.None;
                _techContainer.style.display = DisplayStyle.Flex;
                UpdateResearchUi();
            }
            else
            {
                _trainButton.style.display = DisplayStyle.None;
            }
        }

        private int WalkerTechIndex()
        {
            return _controller.TechCatalog != null
                ? _controller.TechCatalog.IndexOf("tech.dwarf_steam_walker")
                : -1;
        }

        private int SteamLanceTechIndex()
        {
            return _controller.TechCatalog != null
                ? _controller.TechCatalog.IndexOf("tech.dwarf_steam_lance")
                : -1;
        }

        private int SteamTankTechIndex()
        {
            return _controller.TechCatalog != null
                ? _controller.TechCatalog.IndexOf("tech.dwarf_armored_doctrine")
                : -1;
        }

        public static bool IsPointerOverUi(Vector2 screenPoint)
        {
            if (_instance == null)
            {
                return false;
            }

            Vector2 panelPoint = ToPanelPoint(screenPoint);
            return Contains(_instance._topBar, panelPoint)
                || Contains(_instance._minimap, panelPoint)
                || Contains(_instance._modePanel, panelPoint)
                || Contains(_instance._detailsPanel, panelPoint)
                || Contains(_instance._commandBar, panelPoint)
                || Contains(_instance._matchPanel, panelPoint);
        }

        public static bool TryHandleUiClick(Vector2 screenPoint)
        {
            if (_instance == null)
            {
                return false;
            }

            Vector2 panelPoint = ToPanelPoint(screenPoint);
            if (Contains(_instance._matchPanel, panelPoint))
            {
                if (_instance._startButton != null
                    && _instance._startButton.style.display.value
                        != DisplayStyle.None
                    && _instance._startButton.worldBound.Contains(panelPoint))
                {
                    _instance.OnStartClicked();
                    return true;
                }

                if (_instance._restartButton != null
                    && _instance._restartButton.style.display.value
                        != DisplayStyle.None
                    && _instance._restartButton.worldBound.Contains(panelPoint))
                {
                    _instance.OnRestartClicked();
                    return true;
                }

                return true;
            }

            if (Contains(_instance._commandBar, panelPoint))
            {
                for (int i = 0; i < _instance._buildButtons.Count; i++)
                {
                    if (_instance._buildButtons[i].worldBound.Contains(panelPoint))
                    {
                        _instance.OnBuildPaletteClicked(i);
                        return true;
                    }
                }

                if (_instance._pipeButton != null
                    && _instance._pipeButton.worldBound.Contains(panelPoint))
                {
                    _instance.OnPipePaletteClicked();
                    return true;
                }

                if (_instance._flareButton != null
                    && _instance._flareButton.worldBound.Contains(panelPoint))
                {
                    _instance.OnFlarePaletteClicked();
                    return true;
                }

                if (_instance._collapseButton != null
                    && _instance._collapseButton.worldBound.Contains(panelPoint))
                {
                    _instance.OnCollapsePaletteClicked();
                    return true;
                }

                return true;
            }

            if (_instance._techContainer != null
                && _instance._techContainer.style.display.value
                    == DisplayStyle.Flex)
            {
                for (int i = 0; i < _instance._techBranchButtons.Count; i++)
                {
                    if (_instance._techBranchButtons[i].worldBound.Contains(panelPoint))
                    {
                        _instance.OnTechBranchClicked((TechBranch)(i + 1));
                        return true;
                    }
                }

                for (int i = 0; i < _instance._techButtons.Count; i++)
                {
                    if (_instance._techButtons[i].style.display.value
                            != DisplayStyle.None
                        && _instance._techButtons[i].worldBound.Contains(panelPoint))
                    {
                        _instance._controller.TryStartResearch(i);
                        return true;
                    }
                }
            }

            if (_instance._trainButton != null
                && _instance._trainButton.style.display.value
                    == DisplayStyle.Flex
                && _instance._trainButton.worldBound.Contains(panelPoint))
            {
                _instance.OnTrainClicked();
                return true;
            }

            if (_instance._trainButton2 != null
                && _instance._trainButton2.style.display.value
                    == DisplayStyle.Flex
                && _instance._trainButton2.worldBound.Contains(panelPoint))
            {
                _instance.OnSecondaryClicked();
                return true;
            }

            if (_instance._trainButton3 != null
                && _instance._trainButton3.style.display.value
                    == DisplayStyle.Flex
                && _instance._trainButton3.worldBound.Contains(panelPoint))
            {
                _instance.OnThirdClicked();
                return true;
            }

            if (_instance._trainButton4 != null
                && _instance._trainButton4.style.display.value
                    == DisplayStyle.Flex
                && _instance._trainButton4.worldBound.Contains(panelPoint))
            {
                _instance.OnFourthClicked();
                return true;
            }

            return false;
        }

        private static Vector2 ToPanelPoint(Vector2 screenPoint)
        {
            return new Vector2(screenPoint.x, Screen.height - screenPoint.y);
        }

        private static bool Contains(VisualElement element, Vector2 screenPoint)
        {
            return element != null
                && element.style.display.value != DisplayStyle.None
                && element.worldBound.Contains(screenPoint);
        }

        private void SetHealth(float health, float maxHealth)
        {
            float ratio = maxHealth > 0f
                ? Mathf.Clamp01(health / maxHealth)
                : 0f;
            _detailsHp.text = $"HP: {health:0}/{maxHealth:0}";
            _hpFill.style.width = Length.Percent(ratio * 100f);
            _hpFill.style.backgroundColor = ratio > 0.6f
                ? new StyleColor(new Color32(90, 190, 90, 255))
                : ratio > 0.3f
                    ? new StyleColor(new Color32(220, 180, 70, 255))
                    : new StyleColor(new Color32(200, 70, 60, 255));
        }
    }
}
