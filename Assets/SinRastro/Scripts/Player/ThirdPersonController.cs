using UnityEngine;
using UnityEngine.InputSystem;

namespace SinRastro.Player
{
    [DisallowMultipleComponent, RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonController : MonoBehaviour
    {
        public enum MotionState { Idle, Walking, Running, Airborne }

        [SerializeField] private Camera _camera;
        [SerializeField, Min(0f)] private float _walkSpeed = 3.5f;
        [SerializeField, Min(0f)] private float _runSpeed = 6f;
        [SerializeField, Min(0f)] private float _turnSpeed = 720f;
        [SerializeField, Min(0f)] private float _gravity = 22f;
        [SerializeField, Min(0f)] private float _pivotHeight = 1.45f;
        [SerializeField, Min(0.2f)] private float _distance = 4f;
        [SerializeField, Min(0.01f)] private float _collisionRadius = 0.24f;
        [SerializeField, Min(0f)] private float _mouseSensitivity = 0.12f;
        [SerializeField] private LayerMask _cameraMask = Physics.DefaultRaycastLayers;

        [SerializeField, Min(0f)] private float _crouchSpeed = 1.9f;
        public MotionState State { get; private set; }
        public bool IsCrouching { get; private set; }
        public float StrafeDirection { get; private set; }
        private CharacterController _body;
        private UnityEngine.InputSystem.InputActionMap _actions;
        private Vector2 _move, _lookDelta;
        private float _yaw, _pitch = 15f, _verticalSpeed;
        private bool _run, _crouch;
        private readonly RaycastHit[] _cameraHits = new RaycastHit[12];

        private void Awake()
        {
            _body = GetComponent<CharacterController>();
            _yaw = transform.eulerAngles.y;
            if (_camera == null)
            {
                Debug.LogError("Asigna la cámara al controlador de tercera persona.", this);
                enabled = false;
                return;
            }

            _actions = new UnityEngine.InputSystem.InputActionMap("Locomotion");
            var move = _actions.AddAction("Move", UnityEngine.InputSystem.InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.performed += ctx => _move = ctx.ReadValue<Vector2>();
            move.canceled += _ => _move = Vector2.zero;
            var look = _actions.AddAction("Look", UnityEngine.InputSystem.InputActionType.PassThrough, "<Mouse>/delta");
            look.performed += ctx => _lookDelta = ctx.ReadValue<Vector2>();
            var run = _actions.AddAction("Run", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/leftShift");
            run.performed += _ => _run = true;
            run.canceled += _ => _run = false;
            var crouch = _actions.AddAction("Crouch", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/leftCtrl");
            crouch.performed += _ => _crouch = true;
            crouch.canceled += _ => _crouch = false;
            _actions.AddAction("ReleaseCursor", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/escape")
                .performed += _ => SetCursor(false);
            _actions.AddAction("CaptureCursor", UnityEngine.InputSystem.InputActionType.Button, "<Mouse>/leftButton")
                .performed += _ => SetCursor(true);
        }

        private void OnEnable() => _actions?.Enable();
        private void OnDisable()
        {
            _actions?.Disable();
            IsCrouching = false;
            StrafeDirection = 0f;
            if (_actions != null) SetCursor(false);
        }
        private void OnDestroy() => _actions?.Dispose();

        private void OnApplicationFocus(bool focus)
        {
            if (!focus && _actions != null) SetCursor(false);
        }

        private void Update()
        {
            bool captured = Cursor.lockState == CursorLockMode.Locked;
            if (captured)
            {
                _yaw = Mathf.Repeat(_yaw + _lookDelta.x * _mouseSensitivity, 360f);
                _pitch = Mathf.Clamp(_pitch - _lookDelta.y * _mouseSensitivity, -30f, 65f);
            }
            _lookDelta = Vector2.zero;

            var input = captured ? Vector2.ClampMagnitude(_move, 1f) : Vector2.zero;
            var heading = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 direction = heading * new Vector3(input.x, 0f, input.y);
            bool moving = direction.sqrMagnitude > 0.001f;
            IsCrouching = captured && _crouch && _body.isGrounded;
            bool strafing = moving && Mathf.Abs(input.x) > .5f && Mathf.Abs(input.y) < .2f && !_run && !IsCrouching;
            StrafeDirection = strafing && _body.isGrounded ? Mathf.Sign(input.x) : 0f;
            if (moving)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    strafing ? heading : Quaternion.LookRotation(direction), _turnSpeed * Time.deltaTime);
            if (_body.isGrounded && _verticalSpeed < 0f) _verticalSpeed = -2f;
            _verticalSpeed -= _gravity * Time.deltaTime;
            bool running = _run && !IsCrouching;
            float speed = IsCrouching ? _crouchSpeed : running ? _runSpeed : _walkSpeed;
            var collision = _body.Move((direction * speed + Vector3.up * _verticalSpeed) * Time.deltaTime);
            State = (collision & CollisionFlags.Below) == 0 ? MotionState.Airborne :
                !moving ? MotionState.Idle : running ? MotionState.Running : MotionState.Walking;
        }

        private void LateUpdate()
        {
            Vector3 pivot = transform.position + Vector3.up * _pivotHeight;
            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 backward = rotation * Vector3.back;
            int count = Physics.SphereCastNonAlloc(pivot, _collisionRadius, backward, _cameraHits,
                _distance, _cameraMask, QueryTriggerInteraction.Ignore);
            float distance = _distance;
            for (int i = 0; i < count; i++)
            {
                var hit = _cameraHits[i];
                if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
                distance = Mathf.Min(distance, Mathf.Max(0.05f, hit.distance - 0.05f));
            }
            _camera.transform.SetPositionAndRotation(pivot + backward * distance, rotation);
        }

        public void Relocate(Vector3 position)
        {
            if (_body == null) return;
            bool wasEnabled = _body.enabled;
            _body.enabled = false;
            transform.position = position;
            _verticalSpeed = 0f;
            _body.enabled = wasEnabled;
        }

        private void SetCursor(bool captured)
        {
            _lookDelta = Vector2.zero;
            Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !captured;
        }
    }
}
