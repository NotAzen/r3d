using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlayButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private RectTransform mask;
    private float pixelSize;
    [SerializeField] private float targetWidth;
    [SerializeField] private ElasticTween tween;

    private Image fade;
    private bool inTransition = false;
    private float startTime;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        fade = transform.parent.GetChild(6).GetComponent<Image>();
        mask = (RectTransform)transform.parent.GetChild(5);
        pixelSize = mask.transform.GetComponent<Image>().material.GetFloat("_PixelSize");
    }

    // Update is called once per frame
    void Update()
    {
        if (!inTransition)
        {
            tween.SimulatePosition();

            float pixelTarget = targetWidth * tween.Position();
            pixelTarget -= pixelTarget % pixelSize;
            mask.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, pixelTarget);
            //Debug.Log(pixelTarget);
        }
        else
        {
            float multiplier = Mathf.Pow(10f, Time.deltaTime);
            mask.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, mask.rect.width * multiplier);

            fade.color = new Color(0, 0, 0, Time.time - startTime); // fade of doom
        }
    }

    public void StartTransition()
    {
        startTime = Time.time;
        inTransition = true;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (inTransition) return;

        tween.ShiftTarget(1);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (inTransition) return;

        tween.ShiftTarget(0);
    }
}
