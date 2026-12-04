using UnityEngine;

public class Coin : MonoBehaviour
{
    [SerializeField] int value = 1;
    [SerializeField] AudioClip sound;

    bool collected;

    // the spin and the bob are PickupSpin's, on the coin's Visual child

    void OnTriggerEnter(Collider other)
    {
        // the built-in Player tag, and tags are case-sensitive
        if (collected || !other.CompareTag("Player"))
            return;

        collected = true;
        GameManager.Instance.AddScore(value);

        // the sound plays on the SfxPlayer and the sparkle comes from the pool, so neither goes with the coin
        SfxPlayer.Instance.Play(sound);
        SparklePool.Instance.Play(transform.position);
        gameObject.SetActive(false);   // switched off, not destroyed: nothing for the garbage collector
    }
}
