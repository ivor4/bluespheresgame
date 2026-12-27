using BlueSpheres.Core;
using BlueSpheres.Runtime.Items;
using BlueSpheres.Runtime.Stage;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlueSpheres.Runtime.Character
{
    /// <summary>
    /// Controls the player character on the logical 2D toroidal grid with continuous forward movement,
    /// Sonic 3 style 90-degree buffered grid turns, progressive speed acceleration up to 150%,
    /// 2-sphere jump clearance, bumper knockback, and physical trigger collision detection.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Input (New Input System)")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string moveActionName = "Move";
        [SerializeField] private string jumpActionName = "Jump";

        [Header("Visual & Collider")]
        [SerializeField] private PlayerAnimatorView animatorView;
        [SerializeField] private float visualTurnSpeedDegPerSec = 540f;
        [SerializeField] private float colliderRadius = 0.20f;
        [SerializeField] private float colliderBaseY = 0.20f;

        private Rigidbody _rigidbody;
        private SphereCollider _collider;
        private StageController _stageController;

        private InputAction _moveAction;
        private InputAction _jumpAction;

        private int _boardWidth = 32;
        private int _boardHeight = 32;
        private float _posX;
        private float _posZ;
        private CardinalDirection _facingDirection = CardinalDirection.North;
        private float _visualYawDegrees;
        private int _queuedTurn;
        private int _lastTurnInputSign;
        private bool _movementEnabled;

        private SpeedProgression _speedModel = new SpeedProgression();
        private JumpArcModel _jumpModel = new JumpArcModel();

        private bool _hasProtectedCell;
        private GridCoord _protectedCell;
        private float _bumperCooldown;

        public Vector3 LogicalPosition3D => new Vector3(_posX, 0f, _posZ);
        public GridCoord CurrentGridCoord => GridCoord.FromContinuous(_posX, _posZ, _boardWidth, _boardHeight);
        public CardinalDirection FacingDirection => _facingDirection;
        public float VisualYawDegrees => _visualYawDegrees;
        public float CurrentSpeedMultiplier => _speedModel.CurrentSpeedMultiplier;
        public float CurrentSignedVelocity => _speedModel.CurrentSignedVelocity;
        public bool IsJumping => _jumpModel.IsJumping;
        public bool IsClearingSpheres => _jumpModel.IsClearingSpheres;
        public float JumpHeight => _jumpModel.CurrentHeight;
        public bool IsBouncing => _speedModel.IsBouncing;

        private void Awake()
        {
            EnsureComponents();
            BindInputActions();
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            _jumpAction?.Enable();
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _jumpAction?.Disable();
        }

        public void EnsureComponents()
        {
            if (_rigidbody == null) _rigidbody = GetComponent<Rigidbody>();
            if (_collider == null) _collider = GetComponent<SphereCollider>();
            if (animatorView == null) animatorView = GetComponentInChildren<PlayerAnimatorView>();

            if (_rigidbody != null)
            {
                _rigidbody.isKinematic = true;
                _rigidbody.useGravity = false;
                _rigidbody.interpolation = RigidbodyInterpolation.None;
            }

            if (_collider != null)
            {
                _collider.isTrigger = true;
                _collider.radius = colliderRadius;
                _collider.center = new Vector3(0f, colliderBaseY, 0f);
            }
        }

        public void ConfigureReferences(InputActionAsset actions, PlayerAnimatorView view)
        {
            inputActions = actions;
            animatorView = view;
            BindInputActions();
        }

        public void Initialize(
            StageController stageController,
            int boardWidth,
            int boardHeight,
            GridCoord startCoord,
            CardinalDirection startDirection,
            SpeedProgression speedModel,
            JumpArcModel jumpModel)
        {
            EnsureComponents();

            _stageController = stageController;
            _boardWidth = boardWidth;
            _boardHeight = boardHeight;
            _posX = GridCoord.WrapContinuous(startCoord.X, _boardWidth);
            _posZ = GridCoord.WrapContinuous(startCoord.Y, _boardHeight);
            _facingDirection = startDirection;
            _visualYawDegrees = startDirection.ToYawDegrees();
            _queuedTurn = 0;
            _lastTurnInputSign = 0;
            _speedModel = speedModel ?? new SpeedProgression();
            _jumpModel = jumpModel ?? new JumpArcModel();
            _hasProtectedCell = false;
            _bumperCooldown = 0f;
            _movementEnabled = true;

            SyncTransformAndCollider();
        }

        public void SetMovementEnabled(bool enabled)
        {
            _movementEnabled = enabled;
        }

        public void QueueTurnLeft()
        {
            _queuedTurn = -1;
        }

        public void QueueTurnRight()
        {
            _queuedTurn = 1;
        }

        public bool TriggerJump()
        {
            if (!_movementEnabled) return false;
            return _jumpModel.TryStartJump();
        }

        private void Update()
        {
            if (!_movementEnabled) return;
            PollInput();
        }

        private void FixedUpdate()
        {
            if (!_movementEnabled) return;
            StepSimulation(Time.fixedDeltaTime);
        }

        /// <summary>
        /// Advances continuous movement, buffered grid turns, jump arc, and collider height by <paramref name="dt"/>.
        /// Public so PlayMode tests can step deterministically if needed.
        /// </summary>
        public void StepSimulation(float dt)
        {
            if (!_movementEnabled || dt <= 0f) return;

            if (_bumperCooldown > 0f)
            {
                _bumperCooldown = Mathf.Max(0f, _bumperCooldown - dt);
            }

            float velocity = _speedModel.Update(dt, countTowardRamp: true);
            float distanceDelta = velocity * dt;

            AdvanceAlongGrid(distanceDelta);

            if (_jumpModel.IsJumping)
            {
                _jumpModel.Advance(Mathf.Abs(distanceDelta));
            }

            float targetYaw = _facingDirection.ToYawDegrees();
            _visualYawDegrees = Mathf.MoveTowardsAngle(_visualYawDegrees, targetYaw, visualTurnSpeedDegPerSec * dt);

            UpdateProtectedCellRelease();
            SyncTransformAndCollider();

            if (animatorView != null)
            {
                animatorView.UpdateVisualState(
                    dt,
                    _jumpModel.CurrentHeight,
                    _jumpModel.IsJumping,
                    _speedModel.CurrentSpeedMultiplier,
                    _speedModel.IsBouncing);
            }
        }

        public void UpdateVisualBillboard(Transform cameraTransform)
        {
            if (animatorView != null)
            {
                animatorView.UpdateBillboard(cameraTransform);
            }
        }

        private void AdvanceAlongGrid(float signedDistance)
        {
            if (Mathf.Approximately(signedDistance, 0f)) return;

            GridCoord stepDir = _facingDirection.ToStep();
            bool movingAlongX = stepDir.X != 0;

            // Only execute queued 90-degree turns when moving forward (not while bouncing backward)
            if (signedDistance > 0f && _queuedTurn != 0)
            {
                int axisSign = movingAlongX ? stepDir.X : stepDir.Y;
                float axisPos = movingAlongX ? _posX : _posZ;

                float targetIntersection = axisSign > 0
                    ? Mathf.Ceil(axisPos - 1e-4f)
                    : Mathf.Floor(axisPos + 1e-4f);

                float distToIntersection = Mathf.Abs(targetIntersection - axisPos);

                if (distToIntersection <= signedDistance + 1e-4f)
                {
                    float remainder = Mathf.Max(0f, signedDistance - distToIntersection);

                    if (movingAlongX)
                    {
                        _posX = targetIntersection;
                        _posZ = Mathf.Round(_posZ);
                    }
                    else
                    {
                        _posZ = targetIntersection;
                        _posX = Mathf.Round(_posX);
                    }

                    _facingDirection = _queuedTurn > 0
                        ? _facingDirection.TurnRight()
                        : _facingDirection.TurnLeft();
                    _queuedTurn = 0;

                    GridCoord newDir = _facingDirection.ToStep();
                    _posX += newDir.X * remainder;
                    _posZ += newDir.Y * remainder;

                    _posX = GridCoord.WrapContinuous(_posX, _boardWidth);
                    _posZ = GridCoord.WrapContinuous(_posZ, _boardHeight);
                    return;
                }
            }

            _posX = GridCoord.WrapContinuous(_posX + stepDir.X * signedDistance, _boardWidth);
            _posZ = GridCoord.WrapContinuous(_posZ + stepDir.Y * signedDistance, _boardHeight);
        }

        private void SyncTransformAndCollider()
        {
            Vector3 pos = new Vector3(_posX, 0f, _posZ);
            Quaternion rot = Quaternion.Euler(0f, _visualYawDegrees, 0f);

            transform.position = pos;
            transform.rotation = rot;

            if (_collider != null)
            {
                _collider.center = new Vector3(0f, colliderBaseY + _jumpModel.CurrentHeight, 0f);
            }

            if (Application.isPlaying)
            {
                Physics.SyncTransforms();
            }
        }

        private void UpdateProtectedCellRelease()
        {
            if (!_hasProtectedCell) return;

            float dx = GridCoord.ToroidalDelta(_posX, _protectedCell.X, _boardWidth);
            float dz = GridCoord.ToroidalDelta(_posZ, _protectedCell.Y, _boardHeight);
            float distSq = dx * dx + dz * dz;

            if (CurrentGridCoord != _protectedCell && distSq > 0.25f)
            {
                _hasProtectedCell = false;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            HandleTriggerContact(other);
        }

        private void OnTriggerStay(Collider other)
        {
            HandleTriggerContact(other);
        }

        private void HandleTriggerContact(Collider other)
        {
            if (!_movementEnabled || _stageController == null || other == null) return;

            StageItemBase item = other.GetComponent<StageItemBase>();
            if (item == null) return;

            // Jumping above clearance height safely passes over all spheres and bumpers
            if (_jumpModel.IsClearingSpheres && item.ItemType != CellType.Ring)
            {
                return;
            }

            if (_hasProtectedCell && item.Coord == _protectedCell)
            {
                return;
            }

            if (item.ItemType == CellType.BumperSphere && _bumperCooldown > 0f)
            {
                return;
            }

            CellInteractionResult result = _stageController.HandlePlayerTouchedItem(item);
            switch (result.Kind)
            {
                case CellInteractionKind.BlueCollected:
                    // Prevent immediate self-collision with the newly created Red Sphere (or freshly converted Ring)
                    // on the exact cell the player is currently passing through.
                    _protectedCell = result.Coord;
                    _hasProtectedCell = true;
                    break;

                case CellInteractionKind.BumperHit:
                    _speedModel.TriggerBumperBounce();
                    _protectedCell = result.Coord;
                    _hasProtectedCell = true;
                    _bumperCooldown = 0.20f;
                    break;

                case CellInteractionKind.RedHit:
                    _movementEnabled = false;
                    break;
            }
        }

        private void BindInputActions()
        {
            if (inputActions == null) return;
            InputActionMap map = inputActions.FindActionMap(actionMapName, throwIfNotFound: false);
            if (map == null) return;

            _moveAction = map.FindAction(moveActionName, throwIfNotFound: false);
            _jumpAction = map.FindAction(jumpActionName, throwIfNotFound: false);

            if (enabled)
            {
                _moveAction?.Enable();
                _jumpAction?.Enable();
            }
        }

        private void PollInput()
        {
            float horizontal = 0f;
            bool jumpPressed = false;

            if (_moveAction != null)
            {
                horizontal = _moveAction.ReadValue<Vector2>().x;
            }

            if (_jumpAction != null && _jumpAction.WasPressedThisFrame())
            {
                jumpPressed = true;
            }

            // Direct New Input System fallback so keyboard/gamepad always work even if no InputActionAsset is assigned
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
                {
                    QueueTurnLeft();
                }
                else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
                {
                    QueueTurnRight();
                }

                if (kb.spaceKey.wasPressedThisFrame)
                {
                    jumpPressed = true;
                }
            }

            int currentSign = horizontal > 0.5f ? 1 : (horizontal < -0.5f ? -1 : 0);
            if (currentSign != 0 && currentSign != _lastTurnInputSign)
            {
                if (currentSign > 0) QueueTurnRight();
                else QueueTurnLeft();
            }
            _lastTurnInputSign = currentSign;

            if (jumpPressed)
            {
                TriggerJump();
            }
        }
    }
}
