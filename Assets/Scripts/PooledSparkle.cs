using UnityEngine;

// On the sparkle: with Stop Action set to Callback, Unity calls this when the burst has finished,
// and the sparkle goes back to its pool instead of being destroyed.
[RequireComponent(typeof(ParticleSystem))]
public class PooledSparkle : MonoBehaviour
{
    [HideInInspector] public SparklePool pool;

    ParticleSystem ps;

    void Awake() => ps = GetComponent<ParticleSystem>();

    void OnParticleSystemStopped() => pool.Return(ps);
}
