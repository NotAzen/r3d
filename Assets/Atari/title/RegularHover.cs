using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class RegularHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private TextMeshProUGUI text;
    [SerializeField] private float targetSpacing = 10;
    [SerializeField] private ElasticTween tween;

    void Start()
    {
        text = transform.GetChild(0).GetComponent<TextMeshProUGUI>();
    }

    void Update()
    {
        tween.SimulatePosition();

        text.characterSpacing = targetSpacing * tween.Position();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        tween.ShiftTarget(1);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        tween.ShiftTarget(0);
    }
}
