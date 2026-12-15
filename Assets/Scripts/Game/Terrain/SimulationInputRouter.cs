using PvpRts.Core.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PvpRts.Game.Terrain
{
    /// Ввод игрового полигона: камера, выбор юнита, Move, область копания и отмена.
    /// Прямые Keyboard/Mouse допустимы только в этом слое.
    [DisallowMultipleComponent]
    public sealed class SimulationInputRouter : MonoBehaviour
    {
        private const float ClickThresholdSqr = 36f;

        [SerializeField] private SimulationSandboxController _controller;
        [SerializeField] private Camera _camera;
        [SerializeField] private float _panSpeed = 90f;
        [SerializeField] private float _zoomStep = 30f;
        [SerializeField] private float _minZoom = 15f;
        [SerializeField] private float _maxZoom = 1200f;
        [SerializeField] private float _rotationSpeed = 90f;
        [SerializeField] private float _edgeScrollPixels = 14f;

        private bool _digMode;
        private bool _buildMode;
        private bool _pipeMode;
        private bool _collapseMode;
        private bool _flareMode;
        private int _selectedBuildIndex = -1;
        private int _pipeLastCellX = -1;
        private int _pipeLastCellY = -1;
        private int _pipeHoverCellX = -1;
        private int _pipeHoverCellY = -1;
        private bool _digPressActive;
        private bool _digBrushStarted;
        private Vector2 _digPressScreen;
        private Vector3 _digPressWorldPoint;
        private int _digPressCellX = -1;
        private int _digPressCellY = -1;
        private bool _digPressWasDesignated;
        private bool _digBrushCancelling;
        private int _digBrushCellX = -1;
        private int _digBrushCellY = -1;
        private bool _draggingSelection;
        private bool _pointerOverUi;
        private Vector2 _selectionStartScreen;
        private Vector2 _selectionEndScreen;
        private bool _draggingMap;
        private Vector3 _dragGroundPoint;
        private float _backspaceRepeatTimer;

        private static readonly Key[] ConsoleTextKeys =
        {
            Key.A, Key.B, Key.C, Key.D, Key.E, Key.F, Key.G, Key.H, Key.I,
            Key.J, Key.K, Key.L, Key.M, Key.N, Key.O, Key.P, Key.Q, Key.R,
            Key.S, Key.T, Key.U, Key.V, Key.W, Key.X, Key.Y, Key.Z,
            Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9,
            Key.Space, Key.Minus, Key.Equals, Key.LeftBracket, Key.RightBracket,
            Key.Backslash, Key.Semicolon, Key.Quote, Key.Comma, Key.Period,
            Key.Slash, Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3,
            Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8,
            Key.Numpad9, Key.NumpadDivide, Key.NumpadMultiply, Key.NumpadMinus,
            Key.NumpadPlus, Key.NumpadPeriod
        };

        public bool IsDigMode
        {
            get { return _digMode; }
        }

        public bool IsBuildMode
        {
            get { return _buildMode; }
        }

        public bool IsPipeMode
        {
            get { return _pipeMode; }
        }

        public bool IsCollapseMode
        {
            get { return _collapseMode; }
        }

        public bool IsFlareMode
        {
            get { return _flareMode; }
        }

        public void BeginBuildMode(BuildingType type)
        {
            if (_controller == null)
            {
                return;
            }

            for (int i = 0; i < _controller.BuildableCount; i++)
            {
                if (_controller.GetBuildableType(i) != type)
                {
                    continue;
                }

                if (!_controller.IsBuildableUnlocked(i))
                {
                    SimulationDebug.Warn(
                        $"BUILD: {_controller.GetBuildableName(i)} is locked by research");
                    return;
                }

                ExitPipeMode();
                if (!_buildMode)
                {
                    EnterBuildMode();
                }

                SelectBuildType(i);
                return;
            }
        }

        public void BeginPipeMode()
        {
            if (_controller == null)
            {
                return;
            }

            _pipeMode = true;
            _digMode = false;
            _buildMode = false;
            _collapseMode = false;
            _flareMode = false;
            _selectedBuildIndex = -1;
            StopDigBrush();
            CancelSelectionDrag();
            _controller.HideBuildPreview();
            _controller.HidePipePreview();
            _pipeLastCellX = -1;
            _pipeLastCellY = -1;
            _pipeHoverCellX = -1;
            _pipeHoverCellY = -1;
            SimulationDebug.Log(
                $"Pipe mode ON: {_controller.PipeCostGold}g per segment; LMB place, RMB remove, P/Esc exit");
        }

        public void ExitPipeMode()
        {
            if (!_pipeMode)
            {
                return;
            }

            _pipeMode = false;
            _pipeLastCellX = -1;
            _pipeLastCellY = -1;
            _pipeHoverCellX = -1;
            _pipeHoverCellY = -1;
            _controller.HidePipePreview();
        }

        public void BeginCollapseMode()
        {
            if (_controller == null)
            {
                return;
            }

            if (!_controller.CanUseCollapse)
            {
                SimulationDebug.Warn("COLLAPSE mode unavailable: research Collapse Charges");
                return;
            }

            _collapseMode = true;
            _digMode = false;
            _buildMode = false;
            _pipeMode = false;
            _flareMode = false;
            _selectedBuildIndex = -1;
            StopDigBrush();
            CancelSelectionDrag();
            _controller.HideBuildPreview();
            _controller.HidePipePreview();
            SimulationDebug.Log(
                $"Collapse mode ON: {SimulationSandboxController.CollapseCostGold}g per cell; LMB collapse, C/Esc exit");
        }

        public void ExitCollapseMode()
        {
            if (!_collapseMode)
            {
                return;
            }

            _collapseMode = false;
        }

        public void BeginFlareMode()
        {
            if (_controller == null)
            {
                return;
            }

            if (!_controller.CanUseSignalFlare)
            {
                SimulationDebug.Warn("FLARE mode unavailable: research Signal Flares");
                return;
            }

            _flareMode = true;
            _digMode = false;
            _buildMode = false;
            _pipeMode = false;
            _collapseMode = false;
            _selectedBuildIndex = -1;
            StopDigBrush();
            CancelSelectionDrag();
            _controller.HideBuildPreview();
            _controller.HidePipePreview();
            SimulationDebug.Log(
                "Flare mode ON: LMB target cell within support range; F/Esc exit");
        }

        public void ExitFlareMode()
        {
            if (!_flareMode)
            {
                return;
            }

            _flareMode = false;
        }

        public void ExitModes()
        {
            _digMode = false;
            _buildMode = false;
            _collapseMode = false;
            _flareMode = false;
            _selectedBuildIndex = -1;
            _controller.HideBuildPreview();
            StopDigBrush();
            CancelSelectionDrag();
            ExitPipeMode();
        }

        public int SelectedBuildIndex
        {
            get { return _selectedBuildIndex; }
        }

        public void Configure(SimulationSandboxController controller, Camera targetCamera)
        {
            _controller = controller;
            _camera = targetCamera;

            if (_controller != null)
            {
                _controller.SetCamera(targetCamera);
            }
        }

        public void SetZoomRange(float minZoom, float maxZoom)
        {
            _minZoom = minZoom;
            _maxZoom = maxZoom;
        }

        private void Start()
        {
            if (_controller == null)
            {
                _controller = FindAnyObjectByType<SimulationSandboxController>();
            }

            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            if (_controller != null && _camera != null)
            {
                _controller.SetCamera(_camera);
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || _controller == null || _camera == null)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard == null || mouse == null)
            {
                return;
            }

            _pointerOverUi = SimulationHud.IsPointerOverUi(mouse.position.ReadValue());
            if (keyboard.backquoteKey.wasPressedThisFrame)
            {
                if (_controller.DevConsole.IsOpen)
                {
                    _controller.DevConsole.Close();
                }
                else
                {
                    ExitModes();
                    _controller.DevConsole.Open();
                }
            }

            if (_controller.DevConsole.IsOpen)
            {
                if (_pointerOverUi && mouse.leftButton.wasPressedThisFrame)
                {
                    SimulationHud.TryHandleUiClick(mouse.position.ReadValue());
                }

                HandleDevConsoleInput(keyboard, mouse);
                return;
            }

            UpdateCamera(keyboard, mouse);
            if (_pointerOverUi && mouse.leftButton.wasPressedThisFrame)
            {
                SimulationHud.TryHandleUiClick(mouse.position.ReadValue());
            }

            if (keyboard.xKey.wasPressedThisFrame)
            {
                _digMode = !_digMode;
                if (_digMode)
                {
                    _buildMode = false;
                    _collapseMode = false;
                    _flareMode = false;
                    _selectedBuildIndex = -1;
                    _pipeMode = false;
                    _controller.HideBuildPreview();
                    _controller.HidePipePreview();
                    CancelSelectionDrag();
                }
                else
                {
                    StopDigBrush();
                }

                SimulationDebug.Log(_digMode ? "Dig mode ON" : "Dig mode OFF");
            }

            if (keyboard.bKey.wasPressedThisFrame)
            {
                if (_buildMode)
                {
                    ExitBuildMode("Build mode OFF");
                }
                else
                {
                    _pipeMode = false;
                    _collapseMode = false;
                    _flareMode = false;
                    _controller.HidePipePreview();
                    EnterBuildMode();
                }
            }

            if (keyboard.pKey.wasPressedThisFrame)
            {
                if (_pipeMode)
                {
                    ExitPipeMode();
                    SimulationDebug.Log("Pipe mode OFF");
                }
                else
                {
                    BeginPipeMode();
                }
            }

            if (keyboard.digit1Key.wasPressedThisFrame
                && !HandleControlGroupInput(keyboard, 0))
            {
                if (_buildMode)
                {
                    SelectBuildType(0);
                }
                else
                {
                    _controller.TryQueueWorker();
                }
            }
            if (keyboard.digit2Key.wasPressedThisFrame
                && !HandleControlGroupInput(keyboard, 1))
            {
                if (_buildMode)
                {
                    SelectBuildType(1);
                }
                else
                {
                    _controller.TryQueueInfantry();
                }
            }
            if (keyboard.digit3Key.wasPressedThisFrame
                && !HandleControlGroupInput(keyboard, 2))
            {
                if (_buildMode)
                {
                    SelectBuildType(2);
                }
                else
                {
                    _controller.TryQueueDrillingMachine();
                }
            }
            if (keyboard.digit4Key.wasPressedThisFrame
                && !HandleControlGroupInput(keyboard, 3))
            {
                if (_buildMode)
                {
                    SelectBuildType(3);
                }
                else
                {
                    _controller.TryQueueSteamWalker();
                }
            }
            if (keyboard.digit5Key.wasPressedThisFrame
                && !HandleControlGroupInput(keyboard, 4))
            {
                if (_buildMode)
                {
                    SelectBuildType(4);
                }
                else
                {
                    _controller.TryQueueSteamLance();
                }
            }
            if (keyboard.digit6Key.wasPressedThisFrame
                && !HandleControlGroupInput(keyboard, 5))
            {
                if (_buildMode)
                {
                    SelectBuildType(5);
                }
                else
                {
                    _controller.TryQueueSteamTank();
                }
            }
            if (keyboard.digit7Key.wasPressedThisFrame
                && !HandleControlGroupInput(keyboard, 6))
            {
                if (_buildMode)
                {
                    SelectBuildType(6);
                }
                else
                {
                    _controller.TryQueueShieldbearer();
                }
            }
            if (keyboard.digit8Key.wasPressedThisFrame
                && !HandleControlGroupInput(keyboard, 7))
            {
                if (_buildMode)
                {
                    SelectBuildType(7);
                }
                else
                {
                    _controller.TryQueueSteamBorer();
                }
            }
            if (keyboard.digit9Key.wasPressedThisFrame
                && !HandleControlGroupInput(keyboard, 8))
            {
                if (_buildMode)
                {
                    SelectBuildType(8);
                }
                else
                {
                    _controller.TryQueueSteamRepeater();
                }
            }

            if (keyboard.digit0Key.wasPressedThisFrame && !_buildMode)
            {
                _controller.TryQueueRivetCannon();
            }

            if (keyboard.gKey.wasPressedThisFrame && !_buildMode)
            {
                _controller.TryQueueTunnelScout();
            }

            if (keyboard.cKey.wasPressedThisFrame)
            {
                if (_collapseMode)
                {
                    ExitCollapseMode();
                    SimulationDebug.Log("Collapse mode OFF");
                }
                else
                {
                    BeginCollapseMode();
                }
            }

            if (keyboard.fKey.wasPressedThisFrame)
            {
                if (_flareMode)
                {
                    ExitFlareMode();
                    SimulationDebug.Log("Flare mode OFF");
                }
                else
                {
                    BeginFlareMode();
                }
            }

            if (keyboard.backspaceKey.wasPressedThisFrame)
            {
                _digMode = false;
                _buildMode = false;
                _collapseMode = false;
                _flareMode = false;
                _selectedBuildIndex = -1;
                _pipeMode = false;
                _controller.HideBuildPreview();
                _controller.HidePipePreview();
                StopDigBrush();
                CancelSelectionDrag();
                _controller.CancelAllDig();
            }

            if (keyboard.hKey.wasPressedThisFrame)
            {
                _controller.IssueStop();
            }

            if (keyboard.tKey.wasPressedThisFrame)
            {
                _controller.ToggleSelectedWorkerBehavior();
            }

            if (keyboard.deleteKey.wasPressedThisFrame)
            {
                _controller.TryDemolishSelectedBuildings();
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                _digMode = false;
                _buildMode = false;
                _collapseMode = false;
                _flareMode = false;
                _selectedBuildIndex = -1;
                _pipeMode = false;
                _controller.HideBuildPreview();
                _controller.HidePipePreview();
                StopDigBrush();
                CancelSelectionDrag();
                _controller.ClearSelection();
            }

            if (_digMode)
            {
                HandleDigBrush(mouse);
            }
            else if (_buildMode)
            {
                HandleBuildMode(mouse);
            }
            else if (_pipeMode)
            {
                HandlePipeMode(mouse);
            }
            else if (_collapseMode)
            {
                HandleCollapseMode(mouse);
            }
            else if (_flareMode)
            {
                HandleFlareMode(mouse);
            }
            else
            {
                HandleSelectionDrag(mouse, keyboard);

                if (_digPressActive)
                {
                    StopDigBrush();
                }
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                HandleRightClick(mouse, keyboard);
            }
        }

        private void HandleDevConsoleInput(Keyboard keyboard, Mouse mouse)
        {
            SimulationDevConsole console = _controller.DevConsole;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                console.Close();
                _backspaceRepeatTimer = 0f;
                return;
            }

            if (keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                console.Submit();
                _backspaceRepeatTimer = 0f;
                return;
            }

            if (keyboard.upArrowKey.wasPressedThisFrame)
            {
                console.HistoryPrevious();
            }

            if (keyboard.downArrowKey.wasPressedThisFrame)
            {
                console.HistoryNext();
            }

            if (keyboard.pageUpKey.wasPressedThisFrame)
            {
                console.Scroll(SimulationDevConsole.VisibleLineCount - 1);
            }

            if (keyboard.pageDownKey.wasPressedThisFrame)
            {
                console.Scroll(-(SimulationDevConsole.VisibleLineCount - 1));
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (scroll > 0.01f)
            {
                console.Scroll(3);
            }
            else if (scroll < -0.01f)
            {
                console.Scroll(-3);
            }

            if (keyboard.backspaceKey.wasPressedThisFrame)
            {
                console.Backspace();
                _backspaceRepeatTimer = 0.35f;
            }
            else if (keyboard.backspaceKey.isPressed)
            {
                _backspaceRepeatTimer -= Time.unscaledDeltaTime;
                if (_backspaceRepeatTimer <= 0f)
                {
                    console.Backspace();
                    _backspaceRepeatTimer = 0.04f;
                }
            }
            else
            {
                _backspaceRepeatTimer = 0f;
            }

            bool shift = keyboard.leftShiftKey.isPressed
                || keyboard.rightShiftKey.isPressed;
            for (int i = 0; i < ConsoleTextKeys.Length; i++)
            {
                Key key = ConsoleTextKeys[i];
                if (!keyboard[key].wasPressedThisFrame)
                {
                    continue;
                }

                char character = ToConsoleChar(key, shift);
                if (character != '\0')
                {
                    console.InsertChar(character);
                }
            }
        }

        private static char ToConsoleChar(Key key, bool shift)
        {
            if (key >= Key.A && key <= Key.Z)
            {
                char letter = (char)('a' + (key - Key.A));
                return shift ? char.ToUpperInvariant(letter) : letter;
            }

            if (key >= Key.Digit1 && key <= Key.Digit9)
            {
                int index = key - Key.Digit1;
                const string shiftedDigits = "!@#$%^&*(";
                return shift
                    ? shiftedDigits[index]
                    : (char)('1' + index);
            }

            if (key >= Key.Numpad0 && key <= Key.Numpad9)
            {
                return (char)('0' + (key - Key.Numpad0));
            }

            switch (key)
            {
                case Key.Digit0:
                    return shift ? ')' : '0';
                case Key.Space:
                    return ' ';
                case Key.Minus:
                    return shift ? '_' : '-';
                case Key.Equals:
                    return shift ? '+' : '=';
                case Key.LeftBracket:
                    return shift ? '{' : '[';
                case Key.RightBracket:
                    return shift ? '}' : ']';
                case Key.Backslash:
                    return shift ? '|' : '\\';
                case Key.Semicolon:
                    return shift ? ':' : ';';
                case Key.Quote:
                    return shift ? '"' : '\'';
                case Key.Comma:
                    return shift ? '<' : ',';
                case Key.Period:
                    return shift ? '>' : '.';
                case Key.Slash:
                    return shift ? '?' : '/';
                case Key.NumpadDivide:
                    return '/';
                case Key.NumpadMultiply:
                    return '*';
                case Key.NumpadMinus:
                    return '-';
                case Key.NumpadPlus:
                    return '+';
                case Key.NumpadPeriod:
                    return '.';
                default:
                    return '\0';
            }
        }

        private bool HandleControlGroupInput(Keyboard keyboard, int groupIndex)
        {
            if (keyboard.ctrlKey.isPressed)
            {
                _controller.AssignSelectedUnitsToControlGroup(groupIndex);
                return true;
            }

            return _controller.SelectControlGroup(groupIndex);
        }

        private void EnterBuildMode()
        {
            _buildMode = true;
            _digMode = false;
            _collapseMode = false;
            _flareMode = false;
            _selectedBuildIndex = -1;
            StopDigBrush();
            CancelSelectionDrag();
            _controller.HideBuildPreview();

            string options = "";
            for (int i = 0; i < _controller.BuildableCount; i++)
            {
                if (i > 0)
                {
                    options += ", ";
                }

                options += (i + 1) + " - " + _controller.GetBuildableName(i);
            }

            SimulationDebug.Log($"Build mode ON: {options}; choose a type, then LMB places it");
        }

        private void ExitBuildMode(string message)
        {
            _buildMode = false;
            _selectedBuildIndex = -1;
            _controller.HideBuildPreview();
            SimulationDebug.Log(message);
        }

        private void SelectBuildType(int index)
        {
            if (index < 0 || index >= _controller.BuildableCount)
            {
                SimulationDebug.Warn($"BUILD: no building type at slot {index + 1}");
                return;
            }

            if (!_controller.IsBuildableUnlocked(index))
            {
                SimulationDebug.Warn(
                    $"BUILD: {_controller.GetBuildableName(index)} is locked by research");
                return;
            }

            _selectedBuildIndex = index;
            SimulationDebug.Log(
                $"Build type selected: {_controller.GetBuildableName(index)}; move cursor and press LMB");
        }

        private void HandleBuildMode(Mouse mouse)
        {
            if (_pointerOverUi)
            {
                _controller.HideBuildPreview();
                return;
            }

            if (_selectedBuildIndex < 0)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    SimulationDebug.Warn("BUILD: choose a building type first (1)");
                }

                return;
            }

            bool hasPoint = TryGetGroundPoint(mouse, out Vector3 point);
            BuildingType type = _controller.GetBuildableType(_selectedBuildIndex);
            if (hasPoint)
            {
                _controller.ShowBuildPreview(type, point);
            }
            else
            {
                _controller.HideBuildPreview();
            }

            if (!mouse.leftButton.wasPressedThisFrame)
            {
                return;
            }

            if (!hasPoint)
            {
                SimulationDebug.Warn("BUILD ignored: no terrain under cursor");
                return;
            }

            if (_controller.TryPlaceBuilding(type, point))
            {
                ExitBuildMode("Build placed: build mode OFF");
            }
        }

        private void HandleCollapseMode(Mouse mouse)
        {
            if (_pointerOverUi || !mouse.leftButton.wasPressedThisFrame)
            {
                return;
            }

            if (TryGetGroundPoint(mouse, out Vector3 point))
            {
                _controller.TryCollapseAt(point);
            }
        }

        private void HandleFlareMode(Mouse mouse)
        {
            if (_pointerOverUi || !mouse.leftButton.wasPressedThisFrame)
            {
                return;
            }

            if (TryGetGroundPoint(mouse, out Vector3 point))
            {
                _controller.TryLaunchSignalFlare(point);
            }
        }

        private void HandlePipeMode(Mouse mouse)
        {
            if (_pointerOverUi)
            {
                _controller.HidePipePreview();
                return;
            }

            if (!TryGetGroundPoint(mouse, out Vector3 point)
                || !_controller.TryGetCell(point, out int cellX, out int cellY))
            {
                _controller.HidePipePreview();
                return;
            }

            if (cellX != _pipeHoverCellX || cellY != _pipeHoverCellY)
            {
                _pipeHoverCellX = cellX;
                _pipeHoverCellY = cellY;
                _controller.ShowPipePreview(point);
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (_controller.TryPlacePipe(point))
                {
                    _pipeLastCellX = cellX;
                    _pipeLastCellY = cellY;
                    _pipeHoverCellX = -1;
                    _pipeHoverCellY = -1;
                }
            }
            else if (mouse.leftButton.isPressed)
            {
                if (cellX != _pipeLastCellX || cellY != _pipeLastCellY)
                {
                    if (_controller.TryPlacePipe(point))
                    {
                        _pipeLastCellX = cellX;
                        _pipeLastCellY = cellY;
                        _pipeHoverCellX = -1;
                        _pipeHoverCellY = -1;
                    }
                }
            }

            if (mouse.rightButton.wasPressedThisFrame
                && _controller.TryRemovePipe(point))
            {
                _pipeLastCellX = -1;
                _pipeLastCellY = -1;
                _pipeHoverCellX = -1;
                _pipeHoverCellY = -1;
            }
        }

        private void HandleSelectionDrag(Mouse mouse, Keyboard keyboard)
        {
            if (!_draggingSelection && _pointerOverUi)
            {
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                _draggingSelection = true;
                _selectionStartScreen = mouse.position.ReadValue();
                _selectionEndScreen = _selectionStartScreen;
                _controller.ShowSelectionDrag(_selectionStartScreen, _selectionEndScreen);
            }
            else if (_draggingSelection && mouse.leftButton.isPressed)
            {
                _selectionEndScreen = mouse.position.ReadValue();
                _controller.ShowSelectionDrag(_selectionStartScreen, _selectionEndScreen);
            }

            if (_draggingSelection && mouse.leftButton.wasReleasedThisFrame)
            {
                _selectionEndScreen = mouse.position.ReadValue();
                bool isClick = (_selectionEndScreen - _selectionStartScreen).sqrMagnitude
                    < ClickThresholdSqr;
                _draggingSelection = false;
                _controller.HideSelectionDrag();

                bool additive = IsShiftHeld(keyboard);
                if (isClick)
                {
                    HandleLeftClick(mouse, additive);
                }
                else
                {
                    if (additive)
                    {
                        _controller.ToggleEntitiesInRect(
                            _selectionStartScreen,
                            _selectionEndScreen);
                    }
                    else
                    {
                        _controller.SelectEntitiesInRect(
                            _selectionStartScreen,
                            _selectionEndScreen);
                    }

                    SimulationDebug.Log("Selection box finished");
                }
            }
        }

        private void CancelSelectionDrag()
        {
            if (!_draggingSelection)
            {
                return;
            }

            _draggingSelection = false;
            _controller.HideSelectionDrag();
            SimulationDebug.Log("Selection box cancelled");
        }

        private void HandleDigBrush(Mouse mouse)
        {
            if (!_digPressActive && _pointerOverUi)
            {
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                BeginDigPress(mouse);
            }
            else if (_digPressActive && mouse.leftButton.isPressed)
            {
                UpdateDigPress(mouse);
            }

            if (_digPressActive && mouse.leftButton.wasReleasedThisFrame)
            {
                EndDigPress();
            }
        }

        private void BeginDigPress(Mouse mouse)
        {
            if (!TryGetGroundPoint(mouse, out Vector3 point)
                || !_controller.TryGetCell(point, out int cellX, out int cellY))
            {
                return;
            }

            _digPressActive = true;
            _digBrushStarted = false;
            _digPressScreen = mouse.position.ReadValue();
            _digPressWorldPoint = point;
            _digPressCellX = cellX;
            _digPressCellY = cellY;
            _digPressWasDesignated = _controller.IsDigDesignated(cellX, cellY);
            _digBrushCancelling = false;
            _digBrushCellX = -1;
            _digBrushCellY = -1;
        }

        private void UpdateDigPress(Mouse mouse)
        {
            if (!_digPressActive)
            {
                return;
            }

            if (!_digBrushStarted
                && (mouse.position.ReadValue() - _digPressScreen).sqrMagnitude
                    >= ClickThresholdSqr)
            {
                _digBrushStarted = true;
                _digBrushCancelling = _digPressWasDesignated;
                if (_digBrushCancelling)
                {
                    _controller.CancelDigCell(_digPressWorldPoint);
                }
                else if (_controller.CanDesignateDigCell(_digPressCellX, _digPressCellY))
                {
                    _controller.DesignateDigCell(_digPressWorldPoint);
                }

                _digBrushCellX = _digPressCellX;
                _digBrushCellY = _digPressCellY;
            }

            if (_digBrushStarted)
            {
                PaintDigCell(mouse);
            }
        }

        private void EndDigPress()
        {
            if (!_digPressActive)
            {
                return;
            }

            _digPressActive = false;

            if (_digBrushStarted)
            {
                SimulationDebug.Log("Dig brush finished");
            }
            else if (_digPressWasDesignated)
            {
                _controller.CancelDigCell(_digPressWorldPoint);
            }
            else
            {
                _controller.DesignateDigCell(_digPressWorldPoint);
            }

            _digBrushStarted = false;
            _digPressCellX = -1;
            _digPressCellY = -1;
            _digBrushCellX = -1;
            _digBrushCellY = -1;
        }

        private void PaintDigCell(Mouse mouse)
        {
            if (!TryGetGroundPoint(mouse, out Vector3 point)
                || !_controller.TryGetCell(point, out int cellX, out int cellY))
            {
                return;
            }

            if (cellX == _digBrushCellX && cellY == _digBrushCellY)
            {
                return;
            }

            _digBrushCellX = cellX;
            _digBrushCellY = cellY;

            if (_digBrushCancelling)
            {
                if (_controller.IsDigDesignated(cellX, cellY))
                {
                    _controller.CancelDigCell(point);
                }

                return;
            }

            if (!_controller.CanDesignateDigCell(cellX, cellY)
                || _controller.IsDigDesignated(cellX, cellY))
            {
                return;
            }

            _controller.DesignateDigCell(point);
        }

        private void StopDigBrush()
        {
            if (!_digPressActive)
            {
                return;
            }

            _digPressActive = false;
            _digBrushStarted = false;
            _digBrushCancelling = false;
            _digPressCellX = -1;
            _digPressCellY = -1;
            _digBrushCellX = -1;
            _digBrushCellY = -1;
            _controller.HideDigDrag();
            SimulationDebug.Log("Dig brush cancelled");
        }

        private void HandleLeftClick(Mouse mouse, bool additive)
        {
            EntityView nearest = FindEntityUnderCursor(mouse);
            if (nearest != null)
            {
                if (additive)
                {
                    _controller.ToggleEntityInSelection(nearest);
                }
                else
                {
                    _controller.SelectEntity(nearest);
                }

                return;
            }

            if (additive)
            {
                return;
            }

            if (TryGetGroundPoint(mouse, out Vector3 point))
            {
                _controller.SelectCell(point);
            }
            else
            {
                _controller.ClearSelection();
            }
        }

        private void HandleRightClick(Mouse mouse, Keyboard keyboard)
        {
            if (_pointerOverUi || _pipeMode)
            {
                return;
            }

            if (_collapseMode)
            {
                ExitCollapseMode();
                SimulationDebug.Log("Collapse mode cancelled");
                return;
            }

            if (_flareMode)
            {
                ExitFlareMode();
                SimulationDebug.Log("Flare mode cancelled");
                return;
            }

            bool queued = IsShiftHeld(keyboard);

            if (_buildMode)
            {
                ExitBuildMode("Build mode cancelled");
                return;
            }

            EntityView target = FindEntityUnderCursor(mouse);
            if (target is UnitView targetUnit
                && _controller.IssueAttack(targetUnit.UnitId, queued))
            {
                return;
            }

            if (target is BuildingView targetBuilding)
            {
                if (targetBuilding.OwnerPlayer != _controller.ActiveOwnerPlayer)
                {
                    if (_controller.IssueAttack(targetBuilding.BuildingId, queued))
                    {
                        return;
                    }
                }
                else if (_controller.TryAssignBuildingToSelectedWorkers(
                             targetBuilding.BuildingId))
                {
                    return;
                }
            }

            if (TryGetGroundPoint(mouse, out Vector3 point))
            {
                if (_controller.TrySetRallyPoint(point))
                {
                    return;
                }

                if (_controller.TryAssignBuildingAtPoint(point))
                {
                    return;
                }

                if (_controller.TryIssueAttackOnBuilding(point, queued))
                {
                    return;
                }

                if (_controller.TryAssignSelectedToTask(point))
                {
                    return;
                }

                _controller.IssueMove(point, queued);
            }
            else
            {
                SimulationDebug.Warn("MOVE ignored: no terrain under cursor");
            }
        }

        private EntityView FindEntityUnderCursor(Mouse mouse)
        {
            Ray ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
            RaycastHit[] hits = Physics.RaycastAll(ray, 5000f);
            EntityView nearest = null;
            float nearestDistance = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                EntityView view = hits[i].collider.GetComponentInParent<EntityView>();
                if (view != null && hits[i].distance < nearestDistance)
                {
                    nearest = view;
                    nearestDistance = hits[i].distance;
                }
            }

            return nearest;
        }

        private bool TryGetGroundPoint(Mouse mouse, out Vector3 point)
        {
            Ray ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
            RaycastHit[] hits = Physics.RaycastAll(ray, 5000f);

            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider is MeshCollider)
                {
                    point = hits[i].point;
                    return true;
                }
            }

            point = default;
            return false;
        }

        private static bool IsShiftHeld(Keyboard keyboard)
        {
            return keyboard.leftShiftKey.isPressed
                || keyboard.rightShiftKey.isPressed;
        }

        private void UpdateCamera(Keyboard keyboard, Mouse mouse)
        {
            UpdateCameraRotation(keyboard);
            UpdateMiddleMousePan(mouse);

            Vector2 input = Vector2.zero;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            {
                input.y += 1f;
            }

            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            {
                input.y -= 1f;
            }

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            {
                input.x += 1f;
            }

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            {
                input.x -= 1f;
            }

            Vector2 mousePosition = mouse.position.ReadValue();
            float edge = Mathf.Max(1f, _edgeScrollPixels);
            if (mousePosition.x >= 0f
                && mousePosition.x <= Screen.width
                && mousePosition.y >= 0f
                && mousePosition.y <= Screen.height)
            {
                if (mousePosition.x <= edge)
                {
                    input.x -= 1f;
                }
                else if (mousePosition.x >= Screen.width - edge)
                {
                    input.x += 1f;
                }

                if (mousePosition.y <= edge)
                {
                    input.y -= 1f;
                }
                else if (mousePosition.y >= Screen.height - edge)
                {
                    input.y += 1f;
                }
            }

            if (input.sqrMagnitude > 1f)
            {
                input.Normalize();
            }

            Vector3 forward = GroundForward();
            Vector3 right = GroundRight();
            Vector3 offset = (forward * input.y + right * input.x)
                * (_panSpeed * Time.deltaTime);
            Vector3 position = ClampCameraPosition(
                _camera.transform.position + offset);
            _camera.transform.position = position;

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                if (_pointerOverUi)
                {
                    SimulationHud.TryHandleUiScroll(
                        mouse.position.ReadValue(),
                        scroll);
                    return;
                }

                _camera.orthographicSize = Mathf.Clamp(
                    _camera.orthographicSize - Mathf.Sign(scroll) * _zoomStep,
                    _minZoom,
                    _maxZoom);
            }
        }

        private void UpdateCameraRotation(Keyboard keyboard)
        {
            float direction = 0f;
            if (keyboard.qKey.isPressed)
            {
                direction -= 1f;
            }

            if (keyboard.eKey.isPressed)
            {
                direction += 1f;
            }

            if (Mathf.Abs(direction) < 0.01f)
            {
                return;
            }

            Vector3 forward = _camera.transform.forward;
            if (forward.y >= -0.0001f)
            {
                return;
            }

            float groundDistance = _camera.transform.position.y / -forward.y;
            Vector3 focus = _camera.transform.position + forward * groundDistance;
            Vector3 offset = _camera.transform.position - focus;
            offset = Quaternion.AngleAxis(
                direction * _rotationSpeed * Time.deltaTime,
                Vector3.up) * offset;
            _camera.transform.position = focus + offset;
            _camera.transform.LookAt(focus);
        }

        private void UpdateMiddleMousePan(Mouse mouse)
        {
            if (mouse.middleButton.wasPressedThisFrame)
            {
                _draggingMap = TryGetGroundPlanePoint(
                    mouse.position.ReadValue(),
                    out _dragGroundPoint);
            }

            if (!mouse.middleButton.isPressed)
            {
                _draggingMap = false;
                return;
            }

            if (!_draggingMap)
            {
                return;
            }

            if (!TryGetGroundPlanePoint(
                    mouse.position.ReadValue(),
                    out Vector3 currentGroundPoint))
            {
                return;
            }

            Vector3 delta = _dragGroundPoint - currentGroundPoint;
            delta.y = 0f;
            if (delta.sqrMagnitude <= 0.000001f)
            {
                return;
            }

            Vector3 position = ClampCameraPosition(
                _camera.transform.position + delta);
            _camera.transform.position = position;
        }

        private Vector3 GroundForward()
        {
            Vector3 forward = _camera.transform.forward;
            forward.y = 0f;
            forward.Normalize();
            return forward;
        }

        private Vector3 GroundRight()
        {
            Vector3 right = _camera.transform.right;
            right.y = 0f;
            right.Normalize();
            return right;
        }

        private Vector3 ClampCameraPosition(Vector3 position)
        {
            Vector3 cameraForward = _camera.transform.forward;
            if (cameraForward.y >= -0.0001f)
            {
                return position;
            }

            float groundDistance = position.y / -cameraForward.y;
            Vector3 focus = position + cameraForward * groundDistance;
            float limit = _controller.MapSize;
            focus.x = Mathf.Clamp(focus.x, -limit, limit);
            focus.z = Mathf.Clamp(focus.z, -limit, limit);
            return focus - cameraForward * groundDistance;
        }

        private bool TryGetGroundPlanePoint(Vector2 screenPoint, out Vector3 point)
        {
            Ray ray = _camera.ScreenPointToRay(screenPoint);
            if (ray.direction.y >= -0.0001f)
            {
                point = default;
                return false;
            }

            float distance = -ray.origin.y / ray.direction.y;
            if (distance < 0f)
            {
                point = default;
                return false;
            }

            point = ray.origin + ray.direction * distance;
            return true;
        }
    }
}
