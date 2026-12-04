using UnityEngine;

// A pickup that animates with arithmetic: no clip, no Animator.
// The spin is in degrees a second (the same speed at 30 fps as at 120), the bob is a sine
// (it turns round on its own), and bobPhase keeps a row of coins out of step.
public class PickupSpin : MonoBehaviour
{
    [SerializeField] Transform visual;
    [SerializeField] float degreesPerSecond = 90f;   // once round every 4 s
    [SerializeField] float bobHeight = 0.12f;        // metres
    [SerializeField] float bobSpeed = 1.5f;          // bobs a second
    public float bobPhase;                           // radians, set per coin by the level

    Vector3 rest;

    void Awake() => rest = visual.localPosition;

    void Update()
    {
        visual.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.Self);
        float bob = Mathf.Sin(Time.time * bobSpeed * 2f * Mathf.PI + bobPhase) * bobHeight;
        visual.localPosition = rest + new Vector3(0f, bob, 0f);
    }
}
