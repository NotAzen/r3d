using JetBrains.Annotations;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public enum Locks
{
    DoubleJump,
    WallJump,
    Slide,
    Dash,
    CookieLauncher,
}


[Serializable]
public struct BoxColliderSizes
{
    [SerializeField] private Vector2 _offset;
    public readonly Vector2 offset => _offset;
    [SerializeField] private Vector2 _size;
    public readonly Vector2 size => _size;

    public void ChangeCollider(BoxCollider2D coll)
    {
        coll.offset = _offset;
        coll.size = _size;
    }
}

[Serializable]
public struct Cooldown
{
    [SerializeField] private float _cooldown;
    public readonly float cooldown => _cooldown;
    private float lastTriggerTime;

    // public constructor
    public Cooldown(float cooldown = 1f)
    {
        _cooldown = cooldown;
        lastTriggerTime = -cooldown;
    }

    public void ChangeCooldown(float cooldown = 1f)
    {
        _cooldown = cooldown;
    }

    public void Trigger()
    {
        lastTriggerTime = Time.fixedTime;
    }

    public void Drain()
    {
        lastTriggerTime = Time.fixedTime - cooldown;
    }

    public bool IsReady()
    {
        if (lastTriggerTime < cooldown) return true; // UNLESS it's at the very start :sob:
        return Time.fixedTime - lastTriggerTime > cooldown;
    }

    public float Remaining()
    {
        return Mathf.Max((cooldown + lastTriggerTime - Time.fixedTime) / cooldown, 0);
    }

    public void InfoDebug()
    {
        Debug.Log(cooldown);
        Debug.Log(lastTriggerTime);
    }
}

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Ability Unlocks")]
    [HideInInspector]
    private bool canDoubleJump = false;
    [HideInInspector]
    private bool canWallJump = false;
    [HideInInspector]
    private bool canSlide = false;
    [HideInInspector]
    private bool canDash = false;
    [HideInInspector]
    private bool canCookieLauncher = false;

    public bool CanUseCookieLauncher => canCookieLauncher;

    [Header("Collider Changes")]
    [SerializeField] private BoxColliderSizes normalColl;
    [SerializeField] private BoxColliderSizes crouchColl;
    [SerializeField] private BoxColliderSizes slideColl;

    [Header("Base Stats")]
    [SerializeField] private float maxSpeed = 5f;
    [SerializeField] private float acceleration = 10f;
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private float dashSpeed = 10f;
    [SerializeField] private float dashTimeInSeconds = 1f;

    [Header("Control QOL")]
    [Tooltip("In seconds. Time after leaving the jump window you are still able to jump.")][SerializeField] private Cooldown jumpCoyoteTime = new();
    [Tooltip("In seconds. Time after leaving the jump window you are still able to jump.")][SerializeField] private Cooldown wallCoyoteTime = new();
    [Tooltip("In seconds. Time before entering the jump window you are still able to jump.")][SerializeField] private Cooldown bufferTime = new();
    [Tooltip("In seconds. Time before you can dash again.")][SerializeField] private Cooldown dashCooldown = new();
    [SerializeField] private float mininumSlideVelocity = 5f;

    [Header("Friction")]
    [SerializeField] private float resistanceFriction = 2;
    [SerializeField] private float normalFriction = 2;
    [SerializeField] private float slidingFriction = 1;
    private float simulatedXDamping;

    [Header("Stat Buffs")]
    [SerializeField] private float airAccelerationMultiplier = 0.8f;
    [SerializeField] private float speedMultiplier = 1f;

    [Header("Flags")]
    [HideInInspector]
    private bool canMove = true;
    private bool isGrounded = true;
    private bool isOnWall = false;
    private bool isResisting = false;
    private float lastXForce = 0f;
    private bool tryingToUncrouch = false;
    private bool isSliding = false;
    private bool hasSecondJump = false;
    private bool isDashing = false;

    [Header("Trackers")]
    private Vector2 xForce;
    private float storedVelocity;
    private LayerMask ground;
    private float ogGravity;

    [Header("Components")]
    private Transform spriteChild;
    private SpriteRenderer sr;
    private Rigidbody2D rb;
    private BoxCollider2D playerCollider;
    private Animator animator;

    [Header("Animator Hashing")]
    private static readonly int xSpeedHash = Animator.StringToHash("xSpeed");
    private static readonly int yVelHash = Animator.StringToHash("yVel");
    private static readonly int jumpHash = Animator.StringToHash("jump");
    private static readonly int xResistingHash = Animator.StringToHash("xResisting");
    private static readonly int IsGroundedHash = Animator.StringToHash("isGrounded");
    private static readonly int isOnWallHash = Animator.StringToHash("isOnWall");
    private static readonly int isSlidingHash = Animator.StringToHash("isSliding");
    private static readonly int isDashingHash = Animator.StringToHash("isDashing");

    // -------------------------------------------------------------------------------------- //
    // UNITY REGULAR FUNCTIONS //

    // after everything is done loading
    void Awake()
    {
        // increase dash cooldown to account for the actual dash time
        dashCooldown.ChangeCooldown(dashCooldown.cooldown + dashTimeInSeconds);

        spriteChild = transform.GetChild(0);

        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<BoxCollider2D>();
        sr = spriteChild.GetComponent<SpriteRenderer>();
        animator = spriteChild.GetComponent<Animator>();
        ground = LayerMask.GetMask("Ground");

        ogGravity = rb.gravityScale;
    }

    // Update is called once per frame
    void Update()
    {
        spriteChild.localRotation = Quaternion.identity;
        spriteChild.localScale = Vector3.one;

        // rotate jumping sprite
        if (!isGrounded && Mathf.Abs(rb.linearVelocityX) > 0.5f && Mathf.Abs(rb.linearVelocityY) > 2f)
        {
            spriteChild.localRotation = Quaternion.Euler(0, 0, -Mathf.Sign(rb.linearVelocityY) * rb.linearVelocityX);
        }

        // flip sprite
        if (rb.linearVelocityX != 0)
        {
            sr.flipX = rb.linearVelocityX > 0;
        }

        // gen just copying the wall jump code from the animator
        if (isOnWall && !isGrounded && rb.linearVelocityY < 4f)
        {
            spriteChild.localScale = new Vector3(-1, 1, 1);
        }

        // collider changes
        if (isSliding)
        {
            spriteChild.localRotation = Quaternion.Euler(0, 0, sr.flipX ? 11f : -11f);
            slideColl.ChangeCollider(playerCollider);
        }
        else
        {
            normalColl.ChangeCollider(playerCollider);
        }
    }

    private void LateUpdate()
    {
        // animator stuff
        animator.SetFloat(xSpeedHash, Mathf.Abs(rb.linearVelocityX));
        animator.SetFloat(yVelHash, rb.linearVelocityY);
        animator.SetBool(xResistingHash, isResisting);
        animator.SetBool(IsGroundedHash, isGrounded);
        animator.SetBool(isOnWallHash, isOnWall);
        animator.SetBool(isSlidingHash, isSliding);
        animator.SetBool(isDashingHash, isDashing);
    }

    private void FixedUpdate()
    {
        simulatedXDamping = CalculateAppliedFriction();
        float dampingFactor = 1f - simulatedXDamping * Time.fixedDeltaTime;
        dampingFactor = Mathf.Clamp(dampingFactor, 0f, 1f);
        rb.linearVelocityX *= dampingFactor; // simulate damping but just for the x axis

        isGrounded = GroundCheck();
        isOnWall = WallCheck();

        if (!canMove) return;

        // --------------------------------------------- //
        // give player coyote time for jumping
        if (isGrounded)
        {
            hasSecondJump = true;
            jumpCoyoteTime.Trigger();
        }
        if (isOnWall)
        {
            wallCoyoteTime.Trigger();
        }

        // acceleration modifiers
        float appliedAcceleration = acceleration * Time.fixedDeltaTime * 100f;
        if (!isGrounded)
        {
            appliedAcceleration *= airAccelerationMultiplier;
        }
        if (isSliding)
        {
            appliedAcceleration = 0; // no you cant change direction while sliding
        }

        rb.AddForce(appliedAcceleration * xForce); // movement acceleration
        rb.linearVelocityX = Mathf.Clamp(rb.linearVelocityX, -maxSpeed, maxSpeed); // clamp speed

        // --------------------------------------------- //
        // when attempting to uncrouch, if they can't, wait for the next available frame
        if (tryingToUncrouch && CanUncrouch())
        {
            isSliding = false;
        }

        // if unable to jump or not on the wall, store velocities
        if (!isOnWall && wallCoyoteTime.Remaining() == 0)
        {
            storedVelocity = rb.linearVelocityX;
        }

        // if within the buffer window
        if (!bufferTime.IsReady())
        {
            Debug.Log(isGrounded);

            // only when touching ground or wall
            if (!wallCoyoteTime.IsReady() && bufferTime.Remaining() > 0.5f || !jumpCoyoteTime.IsReady())
            {
                rb.linearVelocityY = jumpForce;
                isSliding = false; // cancel slide

                // debug stuf uifskdskfsldfshfadaj;fajl
                //wallCoyoteTime.InfoDebug();
                //Debug.Log("coyote time remaining: " + jumpCoyoteTime.Remaining() + " | " + "on the ground: " + isGrounded + " | " + "buffer remaining: " + bufferTime.Remaining());

                // boost off wall (both must be at the peak of their cooldown)
                if (!wallCoyoteTime.IsReady() && !isGrounded && canWallJump)
                {
                    //Debug.Log("boost");

                    float minBoost = maxSpeed / 2f;
                    //float boost = -storedVelocity - Mathf.Clamp(-storedVelocity, -minBoost, minBoost) + minBoost * Mathf.Sign(-storedVelocity);
                    float boost = -Mathf.Sign(storedVelocity) * Mathf.Max(minBoost, Mathf.Abs(storedVelocity));
                    rb.linearVelocityX = boost;

                    wallCoyoteTime.Drain();
                }

                jumpCoyoteTime.Drain();
                bufferTime.Drain();

                // trigger animator
                animator.SetTrigger(jumpHash);
            }

            // in air basically (unlocks under double jump lock)
            else if (hasSecondJump && canDoubleJump)
            {
                rb.linearVelocityY = jumpForce;

                hasSecondJump = false;

                // trigger animator
                animator.SetTrigger(jumpHash);
            }
        }
    }

    // -------------------------------------------------------------------------------------- //
    // REGULAR FUNCTIONS //

    // friction change function
    private float CalculateAppliedFriction()
    {
        // if in the air no friction ??
        if (!isGrounded)
        {
            return 0;
        }

        if (isSliding)
        {
            // if sliding, reduced friction
            if (CanUncrouch() && isGrounded)
            {
                return slidingFriction;
            }

            // if they cannot uncrouch while sliding, remove friction to keep them sliding until they can uncrouch
            return 0;
        }

        // resistance checks
        bool nonZeroForce = Mathf.Abs(xForce.x) > 0.1f;
        bool isOpposing = Mathf.Sign(xForce.x) != Mathf.Sign(rb.linearVelocityX);

        // if it's already resisting...
        if (isResisting)
        {
            // ...continue resisting until acceleration stops
            isResisting = isOpposing;
            return resistanceFriction;
        }

        // ...else consider whether the player was already in motion
        isResisting = nonZeroForce && isOpposing && Mathf.Abs(rb.linearVelocityX) > 0.1f * maxSpeed;

        // friction
        if (xForce.x == 0 && isGrounded) // isgrounded test ??
        {
            return normalFriction;
        }

        return 0;
    }

    // ability unlock function
    public void UnlockAbility(Locks name)
    {
        switch (name)
        {
            // not evil cases
            case Locks.DoubleJump:
                canDoubleJump = true;
                return;
            case Locks.WallJump:
                canWallJump = true;
                return;
            case Locks.Slide:
                canSlide = true;
                return;
            case Locks.Dash:
                canDash = true;
                return;
            case Locks.CookieLauncher:
                canCookieLauncher = true;
                return;

            // evil case
            default:
                return;
        }
    }

    [ContextMenu("Enable Movement")]
    public void EnableMovement()
    {
        canMove = true;
    }

    [ContextMenu("Disable Movement")]
    public void DisableMovement()
    {
        canMove = false;
    }

    [ContextMenu("Unlock Everything")]
    public void UnlockEverything()
    {
        UnlockAbility(Locks.DoubleJump);
        UnlockAbility(Locks.WallJump);
        UnlockAbility(Locks.Slide);
        UnlockAbility(Locks.Dash);
        UnlockAbility(Locks.CookieLauncher);
    }

    // -------------------------------------------------------------------------------------- //
    // CHECK FUNCTIONS //

    private bool GroundCheck()
    {
        // cast thin box at the player's feet and verify the hit normal points upwards
        Vector2 origin = (Vector2)transform.position + playerCollider.offset + playerCollider.bounds.size.y / 2f * Vector2.down;
        Vector2 boxSize = new(playerCollider.bounds.size.x * 0.95f, 0.05f);

        RaycastHit2D hit = Physics2D.BoxCast(origin, boxSize, 0, Vector2.down, 0, ground);
        return hit.collider != null && hit.normal.y > 0.65f;
    }

    private bool WallCheck()
    {
        // always return false if unable to wall jump
        if (!canWallJump) return false;

        // cast box slightly from player's sides
        Vector2 origin = (Vector2)transform.position + playerCollider.offset;
        Vector2 boxSize = new(1.05f * playerCollider.bounds.size.x, 0.5f * playerCollider.bounds.size.y);

        RaycastHit2D hit = Physics2D.BoxCast(origin, boxSize, 0, Vector2.right, playerCollider.bounds.size.x, ground);
        return hit.collider != null && Mathf.Abs(hit.normal.x) > 0.65f;
    }

    private bool CanUncrouch()
    {
        // cast thin box at the player's feet and verify the hit normal points upwards
        Vector2 origin = (Vector2)transform.position + normalColl.offset;
        //origin += new Vector2(Mathf.Sign(rb.linearVelocityX) * Time.fixedDeltaTime, 0);

        RaycastHit2D hit = Physics2D.BoxCast(origin, normalColl.size, 0, Vector2.down, 0, ground);
        return hit.collider == null;
    }

    // -------------------------------------------------------------------------------------- //
    // UNITY TRIGGER FUNCTIONS //

    public void OnMove(InputAction.CallbackContext ctx)
    {
        Vector2 input = ctx.ReadValue<Vector2>();
        float xInput = input.x;

        xForce = new Vector2(xInput, 0);
    }

    public void OnCrouch(InputAction.CallbackContext ctx)
    {
        if (!canSlide) return; // locked behind slide lock

        // press
        if (ctx.performed)
        {
            // must be moving at a certain speed
            if (Mathf.Abs(rb.linearVelocityX) > 1f && xForce.x != 0)
            {
                // add minimum speed of 
                rb.linearVelocityX = Mathf.Sign(rb.linearVelocityX) * Mathf.Max(mininumSlideVelocity, Mathf.Abs(rb.linearVelocityX));
                isSliding = true;
            }

            tryingToUncrouch = false;

            // state debugging
            Debug.Log("slide: " + isSliding);
        }

        // release
        else if (ctx.canceled)
        {
            if (CanUncrouch())
            {
                isSliding = false;
            }
            else
            {
                tryingToUncrouch = true;
            }
        }
    }

    public void OnJump(InputAction.CallbackContext ctx)
    {
        // short circuits
        if (!ctx.performed) return;

        // can't jump underneath objects
        if (!CanUncrouch()) return;

        bufferTime.Trigger();
    }

    public void OnDash(InputAction.CallbackContext ctx)
    {
        // short circuit
        if (!ctx.performed) return;
        if (!canDash) return;
        if (!dashCooldown.IsReady()) return;

        float direction = sr.flipX ? 1 : -1; // direction player is facing
        rb.linearVelocity = new Vector2(dashSpeed * direction, 0);
        dashCooldown.Trigger();

        StartCoroutine(DashingCoroutine());
    }

    IEnumerator DashingCoroutine()
    {
        yield return null;

        isDashing = true;
        rb.gravityScale = 0;
        DisableMovement();

        yield return new WaitForSeconds(dashTimeInSeconds);

        isDashing = false;
        rb.gravityScale = ogGravity;
        EnableMovement();
    }

    private void OnDrawGizmos()
    {
        if (playerCollider == null) return;

        // cast thin box at the player's feet and verify the hit normal points upwards
        Vector2 origin = (Vector2)transform.position + playerCollider.offset + playerCollider.bounds.size.y / 2f * Vector2.down;
        Vector2 boxSize = new(playerCollider.bounds.size.x * 0.9f, 0.02f);

        // draw the boxcast for debugging purposes
        Gizmos.DrawCube(origin, boxSize);

        Vector2 origin2 = (Vector2)transform.position + playerCollider.offset;
        Vector2 boxSize2 = new(1.05f * playerCollider.bounds.size.x, 0.95f * playerCollider.bounds.size.y);

        // uncrouch thing
        Gizmos.DrawCube(origin2, boxSize2);
    }
}
