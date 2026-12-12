using UnityEngine;
using UnityEngine.InputSystem;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Единый ввод песочницы: камера, выбор рабочего, движение и копание.
    /// Прямые Keyboard/Mouse допустимы только здесь — это слой InputRouter.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SandboxInputRouter : MonoBehaviour
    {
        [SerializeField] private TerrainSandboxController _controller;
        [SerializeField] private Camera _camera;
        [SerializeField] private float _panSpeed = 60f;
        [SerializeField] private float _zoomStep = 25f;
        [SerializeField] private float _minZoom = 60f;
        [SerializeField] private float _maxZoom = 420f;
        private bool _digMode;
        private bool _cancelMode;
        private bool _draggingDig;
        private int _dragStartX;
        private int _dragStartY;
        private int _dragEndX;
        private int _dragEndY;
        private bool _draggingCancel;
        private int _cancelStartX;
        private int _cancelStartY;
        private int _cancelEndX;
        private int _cancelEndY;

        public void Configure(TerrainSandboxController controller, Camera targetCamera)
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
                _controller = FindAnyObjectByType<TerrainSandboxController>();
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

                SandboxDebug.Log(_digMode ? "Dig mode ON" : "Dig mode OFF");

                if (!_digMode)
                {
                    CancelDigDrag();
                }
            }

            if (keyboard.cKey.wasPressedThisFrame)
            {
                _cancelMode = !_cancelMode;
                if (_cancelMode)
                {
                    _digMode = false;
                    CancelDigDrag();
                }

                SandboxDebug.Log(_cancelMode ? "Cancel mode ON" : "Cancel mode OFF");

                if (!_cancelMode)
                {
                    CancelCancelDrag();
                }
            }

            if (keyboard.backspaceKey.wasPressedThisFrame)
            {
                _digMode = false;
                _cancelMode = false;
                CancelDigDrag();
                CancelCancelDrag();
                _controller.CancelAllDig();
                SandboxDebug.Log("Cancel all dig designations");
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

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                _digMode = false;
                _cancelMode = false;
                CancelDigDrag();
                CancelCancelDrag();
                _controller.ClearSelection();
            }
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

            // Ограничиваем точку, на которую смотрит камера, а не её позицию:
            // камера стоит позади и выше фокуса, поэтому clamp позиции обрезал половину карты.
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
            if (!TryRaycast(mouse, out RaycastHit hit)
                || hit.collider.GetComponentInParent<WorkerView>() != null
                || !_controller.TryGetCell(hit.point, out int cellX, out int cellY))
            {
                SandboxDebug.Log("Dig drag: no valid terrain cell under cursor");
                return;
            }

            _draggingDig = true;
            _dragStartX = cellX;
            _dragStartY = cellY;
            _dragEndX = cellX;
            _dragEndY = cellY;
            _controller.ShowDigDrag(_dragStartX, _dragStartY, _dragEndX, _dragEndY);
            SandboxDebug.Log($"Dig drag start: ({cellX}, {cellY})");
        }

        private void UpdateDigDrag(Mouse mouse)
        {
            if (!TryRaycast(mouse, out RaycastHit hit)
                || !_controller.TryGetCell(hit.point, out int cellX, out int cellY))
            {
                return;
            }

            _dragEndX = cellX;
            _dragEndY = cellY;
            _controller.ShowDigDrag(_dragStartX, _dragStartY, _dragEndX, _dragEndY);
        }

        private void EndDigDrag()
        {
            if (!_draggingDig)
            {
                return;
            }

            _draggingDig = false;
            _controller.DesignateDigArea(
                _dragStartX,
                _dragStartY,
                _dragEndX,
                _dragEndY);
            _controller.HideDigDrag();
            SandboxDebug.Log(
                $"Dig drag finished: ({_dragStartX}, {_dragStartY}) -> ({_dragEndX}, {_dragEndY})");
        }

        private void CancelDigDrag()
        {
            if (!_draggingDig)
            {
                return;
            }

            _draggingDig = false;
            _controller.HideDigDrag();
            SandboxDebug.Log("Dig drag cancelled");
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
            if (!TryRaycast(mouse, out RaycastHit hit)
                || hit.collider.GetComponentInParent<WorkerView>() != null
                || !_controller.TryGetCell(hit.point, out int cellX, out int cellY))
            {
                SandboxDebug.Log("Cancel drag: no valid terrain cell under cursor");
                return;
            }

            _draggingCancel = true;
            _cancelStartX = cellX;
            _cancelStartY = cellY;
            _cancelEndX = cellX;
            _cancelEndY = cellY;
            _controller.ShowCancelDrag(_cancelStartX, _cancelStartY, _cancelEndX, _cancelEndY);
            SandboxDebug.Log($"Cancel drag start: ({cellX}, {cellY})");
        }

        private void UpdateCancelDrag(Mouse mouse)
        {
            if (!TryRaycast(mouse, out RaycastHit hit)
                || !_controller.TryGetCell(hit.point, out int cellX, out int cellY))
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
            SandboxDebug.Log(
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
            SandboxDebug.Log("Cancel drag cancelled");
        }

        private void HandleLeftClick(Mouse mouse)
        {
            if (!TryRaycast(mouse, out RaycastHit hit))
            {
                SandboxDebug.Log("Click: nothing under cursor");
                _controller.ClearSelection();
                return;
            }

            WorkerView worker = hit.collider.GetComponentInParent<WorkerView>();
            if (worker != null)
            {
                SandboxDebug.Log($"Click: worker {worker.Worker.Id}");
                _controller.SelectWorker(worker);
                return;
            }

            SandboxDebug.Log("Click: ground, selection cleared");
            _controller.ClearSelection();
        }

        private void HandleRightClick(Mouse mouse)
        {
            if (!TryRaycast(mouse, out RaycastHit hit))
            {
                SandboxDebug.Log("Right click: nothing under cursor");
                return;
            }

            if (hit.collider.GetComponentInParent<WorkerView>() != null)
            {
                SandboxDebug.Log("Right click: hit worker, ignored");
                return;
            }

            if (_controller.TryGetCell(hit.point, out int cellX, out int cellY))
            {
                SandboxDebug.Log($"Right click: MOVE target cell ({cellX}, {cellY})");
            }

            _controller.IssueMove(hit.point);
        }

        private bool TryRaycast(Mouse mouse, out RaycastHit hit)
        {
            Ray ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
            return Physics.Raycast(ray, out hit, 5000f);
        }
    }
}
