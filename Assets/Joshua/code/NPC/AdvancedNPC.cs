using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class AdvancedNPC : MonoBehaviour
{
    private const float CopArrestCooldownSeconds = 5f;
    private const float ThiefBadEndingCooldownSeconds = 60f;

    [Header("Text Options")]
    [SerializeField, Min(0f)] private float textDuration = 2f;
    public TMP_FontAsset defaultFont;
    public TMP_SpriteAsset defaultSpriteAsset;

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
    [SerializeField, Min(0.1f)] private float copBadEndingRaycastDistance = 12f;
    [SerializeField] private Vector2 hostileBoxCastSize = new Vector2(2.5f, 3f);
    [SerializeField, Min(0.1f)] private float hostileBoxCastDistance = 3f;
    [SerializeField, Min(0f)] private float hostileEscapeDistance = 1.5f;

    [Header("Conversation")]
    [SerializeField] private int karma;
    [SerializeField, TextArea]
    private string[] conversationStarterOptions =
    {
        "What brings you here?",
        "Could you help me?",
        "We need to talk."
    };

    [Header("NPC Responses By Karma")]
    [SerializeField, TextArea]
    private string[] badKarmaConversationParts =
    {
        "I don't trust you.",
        "You have caused trouble.",
        "Stay away from me."
    };
    [SerializeField, TextArea]
    private string[] neutralKarmaConversationParts =
    {
        "Let's hear what you have to say.",
        "I will keep an open mind.",
        "That is all I needed to know."
    };
    [SerializeField, TextArea]
    private string[] goodKarmaConversationParts =
    {
        "I am glad you stopped by.",
        "You have helped this place.",
        "Take care, friend."
    };
    [SerializeField, TextArea]
    private string[] goodKarmaConversationResult =
  {
       "Elevator keycard unlocked."

    };
    private string[] goodKarmaConversationResult1 =
 {
       "Do you have my package yet?",
       "no..",
       "well get it"

    };
    [SerializeField, TextArea]
    private string thiefGoodEndingResponse = "i need you to retrieve a package for me, i will give you a reward if you do it";
    [SerializeField, TextArea]
    private string thiefPackageRewardResponse = "wow you got it, here is your reward";
    [SerializeField, TextArea]
    private string GuardRewardResponse = "Here kid you earned it";
    [SerializeField, TextArea]
    private string GuardRewardedResponse = "Stay Safe Kid";
    [SerializeField, TextArea]
    private string thiefPostRewardResponse = "thanks kid";
    [SerializeField, TextArea]
    private string thiefBadEndingCooldownResponse = "Go away, I don't wanna talk right now.";
    [SerializeField, TextArea]
    private string copBadEndingResponse = "To prison.";
    [SerializeField, TextArea]
    private string copEscapeResponse = "How did you get out?";

    [Header("Player Choices By Conversation Part")]
    [SerializeField]
    private ConversationChoiceSet[] conversationChoiceSets =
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
    private Coroutine thiefGoodEndingResponseCoroutine;
    private Coroutine thiefBadEndingResponseCoroutine;
    private Coroutine copBadEndingCoroutine;
    private bool isThiefPackageLoopActive;
    private bool hasThiefGoodEnding;
    private bool hasReceivedThiefReward;
    private bool isShowingThiefGoodEndingResponse;
    private bool hasBeenSentToPrison;
    private bool isCopPrisonTeleporting;
    private float nextCopArrestAllowedTime;
    private float thiefConversationCooldownUntil;
    private int thiefPackageDialogIndex;
    private int playerLayerMask;
    private Transform hostileTargetPlayer;
    private Vector2 lastPrisonPosition;
    public Locks Objname;
    [SerializeField] private Elevator elevator;
    [SerializeField] private bool isHostile;
    [SerializeField] private bool isthief;
    [SerializeField] private bool isCop;
    private Animator anim;
    [SerializeField] private GameObject package;
    private Rigidbody2D rb;
    private int Rewardint = 0;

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
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        package = GameObject.FindGameObjectWithTag("package");
        playerLayerMask = LayerMask.GetMask("Player");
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
            interactionPrompt.spriteAsset = defaultSpriteAsset;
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

    private bool Reward()
    {
        if (isCop)
        {
            if (elevator == null)
            {
                elevator = FindAnyObjectByType<Elevator>();
            }

            if (elevator == null)
            {
                Debug.LogWarning("Cannot unlock the elevator because no elevator was found.", this);
                return false;
            }

            elevator.UnlockSecondFloor();
            return true;
        }
        else if (isthief)
        {
            Transform playerTransform = GetPlayerTransform(playersInRange);
            PlayerMovement playerMovement = playerTransform != null
                ? playerTransform.GetComponent<PlayerMovement>()
                : null;
            if (playerMovement == null)
            {
                Debug.LogWarning("Cannot grant the thief reward because the player is unavailable.", this);
                return false;
            }

            playerMovement.UnlockAbility(Objname);
            return true;
        }

        return false;
    }

    private void ShowCollectibleTextPopup(string line)
    {
        Transform playerTransform = GetPlayerTransform(playersInRange);
        if (playerTransform == null)
        {
            Debug.LogWarning("Cannot show the reward popup because the player is unavailable.", this);
            return;
        }

        GameObject canvasObject = GameObject.FindWithTag("npcText");
        Canvas canvas = canvasObject != null ? canvasObject.GetComponent<Canvas>() : null;
        if (canvas == null)
        {
            Debug.LogWarning("Cannot show the reward popup because the NPC text canvas is unavailable.", this);
            return;
        }

        Camera popupCamera = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        if (popupCamera == null)
        {
            Debug.LogWarning("Cannot show the reward popup because no camera is available.", this);
            return;
        }

        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        Vector2 screenPosition = (Vector2)popupCamera.WorldToScreenPoint(playerTransform.position)
            + Vector2.up * 25f;
        Camera canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : popupCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                screenPosition,
                canvasCamera,
                out Vector2 canvasPosition))
        {
            Debug.LogWarning("Cannot position the reward popup on the NPC text canvas.", this);
            return;
        }

        GameObject popupObject = new GameObject(
            "Collectible Reward Popup",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        popupObject.transform.SetParent(canvas.transform, false);

        TextMeshProUGUI popupText = popupObject.GetComponent<TextMeshProUGUI>();
        popupText.font = defaultFont != null ? defaultFont : TMP_Settings.defaultFontAsset;
        popupText.fontSize = 50f;
        popupText.alignment = TextAlignmentOptions.Center;
        popupText.raycastTarget = false;
        popupText.text = line;
        popupText.color = textColor;

        RectTransform popupRect = popupText.rectTransform;
        popupRect.anchorMin = Vector2.one * 0.5f;
        popupRect.anchorMax = Vector2.one * 0.5f;
        popupRect.pivot = Vector2.one * 0.5f;
        popupRect.sizeDelta = new Vector2(800f, 160f);
        popupRect.anchoredPosition = canvasPosition;
        StartCoroutine(AnimateCollectibleTextPopup(popupText));
    }

    private IEnumerator AnimateCollectibleTextPopup(TextMeshProUGUI popupText)
    {
        RectTransform popupRect = popupText.rectTransform;
        Vector2 startPosition = popupRect.anchoredPosition;
        Color popupColor = popupText.color;
        float duration = Mathf.Max(0.01f, textDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            popupRect.anchoredPosition = startPosition + Vector2.up * (10f * progress);
            popupColor.a = textColor.a * (1f - progress);
            popupText.color = popupColor;
            yield return null;
        }

        if (popupText != null)
        {
            Destroy(popupText.gameObject);
        }
    }
    void Update()
    {
     
        bool isMoving = body.linearVelocity.sqrMagnitude > 0.1f;

        if (isMoving)
        {
            Debug.Log("Object is moving!");
            anim.SetBool("IsIdle", false);
        }
        if (!isMoving)
        {
            anim.SetBool("IsIdle", true);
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

        if (isShowingThiefGoodEndingResponse)
        {
            return;
        }

        if (isthief && Time.time < thiefConversationCooldownUntil)
        {
            ShowThiefBadEndingCooldownResponse();
            return;
        }

        if (HandleThiefPackageInteraction())
        {
            return;
        }

        Transform player = GetPlayerTransform(playersInRange);
        if (player != null)
        {
            StartConversation(player);
        }
    }

    private bool HandleThiefPackageInteraction()
    {
        if (hasReceivedThiefReward)
        {
            interactionPrompt.text = thiefPostRewardResponse;
            SetPromptVisible(true);
            ShowPlayerChoices(false);
            return true;
        }

        if (!hasThiefGoodEnding && !isThiefPackageLoopActive)
        {
            return false;
        }

        if (package == null)
        {
            CompleteThiefPackageReward();
            return true;
        }

        if (goodKarmaConversationResult1 == null || goodKarmaConversationResult1.Length == 0)
        {
            Debug.LogWarning("The thief package dialogue is not configured.", this);
            return true;
        }

        if (!isThiefPackageLoopActive)
        {
            isThiefPackageLoopActive = true;
            thiefPackageDialogIndex = 0;
        }
        else
        {
            thiefPackageDialogIndex = thiefPackageDialogIndex >= goodKarmaConversationResult1.Length - 1
                ? 0
                : thiefPackageDialogIndex + 1;
        }

        interactionPrompt.text = goodKarmaConversationResult1[thiefPackageDialogIndex];
        SetPromptVisible(true);
        ShowPlayerChoices(false);
        return true;
    }

    private void CompleteThiefPackageReward()
    {
        isThiefPackageLoopActive = false;
        if (hasReceivedThiefReward || !Reward())
        {
            return;
        }

        hasReceivedThiefReward = true;
        interactionPrompt.text = thiefPackageRewardResponse;
        SetPromptVisible(true);
        ShowPlayerChoices(false);
        ShowCollectibleTextPopup("Cookie Bomb Unlocked");
    }

    private void ShowThiefBadEndingCooldownResponse()
    {
        interactionPrompt.text = thiefBadEndingCooldownResponse;
        SetPromptVisible(true);
        ShowPlayerChoices(false);

        if (thiefBadEndingResponseCoroutine != null)
        {
            StopCoroutine(thiefBadEndingResponseCoroutine);
        }
        thiefBadEndingResponseCoroutine = StartCoroutine(ClearThiefBadEndingCooldownResponse());
    }

    private IEnumerator ClearThiefBadEndingCooldownResponse()
    {
        yield return new WaitForSeconds(textDuration);

        if (!isConversationActive
            && !isShowingThiefGoodEndingResponse
            && interactionPrompt != null
            && interactionPrompt.text == thiefBadEndingCooldownResponse)
        {
            interactionPrompt.text = interactionPromptText;
            SetPromptVisible(false);
        }

        thiefBadEndingResponseCoroutine = null;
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
        interactionPrompt.text = conversationStarterOptions[ Random.Range(0, conversationStarterOptions.Length)];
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

    private IEnumerator ShowThiefGoodEndingResponse()
    {
        yield return new WaitForSeconds(textDuration);
        interactionPrompt.text = interactionPromptText;
        isShowingThiefGoodEndingResponse = false;
        thiefGoodEndingResponseCoroutine = null;
    }

    private void EndConversation()
    {
        bool wasConversationActive = isConversationActive;
        Transform conversationPlayer = interactingPlayer != null
            ? interactingPlayer
            : GetPlayerTransform(playersInRange);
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
            BadEnding(conversationPlayer);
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
    {
        if (isCop)
        {
            if (Reward())
            {
                if (Rewardint < 1)
                {
                    Rewardint++;
                    interactionPrompt.text = GuardRewardResponse;
                    SetPromptVisible(true);
                    ShowPlayerChoices(false);
                    ShowCollectibleTextPopup("Elevator Unlocked");
                }
                else
                {
                    interactionPrompt.text = GuardRewardedResponse;
                }
            }

        }
        if (isthief)
        {
            if (package == null)
            {
                hasThiefGoodEnding = true;
                CompleteThiefPackageReward();
            }
            else
            {
                hasThiefGoodEnding = true;
                isThiefPackageLoopActive = false;
                isShowingThiefGoodEndingResponse = true;
                thiefPackageDialogIndex = -1;
                interactionPrompt.text = thiefGoodEndingResponse;
                SetPromptVisible(true);
                ShowPlayerChoices(false);
                if (thiefGoodEndingResponseCoroutine != null)
                {
                    StopCoroutine(thiefGoodEndingResponseCoroutine);
                }
                thiefGoodEndingResponseCoroutine = StartCoroutine(ShowThiefGoodEndingResponse());
            }
        }
    }

    public void BadEnding()
    {
        Transform player = interactingPlayer != null
            ? interactingPlayer
            : GetPlayerTransform(playersInRange);
        BadEnding(player);
    }

    private void BadEnding(Transform player)
    {
        if (isCop)
        {
            isHostile = true;
            if (isCopPrisonTeleporting || Time.realtimeSinceStartup < nextCopArrestAllowedTime)
            {
                return;
            }
        }
        else if (isthief)
        {
            thiefConversationCooldownUntil = Time.time + ThiefBadEndingCooldownSeconds;
            return;
        }

        if (!isHostile)
        {
            return;
        }

        if (player == null)
        {
            Debug.LogWarning("Cannot send the cop's target to prison because the player is unavailable.", this);
            return;
        }

        GameObject prisonObject = GameObject.FindGameObjectWithTag("prison");
        if (prisonObject == null)
        {
            Debug.LogWarning("Cannot send the cop's target to prison because no prison object was found.", this);
            return;
        }

        Bounds npcBounds = spriteRenderer != null
            ? spriteRenderer.bounds
            : new Bounds(transform.position, Vector3.zero);
        Vector2 rayOrigin = npcBounds.center;
        Vector2 directionToPlayer = (Vector2)player.position - rayOrigin;
        if (Mathf.Abs(directionToPlayer.x) > Mathf.Epsilon)
        {
            patrolDirection = directionToPlayer.x > 0f ? 1 : -1;
            UpdateSpriteFacing();
        }

        Vector2 rayDirection = directionToPlayer.sqrMagnitude > Mathf.Epsilon
            ? directionToPlayer.normalized
            : Vector2.right * patrolDirection;
        RaycastHit2D hit = Physics2D.Raycast(
            rayOrigin,
            rayDirection,
            copBadEndingRaycastDistance,
            playerLayerMask);
        Transform hitPlayer = hit.collider != null ? FindPlayerRoot(hit.collider.transform) : null;
        if (hitPlayer != player)
        {
            Debug.LogWarning("The cop's bad-ending ray did not hit the player.", this);
            return;
        }

        canMove = true;
        DisableInteractionTriggers();
        playersInRange.Clear();
        hostileTargetPlayer = player;
        interactionPrompt.text = copBadEndingResponse;
        SetPromptVisible(true);
        ShowPlayerChoices(false);

        PlayerMovement playerMovement = player.GetComponent<PlayerMovement>();

        if (copBadEndingCoroutine != null)
        {
            StopCoroutine(copBadEndingCoroutine);
        }
        isCopPrisonTeleporting = true;
        copBadEndingCoroutine = StartCoroutine(

            TeleportPlayerToPrison(player, playerMovement, prisonObject.transform));
    }

    private void DisableInteractionTriggers()
    {
        foreach (Collider2D npcCollider in GetComponents<Collider2D>())
        {
            if (npcCollider.isTrigger)
            {
                npcCollider.enabled = false;
            }
        }
    }

    private IEnumerator TeleportPlayerToPrison(
        Transform player,
        PlayerMovement playerMovement,
        Transform prison)
    {
        yield return new WaitForSecondsRealtime(1f);

        if (player == null || prison == null)
        {
            Debug.LogWarning("Cannot complete the prison teleport because the player or prison object is unavailable.", this);
            if (playerMovement != null)
            {
                playerMovement.EnableMovement();
            }
            interactionPrompt.text = interactionPromptText;
            SetPromptVisible(false);
            isCopPrisonTeleporting = false;
            copBadEndingCoroutine = null;
            yield break;
        }

        if (playerMovement != null)
        {
            playerMovement.DisableMovement();
        }

        Rigidbody2D playerBody = player.GetComponent<Rigidbody2D>();
        if (playerBody != null)
        {
            playerBody.position = prison.position;
            playerBody.linearVelocity = Vector2.zero;
        }
        else
        {
            player.position = prison.position;
        }

        if (playerMovement != null)
        {
            playerMovement.EnableMovement();
        }

        hostileTargetPlayer = player;
        lastPrisonPosition = prison.position;
        hasBeenSentToPrison = true;
        nextCopArrestAllowedTime = Time.realtimeSinceStartup + CopArrestCooldownSeconds;

        yield return new WaitForSeconds(textDuration);
        interactionPrompt.text = interactionPromptText;
        SetPromptVisible(false);
        isCopPrisonTeleporting = false;
        copBadEndingCoroutine = null;
    }

    public void NeutralEnding()
    {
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
        if (isCop && isHostile)
        {
            CheckForEscapedPlayer();
        }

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

    private void CheckForEscapedPlayer()
    {
        if (!hasBeenSentToPrison
            || isCopPrisonTeleporting
            || Time.realtimeSinceStartup < nextCopArrestAllowedTime
            || hostileTargetPlayer == null
            || Vector2.Distance(hostileTargetPlayer.position, lastPrisonPosition) <= hostileEscapeDistance)
        {
            return;
        }

        Vector2 direction = Vector2.right * patrolDirection;
        Bounds npcBounds = spriteRenderer != null
            ? spriteRenderer.bounds
            : new Bounds(transform.position, Vector3.zero);
        Vector2 castOrigin = (Vector2)npcBounds.center
            + direction * (npcBounds.extents.x + hostileBoxCastSize.x * 0.5f);
        RaycastHit2D hit = Physics2D.BoxCast(
            castOrigin,
            hostileBoxCastSize,
            0f,
            direction,
            hostileBoxCastDistance,
            playerLayerMask);
        Transform player = hit.collider != null ? FindPlayerRoot(hit.collider.transform) : null;
        if (player == null)
        {
            return;
        }

        GameObject prisonObject = GameObject.FindGameObjectWithTag("prison");
        if (prisonObject == null)
        {
            return;
        }

        hostileTargetPlayer = player;
        isCopPrisonTeleporting = true;
        interactionPrompt.text = copEscapeResponse;
        SetPromptVisible(true);
        ShowPlayerChoices(false);

        PlayerMovement playerMovement = player.GetComponent<PlayerMovement>();

        copBadEndingCoroutine = StartCoroutine(

            TeleportPlayerToPrison(player, playerMovement, prisonObject.transform));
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


