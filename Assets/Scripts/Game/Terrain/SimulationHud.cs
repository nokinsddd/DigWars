using System;
using System.Collections.Generic;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Tech;
using PvpRts.Core.Terrain;
using PvpRts.Core.Visibility;
using UnityEngine;
using UnityEngine.UIElements;
using EntityId = PvpRts.Core.Sim.EntityId;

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
        private VisualElement _minimapCanvas;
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
        private Button _trainButton5;
        private Button _behaviorButton;
        private Button _demolishButton;
        private VisualElement _techContainer;
        private ScrollView _techScroll;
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
        private VisualElement _alertBanner;
        private Label _alertLabel;
        private float _alertTimer;
        private EntityId _trackedBaseId;
        private float _lastBaseHealth;
        private bool _matchStarted;
        private bool _resultShown;
        private bool _matchOverDelayStarted;
        private float _matchOverDelay;
        private bool _restarting;
        private bool _lastBuildMode;
        private VisualElement _commandBar;
        private readonly List<Button> _buildButtons = new List<Button>();
        private Button _pipeButton;
        private Button _flareButton;
        private Button _collapseButton;
        private VisualElement _devConsolePanel;
        private Label _devConsoleTitle;
        private Label _devConsoleOutput;
        private Label _devConsoleInput;
        private int _lastDevConsoleVersion = -1;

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
            UpdateAlert();
            UpdateMatchUi();
            UpdateCommandBar();
            UpdateHudVisibility();

            if (_inputRouter != null)
            {
                bool buildMode = _inputRouter.IsBuildMode;
                if (buildMode != _lastBuildMode)
                {
                    _lastBuildMode = buildMode;
                    UpdateDetails();
                }
            }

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
            UpdateDevConsoleUi();
        }

        private void BuildUi()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.AddToClassList("hud-root");
            root.style.flexGrow = 1f;
            root.pickingMode = PickingMode.Ignore;

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ApplyFont(root);

            BuildTopBar(root);
            BuildAlert(root);
            BuildModePanel(root);
            BuildMinimap(root);
            BuildDetailsPanel(root);
            BuildCommandBar(root);
            BuildMatchPanel(root);
            BuildDevConsole(root);
        }

        private void BuildDevConsole(VisualElement root)
        {
            _devConsolePanel = new VisualElement();
            _devConsolePanel.pickingMode = PickingMode.Position;
            _devConsolePanel.style.position = Position.Absolute;
            _devConsolePanel.style.left = 16f;
            _devConsolePanel.style.top = 58f;
            _devConsolePanel.style.width = 720f;
            _devConsolePanel.style.display = DisplayStyle.None;
            _devConsolePanel.style.flexDirection = FlexDirection.Column;
            _devConsolePanel.style.paddingLeft = 10f;
            _devConsolePanel.style.paddingRight = 10f;
            _devConsolePanel.style.paddingTop = 8f;
            _devConsolePanel.style.paddingBottom = 10f;
            _devConsolePanel.style.backgroundColor = new Color(0.045f, 0.043f, 0.038f, 0.95f);
            _devConsolePanel.style.borderLeftWidth = 2f;
            _devConsolePanel.style.borderRightWidth = 2f;
            _devConsolePanel.style.borderTopWidth = 2f;
            _devConsolePanel.style.borderBottomWidth = 2f;
            _devConsolePanel.style.borderLeftColor = new StyleColor(new Color32(176, 141, 87, 255));
            _devConsolePanel.style.borderRightColor = new StyleColor(new Color32(74, 60, 39, 255));
            _devConsolePanel.style.borderTopColor = new StyleColor(new Color32(176, 141, 87, 255));
            _devConsolePanel.style.borderBottomColor = new StyleColor(new Color32(74, 60, 39, 255));
            ApplyFont(_devConsolePanel);

            _devConsoleTitle = new Label(
                "DEV CONSOLE  ·  ~ close  ·  Enter run  ·  PgUp/PgDn or wheel scroll");
            _devConsoleTitle.pickingMode = PickingMode.Ignore;
            _devConsoleTitle.style.fontSize = 12f;
            _devConsoleTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            _devConsoleTitle.style.color = new StyleColor(new Color32(255, 179, 71, 255));
            _devConsoleTitle.style.marginBottom = 5f;
            ApplyFont(_devConsoleTitle);
            _devConsolePanel.Add(_devConsoleTitle);

            _devConsoleOutput = new Label();
            _devConsoleOutput.pickingMode = PickingMode.Ignore;
            _devConsoleOutput.style.height = 286f;
            _devConsoleOutput.style.fontSize = 14f;
            _devConsoleOutput.style.color = new StyleColor(new Color32(225, 217, 198, 255));
            _devConsoleOutput.style.backgroundColor = new Color(0.025f, 0.024f, 0.022f, 0.92f);
            _devConsoleOutput.style.paddingLeft = 8f;
            _devConsoleOutput.style.paddingRight = 8f;
            _devConsoleOutput.style.paddingTop = 6f;
            _devConsoleOutput.style.paddingBottom = 6f;
            _devConsoleOutput.style.marginBottom = 6f;
            _devConsoleOutput.style.whiteSpace = WhiteSpace.Normal;
            _devConsoleOutput.style.overflow = Overflow.Hidden;
            ApplyFont(_devConsoleOutput);
            _devConsolePanel.Add(_devConsoleOutput);

            var inputRow = new VisualElement();
            inputRow.pickingMode = PickingMode.Ignore;
            inputRow.style.flexDirection = FlexDirection.Row;
            inputRow.style.alignItems = Align.Center;
            inputRow.style.backgroundColor = new Color(0.09f, 0.085f, 0.075f, 0.92f);
            inputRow.style.paddingLeft = 8f;
            inputRow.style.paddingRight = 8f;
            inputRow.style.paddingTop = 5f;
            inputRow.style.paddingBottom = 5f;

            var prompt = new Label(">");
            prompt.pickingMode = PickingMode.Ignore;
            prompt.style.fontSize = 15f;
            prompt.style.unityFontStyleAndWeight = FontStyle.Bold;
            prompt.style.color = new StyleColor(new Color32(255, 179, 71, 255));
            prompt.style.marginRight = 8f;
            ApplyFont(prompt);
            inputRow.Add(prompt);

            _devConsoleInput = new Label();
            _devConsoleInput.pickingMode = PickingMode.Ignore;
            _devConsoleInput.style.flexGrow = 1f;
            _devConsoleInput.style.fontSize = 15f;
            _devConsoleInput.style.color = new StyleColor(new Color32(247, 239, 217, 255));
            _devConsoleInput.style.whiteSpace = WhiteSpace.NoWrap;
            _devConsoleInput.style.overflow = Overflow.Hidden;
            ApplyFont(_devConsoleInput);
            inputRow.Add(_devConsoleInput);

            _devConsolePanel.Add(inputRow);
            root.Add(_devConsolePanel);
        }

        private void UpdateDevConsoleUi()
        {
            if (_devConsolePanel == null || _controller == null)
            {
                return;
            }

            SimulationDevConsole console = _controller.DevConsole;
            if (console.Version == _lastDevConsoleVersion)
            {
                return;
            }

            _lastDevConsoleVersion = console.Version;
            _devConsolePanel.style.display = console.IsOpen
                ? DisplayStyle.Flex
                : DisplayStyle.None;
            if (!console.IsOpen)
            {
                return;
            }

            _devConsoleTitle.text = console.IsScrolledBack
                ? "DEV CONSOLE  ·  ~ close  ·  Enter run  ·  PgDn/wheel down for latest"
                : "DEV CONSOLE  ·  ~ close  ·  Enter run  ·  PgUp/PgDn or wheel scroll";
            _devConsoleOutput.text = console.VisibleOutput;
            _devConsoleInput.text = console.InputText + "_";
        }

        private void BuildTopBar(VisualElement root)
        {
            _topBar = new VisualElement();
            _topBar.pickingMode = PickingMode.Ignore;
            _topBar.AddToClassList("top-bar");
            root.Add(_topBar);

            _goldLabel = CreateResourceCluster(
                _topBar,
                "GOLD",
                "resource-icon--gold",
                "resource-value--gold");
            _metalLabel = CreateResourceCluster(
                _topBar,
                "METAL",
                "resource-icon--metal",
                "resource-value--metal");
            _energyLabel = CreateResourceCluster(
                _topBar,
                "ENERGY",
                "resource-icon--energy",
                "resource-value--energy");
            _unitsLabel = CreateResourceCluster(
                _topBar,
                "UNITS",
                "resource-icon--units",
                "resource-value--units");

            if (_controller != null && _controller.HasAi)
            {
                var badge = new VisualElement();
                badge.pickingMode = PickingMode.Ignore;
                badge.AddToClassList("ai-badge");

                var dot = new VisualElement();
                dot.pickingMode = PickingMode.Ignore;
                dot.AddToClassList("ai-dot");
                badge.Add(dot);

                var label = new Label("1V1 · DWARF AI");
                label.pickingMode = PickingMode.Ignore;
                label.AddToClassList("ai-label");
                ApplyFont(label);
                badge.Add(label);

                _topBar.Add(badge);
            }

            var spacer = new VisualElement();
            spacer.pickingMode = PickingMode.Ignore;
            spacer.AddToClassList("top-spacer");
            _topBar.Add(spacer);

            var timerBlock = new VisualElement();
            timerBlock.pickingMode = PickingMode.Ignore;
            timerBlock.AddToClassList("timer-block");

            var timerCaption = new Label("MATCH TIME");
            timerCaption.pickingMode = PickingMode.Ignore;
            timerCaption.AddToClassList("resource-caption");
            ApplyFont(timerCaption);
            timerBlock.Add(timerCaption);

            _timerLabel = new Label("00:00");
            _timerLabel.pickingMode = PickingMode.Ignore;
            _timerLabel.AddToClassList("timer-value");
            ApplyFont(_timerLabel);
            timerBlock.Add(_timerLabel);

            _topBar.Add(timerBlock);
        }

        private void BuildAlert(VisualElement root)
        {
            _alertBanner = new VisualElement();
            _alertBanner.pickingMode = PickingMode.Ignore;
            _alertBanner.style.position = Position.Absolute;
            _alertBanner.style.top = 92f;
            _alertBanner.style.left = 0f;
            _alertBanner.style.right = 0f;
            _alertBanner.style.alignItems = Align.Center;
            _alertBanner.style.display = DisplayStyle.None;

            _alertLabel = new Label("MAIN BASE UNDER ATTACK!");
            _alertLabel.pickingMode = PickingMode.Ignore;
            _alertLabel.style.fontSize = 22f;
            _alertLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            _alertLabel.style.color = new StyleColor(new Color32(255, 228, 210, 255));
            _alertLabel.style.backgroundColor = new Color(0.46f, 0.12f, 0.1f, 0.94f);
            _alertLabel.style.paddingLeft = 20f;
            _alertLabel.style.paddingRight = 20f;
            _alertLabel.style.paddingTop = 9f;
            _alertLabel.style.paddingBottom = 9f;
            _alertLabel.style.borderLeftWidth = 2f;
            _alertLabel.style.borderRightWidth = 2f;
            _alertLabel.style.borderTopWidth = 2f;
            _alertLabel.style.borderBottomWidth = 2f;
            _alertLabel.style.borderLeftColor = new StyleColor(new Color32(255, 140, 110, 255));
            _alertLabel.style.borderRightColor = new StyleColor(new Color32(255, 140, 110, 255));
            _alertLabel.style.borderTopColor = new StyleColor(new Color32(255, 140, 110, 255));
            _alertLabel.style.borderBottomColor = new StyleColor(new Color32(255, 140, 110, 255));
            ApplyFont(_alertLabel);
            _alertBanner.Add(_alertLabel);
            root.Add(_alertBanner);
        }

        private void ShowAlert(string message)
        {
            if (_alertBanner == null || _alertLabel == null)
            {
                return;
            }

            _alertLabel.text = message;
            _alertBanner.style.display = DisplayStyle.Flex;
            _alertTimer = 3.5f;
        }

        private void UpdateAlert()
        {
            if (_alertBanner == null || _alertLabel == null)
            {
                return;
            }

            if (_alertTimer > 0f)
            {
                _alertTimer -= Time.deltaTime;
                if (_alertTimer <= 0f)
                {
                    _alertBanner.style.display = DisplayStyle.None;
                }
            }

            if (!_matchStarted
                || _controller == null
                || _controller.World == null)
            {
                return;
            }

            World world = _controller.World;
            int player = _controller.ActiveOwnerPlayer;
            bool found = false;
            BuildingState mainBase = default;
            for (int i = 0; i < world.BuildingCount; i++)
            {
                BuildingState building = world.GetBuildingAt(i);
                if (building.IsAlive
                    && building.OwnerPlayer == player
                    && building.Type == BuildingType.MainBase)
                {
                    mainBase = building;
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                _trackedBaseId = EntityId.Invalid;
                _lastBaseHealth = 0f;
                return;
            }

            if (_trackedBaseId != mainBase.Id)
            {
                _trackedBaseId = mainBase.Id;
                _lastBaseHealth = mainBase.Health;
                return;
            }

            if (mainBase.Health < _lastBaseHealth - 0.5f)
            {
                ShowAlert("MAIN BASE UNDER ATTACK!");
            }

            _lastBaseHealth = mainBase.Health;
        }

        private Label CreateResourceCluster(
            VisualElement parent,
            string caption,
            string iconClass,
            string valueClass)
        {
            var cluster = new VisualElement();
            cluster.pickingMode = PickingMode.Ignore;
            cluster.AddToClassList("resource-cluster");

            var icon = new VisualElement();
            icon.pickingMode = PickingMode.Ignore;
            icon.AddToClassList("resource-icon");
            icon.AddToClassList(iconClass);
            cluster.Add(icon);

            var text = new VisualElement();
            text.pickingMode = PickingMode.Ignore;
            text.AddToClassList("resource-text");

            var captionLabel = new Label(caption);
            captionLabel.pickingMode = PickingMode.Ignore;
            captionLabel.AddToClassList("resource-caption");
            ApplyFont(captionLabel);
            text.Add(captionLabel);

            var valueLabel = new Label("0");
            valueLabel.pickingMode = PickingMode.Ignore;
            valueLabel.AddToClassList("resource-value");
            valueLabel.AddToClassList(valueClass);
            ApplyFont(valueLabel);
            text.Add(valueLabel);

            cluster.Add(text);
            parent.Add(cluster);
            return valueLabel;
        }

        private void BuildModePanel(VisualElement root)
        {
            _modePanel = new VisualElement();
            _modePanel.pickingMode = PickingMode.Ignore;
            _modePanel.AddToClassList("mode-panel");
            _modePanel.style.display = DisplayStyle.None;

            var modeBox = new VisualElement();
            modeBox.pickingMode = PickingMode.Ignore;
            modeBox.AddToClassList("mode-card");
            _modePanel.Add(modeBox);

            _modeTitle = new Label();
            _modeTitle.pickingMode = PickingMode.Ignore;
            _modeTitle.AddToClassList("mode-title");
            ApplyFont(_modeTitle);
            modeBox.Add(_modeTitle);

            _modeOptions = new Label();
            _modeOptions.pickingMode = PickingMode.Ignore;
            _modeOptions.AddToClassList("mode-options");
            ApplyFont(_modeOptions);
            modeBox.Add(_modeOptions);

            _modeHint = new Label();
            _modeHint.pickingMode = PickingMode.Ignore;
            _modeHint.AddToClassList("mode-hint");
            ApplyFont(_modeHint);
            modeBox.Add(_modeHint);

            root.Add(_modePanel);
        }

        private void BuildMinimap(VisualElement root)
        {
            _minimap = new VisualElement();
            _minimap.pickingMode = PickingMode.Ignore;
            _minimap.AddToClassList("minimap-panel");

            var header = new VisualElement();
            header.pickingMode = PickingMode.Ignore;
            header.AddToClassList("minimap-header");

            var mapTitle = new Label("TACTICAL MAP");
            mapTitle.pickingMode = PickingMode.Ignore;
            mapTitle.AddToClassList("minimap-title");
            ApplyFont(mapTitle);
            header.Add(mapTitle);

            var live = new VisualElement();
            live.pickingMode = PickingMode.Ignore;
            live.AddToClassList("minimap-live");
            header.Add(live);
            _minimap.Add(header);

            _minimapCanvas = new VisualElement();
            _minimapCanvas.pickingMode = PickingMode.Ignore;
            _minimapCanvas.AddToClassList("minimap-canvas");
            _minimap.Add(_minimapCanvas);

            root.Add(_minimap);
        }

        private void BuildDetailsPanel(VisualElement root)
        {
            _detailsPanel = new VisualElement();
            _detailsPanel.pickingMode = PickingMode.Position;
            _detailsPanel.AddToClassList("details-panel");
            _detailsPanel.style.display = DisplayStyle.None;
            root.Add(_detailsPanel);

            _detailsTitle = new Label();
            _detailsTitle.pickingMode = PickingMode.Ignore;
            _detailsTitle.AddToClassList("details-title");
            ApplyFont(_detailsTitle);
            _detailsPanel.Add(_detailsTitle);

            _detailsRole = new Label();
            _detailsRole.pickingMode = PickingMode.Ignore;
            _detailsRole.AddToClassList("details-role");
            ApplyFont(_detailsRole);
            _detailsPanel.Add(_detailsRole);

            var rule = new VisualElement();
            rule.pickingMode = PickingMode.Ignore;
            rule.AddToClassList("rule");
            _detailsPanel.Add(rule);

            var hpRow = new VisualElement();
            hpRow.pickingMode = PickingMode.Ignore;
            hpRow.AddToClassList("hp-row");

            var hpCaption = new Label("HP");
            hpCaption.pickingMode = PickingMode.Ignore;
            hpCaption.AddToClassList("stat-caption");
            ApplyFont(hpCaption);
            hpRow.Add(hpCaption);

            _detailsHp = new Label();
            _detailsHp.pickingMode = PickingMode.Ignore;
            _detailsHp.AddToClassList("hp-value");
            ApplyFont(_detailsHp);
            hpRow.Add(_detailsHp);
            _detailsPanel.Add(hpRow);

            var hpBackground = new VisualElement();
            hpBackground.pickingMode = PickingMode.Ignore;
            hpBackground.AddToClassList("hp-track");

            _hpFill = new VisualElement();
            _hpFill.pickingMode = PickingMode.Ignore;
            _hpFill.AddToClassList("hp-fill");
            _hpFill.style.width = Length.Percent(100f);
            hpBackground.Add(_hpFill);
            _detailsPanel.Add(hpBackground);

            _detailsExtra = new Label();
            _detailsExtra.pickingMode = PickingMode.Ignore;
            _detailsExtra.AddToClassList("details-stats");
            ApplyFont(_detailsExtra);
            _detailsPanel.Add(_detailsExtra);

            _trainButton = CreateDetailActionButton(OnTrainClicked, "Train Worker [1]");
            _detailsPanel.Add(_trainButton);
            _trainButton2 = CreateDetailActionButton(OnSecondaryClicked, "Produce Steam Walker [4]");
            _detailsPanel.Add(_trainButton2);
            _trainButton3 = CreateDetailActionButton(OnThirdClicked, "Produce Steam Ironclad [6]");
            _detailsPanel.Add(_trainButton3);
            _trainButton4 = CreateDetailActionButton(OnFourthClicked, "Produce Steam Borer [8]");
            _detailsPanel.Add(_trainButton4);
            _trainButton5 = CreateDetailActionButton(OnFifthClicked, "Produce Rivet Cannon [0]");
            _detailsPanel.Add(_trainButton5);
            _behaviorButton = CreateDetailActionButton(
                OnBehaviorClicked,
                "Worker mode: Auto work [T]");
            _detailsPanel.Add(_behaviorButton);
            _demolishButton = CreateDetailActionButton(
                OnDemolishClicked,
                "Demolish (+50% refund) [Del]");
            _detailsPanel.Add(_demolishButton);

            _techContainer = new VisualElement();
            _techContainer.pickingMode = PickingMode.Ignore;
            _techContainer.AddToClassList("tech-container");
            _techContainer.style.display = DisplayStyle.None;
            _detailsPanel.Add(_techContainer);
        }

        private Button CreateDetailActionButton(System.Action onClick, string text)
        {
            var button = new Button(onClick);
            button.text = text;
            button.pickingMode = PickingMode.Position;
            button.AddToClassList("action-button");
            button.style.display = DisplayStyle.None;
            ApplyFont(button);
            return button;
        }

        private void BuildCommandBar(VisualElement root)
        {
            if (_controller == null)
            {
                return;
            }

            var wrap = new VisualElement();
            wrap.pickingMode = PickingMode.Ignore;
            wrap.AddToClassList("build-palette-wrap");
            root.Add(wrap);

            _commandBar = new VisualElement();
            _commandBar.pickingMode = PickingMode.Position;
            _commandBar.AddToClassList("command-bar");
            _commandBar.style.display = DisplayStyle.None;
            wrap.Add(_commandBar);

            var rows = new List<VisualElement>();
            for (int rowIndex = 0; rowIndex < 3; rowIndex++)
            {
                var row = new VisualElement();
                row.AddToClassList("command-row");
                _commandBar.Add(row);
                rows.Add(row);
            }

            int count = _controller.BuildableCount;
            for (int i = 0; i < count; i++)
            {
                int index = i;
                Button button = CreateCommandButton(
                    () => OnBuildPaletteClicked(index),
                    _controller.GetBuildableShortName(i),
                    GetBuildableCostText(i),
                    (i + 1).ToString(),
                    GetBuildablePreviewClass(_controller.GetBuildableType(i)),
                    _controller.GetBuildableDescription(i),
                    null);
                rows[i / 4].Add(button);
                _buildButtons.Add(button);
            }

            _pipeButton = CreateCommandButton(
                OnPipePaletteClicked,
                "Pipes",
                $"{_controller.PipeCostGold}g / tile",
                "P",
                "build-preview--pipes",
                $"Lay pipe from the base or refinery. {_controller.PipeCostGold}g per segment.",
                null);
            rows[2].Add(_pipeButton);

            _flareButton = CreateCommandButton(
                OnFlarePaletteClicked,
                "Flare",
                $"{SimulationSandboxController.SignalFlareCostGold}g",
                "F",
                "build-preview--flare",
                "Signal flare reveals an area of fog for a short time.",
                null);
            rows[2].Add(_flareButton);

            _collapseButton = CreateCommandButton(
                OnCollapsePaletteClicked,
                "Collapse",
                $"{SimulationSandboxController.CollapseCostGold}g",
                "C",
                "build-preview--collapse",
                "Collapse an empty tunnel cell back into earth.",
                null);
            rows[2].Add(_collapseButton);
        }

        private Button CreateCommandButton(
            System.Action onClick,
            string label,
            string cost,
            string hotkey,
            string previewClass,
            string tooltip,
            string modifierClass)
        {
            var button = new Button(onClick);
            button.text = string.Empty;
            button.tooltip = tooltip;
            button.pickingMode = PickingMode.Position;
            button.AddToClassList("command-button");
            if (!string.IsNullOrEmpty(modifierClass))
            {
                button.AddToClassList(modifierClass);
            }

            var preview = new VisualElement();
            preview.pickingMode = PickingMode.Ignore;
            preview.AddToClassList("build-preview");
            preview.AddToClassList(previewClass);
            button.Add(preview);

            var text = new VisualElement();
            text.pickingMode = PickingMode.Ignore;
            text.AddToClassList("command-text");

            var nameLabel = new Label(label);
            nameLabel.pickingMode = PickingMode.Ignore;
            nameLabel.AddToClassList("command-label");
            ApplyFont(nameLabel);
            text.Add(nameLabel);

            var costLabel = new Label(cost);
            costLabel.pickingMode = PickingMode.Ignore;
            costLabel.AddToClassList("command-cost");
            ApplyFont(costLabel);
            text.Add(costLabel);

            button.Add(text);

            var keyLabel = new Label(hotkey);
            keyLabel.pickingMode = PickingMode.Ignore;
            keyLabel.AddToClassList("hotkey-badge");
            ApplyFont(keyLabel);
            button.Add(keyLabel);

            ApplyFont(button);
            return button;
        }

        private string GetBuildableCostText(int index)
        {
            string description = _controller.GetBuildableDescription(index);
            int dash = description.IndexOf(" — ", StringComparison.Ordinal);
            string cost = dash >= 0
                ? description.Substring(dash + 3)
                : description;
            int suffix = cost.IndexOf(" (", StringComparison.Ordinal);
            if (suffix >= 0)
            {
                cost = cost.Substring(0, suffix);
            }

            return cost;
        }

        private static string GetBuildablePreviewClass(BuildingType type)
        {
            switch (type)
            {
                case BuildingType.Barracks:
                    return "build-preview--barracks";
                case BuildingType.Generator:
                    return "build-preview--generator";
                case BuildingType.ScienceCenter:
                    return "build-preview--science";
                case BuildingType.Hangar:
                    return "build-preview--hangar";
                case BuildingType.Refinery:
                    return "build-preview--refinery";
                case BuildingType.Barricade:
                    return "build-preview--barricade";
                case BuildingType.ListeningPost:
                    return "build-preview--listening";
                case BuildingType.SupplyDepot:
                    return "build-preview--depot";
                case BuildingType.PumpStation:
                    return "build-preview--pump";
                default:
                    return "build-preview--barracks";
            }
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
            _commandBar.style.display = (_matchStarted && building)
                ? DisplayStyle.Flex
                : DisplayStyle.None;
            int selected = _inputRouter.SelectedBuildIndex;
            for (int i = 0; i < _buildButtons.Count; i++)
            {
                bool locked = !_controller.IsBuildableUnlocked(i);
                bool active = building && selected == i && !locked;
                _buildButtons[i].EnableInClassList("is-active", active);
                _buildButtons[i].EnableInClassList("is-locked", locked);
            }

            if (_pipeButton != null)
            {
                _pipeButton.EnableInClassList("is-active", _inputRouter.IsPipeMode);
            }

            if (_flareButton != null)
            {
                bool available = _controller.CanUseSignalFlare;
                _flareButton.EnableInClassList(
                    "is-active",
                    _inputRouter.IsFlareMode && available);
                _flareButton.EnableInClassList("is-locked", !available);
            }

            if (_collapseButton != null)
            {
                bool available = _controller.CanUseCollapse;
                _collapseButton.EnableInClassList(
                    "is-active",
                    _inputRouter.IsCollapseMode && available);
                _collapseButton.EnableInClassList("is-locked", !available);
            }
        }

        private void BuildMatchPanel(VisualElement root)
        {
            _matchPanel = new VisualElement();
            _matchPanel.pickingMode = PickingMode.Position;
            _matchPanel.AddToClassList("match-overlay");
            root.Add(_matchPanel);

            var box = new VisualElement();
            box.pickingMode = PickingMode.Position;
            box.AddToClassList("match-box");
            _matchPanel.Add(box);

            var inner = new VisualElement();
            inner.pickingMode = PickingMode.Ignore;
            inner.AddToClassList("match-box-inner");
            box.Add(inner);

            var overline = new Label("DWARVEN TUNNEL WARFARE");
            overline.pickingMode = PickingMode.Ignore;
            overline.AddToClassList("match-overline");
            ApplyFont(overline);
            inner.Add(overline);

            _matchTitle = new Label("DIGWARS");
            _matchTitle.pickingMode = PickingMode.Ignore;
            _matchTitle.AddToClassList("match-title");
            ApplyFont(_matchTitle);
            inner.Add(_matchTitle);

            _matchSubtitle = new Label("1v1 · Dwarves vs Dwarves");
            _matchSubtitle.pickingMode = PickingMode.Ignore;
            _matchSubtitle.AddToClassList("match-subtitle");
            ApplyFont(_matchSubtitle);
            inner.Add(_matchSubtitle);

            var divider = new VisualElement();
            divider.pickingMode = PickingMode.Ignore;
            divider.AddToClassList("match-divider");
            inner.Add(divider);

            var description = new Label(
                "Mine, build, tunnel through the earth\n"
                + "and destroy the enemy main base.");
            description.pickingMode = PickingMode.Ignore;
            description.AddToClassList("match-description");
            ApplyFont(description);
            inner.Add(description);

            _startButton = CreateMatchButton(OnStartClicked, "START MATCH");
            inner.Add(_startButton);

            _restartButton = CreateMatchButton(OnRestartClicked, "RESTART MATCH");
            _restartButton.style.display = DisplayStyle.None;
            inner.Add(_restartButton);

            var controls = new VisualElement();
            controls.pickingMode = PickingMode.Ignore;
            controls.AddToClassList("match-controls");
            inner.Add(controls);

            _matchHint = new Label();
            _matchHint.pickingMode = PickingMode.Ignore;
            _matchHint.AddToClassList("match-hint");
            _matchHint.text =
                "Destroy the enemy main base.\n"
                + "LMB select · RMB order · X dig · B build · P pipes · C collapse · F flare\n"
                + "Build 1-9 · Produce 1-8 · T worker mode · Shift queues orders\n"
                + "Q/E rotate · MMB drag or screen edges pan · Wheel zoom · ~ dev console";
            ApplyFont(_matchHint);
            controls.Add(_matchHint);
        }

        private Button CreateMatchButton(System.Action onClick, string text)
        {
            var button = new Button(onClick);
            button.text = text;
            button.pickingMode = PickingMode.Position;
            button.AddToClassList("match-button");
            ApplyFont(button);
            return button;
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

            if (!_matchOverDelayStarted)
            {
                _matchOverDelayStarted = true;
                _matchOverDelay = 1.25f;
            }

            _matchOverDelay -= Time.unscaledDeltaTime;
            if (_matchOverDelay > 0f)
            {
                return;
            }

            _resultShown = true;
            int winner = _controller.World.WinnerPlayer;
            bool victory = winner == _controller.ActiveOwnerPlayer;
            _matchTitle.text = victory ? "VICTORY" : "DEFEAT";
            _matchTitle.EnableInClassList("is-victory", victory);
            _matchTitle.EnableInClassList("is-defeat", !victory);
            _matchSubtitle.text = victory
                ? "Enemy Main Base destroyed."
                : "Your Main Base was destroyed by the enemy.";
            int seconds = Mathf.FloorToInt(
                _controller.World.Tick * SimulationTime.TickSeconds);
            _matchHint.text = victory
                ? $"Match time {seconds / 60:00}:{seconds % 60:00}"
                : $"Defeat reason: Main Base destroyed · Match time {seconds / 60:00}:{seconds % 60:00}";
            if (_alertBanner != null)
            {
                _alertBanner.style.display = DisplayStyle.None;
            }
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
            _matchOverDelayStarted = false;
            _matchOverDelay = 0f;
            _trackedBaseId = EntityId.Invalid;
            _lastBaseHealth = 0f;
            _alertTimer = 0f;
            if (_alertBanner != null)
            {
                _alertBanner.style.display = DisplayStyle.None;
            }

            _controller.StartMatch();
            _matchPanel.style.display = DisplayStyle.None;
            UpdateHudVisibility();
            UpdateDetails();
        }

        private void UpdateHudVisibility()
        {
            bool show = _matchStarted;
            if (_topBar != null)
            {
                _topBar.style.display = show
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            }

            if (_minimap != null)
            {
                _minimap.style.display = show
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            }

            if (!show)
            {
                if (_commandBar != null)
                {
                    _commandBar.style.display = DisplayStyle.None;
                }

                if (_detailsPanel != null)
                {
                    _detailsPanel.style.display = DisplayStyle.None;
                }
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
            else if (_actionBuildingType == BuildingType.Barracks)
            {
                _controller.TryQueueSteamRepeater();
            }
        }

        private void OnFifthClicked()
        {
            if (_actionBuildingType == BuildingType.Barracks)
            {
                _controller.TryQueueTunnelScout();
            }
            else if (_actionBuildingType == BuildingType.Hangar)
            {
                _controller.TryQueueRivetCannon();
            }
        }

        private void OnBehaviorClicked()
        {
            if (_controller != null)
            {
                _controller.ToggleSelectedWorkerBehavior();
            }
        }

        private void OnDemolishClicked()
        {
            if (_controller != null)
            {
                _controller.TryDemolishSelectedBuildings();
            }
        }

        private void OnTechBranchClicked(TechBranch branch)
        {
            _techBranchFilter = branch;
            UpdateResearchUi();
            if (_techScroll != null)
            {
                _techScroll.scrollOffset = Vector2.zero;
            }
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
            _techBranchBar.AddToClassList("tech-branch-bar");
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
                branchButton.tooltip = branch.ToString();
                branchButton.pickingMode = PickingMode.Position;
                branchButton.AddToClassList("tech-tab");
                ApplyFont(branchButton);
                _techBranchBar.Add(branchButton);
                _techBranchButtons.Add(branchButton);
            }

            _researchLabel = new Label();
            _researchLabel.pickingMode = PickingMode.Ignore;
            _researchLabel.AddToClassList("research-status");
            ApplyFont(_researchLabel);
            _techContainer.Add(_researchLabel);

            _techScroll = new ScrollView(ScrollViewMode.Vertical);
            _techScroll.AddToClassList("tech-scroll");
            _techScroll.pickingMode = PickingMode.Position;
            _techScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _techScroll.verticalScrollerVisibility = ScrollerVisibility.Auto;

            var grid = new VisualElement();
            grid.AddToClassList("tech-grid");
            _techScroll.Add(grid);
            _techContainer.Add(_techScroll);

            for (int i = 0; i < count; i++)
            {
                var button = new Button();
                button.pickingMode = PickingMode.Position;
                button.AddToClassList("tech-button");
                ApplyFont(button);
                grid.Add(button);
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

            int visibleTechs = 0;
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
                    status = "needs " + GetFirstMissingPrerequisite(
                        player,
                        tech);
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
                string prerequisitesText = GetPrerequisitesText(tech);
                button.tooltip = prerequisitesText.Length > 0
                    ? $"{tech.Branch}: {tech.Description}\nRequires: {prerequisitesText}"
                    : $"{tech.Branch}: {tech.Description}";
                button.text = $"{tech.DisplayName}\n{status}";
                bool inBranch = tech.Branch == _techBranchFilter;
                if (inBranch)
                {
                    visibleTechs++;
                }

                button.style.display = inBranch
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
                bool isCurrent = !researched && current == i;
                button.EnableInClassList("is-researched", researched);
                button.EnableInClassList("is-current", isCurrent);
                button.EnableInClassList(
                    "is-available",
                    !researched && !isCurrent && available);
                button.EnableInClassList(
                    "is-locked",
                    !researched && !isCurrent && !available);
            }

            if (_techScroll != null)
            {
                int rows = (visibleTechs + 1) / 2;
                _techScroll.style.height =
                    Mathf.Min(240f, rows * 40f + 4f);
            }

            for (int i = 0; i < _techBranchButtons.Count; i++)
            {
                bool active = i < 5
                    && (TechBranch)(i + 1) == _techBranchFilter;
                _techBranchButtons[i].EnableInClassList("is-active", active);
            }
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
                _modeOptions.text = buildIndex >= 0
                    ? _controller.GetBuildableDescription(buildIndex)
                    : $"Choose a building in the palette (1-{_controller.BuildableCount})";
                _modeHint.text = buildIndex < 0
                    ? "Click a card or press 1-9 · B/Esc cancel"
                    : "LMB place · click another card to swap · B/Esc cancel";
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
            _minimapCanvas.style.backgroundImage = new StyleBackground(_minimapTexture);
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
                _goldLabel.text = gold.ToString();
            }

            if (metal != _lastMetal)
            {
                _lastMetal = metal;
                _metalLabel.text = metal.ToString();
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
                    $"{energyProduction}/{energyConsumption}";
                _energyLabel.EnableInClassList(
                    "is-danger",
                    energyProduction < energyConsumption);
            }

            if (units != _lastUnits || cap != _lastCap)
            {
                _lastUnits = units;
                _lastCap = cap;
                _unitsLabel.text = $"{units}/{cap}";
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

            if (_trainButton5 != null)
            {
                _trainButton5.style.display = DisplayStyle.None;
            }

            if (_behaviorButton != null)
            {
                _behaviorButton.style.display = DisplayStyle.None;
            }

            if (_demolishButton != null)
            {
                _demolishButton.style.display = DisplayStyle.None;
            }

            if (!_matchStarted
                || (_inputRouter != null && _inputRouter.IsBuildMode))
            {
                HideDetailsPanel();
                return;
            }

            _detailsPanel.EnableInClassList("is-compact", false);

            if (view == null)
            {
                if (_controller.HasSelectedCell
                    && _controller.SelectedCellType != TerrainCellType.Empty
                    && _controller.SelectedCellType != TerrainCellType.Bedrock)
                {
                    UpdateCellDetails();
                }
                else
                {
                    HideDetailsPanel();
                }

                return;
            }

            _detailsPanel.style.display = DisplayStyle.Flex;
            _trainButton.style.display = DisplayStyle.None;
            _detailsTitle.text = view.DisplayName;
            _detailsRole.text = view.RoleLabel.ToUpperInvariant();

            if (view is UnitView unitView)
            {
                _detailsPanel.AddToClassList("is-compact");
                UpdateUnitDetails(unitView);
            }
            else if (view is BuildingView buildingView)
            {
                UpdateBuildingDetails(buildingView);
            }
        }

        private void HideDetailsPanel()
        {
            if (_detailsPanel != null)
            {
                _detailsPanel.style.display = DisplayStyle.None;
                _detailsPanel.EnableInClassList("is-compact", false);
            }

            if (_trainButton != null) _trainButton.style.display = DisplayStyle.None;
            if (_trainButton2 != null) _trainButton2.style.display = DisplayStyle.None;
            if (_trainButton3 != null) _trainButton3.style.display = DisplayStyle.None;
            if (_trainButton4 != null) _trainButton4.style.display = DisplayStyle.None;
            if (_trainButton5 != null) _trainButton5.style.display = DisplayStyle.None;
            if (_behaviorButton != null) _behaviorButton.style.display = DisplayStyle.None;
            if (_demolishButton != null) _demolishButton.style.display = DisplayStyle.None;
            if (_techContainer != null) _techContainer.style.display = DisplayStyle.None;
        }

        private void UpdateCellDetails()
        {
            TerrainCellType type = _controller.SelectedCellType;
            _detailsPanel.style.display = DisplayStyle.Flex;
            _detailsPanel.AddToClassList("is-compact");
            _trainButton.style.display = DisplayStyle.None;
            _detailsTitle.text = GetCellName(type);
            _detailsRole.text = "TERRAIN";

            int maxHealth = _controller.SelectedCellMaxHealth;
            if (type == TerrainCellType.Bedrock)
            {
                _detailsHp.text = "∞";
                _hpFill.style.width = Length.Percent(100f);
                SetHpLevel(1f, true);
            }
            else if (maxHealth <= 0)
            {
                _detailsHp.text = "—";
                _hpFill.style.width = Length.Percent(0f);
                SetHpLevel(0f, true);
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
            bool ownUnit = view.OwnerPlayer == _controller.ActiveOwnerPlayer;
            string extra;
            if (view is WorkerUnitView)
            {
                bool manual = unit.BehaviorMode == WorkerBehaviorMode.Manual;
                extra =
                    $"Activity: {unit.Activity}\n"
                    + $"Cargo: {unit.CargoAmount}/{definition.CargoCapacity} {unit.CargoType}\n"
                    + $"Mode: {(manual ? "Manual — only ordered work" : "Auto — finds work")}";
                if (ownUnit && _behaviorButton != null)
                {
                    _behaviorButton.text = manual
                        ? "Worker mode: Manual only [T]"
                        : "Worker mode: Auto work [T]";
                    _behaviorButton.EnableInClassList("is-locked", false);
                    _behaviorButton.style.display = DisplayStyle.Flex;
                }
                else if (_behaviorButton != null)
                {
                    _behaviorButton.style.display = DisplayStyle.None;
                }
            }
            else
            {
                extra =
                    $"Damage: {definition.AttackDamage}  Range: {definition.AttackRangeCells}\n"
                    + $"Cooldown: {definition.AttackCooldownSeconds:0.0}s";
                if (_behaviorButton != null)
                {
                    _behaviorButton.style.display = DisplayStyle.None;
                }
            }

            if (queued > 0)
            {
                extra += $"\nQueue: {queued}";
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

            bool interactive = building.Type == BuildingType.MainBase
                || building.Type == BuildingType.Barracks
                || building.Type == BuildingType.Hangar
                || building.Type == BuildingType.ScienceCenter;
            _detailsPanel.EnableInClassList("is-compact", !interactive);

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

            BuildingDefinition buildingDefinition =
                _controller.GetBuildingDefinition(building.Id);
            if (building.Type == BuildingType.Refinery)
            {
                int bufferTotal = building.BufferGold + building.BufferMetal;
                int capacity = buildingDefinition != null
                    ? buildingDefinition.BufferCapacity
                    : 0;
                float rate = buildingDefinition != null
                    ? buildingDefinition.ConversionPerSecond
                        * _controller.World.Modifiers.GetRefinerySpeedMultiplier(
                            building.OwnerPlayer)
                    : 0f;
                extra +=
                    $"\nBuffer: {bufferTotal}/{capacity}"
                    + $" ({building.BufferGold} gold, {building.BufferMetal} metal)";
                if (capacity > 0 && bufferTotal >= capacity)
                {
                    extra += " — FULL";
                }

                extra += $"\nProcessing: {rate:0.0}/s";
                extra += _controller.IsRefineryConnected(building)
                    ? "\nPipe: connected to base"
                    : "\nPipe: disconnected — build pipes with P";
            }
            else if (building.Type == BuildingType.SupplyDepot)
            {
                int bufferTotal = building.BufferGold + building.BufferMetal;
                int capacity = buildingDefinition != null
                    ? buildingDefinition.BufferCapacity
                    : 0;
                float rate = buildingDefinition != null
                    ? buildingDefinition.ConversionPerSecond
                    : 0f;
                extra +=
                    $"\nBuffer: {bufferTotal}/{capacity}"
                    + $" ({building.BufferGold} gold, {building.BufferMetal} metal)";
                if (capacity > 0 && bufferTotal >= capacity)
                {
                    extra += " — FULL";
                }

                extra += $"\nProcessing: {rate:0.0}/s"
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
            if (building.OwnerPlayer != _controller.ActiveOwnerPlayer)
            {
                _trainButton.style.display = DisplayStyle.None;
                if (_trainButton2 != null) _trainButton2.style.display = DisplayStyle.None;
                if (_trainButton3 != null) _trainButton3.style.display = DisplayStyle.None;
                if (_trainButton4 != null) _trainButton4.style.display = DisplayStyle.None;
                if (_trainButton5 != null) _trainButton5.style.display = DisplayStyle.None;
                if (_behaviorButton != null) _behaviorButton.style.display = DisplayStyle.None;
                if (_demolishButton != null) _demolishButton.style.display = DisplayStyle.None;
                if (_techContainer != null) _techContainer.style.display = DisplayStyle.None;
                return;
            }

            if (_demolishButton != null)
            {
                bool canDemolish = building.OwnerPlayer == _controller.ActiveOwnerPlayer
                    && building.Type != BuildingType.MainBase;
                _demolishButton.text = "Demolish (+50% refund) [Del]";
                _demolishButton.EnableInClassList("is-locked", !canDemolish);
                _demolishButton.style.display = canDemolish
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            }

            _trainButton2.style.display = DisplayStyle.None;
            _trainButton3.style.display = DisplayStyle.None;
            _trainButton4.style.display = DisplayStyle.None;
            _trainButton5.style.display = DisplayStyle.None;
            _trainButton2.EnableInClassList("is-locked", false);
            _trainButton3.EnableInClassList("is-locked", false);
            _trainButton4.EnableInClassList("is-locked", false);
            _trainButton5.EnableInClassList("is-locked", false);

            if (!building.IsConstructed)
            {
                _trainButton.style.display = DisplayStyle.None;
                return;
            }

            if (building.Type == BuildingType.MainBase)
            {
                _actionBuildingType = BuildingType.MainBase;
                _trainButton.text = "Train Worker (15g/30m) [1]";
                _trainButton.EnableInClassList("is-locked", false);
                _trainButton.style.display = DisplayStyle.Flex;
            }
            else if (building.Type == BuildingType.Barracks)
            {
                _actionBuildingType = BuildingType.Barracks;
                _trainButton.text = "Train Infantry — melee (10g/40m) [2]";
                _trainButton.EnableInClassList("is-locked", false);
                _trainButton.style.display = DisplayStyle.Flex;

                bool lanceUnlocked = _controller.Research != null
                    && _controller.Research.IsResearched(
                        _controller.ActiveOwnerPlayer,
                        SteamLanceTechIndex());
                _trainButton2.text = lanceUnlocked
                    ? "Train Steam Lance (20g/70m) [5]"
                    : "Steam Lance (locked: research)";
                _trainButton2.EnableInClassList("is-locked", !lanceUnlocked);
                _trainButton2.style.display = DisplayStyle.Flex;

                bool shieldbearerUnlocked = _controller.IsTechResearchedByPlayer(
                    _controller.ActiveOwnerPlayer,
                    "tech.dwarf_shieldbearer_doctrine");
                _trainButton3.text = shieldbearerUnlocked
                    ? "Train Shieldbearer (25g/90m) [7]"
                    : "Shieldbearer (locked: research)";
                _trainButton3.EnableInClassList("is-locked", !shieldbearerUnlocked);
                _trainButton3.style.display = DisplayStyle.Flex;

                bool repeaterUnlocked = _controller.IsTechResearchedByPlayer(
                    _controller.ActiveOwnerPlayer,
                    "tech.dwarf_steam_repeater");
                _trainButton4.text = repeaterUnlocked
                    ? "Train Steam Repeater (20g/60m) [9]"
                    : "Steam Repeater (locked: research)";
                _trainButton4.EnableInClassList("is-locked", !repeaterUnlocked);
                _trainButton4.style.display = DisplayStyle.Flex;

                bool scoutUnlocked = _controller.IsTechResearchedByPlayer(
                    _controller.ActiveOwnerPlayer,
                    "tech.dwarf_tunnel_scouts");
                _trainButton5.text = scoutUnlocked
                    ? "Train Tunnel Scout (10g/45m) [G]"
                    : "Tunnel Scout (locked: research)";
                _trainButton5.EnableInClassList("is-locked", !scoutUnlocked);
                _trainButton5.style.display = DisplayStyle.Flex;
            }
            else if (building.Type == BuildingType.Hangar)
            {
                _actionBuildingType = BuildingType.Hangar;
                _trainButton.text = "Produce Drilling Machine (35g/110m) [3]";
                _trainButton.EnableInClassList("is-locked", false);
                _trainButton.style.display = DisplayStyle.Flex;

                bool walkerUnlocked = _controller.Research != null
                    && _controller.Research.IsResearched(
                        _controller.ActiveOwnerPlayer,
                        WalkerTechIndex());
                _trainButton2.text = walkerUnlocked
                    ? "Produce Steam Walker (70g/190m) [4]"
                    : "Steam Walker (locked: research)";
                _trainButton2.EnableInClassList("is-locked", !walkerUnlocked);
                _trainButton2.style.display = DisplayStyle.Flex;

                bool tankUnlocked = _controller.Research != null
                    && _controller.Research.IsResearched(
                        _controller.ActiveOwnerPlayer,
                        SteamTankTechIndex());
                _trainButton3.text = tankUnlocked
                    ? "Produce Steam Ironclad (100g/260m) [6]"
                    : "Steam Ironclad (locked: research)";
                _trainButton3.EnableInClassList("is-locked", !tankUnlocked);
                _trainButton3.style.display = DisplayStyle.Flex;

                bool borerUnlocked = _controller.IsTechResearchedByPlayer(
                    _controller.ActiveOwnerPlayer,
                    "tech.dwarf_steam_borer");
                _trainButton4.text = borerUnlocked
                    ? "Produce Steam Borer (60g/170m) [8]"
                    : "Steam Borer (locked: research)";
                _trainButton4.EnableInClassList("is-locked", !borerUnlocked);
                _trainButton4.style.display = DisplayStyle.Flex;

                bool cannonUnlocked = _controller.IsTechResearchedByPlayer(
                    _controller.ActiveOwnerPlayer,
                    "tech.dwarf_rivet_cannon");
                _trainButton5.text = cannonUnlocked
                    ? "Produce Rivet Cannon (90g/240m) [0]"
                    : "Rivet Cannon (locked: research)";
                _trainButton5.EnableInClassList("is-locked", !cannonUnlocked);
                _trainButton5.style.display = DisplayStyle.Flex;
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

        private string GetFirstMissingPrerequisite(
            int player,
            TechDefinition definition)
        {
            int missing = 0;
            string first = "prerequisite";
            for (int i = 0; i < definition.Prerequisites.Length; i++)
            {
                int prerequisite = definition.Prerequisites[i];
                if (_controller.Research.IsResearched(player, prerequisite))
                {
                    continue;
                }

                if (missing == 0)
                {
                    first = _controller.TechCatalog.Get(prerequisite).DisplayName;
                }

                missing++;
            }

            return missing > 1 ? first + " +" + (missing - 1) : first;
        }

        private string GetPrerequisitesText(TechDefinition definition)
        {
            if (definition.Prerequisites.Length == 0)
            {
                return string.Empty;
            }

            string result = string.Empty;
            for (int i = 0; i < definition.Prerequisites.Length; i++)
            {
                if (i > 0)
                {
                    result += ", ";
                }

                result += _controller.TechCatalog.Get(
                    definition.Prerequisites[i]).DisplayName;
            }

            return result;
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

        public static bool TryHandleUiScroll(
            Vector2 screenPoint,
            float scrollDelta)
        {
            if (_instance == null
                || _instance._techScroll == null
                || _instance._techContainer == null
                || _instance._techContainer.style.display.value
                    == DisplayStyle.None)
            {
                return false;
            }

            Vector2 panelPoint = ToPanelPoint(screenPoint);
            if (!Contains(_instance._techContainer, panelPoint))
            {
                return false;
            }

            float contentHeight =
                _instance._techScroll.contentContainer.layout.height;
            float viewportHeight = _instance._techScroll.layout.height;
            float maxOffset = Mathf.Max(0f, contentHeight - viewportHeight);
            if (maxOffset <= 0f)
            {
                return false;
            }

            Vector2 offset = _instance._techScroll.scrollOffset;
            offset.y = Mathf.Clamp(
                offset.y - scrollDelta * 32f,
                0f,
                maxOffset);
            _instance._techScroll.scrollOffset = offset;
            return true;
        }

        public static bool IsPointerOverUi(Vector2 screenPoint)
        {
            if (_instance == null)
            {
                return false;
            }

            Vector2 panelPoint = ToPanelPoint(screenPoint);
            return Contains(_instance._devConsolePanel, panelPoint)
                || Contains(_instance._topBar, panelPoint)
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
            if (Contains(_instance._devConsolePanel, panelPoint))
            {
                return true;
            }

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

            if (_instance._trainButton5 != null
                && _instance._trainButton5.style.display.value
                    == DisplayStyle.Flex
                && _instance._trainButton5.worldBound.Contains(panelPoint))
            {
                _instance.OnFifthClicked();
                return true;
            }

            if (_instance._behaviorButton != null
                && _instance._behaviorButton.style.display.value
                    == DisplayStyle.Flex
                && _instance._behaviorButton.worldBound.Contains(panelPoint))
            {
                _instance.OnBehaviorClicked();
                return true;
            }

            if (_instance._demolishButton != null
                && _instance._demolishButton.style.display.value
                    == DisplayStyle.Flex
                && _instance._demolishButton.worldBound.Contains(panelPoint))
            {
                _instance.OnDemolishClicked();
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
            _detailsHp.text = $"{health:0} / {maxHealth:0}";
            _hpFill.style.width = Length.Percent(ratio * 100f);
            SetHpLevel(ratio, false);
        }

        private void SetHpLevel(float ratio, bool neutral)
        {
            _hpFill.EnableInClassList("is-neutral", neutral);
            _hpFill.EnableInClassList("is-high", !neutral && ratio > 0.6f);
            _hpFill.EnableInClassList(
                "is-mid",
                !neutral && ratio <= 0.6f && ratio > 0.3f);
            _hpFill.EnableInClassList("is-low", !neutral && ratio <= 0.3f);
        }
    }
}
