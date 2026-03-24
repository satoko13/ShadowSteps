using UnityEngine;

public class LightFlicker : MonoBehaviour
{
    public Light lightSource;
    public float minIntensity = 0.5f;
    public float maxIntensity = 1.5f;
    public float flickerSpeed = 0.1f; // швидкість змін

    void Update()
    {
        if (lightSource != null)
        {
            lightSource.intensity = Random.Range(minIntensity, maxIntensity);
        }
    }
}