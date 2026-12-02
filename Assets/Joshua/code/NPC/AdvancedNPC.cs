using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class AdvancedNPC : MonoBehaviour
{

    [Header("Text Options")]
    [SerializeField, Min(1f)] private float fontSize = 10f;
    [SerializeField] private float textDuration = 2f;
    [SerializeField] private float floatHeight = 10f;
    public TMP_FontAsset defaultFont;

    [Header("Audio Options")]
    private AudioSource audioSource;
    [SerializeField] private AudioClip talkSound;
    [SerializeField, Range(0f, 1f)] private float audioVolume = 1f;
    [SerializeField] private bool randomizeAudioPitch;
    [SerializeField, Min(0.01f)] private float minimumAudioPitch = 0.9f;
    [SerializeField, Min(0.01f)] private float maximumAudioPitch = 1.1f;

    [Header("Patrol")]
    [SerializeField, Min(0f)] private float patrolSpeed = 1f;
    [SerializeField, Range(1f, 50f)] private float minPatrolDistance = 1f;
    [SerializeField, Range(1f, 50f)] private float maxPatrolDistance = 50f;
    [SerializeField, Min(0f)] private float idleDuration = 1f;
    [SerializeField] private LayerMask groundLayers = 1 << 6;
    [SerializeField] private Vector2 wallCheckSize = new Vector2(0.2f, 1f);
    [SerializeField, Min(0f)] private float wallCheckDistance = 0.2f;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.2f, 0.15f);
    [SerializeField, Min(0f)] private float edgeCheckOffset = 0.3f;

    [Header("Interaction")]
    [SerializeField] private string interactionPromptText = "Press E to interact";
    [SerializeField] private Color textColor = new Color(1f, 0.5f, 0f, 1f);
    [SerializeField, Min(0f)] private float promptOffset = 0.25f;
    [SerializeField, Min(0.01f)] private float promptScale = 0.25f;

    [Header("References")]
    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private TextMeshPro interactionPrompt;
    private InputAction interactAction;
    private readonly HashSet<Collider2D> playersInRange = new HashSet<Collider2D>();
    private bool isPromptVisible;
    private bool isIdling;
    private int patrolDirection = 1;
    private float patrolDistance;
    private float patrolStartX;
    private float idleTimeRemaining;
    public bool canMove;

    private void OnEnable()
    {
        if (interactAction == null)
        {
            interactAction = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            interactAction.performed += OnInteract;
        }

        interactAction.Enable();
    }




    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.freezeRotation = true;
        spriteRenderer = GetComponent<SpriteRenderer>();
        CreateInteractionPrompt();
        patrolStartX = body.position.x;
        minPatrolDistance = Mathf.Clamp(minPatrolDistance, 1f, 50f);
        maxPatrolDistance = Mathf.Clamp(maxPatrolDistance, minPatrolDistance, 50f);
        patrolDistance = Random.Range(minPatrolDistance, maxPatrolDistance);
        UpdateSpriteFacing();

        if (defaultFont != null && interactionPrompt != null)
        {
            interactionPrompt.font = defaultFont;
        }
        else
        {

            Debug.LogWarning("Default font or interaction prompt is not assigned.");
            interactionPrompt.font = TMP_Settings.defaultFontAsset;
        }
    }


    private void LateUpdate()
    {
        if (interactionPrompt == null || !isPromptVisible)
        {
            return;
        }

        Bounds bounds = spriteRenderer != null ? spriteRenderer.bounds : new Bounds(transform.position, Vector3.zero);
        interactionPrompt.transform.position = new Vector3( bounds.center.x, bounds.max.y + promptOffset,transform.position.z - 0.1f);
    }

    private void OnInteract(InputAction.CallbackContext context)
    {
        if (!context.performed || playersInRange.Count == 0)
        {
            return;
        }

        Debug.Log("INTERACTED", this);

    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsPlayerCollider(collision) || !playersInRange.Add(collision))
        {
            return;
        }

        SetPromptVisible(true);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!playersInRange.Remove(collision) || playersInRange.Count > 0)
        {
            return;
        }
        SetPromptVisible(false);
    }

    private bool IsPlayerCollider(Collider2D collision)
    {
        Transform currentTransform = collision.transform;
        while (currentTransform != null)
        {
            if (currentTransform.CompareTag("Player"))
            {
                return true;
            }

            currentTransform = currentTransform.parent;
        }

        return false;
    }

    private void SetPromptVisible(bool visible)
    {
        isPromptVisible = visible;
        if (interactionPrompt != null)
        {
            interactionPrompt.gameObject.SetActive(visible);
        }
    }

    private void CreateInteractionPrompt()
    {
        GameObject promptObject = new GameObject("Interaction Prompt");
        interactionPrompt = promptObject.AddComponent<TextMeshPro>();
        interactionPrompt.text = interactionPromptText;
        interactionPrompt.sortingOrder = 1000;
        interactionPrompt.color = textColor;
        interactionPrompt.fontSize = 20f;
        interactionPrompt.alignment = TextAlignmentOptions.Center;
        promptObject.transform.localScale = Vector3.one * promptScale;
        promptObject.SetActive(false);

        MeshRenderer promptRenderer = promptObject.GetComponent<MeshRenderer>();
        if (spriteRenderer != null)
        {
            promptRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            promptRenderer.sortingOrder = spriteRenderer.sortingOrder + 1;
        }
    }

    private void OnDisable()
    {
        interactAction?.Disable();
        playersInRange.Clear();
        SetPromptVisible(false);
    }

    private void OnDestroy()
    {
        interactAction?.Dispose();
        if (interactionPrompt != null)
        {
            Destroy(interactionPrompt.gameObject);
        }
    }

    private void FixedUpdate()
    {
        if (!canMove)
        {
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            return;
        }
        if (isIdling)
        {
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            idleTimeRemaining -= Time.fixedDeltaTime;
            if (idleTimeRemaining <= 0f)
            {
                isIdling = false;
            }

            return;
        }

        float targetX = patrolStartX + patrolDirection * patrolDistance;
        if (HasWallAhead() || !HasGroundAhead()
            || Mathf.Abs(body.position.x - targetX) <= patrolSpeed * Time.fixedDeltaTime)
        {
            ReverseAndIdle();
            return;
        }

        body.linearVelocity = new Vector2(patrolDirection * patrolSpeed, body.linearVelocity.y);
        UpdateSpriteFacing();
    }
    private bool HasWallAhead()
    {
        Vector2 origin = GetCheckOrigin();
        origin.x += patrolDirection * ((spriteRenderer != null ? spriteRenderer.bounds.extents.x : 0f)
            + wallCheckDistance);
        origin.y += spriteRenderer != null ? spriteRenderer.bounds.extents.y : wallCheckSize.y * 0.5f;
        return Physics2D.BoxCast(
            origin,
            wallCheckSize,
            0f,
            Vector2.right * patrolDirection,
            wallCheckDistance,
            groundLayers);
    }
    private bool HasGroundAhead()
    {
        Vector2 origin = GetCheckOrigin();
        origin.x += patrolDirection * ((spriteRenderer != null ? spriteRenderer.bounds.extents.x : 0f)
            + edgeCheckOffset);
        return Physics2D.OverlapBox(origin, groundCheckSize, 0f, groundLayers) != null;
    }
    private Vector2 GetCheckOrigin()
    {
        if (spriteRenderer != null)
        {
            return new Vector2(spriteRenderer.bounds.center.x, spriteRenderer.bounds.min.y);
        }
        return body.position;
    }
    private void ReverseAndIdle()
    {
        patrolDirection *= -1;
        idleTimeRemaining = idleDuration;
        isIdling = idleDuration > 0f;
        UpdateSpriteFacing();
    }
    private void UpdateSpriteFacing()
    {
        if (spriteRenderer != null)
        {
            Vector3 scale = spriteRenderer.transform.localScale;
            scale.x = Mathf.Sign(patrolDirection) * Mathf.Abs(scale.x);
            spriteRenderer.transform.localScale = scale;
        }
    }

}


