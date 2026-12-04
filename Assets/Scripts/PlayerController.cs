using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float speed = 6f;            // metres per second
    [SerializeField] float jumpHeight = 1.8f;     // metres
    [SerializeField] float fallMultiplier = 2.2f; // extra gravity while falling

    [Header("Jump windows")]
    [SerializeField] float coyoteTime = 0.1f;     // seconds after leaving a ledge
    [SerializeField] float jumpBuffer = 0.12f;    // seconds before landing

    [Header("Landing squash")]
    [SerializeField] Transform body;
    [SerializeField] float squashY = 0.7f;
    [SerializeField] float squashDuration = 0.25f;
    [SerializeField] float minAirTime = 0.1f;

    [Header("Sound")]
    [SerializeField] AudioClip jumpSound;

    // power-ups change this, and the player runs the timer so it outlives the pickup
    public float speedMultiplier = 1f;
    Coroutine boost;
    float noControlUntil;

    Rigidbody rb;
    Transform cam;
    InputAction moveAction;
    InputAction jumpAction;

    Vector3 move;
    bool isGrounded, wasGrounded, jumpQueued, rising;
    float lastGroundedTime = -1f;
    float lastPressedTime = -1f;
    float leftGroundTime;
    Vector3 groundPoint, groundNormal = Vector3.up;
    float squashStart = -1f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.sleepThreshold = 0f; // a sleeping body stops sending OnCollisionStay

        cam = Camera.main.transform;
        moveAction = InputSystem.actions.FindAction("Move");
        jumpAction = InputSystem.actions.FindAction("Jump");
    }

    void Update()
    {
        // Update still runs at a time scale of 0, so ignore the keys while paused or on an end screen
        if (PauseMenu.IsPaused || GameManager.Instance.IsOver)
        {
            move = Vector3.zero;
            return;
        }

        // move relative to the camera, flat on the ground
        Vector2 input = moveAction.ReadValue<Vector2>();
        Vector3 forward = cam.forward;
        forward.y = 0f;
        forward.Normalize();
        Vector3 right = cam.right;
        right.y = 0f;
        right.Normalize();
        move = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);

        // coyote time and jump buffer, both as timestamps
        if (isGrounded && !jumpQueued && !rising)
            lastGroundedTime = Time.time;
        if (jumpAction.WasPressedThisFrame())
            lastPressedTime = Time.time;

        bool canJump = Time.time - lastGroundedTime <= coyoteTime;
        bool wantJump = Time.time - lastPressedTime <= jumpBuffer;
        if (canJump && wantJump)
        {
            jumpQueued = true;
            lastGroundedTime = -1f;
            lastPressedTime = -1f;
        }

        // squash once per real landing. A timer, not a coroutine: StartCoroutine allocated on every landing
        if (!isGrounded && wasGrounded)
            leftGroundTime = Time.time;
        if (isGrounded && !wasGrounded && Time.time - leftGroundTime > minAirTime)
            squashStart = Time.time;
        wasGrounded = isGrounded;
        Squash();
    }

    void FixedUpdate()
    {
        // while a knockback is playing out, don't steer, or the next step would wipe the push
        if (Time.time >= noControlUntil)
        {
            Vector3 m = move * speed * speedMultiplier;
            rb.linearVelocity = new Vector3(m.x, rb.linearVelocity.y, m.z);
        }

        if (jumpQueued)
        {
            jumpQueued = false;
            rising = true;

            // zero the fall first, or a coyote jump comes out short
            Vector3 v = rb.linearVelocity;
            v.y = 0f;
            rb.linearVelocity = v;

            float g = -Physics.gravity.y;
            float v0 = Mathf.Sqrt(2f * g * jumpHeight);
            rb.AddForce(Vector3.up * rb.mass * v0, ForceMode.Impulse);
            SfxPlayer.Instance.Play(jumpSound, 0.7f);
        }
        else if (rising && rb.linearVelocity.y <= 0f)
        {
            rising = false;
        }

        if (rb.linearVelocity.y < 0f)
            rb.AddForce(Physics.gravity * (fallMultiplier - 1f), ForceMode.Acceleration);

        // the collision callbacks after this step set it again
        isGrounded = false;
    }

    // a push steering can't wipe: zero the sideways speed so it throws as far at a run as standing still
    public void Knockback(Vector3 push, float seconds)
    {
        Vector3 v = rb.linearVelocity;
        rb.linearVelocity = new Vector3(0f, v.y, 0f);
        rb.AddForce(push, ForceMode.Impulse);
        noControlUntil = Time.time + seconds;
    }

    // refresh: a second pickup stops the running boost and starts the clock again
    public void BoostSpeed(float multiplier, float duration)
    {
        if (boost != null)
            StopCoroutine(boost);
        boost = StartCoroutine(Boost(multiplier, duration));
    }

    IEnumerator Boost(float multiplier, float duration)
    {
        speedMultiplier = multiplier;
        yield return new WaitForSeconds(duration);
        speedMultiplier = 1f;
        boost = null;
    }

    // after a respawn: no boost, no leftover knockback, standing still
    public void ResetState()
    {
        if (boost != null)
            StopCoroutine(boost);
        boost = null;
        speedMultiplier = 1f;
        noControlUntil = 0f;
        jumpQueued = false;
        rising = false;
    }

    void OnCollisionEnter(Collision collision) => CheckGround(collision);
    void OnCollisionStay(Collision collision) => CheckGround(collision);

    void CheckGround(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);
            // only a surface facing up counts, so a wall isn't ground
            if (Vector3.Dot(contact.normal, Vector3.up) > 0.5f)
            {
                isGrounded = true;
                groundPoint = contact.point;
                groundNormal = contact.normal;
            }
        }
    }

    void Squash()
    {
        if (squashStart < 0f) return;
        float elapsed = Time.time - squashStart;
        if (elapsed >= squashDuration)
        {
            SetBodyScale(Vector3.one); // exactly at rest
            squashStart = -1f;
            return;
        }
        // keep the volume: x and z grow when y shrinks
        float side = 1f / Mathf.Sqrt(squashY);
        Vector3 squashed = new Vector3(side, squashY, side);
        SetBodyScale(Vector3.LerpUnclamped(squashed, Vector3.one, Ease.OutBack(elapsed / squashDuration)));
    }

    void SetBodyScale(Vector3 scale)
    {
        // the capsule is 2 m tall, so move it down to keep the feet on the ground
        body.localScale = scale;
        body.localPosition = new Vector3(0f, scale.y - 1f, 0f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawRay(groundPoint, groundNormal);
        Gizmos.DrawWireSphere(groundPoint, 0.1f);
    }
}
