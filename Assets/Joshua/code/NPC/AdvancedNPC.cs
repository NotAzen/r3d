using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class AdvancedNPC : MonoBehaviour
{

    [Header("Text Options")]
    [SerializeField, Min(0f)] private float textDuration = 2f;
    public TMP_FontAsset defaultFont;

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
    [SerializeField, Min(0f)] private float playerChoiceOffset = 0.5f;

    [Header("Conversation")]
    [SerializeField] private int karma;
    [SerializeField, TextArea] private string[] conversationStarterOptions =
    {
        "What brings you here?",
        "Could you help me?",
        "We need to talk."
    };

    [Header("NPC Responses By Karma")]
    [SerializeField, TextArea] private string[] badKarmaConversationParts =
    {
        "I don't trust you.",
        "You have caused trouble.",
        "Stay away from me."
    };
    [SerializeField, TextArea] private string[] neutralKarmaConversationParts =
    {
        "Let's hear what you have to say.",
        "I will keep an open mind.",
        "That is all I needed to know."
    };
    [SerializeField, TextArea] private string[] goodKarmaConversationParts =
    {
        "I am glad you stopped by.",
        "You have helped this place.",
        "Take care, friend."
    };
    [SerializeField, TextArea]
    private string[] goodKarmaConversationResult =
  {
       "the item you seek is here"
        
    };

    [Header("Player Choices By Conversation Part")]
    [SerializeField] private ConversationChoiceSet[] conversationChoiceSets =
    {
        new ConversationChoiceSet
        {
            option1Text = "Offer to help",
            option2Text = "Ask what happened",
            option3Text = "Say it is not your problem"
        },
        new ConversationChoiceSet
        {
            option1Text = "Promise to make things right",
            option2Text = "Ask for more details",
            option3Text = "Blame someone else"
        },
        new ConversationChoiceSet
        {
            option1Text = "Thank them and agree",
            option2Text = "Say you will consider it",
            option3Text = "Refuse and walk away"
        }
    };

    private enum KarmaOutcome
    {
        Good,
        Neutral,
        Bad
    }

    [System.Serializable]
    private class ConversationChoiceSet
    {
        [FormerlySerializedAs("good"), TextArea] public string option1Text = "Option 1";
        public KarmaOutcome option1Outcome = KarmaOutcome.Good;
        [FormerlySerializedAs("neutral"), TextArea] public string option2Text = "Option 2";
        public KarmaOutcome option2Outcome = KarmaOutcome.Neutral;
        [FormerlySerializedAs("bad"), TextArea] public string option3Text = "Option 3";
        public KarmaOutcome option3Outcome = KarmaOutcome.Bad;
    }

    [Header("References")]
    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private TextMeshPro interactionPrompt;
    private TextMeshPro playerChoicePrompt;
    private InputAction interactAction;
    private InputAction choice1Action;
    private InputAction choice2Action;
    private InputAction choice3Action;
    private readonly HashSet<Collider2D> playersInRange = new HashSet<Collider2D>();
    private Transform interactingPlayer;
    private bool isPromptVisible;
    private bool isIdling;
    private int patrolDirection = 1;
    private float patrolDistance;
    private float patrolStartX;
    private float idleTimeRemaining;
    public bool canMove;
    private bool isConversationActive;
    private int conversationPartIndex;
    private bool isPlayerChoiceVisible;
    private bool isConversationFinishing;
    private Coroutine finishConversationCoroutine;
    [SerializeField] private bool isHostile;
    [SerializeField] private bool isthief;
    [SerializeField] private bool isCop;

    public int Karma
    {
        get => karma;
        set => karma = value;
    }

    public void ChangeKarma(int amount)
    {
        karma += amount;
    }

    private void OnEnable()
    {
        if (interactAction == null)
        {
            interactAction = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            interactAction.performed += OnInteract;
            choice1Action = CreateChoiceAction("Conversation choice 1", "<Keyboard>/1", OnChoice1);
            choice1Action.AddBinding("<Keyboard>/numpad1");
            choice2Action = CreateChoiceAction("Conversation choice 2", "<Keyboard>/2", OnChoice2);
            choice2Action.AddBinding("<Keyboard>/numpad2");
            choice3Action = CreateChoiceAction("Conversation choice 3", "<Keyboard>/3", OnChoice3);
            choice3Action.AddBinding("<Keyboard>/numpad3");
        }

        interactAction.Enable();
        choice1Action.Enable();
        choice2Action.Enable();
        choice3Action.Enable();
    }

    private InputAction CreateChoiceAction(
        string actionName,
        string binding,
        System.Action<InputAction.CallbackContext> callback)
    {
        InputAction action = new InputAction(actionName, InputActionType.Button, binding);
        action.performed += callback;
        return action;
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
        if (interactionPrompt != null && isPromptVisible)
        {
            Bounds bounds = spriteRenderer != null ? spriteRenderer.bounds : new Bounds(transform.position, Vector3.zero);
            interactionPrompt.transform.position = new Vector3(bounds.center.x, bounds.max.y + promptOffset, transform.position.z - 0.1f);
        }

        if (playerChoicePrompt != null && isPlayerChoiceVisible && interactingPlayer != null)
        {
            SpriteRenderer playerRenderer = interactingPlayer.GetComponentInChildren<SpriteRenderer>();
            Bounds playerBounds = playerRenderer != null
                ? playerRenderer.bounds
                : new Bounds(interactingPlayer.position, Vector3.zero);
            playerChoicePrompt.transform.position = new Vector3(
                playerBounds.center.x,
                playerBounds.max.y + playerChoiceOffset,
                interactingPlayer.position.z - 0.1f);
            if (playerRenderer != null)
            {
                MeshRenderer choicesRenderer = playerChoicePrompt.GetComponent<MeshRenderer>();
                choicesRenderer.sortingLayerID = playerRenderer.sortingLayerID;
                choicesRenderer.sortingOrder = playerRenderer.sortingOrder + 1;
            }
        }
    }

    private void OnInteract(InputAction.CallbackContext context)
    {
        if (!context.performed || playersInRange.Count == 0)
        {
            return;
        }

        if (isConversationActive)
        {
            if (!isConversationFinishing)
            {
                EndConversation();
            }
            return;
        }

        Transform player = GetPlayerTransform(playersInRange);
        if (player != null)
        {
            StartConversation(player);
        }
    }

    private void OnChoice1(InputAction.CallbackContext context)
    {
        if (context.performed && isConversationActive && !isConversationFinishing)
        {
            SelectConversationChoice(0);
        }
    }

    private void OnChoice2(InputAction.CallbackContext context)
    {
        if (context.performed && isConversationActive && !isConversationFinishing)
        {
            SelectConversationChoice(1);
        }
    }

    private void OnChoice3(InputAction.CallbackContext context)
    {
        if (context.performed && isConversationActive && !isConversationFinishing)
        {
            SelectConversationChoice(2);
        }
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
        EndConversation();
        SetPromptVisible(false);
    }

    private bool IsPlayerCollider(Collider2D collision)
    {
        return FindPlayerRoot(collision.transform) != null;
    }

    private void SetPromptVisible(bool visible)
    {
        isPromptVisible = visible;
        if (interactionPrompt != null)
        {
            interactionPrompt.gameObject.SetActive(visible);
        }
    }

    private Transform GetPlayerTransform(IEnumerable<Collider2D> playerColliders)
    {
        foreach (Collider2D playerCollider in playerColliders)
        {
            if (playerCollider == null)
            {
                continue;
            }

            Transform currentTransform = FindPlayerRoot(playerCollider.transform);
            if (currentTransform != null)
            {
                return currentTransform;
            }
        }

        return null;
    }

    private Transform FindPlayerRoot(Transform candidate)
    {
        while (candidate != null && !candidate.CompareTag("Player"))
        {
            candidate = candidate.parent;
        }

        return candidate;
    }

    private void StartConversation(Transform player)
    {
        if (conversationStarterOptions == null || conversationStarterOptions.Length == 0)
        {
            Debug.LogWarning("No starter conversation lines are configured.", this);
            return;
        }

        if (conversationChoiceSets == null || conversationChoiceSets.Length == 0)
        {
            Debug.LogWarning("No conversation choice sets are configured.", this);
            return;
        }

        interactingPlayer = player;
        isConversationActive = true;
        isConversationFinishing = false;
        conversationPartIndex = 0;
        interactionPrompt.text = conversationStarterOptions[
            Random.Range(0, conversationStarterOptions.Length)];
        SetPromptVisible(true);
        ShowPlayerChoices(true);
    }

    private void SelectConversationChoice(int choiceIndex)
    {
        if (conversationChoiceSets == null || conversationChoiceSets.Length == 0)
        {
            Debug.LogWarning("No conversation choice sets are configured.", this);
            return;
        }

        if (choiceIndex < 0 || choiceIndex > 2)
        {
            Debug.LogWarning("Invalid conversation choice index.", this);
            return;
        }

        ConversationChoiceSet choices = conversationChoiceSets[
            Mathf.Clamp(conversationPartIndex, 0, conversationChoiceSets.Length - 1)];
        if (choices == null)
        {
            Debug.LogWarning("The current conversation choice set is not configured.", this);
            EndConversation();
            return;
        }

        KarmaOutcome outcome = choiceIndex switch
        {
            0 => choices.option1Outcome,
            1 => choices.option2Outcome,
            _ => choices.option3Outcome
        };
        int karmaChange = outcome switch
        {
            KarmaOutcome.Good => 1,
            KarmaOutcome.Neutral => 0,
            KarmaOutcome.Bad => -1,
            _ => 0
        };

        if (outcome != KarmaOutcome.Good
            && outcome != KarmaOutcome.Neutral
            && outcome != KarmaOutcome.Bad)
        {
            Debug.LogWarning("The selected conversation choice has an invalid karma outcome.", this);
            EndConversation();
            return;
        }

        karma += karmaChange;
        if (outcome == KarmaOutcome.Bad)
        {
            Debug.Log("Bad karma choice selected.", this);
        }
        else if (outcome == KarmaOutcome.Neutral)
        {
            Debug.Log("Neutral karma choice selected.", this);
        }

        string[] parts = karma < 0
            ? badKarmaConversationParts
            : karma > 0
                ? goodKarmaConversationParts
                : neutralKarmaConversationParts;

        if (parts == null || parts.Length == 0)
        {
            Debug.LogWarning("No karma conversation parts are configured.", this);
            EndConversation();
            return;
        }

        if (conversationPartIndex >= parts.Length)
        {
            Debug.LogWarning("The selected karma path has no response for this conversation part.", this);
            EndConversation();
            return;
        }

        interactionPrompt.text = parts[conversationPartIndex];
        conversationPartIndex++;
        if (conversationPartIndex >= conversationChoiceSets.Length)
        {
            isConversationFinishing = true;
            ShowPlayerChoices(false);
            finishConversationCoroutine = StartCoroutine(FinishConversationAfterFinalLine());
            return;
        }

        UpdatePlayerChoices();
    }

    private IEnumerator FinishConversationAfterFinalLine()
    {
        yield return new WaitForSeconds(textDuration);
        finishConversationCoroutine = null;
        EndConversation();
    }

    private void EndConversation()
    {
        bool wasConversationActive = isConversationActive;
        isConversationActive = false;
        isConversationFinishing = false;
        conversationPartIndex = 0;
        interactingPlayer = null;
        if (finishConversationCoroutine != null)
        {
            StopCoroutine(finishConversationCoroutine);
            finishConversationCoroutine = null;
        }

        ShowPlayerChoices(false);
        if (interactionPrompt != null)
        {
            interactionPrompt.text = interactionPromptText;
        }

        if (!wasConversationActive)
        {
            return;
        }

        if (karma < 0)
        {
            BadEnding();
        }
        else if (karma > 0)
        {
            GoodEnding();
        }
        else
        {
            NeutralEnding();
        }
    }

    public void GoodEnding()
    {  Debug.Log("Good ending.", this);
        if (isCop) {
            interactionPrompt.text = goodKarmaConversationResult[Random.Range(0, goodKarmaConversationResult.Length)];
        SetPromptVisible(true);
        ShowPlayerChoices(false); 
        }
       

    }

    public void BadEnding()
    {
        Debug.Log("Bad ending.", this);
        if (isCop)
        {
            isHostile = true;
        }
    }

    public void NeutralEnding()
    {
        Debug.Log("Neutral ending.", this);
    }

    private void ShowPlayerChoices(bool visible)
    {
        isPlayerChoiceVisible = visible;
        if (visible && playerChoicePrompt == null)
        {
            GameObject choicesObject = new GameObject("Player Conversation Choices");
            playerChoicePrompt = choicesObject.AddComponent<TextMeshPro>();
            playerChoicePrompt.fontSize = 16f;
            playerChoicePrompt.alignment = TextAlignmentOptions.Center;
            playerChoicePrompt.color = textColor;
            playerChoicePrompt.sortingOrder = 1001;
            playerChoicePrompt.font = defaultFont != null ? defaultFont : TMP_Settings.defaultFontAsset;
            choicesObject.transform.localScale = Vector3.one * promptScale;
            MeshRenderer choicesRenderer = choicesObject.GetComponent<MeshRenderer>();
            if (spriteRenderer != null)
            {
                choicesRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
                choicesRenderer.sortingOrder = spriteRenderer.sortingOrder + 2;
            }
        }

        if (visible)
        {
            UpdatePlayerChoices();
        }

        if (playerChoicePrompt != null)
        {
            playerChoicePrompt.gameObject.SetActive(visible);
        }
    }

    private void UpdatePlayerChoices()
    {
        if (playerChoicePrompt == null)
        {
            return;
        }

        if (conversationChoiceSets == null || conversationChoiceSets.Length == 0)
        {
            Debug.LogWarning("No conversation choice sets are configured.", this);
            playerChoicePrompt.text = "Conversation choices unavailable";
            return;
        }

        ConversationChoiceSet choices = conversationChoiceSets[
            Mathf.Clamp(conversationPartIndex, 0, conversationChoiceSets.Length - 1)];
        if (choices == null)
        {
            Debug.LogWarning("The current conversation choice set is not configured.", this);
            playerChoicePrompt.text = "Conversation choices unavailable";
            return;
        }

        playerChoicePrompt.text =
            $"1: {choices.option1Text}\n2: {choices.option2Text}\n3: {choices.option3Text}";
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
        choice1Action?.Disable();
        choice2Action?.Disable();
        choice3Action?.Disable();
        playersInRange.Clear();
        EndConversation();
        SetPromptVisible(false);
    }

    private void OnDestroy()
    {
        interactAction?.Dispose();
        choice1Action?.Dispose();
        choice2Action?.Dispose();
        choice3Action?.Dispose();
        if (interactionPrompt != null)
        {
            Destroy(interactionPrompt.gameObject);
        }
        if (playerChoicePrompt != null)
        {
            Destroy(playerChoicePrompt.gameObject);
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


