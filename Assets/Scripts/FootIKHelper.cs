using System;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class FootIKHelper : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Animator animator;

    [Header("Enable")]
    [Tooltip("")]
    [SerializeField] private bool enableOnlyWhilePulling = false;
    [SerializeField] private string pullingParam = "IsPulling";

    [Header("Ground")]
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private float rayStartHeight = 0.6f;
    [SerializeField] private float rayLength = 2.0f;
    [SerializeField] private float footOffset = 0.03f;

    [Header("Right foot only fix")]
    [SerializeField] private float rightExtraLift = 0.10f;
    [SerializeField, Range(0f, 1f)] private float rightPosWeight = 1f;

    [Header("Safety clamp")]
    [Tooltip("")]
    [SerializeField] private float minRightFootWorldY = 0.02f;

    [Header("Blend")]
    [SerializeField] private float blendSpeed = 10f;

    [SerializeField] private bool active = true;
    [SerializeField] private Quaternion feetRotFix;

    [Serializable]
    public class Foot
    {
        public HumanBodyBones bone;
        public AvatarIKGoal ik;
        public bool isGrounded;
    }

    [SerializeField] private Foot[] feet;

    private float _w;
    private int _pullingHash;

    public void SetIsGrounded(int footIndex)
    {
        feet[footIndex].isGrounded = true;
    }

    public void SetIsNotGrounded(int footIndex)
    {
        feet[footIndex].isGrounded = false;
    }

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        _pullingHash = Animator.StringToHash(pullingParam);
    }

    private void Update()
    {
        float target = active ? 1f : 0f;
        _w = Mathf.MoveTowards(_w, target, blendSpeed * Time.deltaTime);
    }

    private void OnAnimatorIK(int layerIndex)
    {
        Debug.Log("OnAnimatorIK called");
        if (animator == null) return;

        foreach (var f in feet)
        {
            Transform foot = animator.GetBoneTransform(f.bone);
            if (foot == null) continue;

            Vector3 origin = foot.position + Vector3.up * rayStartHeight;

            if (f.isGrounded &&
                Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayLength, groundMask, QueryTriggerInteraction.Ignore))
            {
                Vector3 targetPos = hit.point + hit.normal * footOffset;
                var tmp = targetPos.y > foot.position.y ? 1 : 0;
                animator.SetIKPositionWeight(f.ik, tmp);
                animator.SetIKRotationWeight(f.ik, tmp);

                animator.SetIKPosition(f.ik, targetPos);
                animator.SetIKRotation(f.ik, Quaternion.FromToRotation(Vector3.up, hit.normal) * foot.rotation *feetRotFix);
            }
            else
            {
                animator.SetIKRotationWeight(f.ik, 0f);
                animator.SetIKRotationWeight(f.ik, 0f);
            }
        }
    }
}