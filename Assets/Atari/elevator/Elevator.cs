using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[Serializable]
public struct ColorPair
{
    public Color primaryColor;
    public Color secondaryColor;
}

[Serializable]
public class ElasticTween
{
    [SerializeField] private float accelerationModifier = 100f;
    [SerializeField] private float positionAcceleration = 0.1f;

    private float acceleration;
    private float velocity;
    private float position;
    private float target;

    public float Position()
    {
        return position;
    }

    public float Target()
    {
        return target;
    }

    public ElasticTween(float accMod = 100, float posAcc = 0.1f)
    {
        accelerationModifier = accMod;
        positionAcceleration = posAcc;
    }

    public void SimulatePosition(bool usesRealtime = false)
    {
        float dt = Time.deltaTime;
        if (usesRealtime) dt = Time.unscaledDeltaTime;

        position += (acceleration * positionAcceleration + velocity) * dt;
        velocity += acceleration * dt;
        acceleration = (target - position) * accelerationModifier;
    }

    public void ShiftTarget(float newTarget)
    {
        target = newTarget;
    }

    // pleeeease only use this if you know what you're doing kthxxx
    public void SetPosition(float newPosition)
    {
        position = newPosition;
    }
}

public enum ElevatorFloor
{
    One, Two
}

[RequireComponent(typeof(Animator))]
public class Elevator : MonoBehaviour, IInteractable
{
    [Header("Object References")]
    private GameObject player => GameObject.FindGameObjectWithTag("Player");
    private Transform HoverDisplay => transform.GetChild(0).GetChild(0);
    private float originalHoverSize;
    private Image HoldBar => HoverDisplay.GetChild(0).GetComponent<Image>();
    private Transform ElevatorDisplay => transform.GetChild(1).GetChild(0);
    private float originalElevatorSize;
    private Transform ButtonGroup => ElevatorDisplay.GetChild(1);
    private Animator ElevatorAnimator => GetComponent<Animator>();

    [Header("Trackers")]
    private bool starting = false;
    private InputAction action;
    private bool inInteraction = false;
    private bool recentlyExited = false;
    private static bool secondFloorUnlocked = false;

    [Header("Tweens")]
    [SerializeField] private ElasticTween hoverTween = new();
    [SerializeField] private ElasticTween displayTween = new();
    [SerializeField] private float holdTweenPercentage = 0.2f;

    [Header("Colors")]
    [SerializeField] private ColorPair inactiveColors;
    [SerializeField] private ColorPair activeColors;

    [Header("Elevator Data")]
    [SerializeField] private ElevatorFloor elevatorFloor;

    void Start()
    {
        // reset elevator unlock
        secondFloorUnlocked = false;

        originalHoverSize = HoverDisplay.localScale.x;
        originalElevatorSize = ElevatorDisplay.localScale.x;

        // enums into an indexable array
        var allFloors = (ElevatorFloor[])Enum.GetValues(typeof(ElevatorFloor));

        for (int i = 0; i < ButtonGroup.childCount; i++)
        {
            // automatically assign button functions
            ElevatorFloor floor = allFloors[i];
            ButtonGroup.GetChild(i).GetComponent<Button>().onClick.AddListener(() => TeleportFloor(floor));
        }
    }

    void Update()
    {
        UpdateButtons();
        AnimateHoldBar();
        AnimateDisplays();

        ElevatorAnimator.SetBool("isOpen", hoverTween.Target() == 1);
    }

    public void StartInteract(InputAction action)
    {
        this.action = action;

        if (inInteraction)
        {
            recentlyExited = true;
            Close();
        }
        else
        {
            recentlyExited = false;
            starting = true;
        }
    }

    public void CancelInteract()
    {
        starting = false;
    }

    [ContextMenu("Lock Second Floor")]
    private void LockSecondFloor()
    {
        secondFloorUnlocked = true;
    }

    [ContextMenu("Unlock Second Floor")]
    public void UnlockSecondFloor()
    {
        secondFloorUnlocked = true;
    }

    private void UpdateButtons()
    {
        // unlock button
        ButtonGroup.GetChild(1).GetComponent<Button>().interactable = secondFloorUnlocked;

        for (int i = 0; i < ButtonGroup.childCount; i++)
        {
            // button itself
            Transform button = ButtonGroup.GetChild(i);

            // components
            Image buttonBG = button.GetComponent<Image>();
            TextMeshProUGUI buttonText = button.GetComponentInChildren<TextMeshProUGUI>();

            // can interact
            if (button.GetComponent<Button>().interactable)
            {
                buttonBG.color = activeColors.primaryColor;
                buttonText.color = activeColors.secondaryColor;
            }
            // not can interact
            else
            {
                buttonBG.color = inactiveColors.primaryColor;
                buttonText.color = inactiveColors.secondaryColor;
            }
        }
    }

    private void AnimateHoldBar()
    {
        // Stop
        if (action == null) return;

        //float goal = (Time.time - startTime) / duration;
        float goal = action.GetTimeoutCompletionPercentage();
        float t = 1f - Mathf.Pow(1f - holdTweenPercentage, Time.deltaTime);
        if (starting && goal != 1) t = 1; // immediate snap if it is starting an interaction
        if (recentlyExited || goal == 1) goal = 0; // Nothing if it exited an interaction OR it already completed it
        //Debug.Log(goal);
        HoldBar.fillAmount = Mathf.Lerp(HoldBar.fillAmount, goal, t);
    }

    private void AnimateDisplays()
    {
        // elastic tween simulation
        hoverTween.SimulatePosition(usesRealtime: true);
        displayTween.SimulatePosition(usesRealtime: true);

        float hoverX = 2f - hoverTween.Position();
        float hoverY = Mathf.Max(hoverTween.Position(), 0);
        HoverDisplay.localScale = new Vector2(hoverX, hoverY) * originalHoverSize;

        float displayX = 2f - displayTween.Position();
        float displayY = Mathf.Max(displayTween.Position(), 0);
        ElevatorDisplay.localScale = new Vector2(displayX, displayY) * originalElevatorSize;
    }

    public void Interact(GameObject interactor, bool close = false)
    {
        if (close || recentlyExited) Close();
        else Open();
    }

    private void Open()
    {
        inInteraction = true;
        displayTween.ShiftTarget(1);

        // Stop Moving PLlease
        player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        player.GetComponent<PlayerMovement>().DisableMovement();
    }

    private void Close()
    {
        inInteraction = false;
        displayTween.ShiftTarget(0);

        // ok u can move now
        player.GetComponent<PlayerMovement>().EnableMovement();
    }

    public void Hover(bool close = false)
    {
        if (close) hoverTween.ShiftTarget(0); // stop hovering
        else hoverTween.ShiftTarget(1); // start hovering
    }

    public void TeleportFloor(ElevatorFloor floor)
    {
        // if its the same floor nothing should happen
        if (floor == elevatorFloor) return;

        foreach (GameObject obj in GameObject.FindGameObjectsWithTag("Elevator"))
        {
            if (obj.GetComponent<Elevator>().elevatorFloor != floor) continue;

            Close();

            player.transform.position = obj.transform.position;
        }
    }

    public void UnlockFloors(ElevatorFloor floor)
    {
        if (floor == ElevatorFloor.Two)
        {
            secondFloorUnlocked = true;
        }
    }
}
