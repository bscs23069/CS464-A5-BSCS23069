using TMPro;
using Unity.Profiling;
using UnityEngine;

// The overlay on the HUD of a development build: the frame time, the batches and the GC bytes,
// each line read from a counter the Profiler already tracks. The names must be spelt exactly:
// a misspelt one reads 0 with no error. "GC Allocated In Frame" only exists in the Editor and
// Development Builds, so in a release build the overlay switches itself off.
// The label is rebuilt four times a second with SetText's number arguments, which don't allocate,
// so the overlay isn't the allocation it measures.
public class FrameStats : MonoBehaviour
{
    [SerializeField] TMP_Text label;
    [SerializeField] float interval = 0.25f;   // four labels a second

    ProfilerRecorder batches, gcAlloc;
    float sum, worst, next;
    int frames;
    long gcMost;

    void Awake()
    {
        if (!Debug.isDebugBuild) gameObject.SetActive(false);
    }

    void OnEnable()
    {
        batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
    }

    void OnDisable()
    {
        batches.Dispose();
        gcAlloc.Dispose();
    }

    void Update()
    {
        float ms = Time.unscaledDeltaTime * 1000f;
        sum += ms;
        frames++;
        if (ms > worst) worst = ms;
        if (gcAlloc.LastValue > gcMost) gcMost = gcAlloc.LastValue;

        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + interval;
        // the average and the worst frame of the last quarter second, and the most a frame allocated in it
        label.SetText("Frame {0:1} ms  (worst {1:1})\nBatches {2}\nGC {3} B in a frame", sum / frames, worst, batches.LastValue, gcMost);
        sum = 0f; frames = 0; worst = 0f; gcMost = 0;
    }
}
