using UnityEngine;
using UnityEngine.InputSystem;

// The door at each level's start. The script decides WHEN (the E key in range, the level intro,
// and closing 1.5 s after you've walked away); the Animator Controller decides HOW: the swing,
// its ease and its overshoot live in the Door_Open and Door_Close clips, not in C#.
public class Door : MonoBehaviour
{
    static readonly int OpenId = Animator.StringToHash("Open");   // hashed once, not on every call

    [SerializeField] Animator animator;
    [SerializeField] AudioSource source;
    [SerializeField] AudioClip openClip, shutClip;
    [SerializeField] float range = 3f;
    [SerializeField] float closeDelay = 1.5f;   // long enough to walk through
    [SerializeField] GameObject prompt;         // "E" over the door

    Transform player;
    float leftAt = -1f;

    public bool IsOpen { get; private set; }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    // the one place the parameter is written: the E key, the intro, the auto-close all come here
    public void SetOpen(bool value)
    {
        IsOpen = value;
        leftAt = -1f;
        animator.SetBool(OpenId, value);
    }

    void Update()
    {
        if (player == null) return;
        bool near = (player.position - transform.position).sqrMagnitude < range * range;
        prompt.SetActive(near && !IsOpen);

        var kb = Keyboard.current;
        if (near && kb != null && kb.eKey.wasPressedThisFrame && !PauseMenu.IsPaused)
            SetOpen(!IsOpen);

        if (!IsOpen) return;
        if (near) { leftAt = -1f; return; }
        if (leftAt < 0f) leftAt = Time.time;
        else if (Time.time - leftAt >= closeDelay) SetOpen(false);
    }

    // Animation Event, one in each clip: the latch and the thud are the clips' frames, not the script's
    public void DoorSound(string id)
    {
        source.PlayOneShot(id == "door-open" ? openClip : shutClip);
    }
}
