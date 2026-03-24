
using System;
using System.Net.WebSockets;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private Vector2 speedWalk = Vector2.one * 0.5f;
    [SerializeField] private Vector2 speedRun = Vector2.one;
    [SerializeField] private Camera cam;

    [Header("Gaze")]
    [SerializeField] private Transform gazeStart;
    [SerializeField] private Transform gazeEnd;
    [SerializeField] private float gazeRadius = 1f;
    [SerializeField] private LayerMask gazeLayerMask;

    [Header("Ground Check (Physics Jump)")]
    [SerializeField] private LayerMask groundLayerMask;
    [SerializeField] private float groundCheckRadius = 0.12f;
    [SerializeField] private float groundCheckOffsetUp = 0.05f;

    [Header("Jump (Physics)")]
    [SerializeField] private float jumpVelocity = 5.5f;
    [SerializeField] private float extraGravityMultiplier = 2.0f;

    [Header("Grab / Pull Settings (SpringJoint)")]
    [SerializeField] private float grabDistance = 0.6f;
    [SerializeField] private float grabSpring = 180f;
    [SerializeField] private float grabDamper = 60f;
    [SerializeField] private float grabMaxInitialDistance = 1.2f;
    [SerializeField] private float grabClampVelocityOnGrab = 0.5f;
    [SerializeField] private Transform grabAnchor;

    [Header("Grab Start Distance Gate")]
    [SerializeField] private bool useStrictGrabStartDistance = true;
    [SerializeField] private float strictGrabStartDistance = 0.28f;

    [Header("Constraints")]
    [SerializeField] private bool freezeObjectRotationWhileGrabbing = true;

    [Header("Diagnostics")]
    [SerializeField] private bool diagnosticDraw = true;

    [Header("Push/Pull Facing")]
    [SerializeField] private bool faceObjectWhilePulling = true;
    [SerializeField] private float faceTurnSpeedDeg = 360f;

    [Header("Ladder")]
    [SerializeField] private float ladderClimbSpeed = 1f;
    [SerializeField] private float ladderSnapSpeed = 5f;

    [SerializeField] private float pulledMaxPlanarSpeed = 1.6f;

    private static readonly int IsOnLadder = Animator.StringToHash("IsOnLadder");
    private static readonly int LadderSpeed = Animator.StringToHash("LadderSpeed");

    private Ladder _currentLadder;
    private bool _isSnappingToLadder;
    private Vector3 _ladderSnapTarget;
    private Quaternion _ladderSnapRotation;
    private LadderIKHelper _ladderIK;

    private MyInputActions _inputActions;
    private Animator _animator;
    private Rigidbody _rigidbody;
    private Collider _bodyCollider;
    private PushPullIKHelper _pushPullIK;

    private static readonly int Horizontal = Animator.StringToHash("Horizontal");
    private static readonly int Vertical = Animator.StringToHash("Vertical");
    private static readonly int Jump = Animator.StringToHash("Jump");
    private static readonly int IsGrounded = Animator.StringToHash("IsGrounded");
    private static readonly int IsPulling = Animator.StringToHash("IsPulling");

    private Vector2 _joystick;
    private readonly Collider[] _overlapResult = new Collider[10];
    private Transform _currentGazeTarget;

    private bool _isGrounded;
    private bool _isJumping;

    private enum PlayerState { Movement = 0, PushPull = 1, Ladder = 2 }
    private PlayerState _currentState;

    private PullPushable _currentPullPushable;
    private SpringJoint _currentPullJoint;
    private RigidbodyConstraints _savedPulledConstraints;
    private Rigidbody _pulledRb;
    private Vector3 _grabOffset;

    private bool _pushPullNoInput;

    private bool IsWithinStrictGrabStartDistance(PullPushable p)
    {
        Collider col = p.GetComponent<Collider>();
        if (col == null) return true;

        Vector3 closest = col.ClosestPoint(transform.position);
        closest.y = transform.position.y;

        Vector3 me = transform.position;
        me.y = closest.y;

        float d = Vector3.Distance(me, closest);
        return d <= strictGrabStartDistance;
    }

    private void UpdatePullJointAnchors()
    {
        if (_currentPullJoint == null) return;
        Vector3 connectedWorld = GetGrabAnchorWorld();
        _currentPullJoint.connectedAnchor = transform.InverseTransformPoint(connectedWorld);
    }

    private void OnValidate()
    {
        if (cam == null) cam = Camera.main;
    }

    private void Awake()
    {
        _inputActions = new MyInputActions();
        _animator = GetComponent<Animator>();
        _rigidbody = GetComponent<Rigidbody>();
        _bodyCollider = GetComponent<Collider>();
        _ladderIK = GetComponent<LadderIKHelper>();
        _pushPullIK = GetComponent<PushPullIKHelper>();
    }

    private void OnEnable() => _inputActions.Default.Enable();
    private void OnDisable() => _inputActions.Default.Disable();

    private void Update()
    {
        CheckGrounded();
        HandleGaze();

        switch (_currentState)
        {
            case PlayerState.Movement:
                HandleMovement();
                HandleJump();
                HandleGrab();
                HandleLadderEnter();
                break;

            case PlayerState.PushPull:
                HandlePushPull();
                break;

            case PlayerState.Ladder:
                HandleLadder();
                break;
        }
    }

    private void FixedUpdate()
    {
        if (!_isGrounded && _rigidbody.linearVelocity.y < 0f)
        {
            _rigidbody.AddForce(Physics.gravity * (extraGravityMultiplier - 1f), ForceMode.Acceleration);
        }
    }

    private void CheckGrounded()
    {
        Bounds b = _bodyCollider != null ? _bodyCollider.bounds : new Bounds(transform.position, Vector3.one);
        Vector3 p = new Vector3(b.center.x, b.min.y + groundCheckOffsetUp, b.center.z);

        _isGrounded = Physics.CheckSphere(p, groundCheckRadius, groundLayerMask, QueryTriggerInteraction.Ignore);

        if (diagnosticDraw)
            Debug.DrawRay(p, Vector3.down * 0.2f, _isGrounded ? Color.green : Color.red);

        _animator.SetBool(IsGrounded, _isGrounded);
        if (_isGrounded) _isJumping = false;
    }

    private void HandleJump()
    {
        if (_inputActions.Default.Jump.WasPressedThisFrame() && !_isJumping && _isGrounded)
        {
            _animator.SetTrigger(Jump);
            _isJumping = true;

            Vector3 v = _rigidbody.linearVelocity;
            v.y = jumpVelocity;
            _rigidbody.linearVelocity = v;
        }
    }

    private void OnAnimatorMove()
    {
        Vector3 dPos = _animator.deltaPosition;
        if (_currentState == PlayerState.Ladder && !_isSnappingToLadder)
        {
            if (_currentLadder != null && _currentLadder.snapPoint != null)
            {
                Vector3 p = _rigidbody.position;
                Vector3 lockPos = _currentLadder.snapPoint.position;

                p.x = lockPos.x;
                p.z = lockPos.z;
                p.y += dPos.y;

                _rigidbody.MovePosition(p);
                _rigidbody.MoveRotation(_ladderSnapRotation);
            }
            else
            {
                _rigidbody.MovePosition(_rigidbody.position + dPos);
            }
            return;
        }

        if (_currentState == PlayerState.PushPull && _pushPullNoInput)
        {
            _rigidbody.MoveRotation(_rigidbody.rotation * _animator.deltaRotation);
            return;
        }

        dPos.y = 0f;
        _rigidbody.MovePosition(_rigidbody.position + dPos);
        _rigidbody.MoveRotation(_rigidbody.rotation * _animator.deltaRotation);

        if (_currentState == PlayerState.PushPull && _pulledRb != null)
        {
            Quaternion deltaRot = _animator.deltaRotation;
            _grabOffset = deltaRot * _grabOffset;
        }
    }

    private void HandleGaze()
    {
        if (gazeStart == null || gazeEnd == null) return;

        int count = Physics.OverlapCapsuleNonAlloc(
            gazeStart.position,
            gazeEnd.position,
            gazeRadius,
            _overlapResult,
            gazeLayerMask,
            QueryTriggerInteraction.Ignore
        );

        Transform target = null;
        float minDist = Single.MaxValue;

        for (int i = 0; i < count; ++i)
        {
            Collider result = _overlapResult[i];
            float dist = (transform.position - result.transform.position).sqrMagnitude;
            if (dist < minDist)
            {
                target = result.transform;
                minDist = dist;
            }
        }

        _currentGazeTarget = target;
    }

    [SerializeField] private float angleMul = 2f, anglePow = 1f;

    private void HandleMovement(float mul = 1f)
    {
        if (cam == null) cam = Camera.main;

        Vector2 vTmp = _inputActions.Default.Movement.ReadValue<Vector2>();
        _joystick = Vector2.MoveTowards(_joystick, vTmp, Time.deltaTime * 4.0f);
        vTmp = _joystick * (_inputActions.Default.Walk.IsPressed() ? speedRun : speedWalk) * mul;

        Vector3 vf1 = transform.forward.x0z();
        Vector3 vf2 = cam.transform.forward.x0z();
        Quaternion qTmp = Quaternion.FromToRotation(vf1, vf2);
        vTmp = (qTmp * vTmp.toX0Z()).xz();

        var h = Mathf.Atan2(vTmp.x, vTmp.y) * angleMul;
        h = Mathf.Abs(Mathf.Pow(h, anglePow)) * Mathf.Sign(h); 

        var v = vTmp.magnitude;

        _animator.SetFloat(Horizontal, h, 0.1f, Time.deltaTime);
        _animator.SetFloat(Vertical, v, 0.1f, Time.deltaTime);
    }

    private Vector3 GetGrabAnchorWorld()
    {
        return grabAnchor != null ? grabAnchor.position : _rigidbody.position;
    }

    private void HandleGrab()
    {
        if (!(_inputActions.Default.Action.IsPressed()
              && _currentGazeTarget != null
              && _currentGazeTarget.TryGetComponent<PullPushable>(out var p)))
            return;

        if (_currentState == PlayerState.PushPull)
            return;

        Rigidbody targetRb = p.GetComponent<Rigidbody>();
        if (targetRb == null)
            return;

        Vector3 playerPos = transform.position;
        Vector3 objectPos = targetRb.position;

        float dist = Vector3.Distance(
            new Vector3(playerPos.x, 0f, playerPos.z),
            new Vector3(objectPos.x, 0f, objectPos.z));

        if (dist > grabMaxInitialDistance)
            return;

        if (useStrictGrabStartDistance && !IsWithinStrictGrabStartDistance(p))
            return;

        _animator.SetBool(IsPulling, true);
        _currentState = PlayerState.PushPull;
        _currentPullPushable = p;
        _pulledRb = targetRb;
        _pushPullNoInput = false;

        _grabOffset = objectPos - playerPos;
        _grabOffset.y = 0f;

        if (_grabOffset.sqrMagnitude > 0.0001f)
            transform.forward = _grabOffset.normalized;

        if (grabClampVelocityOnGrab > 0f)
        {
            _pulledRb.linearVelocity = Vector3.ClampMagnitude(_pulledRb.linearVelocity, grabClampVelocityOnGrab);
            _pulledRb.angularVelocity = Vector3.ClampMagnitude(_pulledRb.angularVelocity, grabClampVelocityOnGrab);
        }

        _savedPulledConstraints = _pulledRb.constraints;
        if (freezeObjectRotationWhileGrabbing)
            _pulledRb.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        _currentPullJoint = p.gameObject.AddComponent<SpringJoint>();
        _currentPullJoint.connectedBody = _rigidbody;

        _currentPullJoint.autoConfigureConnectedAnchor = false;
        Vector3 connectedWorld = GetGrabAnchorWorld();
        _currentPullJoint.connectedAnchor = transform.InverseTransformPoint(connectedWorld);

        Vector3 objectAnchorWorld = targetRb.ClosestPointOnBounds(connectedWorld);
        _currentPullJoint.anchor = p.transform.InverseTransformPoint(objectAnchorWorld);

        _currentPullJoint.enableCollision = true;
        _currentPullJoint.minDistance = 0f;
        _currentPullJoint.maxDistance = grabDistance;
        _currentPullJoint.spring = grabSpring;
        _currentPullJoint.damper = grabDamper;
        _currentPullJoint.massScale = 1f;
        _currentPullJoint.connectedMassScale = 1f;

        if (_pushPullIK != null)
        {
            _pushPullIK.ClearTarget();

            PushPullGripPoints grips = p.GetComponent<PushPullGripPoints>();
            if (grips == null) grips = p.GetComponentInChildren<PushPullGripPoints>();

            if (grips != null &&
                grips.TryGetBestPair(transform.position, out Transform lGrip, out Transform rGrip))
            {
                _pushPullIK.SetGripTargets(lGrip, rGrip);
            }
        }
    }

    private void ReleaseGrab()
    {
        _animator.SetBool(IsPulling, false);
        _currentState = PlayerState.Movement;
        _pushPullNoInput = false;

        if (_pulledRb != null)
        {
            _pulledRb.constraints = _savedPulledConstraints;

            Vector3 lv = _pulledRb.linearVelocity;
            lv.x = 0f;
            lv.z = 0f;
            _pulledRb.linearVelocity = lv;
            _pulledRb.angularVelocity = Vector3.zero;
        }

        _pulledRb = null;
        _currentPullPushable = null;

        if (_currentPullJoint != null)
        {
            Destroy(_currentPullJoint);
            _currentPullJoint = null;
        }

        if (_pushPullIK != null)
            _pushPullIK.ClearTarget();
    }

    private void HandlePushPull()
    {
        if (_inputActions.Default.Action.IsPressed() == false)
        {
            ReleaseGrab();
            return;
        }

        if (_currentPullPushable == null || _currentPullJoint == null || _pulledRb == null)
        {
            ReleaseGrab();
            return;
        }

        UpdatePullJointAnchors();

        if (faceObjectWhilePulling)
            FaceObjectSmooth(_currentPullPushable.transform);

        Vector2 input = _inputActions.Default.Movement.ReadValue<Vector2>();
        _pushPullNoInput = input.sqrMagnitude < 0.0001f;

        if (_pushPullNoInput)
        {
            Vector3 lv = _pulledRb.linearVelocity;
            lv.x = 0f;
            lv.z = 0f;
            _pulledRb.linearVelocity = lv;
            _pulledRb.angularVelocity = Vector3.zero;

            _animator.SetFloat(Horizontal, 0f);
            _animator.SetFloat(Vertical, 0f);
            return;
        }

        _joystick = Vector2.MoveTowards(_joystick, input, Time.deltaTime * 4.0f);

        if (cam == null) cam = Camera.main;

        Vector3 camForward = cam.transform.forward; camForward.y = 0f; camForward.Normalize();
        Vector3 camRight = cam.transform.right; camRight.y = 0f; camRight.Normalize();

        Vector3 worldDir = camForward * _joystick.y + camRight * _joystick.x;
        Vector3 localDir = transform.InverseTransformDirection(worldDir);

        float rawH = localDir.x;
        float rawV = localDir.z;

        float mag = Mathf.Sqrt(rawH * rawH + rawV * rawV);
        if (mag > 1f) { rawH /= mag; rawV /= mag; }

        _animator.SetFloat(Horizontal, rawH, 0.02f, Time.deltaTime);
        _animator.SetFloat(Vertical, rawV, 0.02f, Time.deltaTime);

        Vector3 rbVel = _pulledRb.linearVelocity;
        Vector3 planar = new Vector3(rbVel.x, 0f, rbVel.z);
        if (planar.magnitude > pulledMaxPlanarSpeed)
        {
            planar = planar.normalized * pulledMaxPlanarSpeed;
            _pulledRb.linearVelocity = new Vector3(planar.x, rbVel.y, planar.z);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (_bodyCollider != null)
        {
            Bounds b = _bodyCollider.bounds;
            Vector3 p = new Vector3(b.center.x, b.min.y + groundCheckOffsetUp, b.center.z);

            Gizmos.color = _isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(p, groundCheckRadius);
        }
    }

    private void FaceObjectSmooth(Transform obj)
    {
        Vector3 toObj = obj.position - transform.position;
        toObj.y = 0f;
        if (toObj.sqrMagnitude < 0.0001f) return;

        Quaternion targetRot = Quaternion.LookRotation(toObj.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, faceTurnSpeedDeg * Time.deltaTime);
    }

    private void HandleLadderEnter()
    {
        if (!_inputActions.Default.Action.WasPressedThisFrame())
            return;

        if (_currentGazeTarget == null)
            return;

        Ladder ladder = _currentGazeTarget.GetComponent<Ladder>();
        if (ladder == null)
            ladder = _currentGazeTarget.GetComponentInParent<Ladder>();

        if (ladder == null || ladder.snapPoint == null)
            return;

        _currentLadder = ladder;
        _currentState = PlayerState.Ladder;
        _isSnappingToLadder = true;
        _ladderSnapTarget = ladder.snapPoint.position;
        Vector3 toLadder = ladder.transform.position - ladder.snapPoint.position;
        toLadder.y = 0f;
        if (toLadder.sqrMagnitude < 0.0001f)
        {
            toLadder = -ladder.snapPoint.forward;
            toLadder.y = 0f;
        }

        if (toLadder.sqrMagnitude < 0.0001f)
            toLadder = transform.forward;

        _ladderSnapRotation = Quaternion.LookRotation(toLadder.normalized, Vector3.up);
        _rigidbody.useGravity = false;
        _rigidbody.linearVelocity = Vector3.zero;
        _rigidbody.angularVelocity = Vector3.zero;
        _rigidbody.constraints |= RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;

        _animator.SetBool(IsOnLadder, true);
        _animator.SetFloat(LadderSpeed, 0f);

        if (_ladderIK != null)
            _ladderIK.SetLadder(_currentLadder);
    }

    private void HandleLadder()
    {
        if (_isSnappingToLadder)
        {
            SnapToLadder();
            return;
        }

        float verticalInput = _inputActions.Default.Movement.ReadValue<Vector2>().y;
        _animator.SetFloat(LadderSpeed, verticalInput * ladderClimbSpeed, 0.1f, Time.deltaTime);

        if (_currentLadder != null)
        {
            float playerY = transform.position.y;
            float topY = _currentLadder.topPoint.position.y;
            float bottomY = _currentLadder.bottomPoint.position.y;

            if (playerY >= topY && verticalInput > 0.1f)
            {
                ExitLadder();
                return;
            }

            if (playerY <= bottomY && verticalInput < -0.1f)
            {
                ExitLadder();
                return;
            }
        }

        if (_inputActions.Default.Action.WasPressedThisFrame())
            ExitLadder();
    }

    private void SnapToLadder()
    {
        Vector3 currentPos = transform.position;
        Vector3 targetPos = _ladderSnapTarget;

        transform.position = Vector3.MoveTowards(currentPos, targetPos, ladderSnapSpeed * Time.deltaTime);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, _ladderSnapRotation, 360f * Time.deltaTime);

        if (Vector3.Distance(currentPos, targetPos) < 0.02f)
        {
            transform.position = targetPos;
            transform.rotation = _ladderSnapRotation;
            _isSnappingToLadder = false;
            _rigidbody.position = targetPos;
            _rigidbody.rotation = _ladderSnapRotation;
        }
    }

    private void ExitLadder()
    {
        _currentState = PlayerState.Movement;
        _currentLadder = null;
        _isSnappingToLadder = false;

        _rigidbody.useGravity = true;

        _rigidbody.constraints &= ~RigidbodyConstraints.FreezePositionX;
        _rigidbody.constraints &= ~RigidbodyConstraints.FreezePositionZ;

        _animator.SetBool(IsOnLadder, false);
        if (_ladderIK != null)
            _ladderIK.SetLadder(null);
        _animator.SetFloat(LadderSpeed, 0f);
    }
}