using PvpRts.Core.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Ввод игрового полигона: камера, выбор юнита, Move, область копания и отмена.
    /// Прямые Keyboard/Mouse допустимы только в этом слое.
    /// </summary>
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

        private bool _digMode;
        private bool _cancelMode;
        private bool _buildMode;
        private int _selectedBuildIndex = -1;
        private bool _brushingDig;
        private int _digBrushCellX = -1;
        private int _digBrushCellY = -1;
        private bool _brushingCancel;
        private int _cancelBrushCellX = -1;
        private int _cancelBrushCellY = -1;
        private bool _draggingSelection;
        private Vector2 _selectionStartScreen;
        private Vector2 _selectionEndScreen;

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

            UpdateCamera(keyboard, mouse);

            if (keyboard.xKey.wasPressedThisFrame)
            {
                _digMode = !_digMode;
                if (_digMode)
                {
                    _cancelMode = false;
                    _buildMode = false;
                    _selectedBuildIndex = -1;
                    _controller.HideBuildPreview();
                    StopCancelBrush();
                    CancelSelectionDrag();
                }
                else
                {
                    StopDigBrush();
                }

                SimulationDebug.Log(_digMode ? "Dig mode ON" : "Dig mode OFF");
            }

            if (keyboard.cKey.wasPressedThisFrame)
            {
                _cancelMode = !_cancelMode;
                if (_cancelMode)
                {
                    _digMode = false;
                    _buildMode = false;
                    _selectedBuildIndex = -1;
                    _controller.HideBuildPreview();
                    StopDigBrush();
                    CancelSelectionDrag();
                }
                else
                {
                    StopCancelBrush();
                }

                SimulationDebug.Log(_cancelMode ? "Cancel mode ON" : "Cancel mode OFF");
            }

            if (keyboard.bKey.wasPressedThisFrame)
            {
                if (_buildMode)
                {
                    ExitBuildMode("Build mode OFF");
                }
                else
                {
                    EnterBuildMode();
                }
            }

            if (keyboard.digit1Key.wasPressedThisFrame)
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

            if (keyboard.digit2Key.wasPressedThisFrame)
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

            if (keyboard.backspaceKey.wasPressedThisFrame)
            {
                _digMode = false;
                _cancelMode = false;
                _buildMode = false;
                _selectedBuildIndex = -1;
                _controller.HideBuildPreview();
                StopDigBrush();
                StopCancelBrush();
                CancelSelectionDrag();
                _controller.CancelAllDig();
            }

            if (keyboard.hKey.wasPressedThisFrame)
            {
                _controller.IssueStop();
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                _digMode = false;
                _cancelMode = false;
                _buildMode = false;
                _selectedBuildIndex = -1;
                _controller.HideBuildPreview();
                StopDigBrush();
                StopCancelBrush();
                CancelSelectionDrag();
                _controller.ClearSelection();
            }

            if (_digMode)
            {
                HandleDigBrush(mouse);
            }
            else if (_cancelMode)
            {
                HandleCancelBrush(mouse);
            }
            else if (_buildMode)
            {
                HandleBuildMode(mouse);
            }
            else
            {
                HandleSelectionDrag(mouse);

                if (_brushingDig)
                {
                    StopDigBrush();
                }

                if (_brushingCancel)
                {
                    StopCancelBrush();
                }
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                HandleRightClick(mouse);
            }
        }

        private void EnterBuildMode()
        {
            _buildMode = true;
            _digMode = false;
            _cancelMode = false;
            _selectedBuildIndex = -1;
            StopDigBrush();
            StopCancelBrush();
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

            _selectedBuildIndex = index;
            SimulationDebug.Log(
                $"Build type selected: {_controller.GetBuildableName(index)}; move cursor and press LMB");
        }

        private void HandleBuildMode(Mouse mouse)
        {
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

        private void HandleSelectionDrag(Mouse mouse)
        {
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

                if (isClick)
                {
                    HandleLeftClick(mouse);
                }
                else
                {
                    _controller.SelectEntitiesInRect(
                        _selectionStartScreen,
                        _selectionEndScreen);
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
            if (mouse.leftButton.wasPressedThisFrame)
            {
                _brushingDig = true;
                _digBrushCellX = -1;
                _digBrushCellY = -1;
                PaintDigCell(mouse);
            }
            else if (_brushingDig && mouse.leftButton.isPressed)
            {
                PaintDigCell(mouse);
            }

            if (_brushingDig && mouse.leftButton.wasReleasedThisFrame)
            {
                _brushingDig = false;
                _digBrushCellX = -1;
                _digBrushCellY = -1;
                SimulationDebug.Log("Dig brush finished");
            }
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

            if (_controller.Grid == null
                || !_controller.Grid.IsDiggable(cellX, cellY)
                || _controller.IsDigDesignated(cellX, cellY))
            {
                return;
            }

            _controller.DesignateDigCell(point);
        }

        private void StopDigBrush()
        {
            if (!_brushingDig)
            {
                return;
            }

            _brushingDig = false;
            _digBrushCellX = -1;
            _digBrushCellY = -1;
            _controller.HideDigDrag();
            SimulationDebug.Log("Dig brush cancelled");
        }

        private void HandleCancelBrush(Mouse mouse)
        {
            if (mouse.leftButton.wasPressedThisFrame)
            {
                _brushingCancel = true;
                _cancelBrushCellX = -1;
                _cancelBrushCellY = -1;
                PaintCancelCell(mouse);
            }
            else if (_brushingCancel && mouse.leftButton.isPressed)
            {
                PaintCancelCell(mouse);
            }

            if (_brushingCancel && mouse.leftButton.wasReleasedThisFrame)
            {
                _brushingCancel = false;
                _cancelBrushCellX = -1;
                _cancelBrushCellY = -1;
                SimulationDebug.Log("Cancel brush finished");
            }
        }

        private void PaintCancelCell(Mouse mouse)
        {
            if (!TryGetGroundPoint(mouse, out Vector3 point)
                || !_controller.TryGetCell(point, out int cellX, out int cellY))
            {
                return;
            }

            if (cellX == _cancelBrushCellX && cellY == _cancelBrushCellY)
            {
                return;
            }

            _cancelBrushCellX = cellX;
            _cancelBrushCellY = cellY;

            if (!_controller.IsDigDesignated(cellX, cellY))
            {
                return;
            }

            _controller.CancelDigCell(point);
        }

        private void StopCancelBrush()
        {
            if (!_brushingCancel)
            {
                return;
            }

            _brushingCancel = false;
            _cancelBrushCellX = -1;
            _cancelBrushCellY = -1;
            _controller.HideCancelDrag();
            SimulationDebug.Log("Cancel brush cancelled");
        }

        private void HandleLeftClick(Mouse mouse)
        {
            EntityView nearest = FindEntityUnderCursor(mouse);
            if (nearest != null)
            {
                _controller.SelectEntity(nearest);
            }
            else
            {
                _controller.ClearSelection();
            }
        }

        private void HandleRightClick(Mouse mouse)
        {
            if (_buildMode)
            {
                ExitBuildMode("Build mode cancelled");
                return;
            }

            EntityView target = FindEntityUnderCursor(mouse);
            if (target is UnitView targetUnit
                && _controller.IssueAttack(targetUnit.UnitId))
            {
                return;
            }

            if (target is BuildingView targetBuilding)
            {
                if (targetBuilding.OwnerPlayer != _controller.ActiveOwnerPlayer)
                {
                    if (_controller.IssueAttack(targetBuilding.BuildingId))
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
                if (_controller.TryAssignBuildingAtPoint(point))
                {
                    return;
                }

                if (_controller.TryIssueAttackOnBuilding(point))
                {
                    return;
                }

                if (_controller.TryAssignSelectedToTask(point))
                {
                    return;
                }

                _controller.IssueMove(point);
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

        private void UpdateCamera(Keyboard keyboard, Mouse mouse)
        {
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

            Vector3 forward = _camera.transform.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = _camera.transform.right;
            right.y = 0f;
            right.Normalize();

            Vector3 offset = (forward * input.y + right * input.x)
                * (_panSpeed * Time.deltaTime);
            Vector3 position = _camera.transform.position + offset;

            Vector3 cameraForward = _camera.transform.forward;
            if (cameraForward.y < -0.0001f)
            {
                float groundDistance = position.y / -cameraForward.y;
                Vector3 focus = position + cameraForward * groundDistance;
                float limit = _controller.MapSize;
                focus.x = Mathf.Clamp(focus.x, -limit, limit);
                focus.z = Mathf.Clamp(focus.z, -limit, limit);
                position = focus - cameraForward * groundDistance;
            }

            _camera.transform.position = position;

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _camera.orthographicSize = Mathf.Clamp(
                    _camera.orthographicSize - Mathf.Sign(scroll) * _zoomStep,
                    _minZoom,
                    _maxZoom);
            }
        }
    }
}
