using System.Collections;
using UnityEngine;

// The first two seconds: the level opens rather than appears. The sun comes up from 0 to the
// intensity LevelLighting set in Awake, and the door opens on its own, through the same SetOpen
// the player's E key uses. Both are coroutines, so they don't hold the frame: you can move at once.
public class LevelIntro : MonoBehaviour
{
    [SerializeField] Light sun;
    [SerializeField] Door door;
    [SerializeField] float sunSeconds = 1.5f;
    [SerializeField] float doorAtSeconds = 0.9f;

    void Start()
    {
        StartCoroutine(SunRise());
        StartCoroutine(OpenDoor());
    }

    IEnumerator SunRise()
    {
        float target = sun.intensity;
        for (float t = 0f; t < sunSeconds; t += Time.deltaTime)
        {
            sun.intensity = target * Mathf.SmoothStep(0f, 1f, t / sunSeconds);
            yield return null;
        }
        sun.intensity = target;
    }

    IEnumerator OpenDoor()
    {
        yield return new WaitForSeconds(doorAtSeconds);
        door.SetOpen(true);
    }
}
