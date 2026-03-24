using UnityEngine;

public class Ladder : MonoBehaviour
{
    [Tooltip("Punkt, gdzie stanąć przed wspinaniem")]
    public Transform snapPoint;

    [Tooltip("Dół drabiny")]
    public Transform bottomPoint;

    [Tooltip("Szczyt drabiny")]
    public Transform topPoint;

    [Tooltip("Środek drabiny wzdłuż osi XZ")]
    public Transform centerPoint;

    [Header("Rungs (Szczeble)")]
    [Tooltip("Odległość między szczeblami")]
    public float rungSpacing = 0.3f;

    [Tooltip("Wysokość pierwszego szczebla od bottomPoint")]
    public float firstRungOffset = 0.15f;

    [Tooltip("Odległość rąk od środka drabiny (lewo/prawo)")]
    public float handWidth = 0.15f;

    [Tooltip("Przesunięcie rąk od drabiny (jak daleko od powierzchni)")]
    public float handForwardOffset = 0.05f;
    public float GetNearestRungY(float worldY)
    {
        float bottomY = bottomPoint.position.y + firstRungOffset;
        float topY = topPoint.position.y;
        float relative = worldY - bottomY;
        int rungIndex = Mathf.RoundToInt(relative / rungSpacing);
        rungIndex = Mathf.Max(0, rungIndex);

        float rungY = bottomY + rungIndex * rungSpacing;
        return Mathf.Clamp(rungY, bottomY, topY);
    }
}