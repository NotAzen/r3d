using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

[Serializable]
public class Vector2ElasticTween
{
    [SerializeField] private float accelerationModifier = 100f;
    [SerializeField] private float positionAcceleration = 0.1f;

    private Vector2 acceleration;
    private Vector2 velocity;
    private Vector2 position;
    private Vector2 target;

    public Vector2 Position()
    {
        return position;
    }

    public Vector2 Target()
    {
        return target;
    }

    public Vector2ElasticTween(float accMod = 100, float posAcc = 0.1f)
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

    public void ShiftTarget(Vector2 newTarget)
    {
        target = newTarget;
    }

    // pleeeease only use this if you know what you're doing kthxxx
    public void SetPosition(Vector2 newPosition)
    {
        position = newPosition;
    }
}

public class PushHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Behavior")]
    [SerializeField] private float scalePercentage = 0.1f;
    [SerializeField] private float pushAmount = 100f;
    public Vector2 OriginalPosition { get; private set; } // readonly property for the original position of the object
    [SerializeField] private Color hoverColor = Color.white;
    private Color originalColor;

    [Header("Tweens")]
    [SerializeField] private ElasticTween pushTween;
    [SerializeField] private Vector2ElasticTween pullTween;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        OriginalPosition = transform.localPosition;
        
        originalColor = transform.GetComponent<Image>().color;
        pullTween.SetPosition(transform.localPosition);
        pullTween.ShiftTarget(transform.localPosition);
    }

    // Update is called once per frame
    void Update()
    {
        // push tween
        pushTween.SimulatePosition();
        transform.localScale = Vector3.one * (1 + scalePercentage * pushTween.Position());
        transform.GetComponent<Image>().color = Color.Lerp(originalColor, hoverColor, pushTween.Position()); // change color of background based on the push tween position
        Color.RGBToHSV(transform.GetComponent<Image>().color, out float h, out float s, out float v); // convert bg color to hsv to get the brightness value
        transform.GetChild(0).GetComponent<TextMeshProUGUI>().color = Color.Lerp(Color.black, Color.white, 1 - Mathf.RoundToInt(v)); // change color of text based on the brightness of the background color

        // pull tween
        pullTween.SimulatePosition();
        transform.localPosition = pullTween.Position();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pushTween.ShiftTarget(1);

        // function for returning the amount to push based on the distance from the center of the push
        float pushAmountFunction(float x)
        {
            float exponent = 1 - x / pushAmount;
            return Mathf.Pow(1.5f, exponent) * pushAmount;
        }

        // push every other element
        for (int i = 0; i < transform.parent.childCount; i++)
        {
            Transform child = transform.parent.GetChild(i);
            PushHover childHover = child.GetComponent<PushHover>();

            // object has pushhover + don't push yourself
            if (childHover != null && child != transform)
            {
                // push the other elements away
                Vector2 pushDirection = childHover.OriginalPosition - OriginalPosition;
                float pushMagnitude = pushAmountFunction(pushDirection.magnitude);

                childHover.pullTween.ShiftTarget((Vector2)child.localPosition + pushDirection.normalized * pushMagnitude);
            }
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pushTween.ShiftTarget(0);

        // push every other element
        for (int i = 0; i < transform.parent.childCount; i++)
        {
            Transform child = transform.parent.GetChild(i);
            PushHover childHover = child.GetComponent<PushHover>();

            // object has pushhover + don't push yourself
            if (childHover != null && child != transform)
            {
                childHover.pullTween.ShiftTarget(childHover.OriginalPosition);
            }
        }
    }
}
