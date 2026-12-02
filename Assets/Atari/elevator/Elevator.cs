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

    public void SimulatePosition()
    {
        position += (acceleration * positionAcceleration + velocity) * Time.deltaTime;
        velocity += acceleration * Time.deltaTime;
        acceleration = (target - position) * accelerationModifier;
    }

    public void ShiftTarget(float newTarget)
    {
        target = newTarget;
    }
}

public class Elevator : MonoBehaviour, IInteractable
{
    [Header("Object References")]
    private Transform HoverDisplay => transform.GetChild(0).GetChild(0);
    private Transform ElevatorDisplay => transform.GetChild(1).GetChild(0);
    private Transform ButtonGroup => ElevatorDisplay.GetChild(1);

    [Header("Trackers")]
    private bool inInteraction = false;
    private int floorsUnlocked = 0;

    [Header("Tweens")]
    [SerializeField] private ElasticTween hoverTween = new();
    [SerializeField] private ElasticTween displayTween = new();

    [Header("Elevator Data")]
    [SerializeField] private ElevatorFloor elevatorFloor;
    private enum ElevatorFloor
    {
        One, Two, Three
    }
    private ElevatorFloor[] AllFloors => (ElevatorFloor[])Enum.GetValues(typeof(ElevatorFloor));

    void Start()
    {
        // enums into an indexable array
        var allFloors = (ElevatorFloor[])Enum.GetValues(typeof(ElevatorFloor));

        for (int i = 0; i < ButtonGroup.childCount; i++)
        {
            // automatically assign button functions
            ButtonGroup.GetChild(i).GetComponent<Button>().onClick.AddListener(() => TeleportFloor(allFloors[i]));
        }
    }

    void Update()
    {
        UpdateElevatorButtons();
        AnimateDisplays();
    }

    private void UpdateElevatorButtons()
    {
        for (int i = 0; i < ButtonGroup.childCount; i++)
        {
            if (i <= floorsUnlocked)
            {
                var allFloors = (ElevatorFloor[])Enum.GetValues(typeof(ElevatorFloor));
            }
            else
            {

            }
        }
    }

    private void AnimateDisplays()
    {
        // elastic tween simulation
        hoverTween.SimulatePosition();
        displayTween.SimulatePosition();

        float hoverX = 2f - hoverTween.Position();
        float hoverY = Mathf.Max(hoverTween.Position(), 0);
        HoverDisplay.localScale = new Vector2(hoverX, hoverY);

        float displayX = 2f - displayTween.Position();
        float displayY = Mathf.Max(displayTween.Position(), 0);
        ElevatorDisplay.localScale = new Vector2(displayX, displayY);
    }

    public void Interact(GameObject interactor, bool close = false)
    {
        if (close || inInteraction) Close();
        else Open();
    }

    private void Open()
    {
        inInteraction = true;
        displayTween.ShiftTarget(1);
    }

    private void Close()
    {
        displayTween.ShiftTarget(0);
    }

    public void Hover(bool close = false)
    {
        if (close) hoverTween.ShiftTarget(0); // stop hovering
        else hoverTween.ShiftTarget(1); // start hovering
    }

    private void TeleportFloor(ElevatorFloor floor)
    {
        foreach (GameObject obj in GameObject.FindGameObjectsWithTag("Elevator"))
        {

        }
    }
}
