using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PushPullIKHelper : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float posWeight = 1f;
    [SerializeField] private float rotWeight = 0.55f;
    [SerializeField] private float blendSpeed = 10f;

    private Transform _leftGrip;
    private Transform _rightGrip;
    private bool _active;
    private float _w;

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
    }

    public void SetGripTargets(Transform leftGrip, Transform rightGrip)
    {
        _leftGrip = leftGrip;
        _rightGrip = rightGrip;
        _active = (_leftGrip != null && _rightGrip != null);
    }

    public void ClearTarget()
    {
        _active = false;
        _leftGrip = null;
        _rightGrip = null;
    }

    private void Update()
    {
        float target = _active ? 1f : 0f;
        _w = Mathf.MoveTowards(_w, target, blendSpeed * Time.deltaTime);
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (animator == null) return;

        float pW = _w * posWeight;
        float rW = _w * rotWeight;

        animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, pW);
        animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, rW);
        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, pW);
        animator.SetIKRotationWeight(AvatarIKGoal.RightHand, rW);

        if (_w <= 0.001f || _leftGrip == null || _rightGrip == null) return;

        animator.SetIKPosition(AvatarIKGoal.LeftHand, _leftGrip.position);
        animator.SetIKRotation(AvatarIKGoal.LeftHand, _leftGrip.rotation);

        animator.SetIKPosition(AvatarIKGoal.RightHand, _rightGrip.position);
        animator.SetIKRotation(AvatarIKGoal.RightHand, _rightGrip.rotation);
    }
}