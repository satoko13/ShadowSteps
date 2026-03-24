using UnityEngine;

[RequireComponent(typeof(Animator))]
public class FootPlacementIK : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Animator animator;

    [Header("Ground")]
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private float rayStartHeight = 0.6f;
    [SerializeField] private float rayLength = 1.6f;
    [SerializeField] private float footOffset = 0.03f;

    [Header("Weights")]
    [SerializeField, Range(0f, 1f)] private float leftPosWeight = 1f;
    [SerializeField, Range(0f, 1f)] private float rightPosWeight = 1f;
    [SerializeField, Range(0f, 1f)] private float rotWeight = 0f; 

    [Header("Per-foot tweak")]
    [SerializeField] private float leftExtraLift = 0f;
    [SerializeField] private float rightExtraLift = 0f;

    [SerializeField] private float plantStart = 0.18f;
    [SerializeField] private float plantEnd = 0.02f;

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (animator == null) return;

        SolveFoot(AvatarIKGoal.LeftFoot, HumanBodyBones.LeftFoot, leftPosWeight, leftExtraLift);
        SolveFoot(AvatarIKGoal.RightFoot, HumanBodyBones.RightFoot, rightPosWeight, rightExtraLift);
    }

    private void SolveFoot(AvatarIKGoal goal, HumanBodyBones bone, float posW, float extraLift)
    {
        Transform foot = animator.GetBoneTransform(bone);
        if (foot == null)
        {
            animator.SetIKPositionWeight(goal, 0f);
            animator.SetIKRotationWeight(goal, 0f);
            return;
        }

        Vector3 origin = foot.position + Vector3.up * rayStartHeight;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayLength, groundMask, QueryTriggerInteraction.Ignore))
        {
            Vector3 targetPos = hit.point + hit.normal * footOffset + Vector3.up * extraLift;

            float footToGround = Mathf.Max(0f, foot.position.y - hit.point.y);
            float plant01 = Mathf.InverseLerp(plantStart, plantEnd, footToGround); 
            float finalPosW = posW * plant01;

            animator.SetIKPositionWeight(goal, finalPosW);
            animator.SetIKRotationWeight(goal, 0f);
            animator.SetIKPosition(goal, targetPos);

            if (rotWeight > 0.001f)
            {
                Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, hit.normal).normalized;
                if (fwd.sqrMagnitude < 0.001f) fwd = transform.forward;
                animator.SetIKRotation(goal, Quaternion.LookRotation(fwd, hit.normal));
            }
        }
        else
        {
            animator.SetIKPositionWeight(goal, 0f);
            animator.SetIKRotationWeight(goal, 0f);
        }
    }
}