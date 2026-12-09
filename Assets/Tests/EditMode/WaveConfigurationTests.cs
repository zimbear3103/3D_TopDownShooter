using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public class WaveConfigurationTests
{
    private const string ScopeBLevelPath = "Assets/ZombieWar/ScriptableObjects/Tests/ScopeBLevel.asset";
    private const string LegacyLevelPath = "Assets/ZombieWar/ScriptableObjects/Tests/LegacyQuotaLevel.asset";

    [Test]
    public void WaveProgression_LegacyLevelUsesModeZeroAndKeepsQuota()
    {
        var level = AssetDatabase.LoadAssetAtPath<LevelScriptableObject>(LegacyLevelPath);
        Assert.That(level.TryValidate(out var error), Is.True, error);
        Assert.That(GetProperty(level, "WaveProgression").ToString(), Is.EqualTo("SpawnQuota"));
        Assert.That(System.Convert.ToInt32(GetProperty(level, "WaveProgression")), Is.Zero);
        Assert.That(level.Waves.Select(wave => wave.ZombieGroups.Sum(group => group.ZombieCount)),
            Is.EqualTo(new[] { 60, 90 }));
    }

    [Test]
    public void WaveProgression_ScopeBLevelHasTenPhasesAndThreeSeparateNamedEncounters()
    {
        var level = AssetDatabase.LoadAssetAtPath<LevelScriptableObject>(ScopeBLevelPath);
        Assert.That(level.TryValidate(out var error), Is.True, error);
        Assert.That(GetProperty(level, "WaveProgression").ToString(), Is.EqualTo("SurvivalTimeline"));
        Assert.That(level.Waves.Select(wave => (float)GetProperty(wave, "StartSecond")),
            Is.EqualTo(new float[] { 0, 15, 30, 45, 60, 75, 90, 105, 120, 135 }));
        Assert.That(level.SurvivalDuration, Is.EqualTo(180f));
        Assert.That(level.AliveCap, Is.EqualTo(100));
        for (int i = 0; i < level.Waves.Count; i++)
        {
            string[] expected = i < 2 ? new[] { "Walker" } : i < 4 ? new[] { "Walker", "Runner" } :
                new[] { "Walker", "Runner", "Tank" };
            Assert.That(level.Waves[i].ZombieGroups.Select(group => group.ZombiePrefab.name),
                Is.EquivalentTo(expected), $"wave {i + 1}");
        }
        Assert.That(level.Waves[9].SpawnInterval, Is.GreaterThan(level.Waves[8].SpawnInterval));

        var serialized = new SerializedObject(level);
        var encounters = serialized.FindProperty("m_namedEncounters");
        Assert.That(encounters, Is.Not.Null);
        Assert.That(encounters.arraySize, Is.EqualTo(3));
        AssertEncounter(encounters.GetArrayElementAtIndex(0), "rifle_carrier", 3, "RifleCarrier", WeaponKind.Rifle);
        AssertEncounter(encounters.GetArrayElementAtIndex(1), "shotgun_carrier", 6, "ShotgunCarrier", WeaponKind.Shotgun);
        AssertEncounter(encounters.GetArrayElementAtIndex(2), "boss", 10, "BossBrute", null);
    }

    [TestCase(0, 1f)]
    [TestCase(1, -1f)]
    [TestCase(1, float.NaN)]
    [TestCase(1, float.PositiveInfinity)]
    [TestCase(2, 15f)]
    [TestCase(9, 180f)]
    public void TryValidate_InvalidTimelineStartRejectsLevel(int index, float seconds)
    {
        WithLevel((level, serialized) =>
        {
            var start = serialized.FindProperty("m_waves").GetArrayElementAtIndex(index)
                .FindPropertyRelative("m_startSecond");
            Assert.That(start, Is.Not.Null, "Timeline data needs a serialized start time.");
            start.floatValue = seconds;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(level.TryValidate(out var error), Is.False);
            Assert.That(error, Does.Contain("Start"));
        });
    }

    [TestCase("duplicate")]
    [TestCase("due")]
    [TestCase("missing")]
    [TestCase("agent")]
    [TestCase("component")]
    [TestCase("cap")]
    public void TryValidate_InvalidEncounterOrCapRejectsLevel(string problem)
    {
        var badRoot = new GameObject("Invalid encounter prefab");
        try
        {
            var agent = badRoot.AddComponent<NavMeshAgent>();
            var zombie = badRoot.AddComponent<ZombieController>();
            WithLevel((level, serialized) =>
            {
                var encounters = serialized.FindProperty("m_namedEncounters");
                Assert.That(encounters, Is.Not.Null);
                var first = encounters.GetArrayElementAtIndex(0);
                var definition = encounters.GetArrayElementAtIndex(1);
                var prefab = definition.FindPropertyRelative("m_prefab");
                switch (problem)
                {
                    case "duplicate":
                        definition.FindPropertyRelative("m_id").stringValue = first.FindPropertyRelative("m_id").stringValue;
                        break;
                    case "due":
                        definition.FindPropertyRelative("m_dueWaveNumber").intValue = 11;
                        break;
                    case "missing":
                        prefab.objectReferenceValue = null;
                        break;
                    case "agent":
                        agent.agentTypeID = 42;
                        prefab.objectReferenceValue = zombie;
                        break;
                    case "component":
                        agent.enabled = false;
                        badRoot.GetComponent<ZombieStats>().enabled = false;
                        prefab.objectReferenceValue = zombie;
                        break;
                    case "cap":
                        serialized.FindProperty("m_aliveCap").intValue = 3;
                        break;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(level.TryValidate(out var error), Is.False);
                Assert.That(error, Is.Not.Empty);
            });
        }
        finally
        {
            Object.DestroyImmediate(badRoot);
        }
    }

    [TestCase("Walker", 100f, 2f, 10f)]
    [TestCase("Runner", 60f, 3f, 8f)]
    [TestCase("Tank", 300f, 1.2f, 20f)]
    public void ZombieData_ArchetypeWiresItsOwnStats(string name, float hp, float speed, float damage)
    {
        var data = AssetDatabase.LoadAssetAtPath<ZombieScriptableObject>($"Assets/ZombieWar/ScriptableObjects/Enemies/{name}.asset");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/ZombieWar/Prefabs/Ingame/Enemies/{name}.prefab");
        Assert.That(data, Is.Not.Null);
        Assert.That(prefab, Is.Not.Null);
        Assert.That(prefab.GetComponent<ZombieStats>().Data, Is.SameAs(data));
        Assert.That(data.MaxHealth, Is.EqualTo(hp));
        Assert.That(data.MoveSpeed, Is.EqualTo(speed));
        Assert.That(data.Damage, Is.EqualTo(damage));
        Assert.That(data.AmmoDropChance, Is.EqualTo(0.25f));
        Assert.That(data.GuaranteedGunDrop, Is.Null);
    }

    private static void AssertEncounter(SerializedProperty entry, string id, int due, string name, WeaponKind? kind)
    {
        Assert.That(entry.FindPropertyRelative("m_id").stringValue, Is.EqualTo(id));
        Assert.That(entry.FindPropertyRelative("m_dueWaveNumber").intValue, Is.EqualTo(due));
        var zombie = (ZombieController)entry.FindPropertyRelative("m_prefab").objectReferenceValue;
        Assert.That(zombie, Is.Not.Null);
        Assert.That(zombie.name, Is.EqualTo(name));
        var data = zombie.GetComponent<ZombieStats>().Data;
        Assert.That(data.name, Is.EqualTo(name));
        Assert.That(data.AmmoDropChance, Is.EqualTo(kind.HasValue ? 0.25f : 0f));
        if (kind.HasValue)
            Assert.That(data.GuaranteedGunDrop.Kind, Is.EqualTo(kind.Value));
        else
            Assert.That(data.GuaranteedGunDrop, Is.Null);
    }

    private static object GetProperty(object target, string name)
    {
        PropertyInfo property = target.GetType().GetProperty(name);
        Assert.That(property, Is.Not.Null, $"Missing {name}.");
        return property.GetValue(target);
    }

    private static void WithLevel(System.Action<LevelScriptableObject, SerializedObject> assert)
    {
        var level = Object.Instantiate(AssetDatabase.LoadAssetAtPath<LevelScriptableObject>(ScopeBLevelPath));
        try
        {
            assert(level, new SerializedObject(level));
        }
        finally
        {
            Object.DestroyImmediate(level);
        }
    }
}
