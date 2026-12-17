using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
[RequireComponent(typeof(RectTransform))]
public class ShaderMask : MonoBehaviour
{
    private Image image;
    private RectTransform rectTransform;

    void Awake()
    {
        image = GetComponent<Image>();
        rectTransform = GetComponent<RectTransform>();
    }

    // Update is called once per frame
    void Update()
    {
        image.materialForRendering.SetFloat("_Width", rectTransform.rect.width);
        image.materialForRendering.SetFloat("_Height", rectTransform.rect.height);
    }
}
