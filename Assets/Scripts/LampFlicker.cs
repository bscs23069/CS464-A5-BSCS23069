using UnityEngine;

// A lamp that breathes: Perlin noise is smooth and repeatable, where Random.value would jitter.
// Only on realtime lamps: a baked lamp's light is in the lightmap and can't change.
public class LampFlicker : MonoBehaviour
{
    [SerializeField] Light lamp;
    [SerializeField] float amount = 0.25f;   // ± a quarter of its intensity
    [SerializeField] float speed = 3f;
    [SerializeField] float seed = 7f;

    float baseIntensity;

    void Awake() => baseIntensity = lamp.intensity;

    void Update()
    {
        float noise = Mathf.PerlinNoise(seed, Time.time * speed) * 2f - 1f;
        lamp.intensity = baseIntensity * (1f + noise * amount);
    }
}
