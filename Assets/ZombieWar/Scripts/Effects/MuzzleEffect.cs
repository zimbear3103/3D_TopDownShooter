using UnityEngine;
using UnityEngine.Serialization;

public class MuzzleEffect : MonoBehaviour
{
    [SerializeField] private ParticleSystem[] m_muzzleParticleSystems;
    [SerializeField] private Light m_light;
    [FormerlySerializedAs("time")]
    [SerializeField, Min(0f)] private float m_duration = 0.05f;

    private float m_stopTime;

    private void Awake()
    {
        ClearEffects();
        enabled = false;
    }

    private void Update()
    {
        if (Time.time >= m_stopTime)
            enabled = false;
    }

    private void OnDisable()
    {
        ClearEffects();
    }

    public void PlayMuzzle()
    {
        if (m_muzzleParticleSystems != null)
        {
            foreach (var particles in m_muzzleParticleSystems)
                particles.Play();
        }

        if (m_light != null)
            m_light.enabled = true;

        m_stopTime = Time.time + m_duration;
        enabled = true;
    }

    public void StopMuzzle()
    {
        if (!isActiveAndEnabled)
            ClearEffects();

        enabled = false;
    }

    private void ClearEffects()
    {
        if (m_muzzleParticleSystems != null)
        {
            foreach (var particles in m_muzzleParticleSystems)
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (m_light != null)
            m_light.enabled = false;
    }
}
