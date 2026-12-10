using UnityEngine;
using UnityEngine.Rendering.Universal;

public class RandomLights : MonoBehaviour
{

    public Light2D[] Lights;

    public AnimationCurve Brightness;

    private float offset;
    private float time;

    private void Awake()
    {
        offset = Random.Range(0f, 1f);
    }

    void Update()
    {
        for(int i = Lights.Length - 1; i >= 0; i--) {
            Lights[i].intensity = Brightness.Evaluate(offset + Mathf.Repeat(time, 1));
        }

        time += Time.deltaTime * Mathf.PerlinNoise1D(offset + Time.time);
    }
}
