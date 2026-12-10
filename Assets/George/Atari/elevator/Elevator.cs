using System;
using UnityEngine;
using UnityEngine.UI;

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
}

public enum ElevatorFloor
{
    One, Two
}

public class Elevator : MonoBehaviour, IInteractable
{
    [Header("Object References")]
    private GameObject player => GameObject.FindGameObjectWithTag("Player");
    private Transform HoverDisplay => transform.GetChild(0).GetChild(0);
    private float originalHoverSize;
    private Transform ElevatorDisplay => transform.GetChild(1).GetChild(0);
    private float originalElevatorSize;
    private Transform ButtonGroup => ElevatorDisplay.GetChild(1);

    [Header("Trackers")]
    private bool inInteraction = false;
    private bool recentlyExited = false;
    private static bool secondFloorUnlocked;

    [Header("Tweens")]
    [SerializeField] private ElasticTween hoverTween = new();
    [SerializeField] private ElasticTween displayTween = new();
    [SerializeField] private ElasticTween holdTween = new();

    [Header("Elevator Data")]
    [SerializeField] private ElevatorFloor elevatorFloor;

    void Start()
    {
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
        AnimateHoldBar();
        AnimateDisplays();
    }

    public void StartInteract()
    {
        if (inInteraction)
        {
            recentlyExited = true;
            Close();
        }
        else
        {
            recentlyExited = false;
        }
    }

    public void CancelInteract()
    {

    }

    private void AnimateHoldBar()
    {
        holdTween.SimulatePosition();

        HoverDisplay.GetChild(0).GetComponent<UnityEngine.UI.Image>();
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
        foreach (GameObject obj in GameObject.FindGameObjectsWithTag("Elevator"))
        {
            if (obj.GetComponent<Elevator>().elevatorFloor != floor) continue;

            Close();

            player.transform.position = obj.transform.position;
        }
    }

    public void UnlockFloors(ElevatorFloor floor)
    {
    }
}
