using UnityEngine;

public class LadderIKHelper : MonoBehaviour
{
    [Range(0f, 1f)]
    public float handIKWeight = 0.5f;

    [Tooltip("Przesuwanie rąk bliżej drabiny")]
    public float handForwardOffset = 0.1f;

    private Animator _animator;
    private Ladder _currentLadder;
    private bool _isOnLadder;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    public void SetLadder(Ladder ladder)
    {
        _currentLadder = ladder;
        _isOnLadder = ladder != null;
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (!_isOnLadder || _currentLadder == null)
        {
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
            _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
            return;
        }

        Vector3 centerPos = _currentLadder.centerPoint.position;

      
        Vector3 toPlayer = transform.position - centerPos;
        toPlayer.y = 0f;
        toPlayer.Normalize();

        Vector3 leftHandBone = _animator.GetBoneTransform(HumanBodyBones.LeftHand).position;
        Vector3 rightHandBone = _animator.GetBoneTransform(HumanBodyBones.RightHand).position;
        float ladderDepth = Vector3.Dot(centerPos, toPlayer);

        float leftDepthDiff = Vector3.Dot(leftHandBone, toPlayer) - ladderDepth;
        Vector3 leftHandPos = leftHandBone - toPlayer * leftDepthDiff + toPlayer * handForwardOffset;

        float rightDepthDiff = Vector3.Dot(rightHandBone, toPlayer) - ladderDepth;
        Vector3 rightHandPos = rightHandBone - toPlayer * rightDepthDiff + toPlayer * handForwardOffset;

        _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, handIKWeight);
        _animator.SetIKPosition(AvatarIKGoal.LeftHand, leftHandPos);

        _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, handIKWeight);
        _animator.SetIKPosition(AvatarIKGoal.RightHand, rightHandPos);
    }
}