using UnityEngine;
using UnityEngine.InputSystem;

namespace ExtincionInversa.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Transform CombatTarget; public float ActionMoveScale=1f; public bool IsSprinting {get;private set;}
        [Header("Movimiento")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float acceleration = 18f;
        [SerializeField] private float braking = 24f;
        private Vector3 _planarVelocity;
        [SerializeField] private float gravity = -9.81f;
        [SerializeField] private float jumpHeight = 1.2f;
        [SerializeField] private float groundedVelocity = -2f;

        [Header("Cámara / Mirada")]
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private float mouseSensitivity = 2f;
        [SerializeField, Min(.01f)] private float mouseDegreesPerPixel = .1f;
        [SerializeField, Min(1f)] private float gamepadLookSpeed = 110f;
        [SerializeField, Min(1f)] private float lookSharpness = 22f;
        [SerializeField, Min(30f)] private float maximumLookSpeed = 240f;
        [SerializeField] private float minPitch = -30f;
        [SerializeField] private float maxPitch = 60f;

        private CharacterController _characterController;
        private PlayerControls _controls;
        private Vector2 _moveInput;
        private Vector2 _lookInput;
        private float _pitch;
        private float _targetPitch, _targetYaw;
        private bool _mouseLook;
        private Vector3 _verticalVelocity;
        [Header("Tolerancia del salto")]
        [SerializeField, Range(0f, .25f)] private float coyoteTime = .12f;
        [SerializeField, Range(0f, .25f)] private float jumpBufferTime = .14f;
        private float _lastGroundedTime = float.NegativeInfinity;
        private float _lastJumpPressedTime = float.NegativeInfinity;
        private bool _jumpConsumed;
        private PlayerHealth _health;

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _health = GetComponent<PlayerHealth>();

            if (cameraTarget == null)
            {
                Debug.LogWarning($"[PlayerController] No se asignó 'Camera Target' en {gameObject.name}.");
            }
        }

        private void OnEnable()
        {
            if (_controls == null)
            {
                _controls = new PlayerControls();
            }

            _controls.Player.Enable();
            _targetYaw = transform.eulerAngles.y;
            _pitch = cameraTarget ? Mathf.DeltaAngle(0, cameraTarget.localEulerAngles.x) : 0;
            _targetPitch = _pitch;
            _lookInput = _moveInput = Vector2.zero;
            _controls.Player.Move.performed += OnMove;
            _controls.Player.Move.canceled += OnMove;
            _controls.Player.Look.performed += OnLook;
            _controls.Player.Look.canceled += OnLook;
            _controls.Player.Jump.performed += OnJump;
        }

        private void OnDisable()
        {
            _controls.Player.Move.performed -= OnMove;
            _controls.Player.Move.canceled -= OnMove;

            _controls.Player.Look.performed -= OnLook;
            _controls.Player.Look.canceled -= OnLook;

            _controls.Player.Jump.performed -= OnJump;

            _controls.Player.Disable();
            _lookInput = _moveInput = Vector2.zero;
            _planarVelocity = Vector3.zero;
            _verticalVelocity = Vector3.zero;
            _lastGroundedTime = float.NegativeInfinity;
            _jumpConsumed = false;
            _lastJumpPressedTime = float.NegativeInfinity;
        }

        private void OnMove(InputAction.CallbackContext ctx)
        {
            _moveInput = ctx.ReadValue<Vector2>();
        }

        private void OnLook(InputAction.CallbackContext ctx)
        {
            _lookInput = ctx.ReadValue<Vector2>();
            _mouseLook = ctx.control.device is Mouse;
        }

        private void OnJump(InputAction.CallbackContext ctx)
        {
            if (Time.timeScale > 0f && (!_health || !_health.IsDead))
                _lastJumpPressedTime = Time.time;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || (_health && _health.IsDead)) return;
            HandleLook();
            HandleMovement();
        }

        private void HandleLook()
        {
            // Mouse delta is already accumulated per frame; a stick is a rate per second.
            float dt = Time.deltaTime;
            Vector2 delta = _lookInput * ExtincionInversa.Campaign.GamePreferences.Sensitivity * (_mouseLook
                ? mouseSensitivity * mouseDegreesPerPixel : gamepadLookSpeed * dt);
            if(CombatTarget)
            {
                Vector3 direction=CombatTarget.position-transform.position;
                _targetYaw=Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
                _targetPitch=Mathf.Lerp(_targetPitch,8,dt*5);delta=Vector2.zero;
            }
            delta = Vector2.ClampMagnitude(delta, maximumLookSpeed * dt);
            _targetYaw = Mathf.Repeat(_targetYaw + delta.x, 360f);
            _targetPitch = Mathf.Clamp(_targetPitch - delta.y*(ExtincionInversa.Campaign.GamePreferences.InvertY?-1:1), minPitch, maxPitch);
            float blend = 1f - Mathf.Exp(-lookSharpness * dt);
            transform.rotation = Quaternion.Euler(0, Mathf.LerpAngle(transform.eulerAngles.y, _targetYaw, blend), 0);
            _pitch = Mathf.Lerp(_pitch, _targetPitch, blend);
            if (_mouseLook) _lookInput = Vector2.zero;

            if (cameraTarget != null)
            {
                cameraTarget.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            _lookInput = Vector2.zero;
            _targetYaw = transform.eulerAngles.y;
            _targetPitch = _pitch;
            if (!focused) { _moveInput = Vector2.zero; _lastJumpPressedTime = float.NegativeInfinity; }
        }

        public void ResetLookAfterPause()
        {
            _lookInput = Vector2.zero;
            _targetYaw = transform.eulerAngles.y;
            _targetPitch = _pitch;
            _lastJumpPressedTime = float.NegativeInfinity;
        }

        private void OnDestroy() { _controls?.Dispose(); }

        private void HandleMovement()
        {
            Vector3 moveDirection = transform.right * _moveInput.x + transform.forward * _moveInput.y;
            moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);

            if (_characterController.isGrounded && _verticalVelocity.y <= 0f)
            {
                _lastGroundedTime = Time.time;
                _jumpConsumed = false;
                _verticalVelocity.y = groundedVelocity;
            }

            // Remember a slightly early press and tolerate a step past an edge.
            bool buffered = Time.time - _lastJumpPressedTime <= jumpBufferTime;
            bool canJump = !_jumpConsumed && Time.time - _lastGroundedTime <= coyoteTime;
            if (buffered && canJump)
            {
                _verticalVelocity.y = Mathf.Sqrt(Mathf.Max(0f, jumpHeight * -2f * gravity));
                _jumpConsumed = true;
                _lastJumpPressedTime = float.NegativeInfinity;
                _lastGroundedTime = float.NegativeInfinity;
            }

            _verticalVelocity.y += gravity * Time.deltaTime;

            var keys=Keyboard.current;var pad=Gamepad.current;
            IsSprinting=ActionMoveScale>=.99f&&_moveInput.y>.3f&&
                ((keys!=null&&keys.leftCtrlKey.isPressed)||(pad!=null&&pad.leftStickButton.isPressed));
            float pace=moveSpeed*Mathf.Clamp01(ActionMoveScale)*(IsSprinting?1.45f:1);
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, moveDirection * pace,
                (moveDirection.sqrMagnitude > .001f ? acceleration : braking) * Time.deltaTime);
            Vector3 finalVelocity = _planarVelocity + _verticalVelocity;
            CollisionFlags flags = _characterController.Move(finalVelocity * Time.deltaTime);
            if ((flags & CollisionFlags.Above) != 0 && _verticalVelocity.y > 0f)
                _verticalVelocity.y = 0f;
        }
    }
}
