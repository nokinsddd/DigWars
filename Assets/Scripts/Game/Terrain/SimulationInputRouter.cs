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
        private bool _draggingDig;
        private Vector2 _digStartScreen;
        private Vector2 _digEndScreen;
        private Vector3 _digStartWorldPoint;
        private bool _draggingCancel;
        private Vector2 _cancelStartScreen;
        private Vector2 _cancelEndScreen;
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
                    CancelCancelDrag();
                    CancelSelectionDrag();
                }
                else
                {
                    CancelDigDrag();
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
                    CancelDigDrag();
                    CancelSelectionDrag();
                }
                else
                {
                    CancelCancelDrag();
                }

                SimulationDebug.Log(_cancelMode ? "Cancel mode ON" : "Cancel mode OFF");
            }

            if (keyboard.bKey.wasPressedThisFrame)
            {
                _buildMode = !_buildMode;
                if (_buildMode)
                {
                    _digMode = false;
                    _cancelMode = false;
                    CancelDigDrag();
                    CancelCancelDrag();
                    CancelSelectionDrag();
                }

                SimulationDebug.Log(
                    _buildMode
                        ? "Build mode ON: LMB places barracks"
                        : "Build mode OFF");
            }

            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                _controller.TryQueueWorker();
            }

            if (keyboard.backspaceKey.wasPressedThisFrame)
            {
                _digMode = false;
                _cancelMode = false;
                _buildMode = false;
                CancelDigDrag();
                CancelCancelDrag();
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
                CancelDigDrag();
                CancelCancelDrag();
                CancelSelectionDrag();
                _controller.ClearSelection();
            }

            if (_digMode)
            {
                HandleDigDrag(mouse);
            }
            else if (_cancelMode)
            {
                HandleCancelDrag(mouse);
            }
            else if (_buildMode)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    HandleBuildClick(mouse);
                }
            }
            else
            {
                HandleSelectionDrag(mouse);

                if (_draggingDig)
                {
                    CancelDigDrag();
                }

                if (_draggingCancel)
                {
                    CancelCancelDrag();
                }
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                HandleRightClick(mouse);
            }
        }

        private void HandleBuildClick(Mouse mouse)
        {
            if (!TryGetGroundPoint(mouse, out Vector3 point))
            {
                SimulationDebug.Warn("BUILD ignored: no terrain under cursor");
                return;
            }

            _controller.TryPlaceBarracks(point);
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
                    _controller.SelectUnitsInRect(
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

        private void HandleDigDrag(Mouse mouse)
        {
            if (mouse.leftButton.wasPressedThisFrame)
            {
                BeginDigDrag(mouse);
            }
            else if (_draggingDig && mouse.leftButton.isPressed)
            {
                UpdateDigDrag(mouse);
            }

            if (_draggingDig && mouse.leftButton.wasReleasedThisFrame)
            {
                _digEndScreen = mouse.position.ReadValue();
                EndDigDrag();
            }
        }

        private void BeginDigDrag(Mouse mouse)
        {
            if (!TryGetGroundPoint(mouse, out _digStartWorldPoint))
            {
                SimulationDebug.Warn("Dig drag: no terrain cell under cursor");
                return;
            }

            _draggingDig = true;
            _digStartScreen = mouse.position.ReadValue();
            _digEndScreen = _digStartScreen;
            _controller.ShowDigDrag(_digStartScreen, _digEndScreen);
            SimulationDebug.Log("Dig drag started");
        }

        private void UpdateDigDrag(Mouse mouse)
        {
            _digEndScreen = mouse.position.ReadValue();
            _controller.ShowDigDrag(_digStartScreen, _digEndScreen);
        }

        private void EndDigDrag()
        {
            if (!_draggingDig)
            {
                return;
            }

            bool isClick = (_digEndScreen - _digStartScreen).sqrMagnitude
                < ClickThresholdSqr;
            _draggingDig = false;
            _controller.HideDigDrag();

            if (isClick)
            {
                int added = _controller.DesignateDigCell(_digStartWorldPoint);
                SimulationDebug.Log($"Dig click finished: +{added} cell");
                return;
            }

            _controller.DesignateDigArea(_digStartScreen, _digEndScreen);
            SimulationDebug.Log("Dig drag finished");
        }

        private void CancelDigDrag()
        {
            if (!_draggingDig)
            {
                return;
            }

            _draggingDig = false;
            _controller.HideDigDrag();
            SimulationDebug.Log("Dig drag cancelled");
        }

        private void HandleCancelDrag(Mouse mouse)
        {
            if (mouse.leftButton.wasPressedThisFrame)
            {
                BeginCancelDrag(mouse);
            }
            else if (_draggingCancel && mouse.leftButton.isPressed)
            {
                UpdateCancelDrag(mouse);
            }

            if (_draggingCancel && mouse.leftButton.wasReleasedThisFrame)
            {
                EndCancelDrag();
            }
        }

        private void BeginCancelDrag(Mouse mouse)
        {
            if (!TryGetGroundPoint(mouse, out _))
            {
                SimulationDebug.Warn("Cancel drag: no terrain cell under cursor");
                return;
            }

            _draggingCancel = true;
            _cancelStartScreen = mouse.position.ReadValue();
            _cancelEndScreen = _cancelStartScreen;
            _controller.ShowCancelDrag(_cancelStartScreen, _cancelEndScreen);
            SimulationDebug.Log("Cancel drag started");
        }

        private void UpdateCancelDrag(Mouse mouse)
        {
            _cancelEndScreen = mouse.position.ReadValue();
            _controller.ShowCancelDrag(_cancelStartScreen, _cancelEndScreen);
        }

        private void EndCancelDrag()
        {
            if (!_draggingCancel)
            {
                return;
            }

            _draggingCancel = false;
            _controller.CancelDigArea(_cancelStartScreen, _cancelEndScreen);
            _controller.HideCancelDrag();
            SimulationDebug.Log("Cancel drag finished");
        }

        private void CancelCancelDrag()
        {
            if (!_draggingCancel)
            {
                return;
            }

            _draggingCancel = false;
            _controller.HideCancelDrag();
            SimulationDebug.Log("Cancel drag cancelled");
        }

        private void HandleLeftClick(Mouse mouse)
        {
            Ray ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
            RaycastHit[] hits = Physics.RaycastAll(ray, 5000f);
            UnitView nearest = null;
            float nearestDistance = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                UnitView view = hits[i].collider.GetComponentInParent<UnitView>();
                if (view != null && hits[i].distance < nearestDistance)
                {
                    nearest = view;
                    nearestDistance = hits[i].distance;
                }
            }

            if (nearest != null)
            {
                _controller.SelectUnit(nearest);
            }
            else
            {
                _controller.ClearSelection();
            }
        }

        private void HandleRightClick(Mouse mouse)
        {
            if (TryGetGroundPoint(mouse, out Vector3 point))
            {
                _controller.IssueMove(point);
            }
            else
            {
                SimulationDebug.Warn("MOVE ignored: no terrain under cursor");
            }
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
