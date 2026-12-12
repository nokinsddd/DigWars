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
                SandboxDebug.Log(_digMode ? "Dig mode ON" : "Dig mode OFF");
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                HandleLeftClick(mouse);
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                HandleRightClick(mouse);
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                _digMode = false;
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
            float limit = _controller.MapSize * 0.9f;
            position.x = Mathf.Clamp(position.x, -limit, limit);
            position.z = Mathf.Clamp(position.z, -limit, limit);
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

            if (_digMode)
            {
                if (_controller.TryGetCell(hit.point, out int cellX, out int cellY))
                {
                    SandboxDebug.Log($"Click: DIG target cell ({cellX}, {cellY})");
                }

                _controller.IssueDig(hit.point);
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
