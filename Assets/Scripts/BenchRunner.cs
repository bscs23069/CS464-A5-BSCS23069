using System.Collections;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

// How I measured, in a development build: start the build with  -bench -benchOut <folder>  and it
// plays each level for itself. It waits out the 2 s intro, then walks the player onto every coin in
// turn (0.4 s apart) while recording each frame: its time, the batches, the GC bytes it allocated
// and whether a garbage collection ran. Everything is written into arrays made beforehand, so the
// recording itself allocates nothing. The vsync is off while it runs, so a frame's time is its cost.
// It also saves the README's screenshots. In a normal run it does nothing.
public class BenchRunner : MonoBehaviour
{
    const int Capacity = 200000;
    const float Seconds = 8f, CoinEvery = 0.4f;

    readonly float[] ms = new float[Capacity];
    readonly long[] batchCount = new long[Capacity], gcBytes = new long[Capacity];
    readonly byte[] level = new byte[Capacity], collected = new byte[Capacity], pickup = new byte[Capacity];
    int n;
    string outDir;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        int at = System.Array.IndexOf(args, "-bench");
        if (at < 0) return;
        var go = new GameObject("BenchRunner");
        DontDestroyOnLoad(go);
        var b = go.AddComponent<BenchRunner>();
        int o = System.Array.IndexOf(args, "-benchOut");
        b.outDir = o >= 0 && o + 1 < args.Length ? args[o + 1] : Application.persistentDataPath;
    }

    IEnumerator Start()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        Directory.CreateDirectory(outDir);
        var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        var gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");

        for (int l = 1; l <= 5; l++)
        {
            SceneManager.LoadScene(l);
            yield return null;
            yield return new WaitForSecondsRealtime(2.2f);   // the intro: the sun is up and the door open
            // a picture of the level in its own light, from near the goal and its lamp, without the overlay
            var body = GameObject.FindGameObjectWithTag("Player").GetComponent<Rigidbody>();
            var goal = GameObject.Find("Goal").transform.position;
            Vector3 home = body.position;
            body.position = goal + new Vector3(0f, 1.05f, -7f);
            body.linearVelocity = Vector3.zero;
            var stats = FindAnyObjectByType<FrameStats>(FindObjectsInactive.Include);
            stats.transform.root.gameObject.SetActive(false);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, $"level-{l}.png"));
            yield return null; yield return null;
            stats.transform.root.gameObject.SetActive(true);
            body.position = home;
            body.linearVelocity = Vector3.zero;
            yield return new WaitForSecondsRealtime(0.5f);

            var coins = FindObjectsByType<Coin>(FindObjectsSortMode.None);
            System.Array.Sort(coins, (a, b) => a.transform.position.z.CompareTo(b.transform.position.z));
            var player = GameObject.FindGameObjectWithTag("Player").GetComponent<Rigidbody>();
            int nextCoin = 0;
            float start = Time.realtimeSinceStartup, nextMove = start + CoinEvery;
            int gcs = System.GC.CollectionCount(0);
            bool shot = false;
            yield return null;
            while (Time.realtimeSinceStartup - start < Seconds && n < Capacity)
            {
                bool moved = false;
                if (Time.realtimeSinceStartup >= nextMove && nextCoin < coins.Length)
                {
                    nextMove += CoinEvery;
                    var c = coins[nextCoin++];
                    if (c != null && c.gameObject.activeInHierarchy)
                    {
                        player.position = c.transform.position;
                        player.linearVelocity = Vector3.zero;
                        moved = true;
                    }
                }
                yield return null;
                int now = System.GC.CollectionCount(0);
                ms[n] = Time.unscaledDeltaTime * 1000f;
                batchCount[n] = batches.LastValue;
                gcBytes[n] = gcAlloc.LastValue;
                level[n] = (byte)l;
                collected[n] = (byte)(now - gcs);
                pickup[n] = (byte)(moved ? 1 : 0);
                gcs = now;
                n++;
            }
            // the overlay's picture, taken after the recording so the capture isn't one of the measured frames
            if (l == 1 && !shot)
            {
                shot = true;
                yield return new WaitForSecondsRealtime(0.5f);
                ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "build-framestats.png"));
                yield return null; yield return null;
            }
        }
        batches.Dispose();
        gcAlloc.Dispose();

        var sb = new StringBuilder("level,ms,batches,gc_bytes,gc_collections,teleported\n");
        for (int i = 0; i < n; i++)
            sb.Append(level[i]).Append(',').Append(ms[i].ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)).Append(',')
              .Append(batchCount[i]).Append(',').Append(gcBytes[i]).Append(',').Append(collected[i]).Append(',').Append(pickup[i]).Append('\n');
        File.WriteAllText(Path.Combine(outDir, "frames.csv"), sb.ToString());
        Application.Quit();
    }
}
