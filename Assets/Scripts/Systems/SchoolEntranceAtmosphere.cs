using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Volume))]
public class SchoolEntranceAtmosphere : MonoBehaviour
{
    [SerializeField] Light headlight;       // 경찰차 왼쪽 헤드라이트
    [SerializeField] Light extraHeadlight;  // 경찰차 오른쪽 헤드라이트
    [SerializeField] Vector3 halfSize = new Vector3(9f, 4f, 8f);
    [SerializeField, Min(0.1f)] float blendDistance = 5f;
    [SerializeField] Color fogColor = new Color(0.05f, 0.06f, 0.08f);
    [SerializeField, Min(0f)] float fogDensity = 0.016f;

    Volume volume;
    float headlightIntensity, extraHeadlightIntensity;
    bool hasSavedFog, previousFog;
    Color previousFogColor;
    FogMode previousFogMode;
    float previousFogDensity;

    void Awake()
    {
        volume = GetComponent<Volume>();
        if (headlight != null) headlightIntensity = headlight.intensity;
        if (extraHeadlight != null) extraHeadlightIntensity = extraHeadlight.intensity;
    }

    void LateUpdate()
    {
        Camera view = Camera.main;
        if (view == null || SceneManager.GetActiveScene() != gameObject.scene) return;

        Vector3 position = transform.InverseTransformPoint(view.transform.position);
        Vector3 outside = new Vector3(
            Mathf.Max(0f, Mathf.Abs(position.x) - halfSize.x),
            Mathf.Max(0f, Mathf.Abs(position.y) - halfSize.y),
            Mathf.Max(0f, Mathf.Abs(position.z) - halfSize.z));
        float weight = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(outside.magnitude / blendDistance));
        volume.weight = weight;
        if (headlight != null) headlight.intensity = headlightIntensity * weight;
        if (extraHeadlight != null) extraHeadlight.intensity = extraHeadlightIntensity * weight;

        if (weight <= 0f)
        {
            RestoreFog();
            return;
        }

        if (!hasSavedFog)
        {
            previousFog = RenderSettings.fog;
            previousFogColor = RenderSettings.fogColor;
            previousFogMode = RenderSettings.fogMode;
            previousFogDensity = RenderSettings.fogDensity;
            hasSavedFog = true;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity * weight;
    }

    void OnDisable()
    {
        if (volume != null) volume.weight = 0f;
        if (headlight != null) headlight.intensity = 0f;
        if (extraHeadlight != null) extraHeadlight.intensity = 0f;
        RestoreFog();
    }

    void RestoreFog()
    {
        if (!hasSavedFog) return;
        hasSavedFog = false;
        if (SceneManager.GetActiveScene() != gameObject.scene) return;
        RenderSettings.fog = previousFog;
        RenderSettings.fogColor = previousFogColor;
        RenderSettings.fogMode = previousFogMode;
        RenderSettings.fogDensity = previousFogDensity;
    }
}
