using UnityEngine;

public class PlayerFootsteps : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private Animator animator;

    [Header("Footstep Clips")]
    [SerializeField] private AudioClip[] footstepClips;

    [Header("Sound Randomize")]
    [SerializeField] private Vector2 volumeRange = new Vector2(0.85f, 1f);
    [SerializeField] private Vector2 pitchRange = new Vector2(0.98f, 1.02f);

    [Header("Checks")]
    [SerializeField] private bool requireGrounded = true;
    [SerializeField] private float minDeltaToPlay = 0.0001f;

    [Header("Timing")]
    [SerializeField] private float minStepInterval = 0.12f;

    private bool _hasIsGroundedParam;
    private float _lastStepTime = -999f;
    private int _nextClipIndex = 0;

    private void Awake()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (animator == null) animator = GetComponent<Animator>();

        if (animator != null)
        {
            foreach (var p in animator.parameters)
            {
                if (p.name == "IsGrounded" && p.type == AnimatorControllerParameterType.Bool)
                {
                    _hasIsGroundedParam = true;
                    break;
                }
            }
        }
    }

    public void PlayFootstep()
    {
        if (audioSource == null) return;
        if (footstepClips == null || footstepClips.Length == 0) return;
        if (Time.time - _lastStepTime < minStepInterval) return;

        if (requireGrounded && animator != null && _hasIsGroundedParam && !animator.GetBool("IsGrounded"))
            return;

        if (animator != null && minDeltaToPlay > 0f)
        {
            Vector3 d = animator.deltaPosition;
            d.y = 0f;
            if (d.magnitude < minDeltaToPlay) return;
        }
        AudioClip clip = footstepClips[_nextClipIndex];
        _nextClipIndex = (_nextClipIndex + 1) % footstepClips.Length;

        float volume = Random.Range(volumeRange.x, volumeRange.y);
        float pitch = Random.Range(pitchRange.x, pitchRange.y);

        audioSource.pitch = pitch;
        audioSource.PlayOneShot(clip, volume);

        _lastStepTime = Time.time;
    }
}