using UnityEngine;
using UnityEngine.InputSystem;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Ввод игрового полигона: камера, выбор юнита, Move и Dig.
    /// Прямые Keyboard/Mouse допустимы только в этом слое.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SimulationInputRouter : MonoBehaviour
    {
        [SerializeField] private SimulationSandboxController _controller;
        [SerializeField] private Camera _camera;
        [SerializeField] private float _panSpeed = 90f;
        [SerializeField] private float _zoomStep = 30f;
        [SerializeField] private float _minZoom = 30f;
        [SerializeField] private float _maxZoom = 1200f;

        private bool _digMode;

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
                SimulationDebug.Log(_digMode ? "Dig mode ON" : "Dig mode OFF");
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                _digMode = false;
                _controller.ClearSelection();
            }

            if (keyboard.backspaceKey.wasPressedThisFrame)
            {
                _controller.IssueStop();
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                HandleLeftClick(mouse);
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                HandleRightClick(mouse);
            }
        }

        private void HandleLeftClick(Mouse mouse)
        {
            if (_digMode)
            {
                if (TryGetGroundPoint(mouse, out Vector3 point))
                {
                    _controller.IssueDig(point);
                }

                return;
            }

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
