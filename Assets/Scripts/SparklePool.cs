using System.Collections.Generic;
using UnityEngine;

// Make once, move after. A coin used to Instantiate its sparkle and Destroy itself: an allocation on
// every pickup, and the first one of a level was the worst frame. Now the sparkles are made at Start,
// a pickup rents one off the free stack and moves it, and it comes back when it has finished:
// nothing is destroyed, so nothing is collected.
public class SparklePool : MonoBehaviour
{
    public static SparklePool Instance { get; private set; }

    [SerializeField] ParticleSystem prefab;   // Stop Action: Callback, so it says when it's done
    [SerializeField] int prewarm = 6;         // more than are ever alive at once: a sparkle lasts 0.6 s

    readonly Stack<ParticleSystem> free = new Stack<ParticleSystem>();

    void Awake()
    {
        Instance = this;
        for (int i = 0; i < prewarm; i++) free.Push(Make());
    }

    ParticleSystem Make()
    {
        var p = Instantiate(prefab, transform);
        p.GetComponent<PooledSparkle>().pool = this;
        p.gameObject.SetActive(false);
        return p;
    }

    public void Play(Vector3 at)
    {
        ParticleSystem item = free.Count > 0 ? free.Pop() : Make();
        item.transform.position = at;
        item.gameObject.SetActive(true);
        item.Play();
    }

    public void Return(ParticleSystem item)
    {
        item.gameObject.SetActive(false);
        free.Push(item);
    }
}
