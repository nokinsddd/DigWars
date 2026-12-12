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
        [SerializeField] private SimulationSandboxController _controller;
        [SerializeField] private Camera _camera;
        [SerializeField] private float _panSpeed = 90f;
        [SerializeField] private float _zoomStep = 30f;
        [SerializeField] private float _minZoom = 15f;
        [SerializeField] private float _maxZoom = 1200f;

        private bool _digMode;
        private bool _cancelMode;
        private bool _draggingDig;
        private int _digStartX;
        private int _digStartY;
        private int _digEndX;
        private int _digEndY;
        private bool _draggingCancel;
        private int _cancelStartX;
        private int _cancelStartY;
        private int _cancelEndX;
        private int _cancelEndY;

        public void Configure(SimulationSandboxController controller, Camera targetCamera)
        {
            _controller = controller;
            _camera = targetCamera;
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
                    CancelCancelDrag();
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
                    CancelDigDrag();
                }
                else
                {
                    CancelCancelDrag();
                }

                SimulationDebug.Log(_cancelMode ? "Cancel mode ON" : "Cancel mode OFF");
            }

            if (keyboard.backspaceKey.wasPressedThisFrame)
            {
                _digMode = false;
                _cancelMode = false;
                CancelDigDrag();
                CancelCancelDrag();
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
                CancelDigDrag();
                CancelCancelDrag();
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
            else
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    HandleLeftClick(mouse);
                }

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
                EndDigDrag();
            }
        }

        private void BeginDigDrag(Mouse mouse)
        {
            if (!TryGetCell(mouse, out int cellX, out int cellY))
            {
                SimulationDebug.Warn("Dig drag: no terrain cell under cursor");
                return;
            }

            _draggingDig = true;
            _digStartX = cellX;
            _digStartY = cellY;
            _digEndX = cellX;
            _digEndY = cellY;
            _controller.ShowDigDrag(_digStartX, _digStartY, _digEndX, _digEndY);
            SimulationDebug.Log($"Dig drag start: ({cellX}, {cellY})");
        }

        private void UpdateDigDrag(Mouse mouse)
        {
            if (!TryGetCell(mouse, out int cellX, out int cellY))
            {
                return;
            }

            _digEndX = cellX;
            _digEndY = cellY;
            _controller.ShowDigDrag(_digStartX, _digStartY, _digEndX, _digEndY);
        }

        private void EndDigDrag()
        {
            if (!_draggingDig)
            {
                return;
            }

            _draggingDig = false;
            _controller.DesignateDigArea(_digStartX, _digStartY, _digEndX, _digEndY);
            _controller.HideDigDrag();
            SimulationDebug.Log(
                $"Dig drag finished: ({_digStartX}, {_digStartY}) -> ({_digEndX}, {_digEndY})");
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
            if (!TryGetCell(mouse, out int cellX, out int cellY))
            {
                SimulationDebug.Warn("Cancel drag: no terrain cell under cursor");
                return;
            }

            _draggingCancel = true;
            _cancelStartX = cellX;
            _cancelStartY = cellY;
            _cancelEndX = cellX;
            _cancelEndY = cellY;
            _controller.ShowCancelDrag(_cancelStartX, _cancelStartY, _cancelEndX, _cancelEndY);
            SimulationDebug.Log($"Cancel drag start: ({cellX}, {cellY})");
        }

        private void UpdateCancelDrag(Mouse mouse)
        {
            if (!TryGetCell(mouse, out int cellX, out int cellY))
            {
                return;
            }

            _cancelEndX = cellX;
            _cancelEndY = cellY;
            _controller.ShowCancelDrag(_cancelStartX, _cancelStartY, _cancelEndX, _cancelEndY);
        }

        private void EndCancelDrag()
        {
            if (!_draggingCancel)
            {
                return;
            }

            _draggingCancel = false;
            _controller.CancelDigArea(
                _cancelStartX,
                _cancelStartY,
                _cancelEndX,
                _cancelEndY);
            _controller.HideCancelDrag();
            SimulationDebug.Log(
                $"Cancel drag finished: ({_cancelStartX}, {_cancelStartY}) -> ({_cancelEndX}, {_cancelEndY})");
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

        private bool TryGetCell(Mouse mouse, out int cellX, out int cellY)
        {
            if (TryGetGroundPoint(mouse, out Vector3 point))
            {
                return _controller.TryGetCell(point, out cellX, out cellY);
            }

            cellX = -1;
            cellY = -1;
            return false;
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
