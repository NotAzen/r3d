using System;
using UnityEngine;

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
    private Transform HoverDisplay => transform.GetChild(0);

    private bool isHover = false;
    private bool inInteraction = false;

    [SerializeField] private ElasticTween hoverTween = new();

    void Update()
    {
        // elastic tween simulation
        hoverTween.SimulatePosition();

        float hoverX = 1 - 0.5f * hoverTween.Position();
        float hoverY = Mathf.Max(0.5f * hoverTween.Position(), 0);
        HoverDisplay.localScale = new Vector2(hoverX, hoverY);
    }

    public void Interact(GameObject interactor)
    {
        if (inInteraction) Close();
        else Open();
    }

    private void Open()
    {
        inInteraction = true;
    }

    private void Close()
    {
        inInteraction = false;
    }

    public void Hover()
    {
        if (isHover) hoverTween.ShiftTarget(0); // stop hovering
        else hoverTween.ShiftTarget(1); // start hovering

        isHover = !isHover; // flip
    }
}
