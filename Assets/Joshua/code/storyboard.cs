
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using UnityEngine.UI;

[RequireComponent(typeof(Camera))]
public class storyboard : MonoBehaviour
{
    private const int ArcLengthSamplesPerSegment = 64;

    private enum KnotCameraPreset
    {
        None,
        SlightShake,
        MediumShake,
        StrongShake
    }

    [System.Serializable]
    private class KnotCameraControl
    {
        public KnotCameraPreset preset;
        [Range(0f, 2f)] public float strength = 1f;
        [Tooltip("Orthographic size or vertical field of view, depending on camera mode.")]
        [Min(0.01f)] public float cameraSize = 8f;
        [Tooltip("World-space Euler rotation applied at this knot.")]
        public Vector3 cameraRotation;
    }

    [SerializeField] private SplineContainer cameraPath;
    [SerializeField] private Image fadeOverlay;
    [SerializeField, Min(0.01f)] private float travelDuration = 10f;
    [SerializeField, Min(0.01f)] private float fadeDuration = 2f;
    [SerializeField, Min(0f)] private float knotPauseDuration = 1f;
    [SerializeField, Tooltip("Each list element controls the matching zero-based spline knot.")]
    private List<KnotCameraControl> knotCameraControls = new List<KnotCameraControl>();
    [SerializeField, Min(2)] private int gizmoSamples = 20;
    [SerializeField, Min(0.1f)] private float cameraGizmoDistance = 8f;
    [SerializeField, Tooltip("Zero-based knot indices where the camera frustum gizmo is drawn.")]
    private List<int> cameraGizmoKnotIndices = new List<int>();

    private float elapsedSegmentTime;
    private float elapsedKnotPause;
    private float elapsedFadeTime;
    private int segmentCount;
    private int currentSegment;
    private float[,] segmentArcLengths;
    private float[] segmentLengths;
    private float totalPathLength;
    private int pausedKnotIndex;
    private Camera cameraComponent;
    private float defaultCameraSize;
    private Quaternion defaultCameraRotation;
    private bool isPaused = true;
    private bool reachedEndKnot;
    private bool isFading;
    private bool sceneLoadRequested;
    public string sceneName;

    void Start()
    {
        if (cameraPath == null)
        {
            Debug.LogError("A spline container must be assigned to the storyboard.", this);
            enabled = false;
            return;
        }

        int knotCount = cameraPath.Spline.Count;
        if (knotCount < 2)
        {
            Debug.LogError("The storyboard spline must contain at least two knots.", this);
            enabled = false;
            return;
        }

        cameraComponent = GetComponent<Camera>();
        defaultCameraSize = cameraComponent.orthographic
            ? cameraComponent.orthographicSize
            : cameraComponent.fieldOfView;
        defaultCameraRotation = transform.rotation;

        EnsureKnotCameraControls(knotCount);
        segmentCount = cameraPath.Spline.Closed ? knotCount : knotCount - 1;
        if (!BuildArcLengthCache())
        {
            enabled = false;
            return;
        }

        fadeOverlay = fadeOverlay != null ? fadeOverlay : CreateFadeOverlay();
        fadeOverlay.color = new Color(0f, 0f, 0f, 0f);

        if (!SetCameraAtKnot(0))
        {
            enabled = false;
        }
    }

    void LateUpdate()
    {
        if (!isFading)
        {
            if (isPaused)
            {
                elapsedKnotPause += Time.deltaTime;
                if (elapsedKnotPause < knotPauseDuration)
                {
                    ApplyKnotCameraPreset(pausedKnotIndex);
                    return;
                }

                elapsedKnotPause = 0f;
                if (!SetCameraAtKnot(pausedKnotIndex))
                {
                    enabled = false;
                    return;
                }

                if (reachedEndKnot)
                {
                    isFading = true;
                    return;
                }

                isPaused = false;
            }

            float segmentDuration = Mathf.Max(
                0.01f,
                Mathf.Max(0.01f, travelDuration) * segmentLengths[currentSegment] / totalPathLength);
            elapsedSegmentTime += Time.deltaTime;
            float segmentProgress = Mathf.Clamp01(elapsedSegmentTime / segmentDuration);
            if (segmentProgress >= 1f)
            {
                pausedKnotIndex = currentSegment + 1;
                if (cameraPath.Spline.Closed)
                {
                    pausedKnotIndex %= cameraPath.Spline.Count;
                }

                if (!SetCameraAtKnot(pausedKnotIndex))
                {
                    enabled = false;
                    return;
                }

                elapsedSegmentTime = 0f;
                isPaused = true;
                if (currentSegment == segmentCount - 1)
                {
                    reachedEndKnot = true;
                }
                else
                {
                    currentSegment++;
                }
            }
            else
            {
                float curveProgress = GetCurveProgress(segmentProgress);
                if (!TryGetSegmentPosition(currentSegment, curveProgress, out Vector3 position))
                {
                    enabled = false;
                    return;
                }

                transform.position = position;
                ApplyCameraSettingsAlongSegment(currentSegment, curveProgress);
            }

            return;
        }

        elapsedFadeTime += Time.deltaTime;
        Color color = fadeOverlay.color;
        color.a = Mathf.Clamp01(elapsedFadeTime / Mathf.Max(0.01f, fadeDuration));
        fadeOverlay.color = color;

        if (color.a >= 1f && !sceneLoadRequested)
        {
            sceneLoadRequested = true;
            LoadNextScene();
        }
    }

    private void OnValidate()
    {
        if (cameraPath != null && cameraPath.Spline != null)
        {
            EnsureKnotCameraControls(cameraPath.Spline.Count);
        }
    }

    private void EnsureKnotCameraControls(int knotCount)
    {
        Camera camera = cameraComponent != null ? cameraComponent : GetComponent<Camera>();
        float size = camera != null
            ? camera.orthographic ? camera.orthographicSize : camera.fieldOfView
            : 8f;
        Vector3 rotation = transform.eulerAngles;

        while (knotCameraControls.Count < knotCount)
        {
            knotCameraControls.Add(new KnotCameraControl
            {
                cameraSize = size,
                cameraRotation = rotation
            });
        }
    }

    private void ApplyKnotCameraPreset(int knotIndex)
    {
        if (knotIndex < 0 || knotIndex >= knotCameraControls.Count ||
            !TryGetKnotPosition(knotIndex, out Vector3 knotPosition))
        {
            return;
        }

        transform.position = knotPosition;
        ApplyCameraSettingsAtKnot(knotIndex);
        transform.rotation = GetKnotCameraRotation(knotIndex, transform.rotation);
    }

    private Quaternion GetKnotCameraRotation(int knotIndex, Quaternion baseRotation)
    {
        if (knotIndex < 0 || knotIndex >= knotCameraControls.Count)
        {
            return baseRotation;
        }

        KnotCameraControl control = knotCameraControls[knotIndex];
        float amplitudeDegrees;
        float frequency;
        switch (control.preset)
        {
            case KnotCameraPreset.SlightShake:
                amplitudeDegrees = 0.35f;
                frequency = 12f;
                break;
            case KnotCameraPreset.MediumShake:
                amplitudeDegrees = 1f;
                frequency = 16f;
                break;
            case KnotCameraPreset.StrongShake:
                amplitudeDegrees = 2f;
                frequency = 20f;
                break;
            default:
                return baseRotation;
        }

        float time = Time.time * frequency;
        float yaw = (Mathf.PerlinNoise(0f, time) * 2f - 1f) * amplitudeDegrees * control.strength;
        float pitch = (Mathf.PerlinNoise(10f, time) * 2f - 1f) * amplitudeDegrees * control.strength;
        float roll = (Mathf.PerlinNoise(20f, time) * 2f - 1f) * amplitudeDegrees * control.strength;
        return baseRotation * Quaternion.Euler(pitch, yaw, roll);
    }

    private void ApplyCameraSettingsAtKnot(int knotIndex)
    {
        GetCameraSettings(knotIndex, out float size, out Quaternion rotation);
        SetCameraSize(size);
        transform.rotation = rotation;
    }

    private void ApplyCameraSettingsAlongSegment(int segmentIndex, float progress)
    {
        int nextKnotIndex = (segmentIndex + 1) % cameraPath.Spline.Count;
        GetCameraSettings(segmentIndex, out float startSize, out Quaternion startRotation);
        GetCameraSettings(nextKnotIndex, out float endSize, out Quaternion endRotation);
        SetCameraSize(Mathf.Lerp(startSize, endSize, progress));
        transform.rotation = Quaternion.Slerp(startRotation, endRotation, progress);
    }

    private void GetCameraSettings(int knotIndex, out float size, out Quaternion rotation)
    {
        size = defaultCameraSize;
        rotation = defaultCameraRotation;
        if (knotIndex < 0 || knotIndex >= knotCameraControls.Count)
        {
            return;
        }

        KnotCameraControl control = knotCameraControls[knotIndex];
        size = control.cameraSize;
        rotation = Quaternion.Euler(control.cameraRotation);
    }

    private void SetCameraSize(float size)
    {
        if (cameraComponent.orthographic)
        {
            cameraComponent.orthographicSize = Mathf.Max(0.01f, size);
        }
        else
        {
            cameraComponent.fieldOfView = Mathf.Clamp(size, 1f, 179f);
        }
    }

    private void LoadNextScene()
    {
        int activeBuildIndex = SceneManager.GetActiveScene().buildIndex;
        int nextBuildIndex = activeBuildIndex < 0 ? 0 : activeBuildIndex + 1;
        if (nextBuildIndex >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogError("There is no next scene enabled in Build Settings.", this);
            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    private bool BuildArcLengthCache()
    {
        segmentArcLengths = new float[segmentCount, ArcLengthSamplesPerSegment + 1];
        segmentLengths = new float[segmentCount];
        totalPathLength = 0f;

        for (int segment = 0; segment < segmentCount; segment++)
        {
            if (!TryGetKnotPosition(segment, out Vector3 previousPosition))
            {
                return false;
            }

            float length = 0f;
            for (int sample = 1; sample <= ArcLengthSamplesPerSegment; sample++)
            {
                float segmentProgress = sample / (float)ArcLengthSamplesPerSegment;
                int nextKnot = (segment + 1) % cameraPath.Spline.Count;
                Vector3 position;
                bool gotPosition;
                if (sample == ArcLengthSamplesPerSegment)
                {
                    gotPosition = TryGetKnotPosition(nextKnot, out position);
                }
                else
                {
                    gotPosition = TryGetSegmentPosition(segment, segmentProgress, out position);
                }

                if (!gotPosition)
                {
                    return false;
                }

                length += Vector3.Distance(previousPosition, position);
                segmentArcLengths[segment, sample] = length;
                previousPosition = position;
            }

            segmentLengths[segment] = length;
            totalPathLength += length;
        }

        if (totalPathLength <= Mathf.Epsilon)
        {
            Debug.LogError("The storyboard spline must have a non-zero length.", this);
            return false;
        }

        return true;
    }

    private float GetCurveProgress(float segmentProgress)
    {
        float targetDistance = segmentProgress * segmentLengths[currentSegment];
        float previousDistance = 0f;

        for (int sample = 1; sample <= ArcLengthSamplesPerSegment; sample++)
        {
            float distance = segmentArcLengths[currentSegment, sample];
            if (targetDistance <= distance)
            {
                float sampleLength = distance - previousDistance;
                float sampleProgress = sampleLength > Mathf.Epsilon
                    ? (targetDistance - previousDistance) / sampleLength
                    : 0f;
                return (sample - 1 + sampleProgress) / ArcLengthSamplesPerSegment;
            }

            previousDistance = distance;
        }

        return 1f;
    }

    private bool TryGetSegmentPosition(int segmentIndex, float progress, out Vector3 position)
    {
        int splineSegmentCount = cameraPath.Spline.Closed
            ? cameraPath.Spline.Count
            : cameraPath.Spline.Count - 1;
        if (segmentIndex < 0 || segmentIndex >= splineSegmentCount)
        {
            Debug.LogError($"Segment index {segmentIndex} is outside the storyboard spline.", this);
            position = Vector3.zero;
            return false;
        }

        if (progress <= 0f)
        {
            return TryGetKnotPosition(segmentIndex, out position);
        }

        int nextKnot = (segmentIndex + 1) % cameraPath.Spline.Count;
        if (progress >= 1f)
        {
            return TryGetKnotPosition(nextKnot, out position);
        }

        var curve = cameraPath.Spline.GetCurve(segmentIndex);
        float inverse = 1f - progress;
        var localPosition =
            curve.P0 * (inverse * inverse * inverse) +
            curve.P1 * (3f * inverse * inverse * progress) +
            curve.P2 * (3f * inverse * progress * progress) +
            curve.P3 * (progress * progress * progress);

        Vector3 localPositionVector = new Vector3(localPosition.x, localPosition.y, localPosition.z);
        position = cameraPath.transform.TransformPoint(localPositionVector);
        return true;
    }

    private bool SetCameraAtKnot(int knotIndex)
    {
        if (!TryGetKnotPosition(knotIndex, out Vector3 position))
        {
            return false;
        }

        transform.position = position;
        ApplyCameraSettingsAtKnot(knotIndex);
        return true;
    }

    private bool TryGetKnotPosition(int knotIndex, out Vector3 position)
    {
        int knotCount = cameraPath.Spline.Count;
        if (cameraPath.Spline.Closed)
        {
            knotIndex = (knotIndex % knotCount + knotCount) % knotCount;
        }
        else if (knotIndex < 0 || knotIndex >= knotCount)
        {
            Debug.LogError($"Knot index {knotIndex} is outside the storyboard spline.", this);
            position = Vector3.zero;
            return false;
        }

        var knotPosition = cameraPath.Spline[knotIndex].Position;
        Vector3 localPosition = new Vector3(knotPosition.x, knotPosition.y, knotPosition.z);
        position = cameraPath.transform.TransformPoint(localPosition);
        return true;
    }

    private Image CreateFadeOverlay()
    {
        GameObject canvasObject = new GameObject("Storyboard Fade Canvas", typeof(RectTransform), typeof(Canvas));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        GameObject imageObject = new GameObject("Black Fade", typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(canvas.transform, false);

        RectTransform rectTransform = imageObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        Image image = imageObject.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0f);
        image.raycastTarget = false;
        return image;
    }

    private void OnDrawGizmos()
    {
        if (cameraPath == null || cameraPath.Spline.Count < 2)
        {
            return;
        }

        Camera camera = GetComponent<Camera>();
        if (camera == null)
        {
            return;
        }

        Color previousColor = Gizmos.color;
        int knotCount = cameraPath.Spline.Count;
        int segments = cameraPath.Spline.Closed ? knotCount : knotCount - 1;
        int samplesPerSegment = Mathf.Max(2, gizmoSamples);
        Vector3 previousPosition = Vector3.zero;
        bool hasPreviousPosition = false;

        for (int segment = 0; segment < segments; segment++)
        {
            for (int sample = 0; sample <= samplesPerSegment; sample++)
            {
                if (segment > 0 && sample == 0)
                {
                    continue;
                }

                float progress = sample / (float)samplesPerSegment;
                if (!TryGetSegmentPosition(segment, progress, out Vector3 point))
                {
                    Gizmos.color = previousColor;
                    return;
                }

                if (hasPreviousPosition)
                {
                    Gizmos.color = Color.cyan;
                    Gizmos.DrawLine(previousPosition, point);
                }

                previousPosition = point;
                hasPreviousPosition = true;
            }
        }

        for (int knot = 0; knot < knotCount; knot++)
        {
            if (!TryGetKnotPosition(knot, out Vector3 point))
            {
                Gizmos.color = previousColor;
                return;
            }

            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(point, 0.12f);
            if (cameraGizmoKnotIndices.Contains(knot))
            {
                GetGizmoCameraSettings(knot, camera, out float cameraSize, out Quaternion cameraRotation);
                if (Application.isPlaying && isPaused && knot == pausedKnotIndex)
                {
                    cameraRotation = GetKnotCameraRotation(knot, cameraRotation);
                }

                Gizmos.color = Color.magenta;
                DrawCamera(point, camera, cameraRotation, cameraSize);
            }
        }

        Gizmos.color = previousColor;
    }

    private void GetGizmoCameraSettings(int knotIndex, Camera camera, out float size, out Quaternion rotation)
    {
        size = camera.orthographic ? camera.orthographicSize : camera.fieldOfView;
        rotation = transform.rotation;
        if (knotIndex >= 0 && knotIndex < knotCameraControls.Count)
        {
            KnotCameraControl control = knotCameraControls[knotIndex];
            size = control.cameraSize;
            rotation = Quaternion.Euler(control.cameraRotation);
        }
    }

    private void DrawCamera(Vector3 position, Camera camera, Quaternion rotation, float cameraSize)
    {
        float nearDistance = Mathf.Max(0.01f, camera.nearClipPlane);
        float farDistance = Mathf.Max(nearDistance + 0.01f, Mathf.Min(cameraGizmoDistance, camera.farClipPlane));
        Vector3 right = rotation * Vector3.right;
        Vector3 up = rotation * Vector3.up;
        Vector3 forward = rotation * Vector3.forward;

        GetCameraPlane(camera, cameraSize, position, right, up, forward, nearDistance,
            out Vector3 nearTopLeft, out Vector3 nearTopRight, out Vector3 nearBottomLeft, out Vector3 nearBottomRight);
        GetCameraPlane(camera, cameraSize, position, right, up, forward, farDistance,
            out Vector3 farTopLeft, out Vector3 farTopRight, out Vector3 farBottomLeft, out Vector3 farBottomRight);

        Gizmos.DrawLine(nearTopLeft, nearTopRight);
        Gizmos.DrawLine(nearTopRight, nearBottomRight);
        Gizmos.DrawLine(nearBottomRight, nearBottomLeft);
        Gizmos.DrawLine(nearBottomLeft, nearTopLeft);
        Gizmos.DrawLine(farTopLeft, farTopRight);
        Gizmos.DrawLine(farTopRight, farBottomRight);
        Gizmos.DrawLine(farBottomRight, farBottomLeft);
        Gizmos.DrawLine(farBottomLeft, farTopLeft);
        Gizmos.DrawLine(nearTopLeft, farTopLeft);
        Gizmos.DrawLine(nearTopRight, farTopRight);
        Gizmos.DrawLine(nearBottomLeft, farBottomLeft);
        Gizmos.DrawLine(nearBottomRight, farBottomRight);
    }

    private static void GetCameraPlane(
        Camera camera,
        float cameraSize,
        Vector3 position,
        Vector3 right,
        Vector3 up,
        Vector3 forward,
        float distance,
        out Vector3 topLeft,
        out Vector3 topRight,
        out Vector3 bottomLeft,
        out Vector3 bottomRight)
    {
        float halfHeight = camera.orthographic
            ? cameraSize
            : Mathf.Tan(cameraSize * 0.5f * Mathf.Deg2Rad) * distance;
        float halfWidth = halfHeight * camera.aspect;
        Vector3 center = position + forward * distance;

        topLeft = center - right * halfWidth + up * halfHeight;
        topRight = center + right * halfWidth + up * halfHeight;
        bottomLeft = center - right * halfWidth - up * halfHeight;
        bottomRight = center + right * halfWidth - up * halfHeight;
    }
}
