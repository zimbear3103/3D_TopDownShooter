using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class CityLighting : MonoBehaviour
{
    [SerializeField, ColorUsage(false)] private Color m_moonlight = new(0.64f, 0.77f, 1f);
    [SerializeField, Min(0f)] private float m_moonlightIntensity = 1.05f;
    [SerializeField, ColorUsage(false)] private Color m_streetAmbient = new(0.40f, 0.44f, 0.49f);

    private Light m_directionalLight;
    private Color m_originalLightColor;
    private float m_originalLightIntensity;
    private AmbientMode m_originalAmbientMode;
    private Color m_originalAmbient;

    private void OnEnable()
    {
        m_originalAmbientMode = RenderSettings.ambientMode;
        m_originalAmbient = RenderSettings.ambientLight;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = m_streetAmbient;

        foreach (Light light in FindObjectsByType<Light>())
        {
            if (light.type != LightType.Directional || !light.isActiveAndEnabled || light.gameObject.scene != gameObject.scene)
                continue;

            m_directionalLight = light;
            m_originalLightColor = light.color;
            m_originalLightIntensity = light.intensity;
            light.color = m_moonlight;
            light.intensity = m_moonlightIntensity;
            break;
        }
    }

    private void OnDisable()
    {
        if (m_directionalLight != null)
        {
            m_directionalLight.color = m_originalLightColor;
            m_directionalLight.intensity = m_originalLightIntensity;
        }

        RenderSettings.ambientLight = m_originalAmbient;
        RenderSettings.ambientMode = m_originalAmbientMode;
    }
}
