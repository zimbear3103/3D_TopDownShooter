using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class MilitaryBasePolishTests
{
    private const string m_sourcePath = "Assets/ZombieWar/Prefabs/Map/LevelMap/ScopeBTest/ScopeBMap.prefab";
    private const string m_prototypePath = "Assets/ZombieWar/Prefabs/Tests/Maps/MilitaryBasePolish.prefab";
    private const string m_dressingPath = "Assets/ZombieWar/Prefabs/Map/Dressing/MilitaryBaseDressing.prefab";

    [Test]
    public void Prototype_VisualDressingPreservesMapNavigationAndCollision()
    {
        GameObject prototypeAsset = AssetDatabase.LoadAssetAtPath<GameObject>(m_prototypePath);
        Assert.That(prototypeAsset, Is.Not.Null, "The editable map prototype is missing.");
        Assert.That(PrefabUtility.GetPrefabAssetType(prototypeAsset), Is.EqualTo(PrefabAssetType.Variant));
        Assert.That(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(prototypeAsset)), Is.EqualTo(m_sourcePath));

        GameObject baseline = PrefabUtility.LoadPrefabContents(m_sourcePath);
        try
        {
            GameObject prototype = PrefabUtility.LoadPrefabContents(m_prototypePath);
            try
            {
                AssertDressingIsEditableAndVisible(prototype);
                AssertMapReferencesMatch(baseline, prototype);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prototype);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(baseline);
        }
    }

    private static void AssertDressingIsEditableAndVisible(GameObject prototype)
    {
        var instances = prototype.transform.Cast<Transform>()
            .Where(child => AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromOriginalSource(child.gameObject)) == m_dressingPath)
            .ToArray();
        Assert.That(instances, Has.Length.EqualTo(1), "The map needs exactly one instance of the dressing prefab.");
        Transform dressing = instances[0];
        Assert.That(dressing.GetComponentsInChildren<Collider>(true), Is.Empty);
        var meshes = dressing.GetComponentsInChildren<MonoBehaviour>()
            .Where(component => component != null && component.GetType().FullName == "UnityEngine.ProBuilder.ProBuilderMesh")
            .ToArray();
        Assert.That(meshes, Has.Length.GreaterThanOrEqualTo(3));
        foreach (MonoBehaviour mesh in meshes)
        {
            MeshFilter filter = mesh.GetComponent<MeshFilter>();
            MeshRenderer renderer = mesh.GetComponent<MeshRenderer>();
            Assert.That(filter, Is.Not.Null, mesh.name);
            Assert.That(filter.sharedMesh, Is.Not.Null, mesh.name);
            Assert.That(AssetDatabase.Contains(filter.sharedMesh), Is.True, mesh.name);
            Assert.That(filter.sharedMesh.vertexCount, Is.GreaterThanOrEqualTo(3), mesh.name);
            Assert.That(renderer, Is.Not.Null, mesh.name);
            Assert.That(renderer.enabled, Is.True, mesh.name);
            Assert.That(renderer.sharedMaterial, Is.Not.Null, mesh.name);
        }
    }

    private static void AssertMapReferencesMatch(GameObject baseline, GameObject prototype)
    {
        var stockMap = new SerializedObject(baseline.GetComponent<LevelMap>());
        var prototypeMap = new SerializedObject(prototype.GetComponent<LevelMap>());
        Assert.That(prototype.transform.lossyScale, Is.EqualTo(Vector3.one));
        Assert.That(prototype.GetComponentsInChildren<Collider>(true).Length,
            Is.EqualTo(baseline.GetComponentsInChildren<Collider>(true).Length));
        Assert.That(prototype.GetComponent<Terrain>().terrainData, Is.EqualTo(baseline.GetComponent<Terrain>().terrainData));
        Assert.That(prototype.GetComponent<TerrainCollider>().terrainData, Is.EqualTo(baseline.GetComponent<TerrainCollider>().terrainData));

        var stockSurface = new SerializedObject(stockMap.FindProperty("m_navMeshSurface").objectReferenceValue);
        var prototypeSurface = new SerializedObject(prototypeMap.FindProperty("m_navMeshSurface").objectReferenceValue);
        Assert.That(((Component)prototypeSurface.targetObject).transform.lossyScale, Is.EqualTo(Vector3.one));
        Assert.That(prototypeSurface.FindProperty("m_NavMeshData").objectReferenceValue,
            Is.EqualTo(stockSurface.FindProperty("m_NavMeshData").objectReferenceValue));
        Assert.That(prototypeSurface.FindProperty("m_UseGeometry").enumValueIndex,
            Is.EqualTo(stockSurface.FindProperty("m_UseGeometry").enumValueIndex));
        Assert.That(prototypeSurface.FindProperty("m_CollectObjects").enumValueIndex,
            Is.EqualTo(stockSurface.FindProperty("m_CollectObjects").enumValueIndex));

        AssertMarkerMatches(stockMap.FindProperty("m_playerSpawnPoint"), prototypeMap.FindProperty("m_playerSpawnPoint"));
        SerializedProperty stockMarkers = stockMap.FindProperty("m_zombieSpawnPoints");
        SerializedProperty prototypeMarkers = prototypeMap.FindProperty("m_zombieSpawnPoints");
        Assert.That(stockMarkers.arraySize, Is.EqualTo(14));
        Assert.That(prototypeMarkers.arraySize, Is.EqualTo(stockMarkers.arraySize));
        for (int i = 0; i < stockMarkers.arraySize; i++)
        {
            AssertMarkerMatches(stockMarkers.GetArrayElementAtIndex(i), prototypeMarkers.GetArrayElementAtIndex(i));
        }
    }

    private static void AssertMarkerMatches(SerializedProperty stockProperty, SerializedProperty prototypeProperty)
    {
        var stock = (Transform)stockProperty.objectReferenceValue;
        var prototype = (Transform)prototypeProperty.objectReferenceValue;
        Assert.That(prototype.name, Is.EqualTo(stock.name));
        Assert.That(prototype.position, Is.EqualTo(stock.position), stock.name);
        Assert.That(prototype.rotation, Is.EqualTo(stock.rotation), stock.name);
    }
}
