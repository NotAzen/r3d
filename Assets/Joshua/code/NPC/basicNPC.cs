using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class basicNPC : MonoBehaviour
{
    private static int nextConversationOrder;

    [Header("Text Options")]
    [SerializeField, TextArea] private string[] textOptions =
    {
        "Option 1",
        "Option 2",
        "Option 3"
    };
    [SerializeField, TextArea] private string[] npcTextStarterOptions =
    {
        "Option 1",
        "Option 2",
        "Option 3"
    };
    [SerializeField, TextArea] private string[] npcTextResponseOptions =
   {
        "Option 1",
        "Option 2",
        "Option 3"
    };
    [SerializeField, TextArea]
    private string[] npcTextResponseOptions2 =
{
        "Option 1",
        "Option 2",
        "Option 3"
    };
    [SerializeField, TextArea]
    private string[] npcTextSignOffOptions =
{
        "Option 1",
        "Option 2",
        "Option 3"
    };
    [SerializeField] private bool randomizeTextColor = true;
    [SerializeField] private Color textColor = new Color(1f, 0.5f, 0f, 1f);
    [SerializeField, Min(1f)] public float fontSize = 40f;
     private Vector2 textBoxSize = new Vector2(500f, 90f);
     private Vector2 textOffset = new Vector2(50f, 50f);
    [SerializeField] private float textDuration = 2f;
    [SerializeField] private float floatHeight = 10f;
    [SerializeField, Min(0f)] private float spawnWobbleDuration = 1f;
    [SerializeField, Min(0f)] private float spawnWobbleHeight = 1f;
    [SerializeField, Min(0f)] private float spawnWobbleRotation = 4f;
    [SerializeField, Min(0f)] private float spawnWobbleFrequency = 2f;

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
    [SerializeField, Min(0f)] private float minIdleDuration = 2f;
    [SerializeField, Min(0f), FormerlySerializedAs("idleDuration")] private float maxIdleDuration = 15f;
    [SerializeField] private LayerMask groundLayers = 1 << 6;
    [SerializeField] private Vector2 wallCheckSize = new Vector2(0.2f, 1f);
    [SerializeField, Min(0f)] private float wallCheckDistance = 0.2f;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.2f, 0.15f);
    [SerializeField, Min(0f)] private float edgeCheckOffset = 0.3f;

    [Header("References")]
    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private Canvas canvas;
    private readonly HashSet<Collider2D> playersInRange = new HashSet<Collider2D>();
    private readonly HashSet<Collider2D> activeTalkers = new HashSet<Collider2D>();
    private bool isTalking;
    private bool isNpcConversation;
    private bool isIdling;
    private int patrolDirection = 1;
    private int conversationOrder;
    private float patrolDistance;
    private float patrolStartX;
    private float idleTimeRemaining;
    private Camera worldCamera;
    private RectTransform canvasRect;
    public TMP_FontAsset defaultFont;
    public TMP_SpriteAsset defaultSpriteAsset;
    private Animator anim;
  
    private void Awake()
    {
        anim = GetComponent<Animator>();
        conversationOrder = nextConversationOrder++;
        body = GetComponent<Rigidbody2D>();
        body.freezeRotation = true;
        spriteRenderer = GetComponent<SpriteRenderer>();
        patrolStartX = body.position.x;
        minPatrolDistance = Mathf.Clamp(minPatrolDistance, 1f, 50f);
        maxPatrolDistance = Mathf.Clamp(maxPatrolDistance, minPatrolDistance, 50f);
        minIdleDuration = Mathf.Max(0f, minIdleDuration);
        maxIdleDuration = Mathf.Max(minIdleDuration, maxIdleDuration);
        patrolDistance = Random.Range(minPatrolDistance, maxPatrolDistance);

        if (randomizeTextColor)
        {
            textColor = Random.ColorHSV(0f, 1f, 0.7f, 1f, 0.8f, 1f);
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        if (randomizeAudioPitch)
        {
            minimumAudioPitch = Mathf.Clamp(minimumAudioPitch, 0.01f, 3f);
            maximumAudioPitch = Mathf.Clamp(maximumAudioPitch, minimumAudioPitch, 3f);
            audioSource.pitch = Random.Range(minimumAudioPitch, maximumAudioPitch);
        }
        else
        {
            audioSource.pitch = 1f;
        }

        UpdateSpriteFacing();
        canvas = GameObject.FindWithTag("npcText").GetComponent<Canvas>();
            canvasRect = canvas.GetComponent<RectTransform>();
            worldCamera = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
            defaultFont = TMP_Settings.defaultFontAsset;
        
        
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            if (!playersInRange.Add(collision))
            {
                return;
            }

            if (Random.Range(0, 3) != 0)
            {
                return;
            }

            activeTalkers.Add(collision);
            isTalking = true;
            anim.SetBool("IsIdle", true);
            FacePosition(collision.transform.position);
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            ShowText(textOptions);
            Debug.Log("Talking");
        }
        else if (collision.CompareTag("NPC"))
        {
            basicNPC otherNpc = collision.GetComponentInParent<basicNPC>();
            if (otherNpc == null || otherNpc == this || !activeTalkers.Add(collision))
            {
                return;
            }

            if (Random.Range(0, 3) != 0)
            {
                activeTalkers.Remove(collision);
                return;
            }

            isTalking = true;
           
            if (conversationOrder < otherNpc.conversationOrder
                && !isNpcConversation && !otherNpc.isNpcConversation)
            { 
                anim.SetBool("IsIdle", true);
                StartCoroutine(NpcConversation(otherNpc));
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        bool wasTalkingToPlayer = collision.CompareTag("Player") && activeTalkers.Remove(collision);
        playersInRange.Remove(collision);
        if (!wasTalkingToPlayer && !activeTalkers.Remove(collision))
        {
            return;
        }

        isTalking = activeTalkers.Count > 0;
        if (wasTalkingToPlayer)
        {
            isIdling = false;
            anim.SetBool("IsIdle", false);
            idleTimeRemaining = 0f;
        }

        Debug.Log("out of range");
    }

    private void FixedUpdate()
    {
        if (isTalking || isNpcConversation)
        {
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            anim.SetBool("IsIdle", true);
            return;
        }

        if (isIdling)
        {
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            anim.SetBool("IsIdle", true);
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
        anim.SetBool("IsIdle", Mathf.Abs(body.linearVelocity.x) <= 0.01f);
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
        idleTimeRemaining = Random.Range(minIdleDuration, maxIdleDuration);
        isIdling = idleTimeRemaining > 0f;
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

    private void FacePosition(Vector2 position)
    {
        float horizontalDifference = position.x - body.position.x;
        if (!Mathf.Approximately(horizontalDifference, 0f))
        {
            patrolDirection = horizontalDifference > 0f ? 1 : -1;
            UpdateSpriteFacing();
        }
    }

    private void ShowText(string[] options)
    {

        ShowText(options[Random.Range(0, options.Length)]);
    }

    private void ShowText(string line)
    {
        Vector2 screenPosition = (Vector2)worldCamera.WorldToScreenPoint(transform.position) + textOffset;
        Camera canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle( canvasRect, screenPosition, canvasCamera, out Vector2 canvasPosition))
        {
            return;
        }

        if (defaultFont == null)
            defaultFont = TMP_Settings.defaultFontAsset;
        TextMeshProUGUI text = CreateText();
        text.gameObject.SetActive(true);
        text.font = defaultFont;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.text = line;
        text.color = textColor;
        text.spriteAsset = defaultSpriteAsset;
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.one * 0.5f;
        textRect.anchorMax = Vector2.one * 0.5f;
        textRect.pivot = Vector2.one * 0.5f;
        textRect.sizeDelta = textBoxSize;
        textRect.anchoredPosition = canvasPosition;
        StartCoroutine(AnimateText(text));
        PlayTalkAudio();
    }

    private IEnumerator NpcConversation(basicNPC otherNpc)
    {
        anim.SetBool("IsIdle", true);
        isNpcConversation = true;
        otherNpc.isNpcConversation = true;
        isTalking = true;
        otherNpc.isTalking = true;

        FacePosition(otherNpc.body.position);
        otherNpc.FacePosition(body.position);

        int firstStarterCount = npcTextStarterOptions != null ? npcTextStarterOptions.Length : 0;
        int secondStarterCount = otherNpc.npcTextStarterOptions != null ? otherNpc.npcTextStarterOptions.Length : 0;
        int starterCount = Mathf.Max(firstStarterCount, secondStarterCount);

        if (starterCount == 0)
        {
            Debug.LogWarning("No NPC dialogue starters are configured.", this);
            FinishNpcConversation(-1);
            otherNpc.FinishNpcConversation(1);
            yield break;
        }

        int dialogueIndex = Random.Range(0, starterCount);

        for (int lineIndex = 0; lineIndex < 4; lineIndex++)
        {
            basicNPC speaker = lineIndex % 2 == 0 ? this : otherNpc;
            string line = speaker.GetNpcConversationLine(dialogueIndex, lineIndex);

            if (!string.IsNullOrEmpty(line))
            {
                speaker.ShowText(line);
            }
            else
            {
                Debug.LogWarning("No NPC dialogue line is configured for this conversation turn.", speaker);
            }

            yield return new WaitForSeconds(Mathf.Max(0.01f, speaker.textDuration));
        }

        bool thisGoesLeft = body.position.x < otherNpc.body.position.x
            || (Mathf.Approximately(body.position.x, otherNpc.body.position.x)
                && conversationOrder < otherNpc.conversationOrder);
        FinishNpcConversation(thisGoesLeft ? -1 : 1);
        otherNpc.FinishNpcConversation(thisGoesLeft ? 1 : -1);
    }

    private string GetNpcConversationLine(int dialogueIndex, int turnIndex)
    {
        string[] options = turnIndex switch
        {
            0 => npcTextStarterOptions,
            1 => npcTextResponseOptions,
            2 => npcTextResponseOptions2,
            _ => npcTextSignOffOptions
        };

        if (options == null || options.Length == 0)
        {
            return null;
        }

        return options[Mathf.Clamp(dialogueIndex, 0, options.Length - 1)];
    }

    private void FinishNpcConversation(int direction)
    {
        isNpcConversation = false;
        activeTalkers.RemoveWhere(collider => collider != null && collider.CompareTag("NPC"));
        isTalking = activeTalkers.Count > 0;
        isIdling = false;
        idleTimeRemaining = 0f;
        patrolDirection = direction;
        patrolStartX = body.position.x;
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        UpdateSpriteFacing();
    }

    private TextMeshProUGUI CreateText()
    {
        GameObject textObject = new GameObject(
            "NPC Speech Text",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        textObject.transform.SetParent(canvas.transform, false);
        return textObject.GetComponent<TextMeshProUGUI>();
    }


    private void PlayTalkAudio()
    {
        

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        audioSource.PlayOneShot(talkSound, audioVolume);
    }

    private IEnumerator AnimateText(TextMeshProUGUI text)
    {
        RectTransform textRect = text.rectTransform;
        Vector2 startPosition = textRect.anchoredPosition;
        Color color = text.color;
        float duration = Mathf.Max(0.01f, textDuration);
        float wobbleDuration = Mathf.Max(0f, spawnWobbleDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float wobbleProgress = wobbleDuration > 0f ? Mathf.Clamp01(elapsed / wobbleDuration) : 1f;
            float wobbleEnvelope = 1f - wobbleProgress;
            float wobbleWave = Mathf.Sin(elapsed * spawnWobbleFrequency * Mathf.PI * 2f);
            float verticalWobble = wobbleWave * spawnWobbleHeight * wobbleEnvelope;
            float rotationWobble = wobbleWave * spawnWobbleRotation * wobbleEnvelope;
            textRect.anchoredPosition = startPosition
                + Vector2.up * (floatHeight * progress + verticalWobble);
            textRect.localRotation = Quaternion.Euler(0f, 0f, rotationWobble);
            color.a = textColor.a * (1f - progress);
            text.color = color;
            yield return null;
        }

        textRect.localRotation = Quaternion.identity;
        text.gameObject.SetActive(false);
        Destroy(text.gameObject);
    }
}
