using UnityEngine;

public class PushPullGripPoints : MonoBehaviour
{
    [System.Serializable]
    public class GripPair
    {
        public Transform left;
        public Transform right;
    }

    [Header("Pairs by local face")]
    public GripPair posZ; 
    public GripPair negZ;
    public GripPair posX; 
    public GripPair negX; 

    public bool TryGetBestPair(Vector3 playerWorldPos, out Transform left, out Transform right)
    {
        left = null;
        right = null;

        Vector3 local = transform.InverseTransformPoint(playerWorldPos);

        float ax = Mathf.Abs(local.x);
        float az = Mathf.Abs(local.z);

        GripPair pair;
        if (az >= ax)
            pair = local.z >= 0f ? posZ : negZ;
        else
            pair = local.x >= 0f ? posX : negX;

        if (pair == null || pair.left == null || pair.right == null)
            return false;

        left = pair.left;
        right = pair.right;
        return true;
    }

    private void OnDrawGizmos()
    {
        DrawPair(posZ, Color.green);
        DrawPair(negZ, Color.yellow);
        DrawPair(posX, Color.cyan);
        DrawPair(negX, Color.magenta);
    }

    private void DrawPair(GripPair p, Color c)
    {
        if (p == null) return;
        Gizmos.color = c;
        if (p.left) Gizmos.DrawSphere(p.left.position, 0.02f);
        if (p.right) Gizmos.DrawSphere(p.right.position, 0.02f);
        if (p.left && p.right) Gizmos.DrawLine(p.left.position, p.right.position);
    }
}