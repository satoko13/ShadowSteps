using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class PullPushable : MonoBehaviour
{
    private Rigidbody _rigidbody;
    private Collider _collider;

    public Rigidbody Rigidbody => _rigidbody;
    public Collider Collider => _collider;

    private void Awake()
    {
        
    }
}