using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum WaveProgressionMode
{
    SpawnQuota = 0,
    SurvivalTimeline = 1
}

[System.Serializable]
public class NamedEncounter
{
    [SerializeField] private string m_id;
    [SerializeField, Min(1)] private int m_dueWaveNumber;
    [SerializeField] private ZombieController m_prefab;

    public string Id => m_id;
    public int DueWaveNumber => m_dueWaveNumber;
    public ZombieController Prefab => m_prefab;
}

[CreateAssetMenu(fileName = "LevelData", menuName = "Level/Level")]
public class LevelScriptableObject : ScriptableObject
{
    [SerializeField] private string m_levelId = "level_01";
    [SerializeField] private string m_levelName = "Level 1";
    [Tooltip("Assign LevelMap from the root of a map prefab. Spawn points and baked NavMesh belong to this prefab.")]
    [SerializeField] private LevelMap m_mapPrefab;
    [Tooltip("Survive this many gameplay seconds to win. Pausing does not advance the timer.")]
    [SerializeField, Min(0.01f)] private float m_survivalDuration = 180f;

    [Header("Zombie Waves")]
    [SerializeField] private WaveProgressionMode m_waveProgression;
    [SerializeField] private List<ZombieSpawner.Wave> m_waves = new();
    [SerializeField] private List<NamedEncounter> m_namedEncounters = new();
    [SerializeField, Min(1)] private int m_aliveCap = 40;
    [Tooltip("Minimum horizontal distance in metres between the player and a zombie spawn.")]
    [SerializeField, Min(0f)] private float m_playerSafetyRadius = 5f;

    public string LevelId => m_levelId;
    public string LevelName => m_levelName;
    public LevelMap MapPrefab => m_mapPrefab;
    public float SurvivalDuration => m_survivalDuration;
    public IReadOnlyList<ZombieSpawner.Wave> Waves => m_waves;
    public WaveProgressionMode WaveProgression => m_waveProgression;
    public IReadOnlyList<NamedEncounter> NamedEncounters => m_namedEncounters;
    public int AliveCap => m_aliveCap;
    public float PlayerSafetyRadius => m_playerSafetyRadius;

    public bool TryValidate(out string error)
    {
        if (string.IsNullOrWhiteSpace(m_levelId) || string.IsNullOrWhiteSpace(m_levelName))
        {
            error = "Level ID and Level Name are required.";
            return false;
        }

        if (m_mapPrefab == null || m_mapPrefab.transform.parent != null)
        {
            error = "Assign a LevelMap component on the root of a map prefab.";
            return false;
        }

        if (!m_mapPrefab.TryValidate(out error))
            return false;

        if (!IsFinite(m_survivalDuration) || m_survivalDuration <= 0f)
        {
            error = "Survival Duration must be a finite number above zero.";
            return false;
        }

        if (m_aliveCap < 1 || !IsFinite(m_playerSafetyRadius) || m_playerSafetyRadius < 0f)
        {
            error = "Alive Cap must be at least 1 and Player Safety Radius must be a finite non-negative number.";
            return false;
        }

        if (m_waves == null || m_waves.Count == 0)
        {
            error = "At least one zombie wave is required.";
            return false;
        }

        if (m_waveProgression != WaveProgressionMode.SpawnQuota &&
            m_waveProgression != WaveProgressionMode.SurvivalTimeline)
        {
            error = "Unknown Wave Progression mode.";
            return false;
        }

        bool timed = m_waveProgression == WaveProgressionMode.SurvivalTimeline;
        for (int waveIndex = 0; waveIndex < m_waves.Count; waveIndex++)
        {
            ZombieSpawner.Wave wave = m_waves[waveIndex];
            if (wave == null || !IsFinite(wave.SpawnInterval) || wave.SpawnInterval <= 0f)
            {
                error = $"Wave {waveIndex + 1} needs a finite Spawn Interval above zero.";
                return false;
            }

            if (timed && (!IsFinite(wave.StartSecond) || wave.StartSecond >= m_survivalDuration ||
                (waveIndex == 0 ? wave.StartSecond != 0f : wave.StartSecond <= m_waves[waveIndex - 1].StartSecond)))
            {
                error = $"Wave {waveIndex + 1} Start Second must begin at zero, increase strictly and precede the end of the run.";
                return false;
            }

            if (wave.ZombieGroups == null || wave.ZombieGroups.Count == 0)
            {
                error = $"Wave {waveIndex + 1} needs at least one zombie group.";
                return false;
            }

            for (int groupIndex = 0; groupIndex < wave.ZombieGroups.Count; groupIndex++)
            {
                ZombieSpawner.ZombieGroup group = wave.ZombieGroups[groupIndex];
                if (group == null || group.ZombiePrefab == null || group.ZombieCount < 1)
                {
                    error = $"Wave {waveIndex + 1}, group {groupIndex + 1} needs a zombie prefab and a count of at least 1.";
                    return false;
                }

                if (!TryValidateZombie(group.ZombiePrefab, out error))
                    return false;
            }
        }

        if (timed)
        {
            if (m_aliveCap < 4)
            {
                error = "Survival Timeline needs an Alive Cap of at least 4.";
                return false;
            }

            var ids = new HashSet<string>(System.StringComparer.Ordinal);
            if (m_namedEncounters != null)
            {
                foreach (NamedEncounter encounter in m_namedEncounters)
                {
                    if (encounter == null || string.IsNullOrWhiteSpace(encounter.Id) || !ids.Add(encounter.Id) ||
                        encounter.DueWaveNumber < 1 || encounter.DueWaveNumber > m_waves.Count || encounter.Prefab == null)
                    {
                        error = "Every named encounter needs a unique ID, a valid due wave and a zombie prefab.";
                        return false;
                    }

                    if (!TryValidateZombie(encounter.Prefab.gameObject, out error))
                        return false;

                    if (encounter.Id == "boss" &&
                        (!encounter.Prefab.TryGetComponent(out BossAoEController stomp) || !stomp.IsConfigured))
                    {
                        error = "The boss encounter needs an enabled BossAoEController with valid stomp settings and a telegraph prefab.";
                        return false;
                    }
                }
            }
        }

        error = null;
        return true;
    }

    private bool TryValidateZombie(GameObject prefab, out string error)
    {
        var controller = prefab.GetComponent<ZombieController>();
        var stats = prefab.GetComponent<ZombieStats>();
        var agent = prefab.GetComponent<NavMeshAgent>();
        if (prefab.transform.parent != null || controller == null || !controller.enabled || stats == null ||
            !stats.enabled || agent == null || !agent.enabled || agent.agentTypeID != m_mapPrefab.NavMeshSurface.agentTypeID)
        {
            error = $"{prefab.name} needs enabled zombie components on its root and the map's NavMesh agent type.";
            return false;
        }

        error = null;
        return true;
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
