using System.Collections.Generic;
using LifelikeMotion.IKFootPlacement;
using UnityEngine;

namespace ZombieGame
{
    public class CharacterMovementAndRotation : PlayerInputParent
    {
        #region References

        private CharacterController cc;
        private Animator animator;
        [SerializeField] private IKFootPlacement iKFootPlacement;
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private LayerMask _groundLayer;
        [SerializeField] protected Transform bulletPrefab;
        [SerializeField] protected Transform bulletSpawn;

        #endregion

        #region Variables

        [Header("Movement")]
        protected float _currentSpeed;
        [SerializeField] private float movementSpeed = 5f;
        [SerializeField] private float jumpSpeed = 5f;
        [SerializeField] private float gravity = 15f;
        [SerializeField] protected float _maxSpeed = 10f;
        [SerializeField] protected float _accelerationFactor = 3f;
        [SerializeField] protected float _deaccelerationFactor = 30f;

        [Header("Sprint")]
        [SerializeField] protected float sprintingSpeed = 15f;
        [SerializeField] protected float sprintMultiplier = 3f;

        [Header("Rotation")]
        [SerializeField] private float mouseSensitivity = 1.5f;
        [SerializeField] private float mouseSmoothing = 0f;
        [SerializeField] private float gamepadSmoothing = 0f;
        [SerializeField] private float smoothing = 0f;

        private bool receiveInput = true;
        private bool isMoving = true;
        private float horizontal;
        private float vertical;
        [HideInInspector] public bool jumped;

        private Vector3 velocity;
        private Vector3 ccPosition;

        private Vector3 rotation;
        private float mouseX;
        private float mouseY;
        private float rotationX = 0f;
        private float rotationX_target = 0f;
        private float rotationY_target = 0f;

        // Command pattern
        private ICommand _moveCommand;
        private ICommand _rotateCommand;
        private ICommand _jumpCommand;
        private ICommand _startSprintCommand;
        private ICommand _stopSprintCommand;
        private readonly Queue<ICommand> _commandQueue = new Queue<ICommand>();

        #endregion

        #region Start

        private void Start()
        {
            cc = GetComponent<CharacterController>();
            animator = GetComponent<Animator>();

            transform.rotation = Quaternion.Euler(0f, -45f, 0f);
            rotation.y = transform.eulerAngles.y;

            _moveCommand = new MoveCommand(this);
            _rotateCommand = new RotateCommand(this);
            _jumpCommand = new JumpCommand(this);
            _startSprintCommand = new SprintCommand(this, true);
            _stopSprintCommand = new SprintCommand(this, false);
        }

        #endregion

        #region Update

        private void Update()
        {
            GetInputData();
            QueueCommands();
            ExecuteCommands();
        }

        #endregion

        #region Command Invoker

        private void QueueCommands()
        {
            if (Input.GetAxis("Jump") > 0 && !jumped)
            {
                _commandQueue.Enqueue(_jumpCommand);
            }
            else
            {
                jumped = false;
            }

            _commandQueue.Enqueue(_moveCommand);
            _commandQueue.Enqueue(_rotateCommand);
        }

        private void ExecuteCommands()
        {
            while (_commandQueue.Count > 0)
            {
                ICommand command = _commandQueue.Dequeue();
                command.Execute();
            }
        }

        #endregion

        #region Movement Functions

        private void GetInputData()
        {
            if (receiveInput)
            {
                vertical = _currentMovement.z;
                horizontal = _currentMovement.x;

                multiplyMatrix(_currentRotation);
                mouseX = _currentRotation.x;
                mouseY = _currentRotation.z;

                if (iKFootPlacement != null)
                {
                    iKFootPlacement.isGrounded = cc.isGrounded;
                }

                if (vertical != 0 || horizontal != 0)
                {
                    isMoving = true;
                    if (iKFootPlacement != null) iKFootPlacement.isMoving = true;
                }
                else
                {
                    isMoving = false;
                    if (iKFootPlacement != null) iKFootPlacement.isMoving = false;
                }
            }
        }

        public void TriggerJump()
        {
            jumped = true;
        }

        public void CalculateMovement()
        {
            Vector3 _velocity = Vector3.zero;
            _velocity.z = vertical;
            _velocity.x = horizontal;

            animator.SetFloat("Z", vertical);
            animator.SetFloat("X", horizontal);

            // idle animation
            if (!_isMovementPressed)
            {
                animator.SetFloat("Z", 0);
                animator.SetFloat("X", 0);
                animator.SetBool("Movement Pressed", false);
            }
            else
            {
                animator.SetBool("Movement Pressed", true);
            }

            _velocity = Vector3.ClampMagnitude(_velocity, 1);

            velocity.z = _velocity.z * _currentSpeed;
            velocity.x = _velocity.x * _currentSpeed;

            if (cc.isGrounded && !jumped)
            {
                velocity.y = -2;
            }
            else if (cc.isGrounded && jumped)
            {
                velocity.y = jumpSpeed;
                if (iKFootPlacement != null)
                {
                    iKFootPlacement.isGrounded = false;
                    iKFootPlacement.jumped = true;
                }

                isMoving = true;
                jumped = false;
            }
            else
            {
                velocity.y -= gravity * Time.deltaTime;
                isMoving = true;
            }

            cc.Move(multiplyMatrix(velocity) * Time.deltaTime);

            if (!isMoving)
            {
                cc.transform.position = new Vector3(ccPosition.x, cc.transform.position.y, ccPosition.z);
            }
            else
            {
                ccPosition = cc.transform.position;
            }
        }

        public void CalculateSpeed()
        {
            // if the input will become 0 from the keyboard and the current speed > 0 deceleration
            if (!_isMovementPressed && _currentSpeed > 0)
            {
                _currentSpeed -= _deaccelerationFactor * Time.deltaTime;
            }
            // if the input is not zero and the current speed is less than max speed acceleration
            else if (_isMovementPressed && _currentSpeed < _maxSpeed)
            {
                _currentSpeed += _accelerationFactor * Time.deltaTime;
            }

            _currentSpeed = Mathf.Clamp(_currentSpeed, 0, _maxSpeed);
        }

        public void ApplySprint()
        {
            if (_isSprintPressed && _currentSpeed > 0)
            {
                _startSprintCommand.Execute();
            }
            else
            {
                _stopSprintCommand.Execute();
            }

            _accelerationFactor = Mathf.Clamp(_accelerationFactor, 0, 15f);
            _currentSpeed = Mathf.Clamp(_currentSpeed, 0, _maxSpeed);
        }

        protected override void StartSprint()
        {
            if (_startSprintCommand != null)
            {
                _startSprintCommand.Execute();
            }
        }

        protected override void StopSprint()
        {
            if (_stopSprintCommand != null)
            {
                _stopSprintCommand.Execute();
            }
        }

        public void ExecuteStartSprint()
        {
            _maxSpeed = sprintingSpeed;
            _accelerationFactor *= sprintMultiplier;
            _currentSpeed += _accelerationFactor * Time.deltaTime;
            animator.speed = 1.5f;
        }

        public void ExecuteStopSprint()
        {
            _maxSpeed = 5f; // Your walk speed
            _accelerationFactor = 3f;

            if (_currentSpeed > _maxSpeed)
            {
                _currentSpeed -= _deaccelerationFactor * Time.deltaTime;
            }

            if (!isMoving)
            {
                cc.transform.position = new Vector3(ccPosition.x, cc.transform.position.y, ccPosition.z);
            }
            else
            {
                ccPosition = cc.transform.position;
            }

            animator.speed = 1.5f;
        }

        #endregion

        #region Rotation Functions

        private Quaternion _SkewedRotaion()
        {
            Vector3 lookDirection = multiplyMatrix(_currentRotation);

            if (lookDirection != Vector3.zero)
            {
                return Quaternion.LookRotation(lookDirection, Vector3.up);
            }
            else
            {
                return transform.rotation;
            }
        }

        public void ApplyRotation()
        {
            if (gamepadSmoothing <= 0 && mouseSmoothing <= 0 && _isRotationPressed)
            {
                rotation.y += mouseX * mouseSensitivity;
                rotationY_target = rotation.y;
                rotationX_target += mouseX * mouseSensitivity;
                rotationX_target = Mathf.Clamp(rotationX_target, -90, 90);
                rotationX = rotationX_target;

                float _rotation_Angle = rotationX_target / 90f;
                animator.SetFloat("Rotation_Angle", _rotation_Angle);

                Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit, 200f, _groundLayer))
                {
                    Vector3 targetPostion = hit.point;
                    Vector3 direction = targetPostion - transform.position;
                    direction.y = 0;
                    if (direction != Vector3.zero)
                    {
                        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
                        Quaternion targetAngle = Quaternion.Euler(0f, targetRotation.eulerAngles.y, 0f);
                        transform.rotation =
                            Quaternion.Slerp(transform.rotation, targetAngle, Time.deltaTime * mouseSmoothing);
                    }
                }

                if (_isRotationPressed)
                {
                    transform.rotation = Quaternion.LookRotation(_currentRotation, Vector3.up);
                    transform.rotation =
                        Quaternion.Slerp(transform.rotation, _SkewedRotaion(),
                            Time.deltaTime * gamepadSmoothing);
                }
            }
            else if (mouseSmoothing > 0 || (gamepadSmoothing > 0 && _isRotationPressed))
            {
                rotationY_target += mouseX * mouseSensitivity;
                rotationX_target += mouseX * mouseSensitivity;
                rotationX_target = Mathf.Clamp(rotationX_target, -90, 90);

                rotationX = Mathf.Lerp(rotationX, rotationX_target, Time.deltaTime / smoothing);
                float _rotation_Angle = rotationX / 90f;
                animator.SetFloat("Rotation_Angle", _rotation_Angle);

                Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit, 200f, _groundLayer))
                {
                    rotation.y = Mathf.Lerp(rotation.y, rotationY_target, Time.deltaTime / mouseSmoothing);
                    Vector3 targetPostion = hit.point;
                    Vector3 direction = targetPostion - transform.position;
                    direction.y = 0;
                    if (direction != Vector3.zero)
                    {
                        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
                        Quaternion targetAngle = Quaternion.Euler(0f, targetRotation.eulerAngles.y, 0f);
                        transform.rotation =
                            Quaternion.Slerp(transform.rotation, targetAngle, Time.deltaTime * mouseSmoothing);
                    }
                }

                if (_isRotationPressed)
                {
                    rotation.y = Mathf.Lerp(rotation.y, rotationY_target, Time.deltaTime / gamepadSmoothing);
                    transform.rotation = Quaternion.LookRotation(_currentRotation, Vector3.up);
                    transform.rotation =
                        Quaternion.Slerp(transform.rotation, _SkewedRotaion(),
                            Time.deltaTime * gamepadSmoothing);
                }
            }
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmos()
        {
            if (_mainCamera == null) return;

            Gizmos.color = Color.red;
            Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f, _groundLayer))
            {
                rotation.y = Mathf.Lerp(rotation.y, rotationY_target, Time.deltaTime / mouseSmoothing);
                Vector3 targetPostion = hit.point;
                Vector3 direction = targetPostion - transform.position;
                direction.y = 0;
                if (direction != Vector3.zero)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
                    Quaternion targetAngle = Quaternion.Euler(0f, targetRotation.eulerAngles.y, 0f);
                    transform.rotation =
                        Quaternion.Slerp(transform.rotation, targetAngle, Time.deltaTime * mouseSmoothing);
                }

                Gizmos.DrawLine(transform.position, hit.point);
            }
        }

        #endregion
    }
}
