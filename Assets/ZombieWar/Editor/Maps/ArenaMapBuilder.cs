using System;
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal sealed class ArenaMapBuilder
{
    private const string MapDirectory = "Assets/ZombieWar/Prefabs/Map/LevelMap";
    private const string PropDirectory = "Assets/ZombieWar/Prefabs/Map/";

    private readonly string m_directory;
    private readonly Transform m_spawnGroup;
    private readonly Transform m_supplyGroup;
    private readonly List<Transform> m_spawnPoints = new();
    private Transform m_playerSpawn;

    private ArenaMapBuilder(Transform root)
    {
        Root = root;
        m_directory = $"{MapDirectory}/{root.name}";
        if (!AssetDatabase.IsValidFolder(m_directory))
            AssetDatabase.CreateFolder(MapDirectory, root.name);

        m_spawnGroup = Group("Spawn Points");
        m_supplyGroup = Group("Ammo Supply");
    }

    public Transform Root { get; }

    [MenuItem("Tools/Zombie War/Maps/Regenerate Forest Outpost")]
    public static void BuildForest()
    {
        Build("ForestOutpost", ForestMilitaryLayout.Build);
    }

    [MenuItem("Tools/Zombie War/Maps/Regenerate Ruined City")]
    public static void BuildCity()
    {
        Build("RuinedCity", map =>
        {
            RuinedCityLayout.Build(map);
            map.Root.gameObject.AddComponent<CityLighting>();
        });
    }

    public static void BuildAll()
    {
        BuildForest();
        BuildCity();
    }

    public Transform Group(string name, Transform parent = null)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent == null ? Root : parent, false);
        return group;
    }

    public GameObject Box(Transform parent, string name, Vector3 position, Vector3 size,
        Material mat, bool solid = false, float yaw = 0f)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        box.transform.localScale = size;
        box.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (!solid)
            Object.DestroyImmediate(box.GetComponent<BoxCollider>());
        return box;
    }

    public GameObject Prop(Transform parent, string prefabRelativePath, Vector3 position,
        float yaw = 0f, float scale = 1f)
    {
        string path = PropDirectory + prefabRelativePath;
        if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            path += ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
            throw new InvalidOperationException($"Missing map prop at {path}.");

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        instance.transform.localScale = prefab.transform.localScale * scale;
        return instance;
    }

    public Material Material(string name, Color color, float smoothness = 0f,
        Texture2D texture = null, float tiling = 1f)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            throw new InvalidOperationException("The Universal Render Pipeline Lit shader is unavailable.");

        var material = new Material(shader) { name = name, enableInstancing = true };
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        if (texture != null)
        {
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", Vector2.one * tiling);
        }
        return Save(material, name + ".mat");
    }

    public T Save<T>(T asset, string fileName) where T : Object
    {
        string path = $"{m_directory}/{fileName}";
        asset.name = Path.GetFileNameWithoutExtension(fileName);
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        EditorUtility.CopySerialized(asset, existing);
        EditorUtility.SetDirty(existing);
        AssetDatabase.SaveAssetIfDirty(existing);
        Object.DestroyImmediate(asset);
        return existing;
    }

    public GameObject Ground(float width, float length, Material material)
    {
        return Box(Root, "Walkable Ground", new Vector3(0f, -0.25f, 0f),
            new Vector3(width, 0.5f, length), material, true);
    }

    public GameObject GroundBackdrop(float width, float length, Material material)
    {
        var ground = Box(Root, "Backdrop Ground", new Vector3(0f, -0.29f, 0f),
            new Vector3(width, 0.5f, length), material);
        ground.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        return ground;
    }

    public void Player(Vector3 position, float yaw = 0f)
    {
        m_playerSpawn = Group("Player Spawn", m_spawnGroup);
        m_playerSpawn.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
    }

    public void Spawn(string name, Vector3 position)
    {
        var marker = Group(name, m_spawnGroup);
        marker.localPosition = position;
        m_spawnPoints.Add(marker);
    }

    public void Supply(string name, Vector3 position, float yaw = 0f)
    {
        Prop(m_supplyGroup, "Decorations/Box_003", position, yaw).name = name;
    }

    private static void Build(string name, Action<ArenaMapBuilder> layout)
    {
        var preview = EditorSceneManager.NewPreviewScene();
        var root = new GameObject(name);
        SceneManager.MoveGameObjectToScene(root, preview);

        try
        {
            var builder = new ArenaMapBuilder(root.transform);
            layout(builder);
            builder.BakeAndSave();
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private void BakeAndSave()
    {
        if (m_playerSpawn == null || m_spawnPoints.Count < 12 || m_supplyGroup.childCount < 2)
            throw new InvalidOperationException($"{Root.name} needs a player spawn, at least 12 enemy spawns and two ammo supplies.");

        var surface = Root.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        if (surface.navMeshData == null)
            throw new InvalidOperationException($"NavMesh bake failed for {Root.name}.");

        VerifyRoutes(surface);
        surface.navMeshData = Save(surface.navMeshData, Root.name + "NavMesh.asset");

        var levelMap = Root.gameObject.AddComponent<LevelMap>();
        var serialized = new SerializedObject(levelMap);
        serialized.FindProperty("m_playerSpawnPoint").objectReferenceValue = m_playerSpawn;
        serialized.FindProperty("m_navMeshSurface").objectReferenceValue = surface;
        var points = serialized.FindProperty("m_zombieSpawnPoints");
        points.arraySize = m_spawnPoints.Count;
        for (int i = 0; i < m_spawnPoints.Count; i++)
            points.GetArrayElementAtIndex(i).objectReferenceValue = m_spawnPoints[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();

        if (!levelMap.TryValidate(out string error))
            throw new InvalidOperationException(error);
        string prefabPath = $"{m_directory}/{Root.name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(Root.gameObject, prefabPath, out bool success);
        if (!success)
            throw new InvalidOperationException($"Could not save {prefabPath}.");

        Debug.Log($"Baked {prefabPath}; {m_spawnPoints.Count} connected enemy routes.");
    }

    private void VerifyRoutes(NavMeshSurface surface)
    {
        // Preview scene surfaces do not register their baked data automatically.
        Vector3 offset = Vector3.down * 1000f;
        var instance = NavMesh.AddNavMeshData(surface.navMeshData, surface.transform.position + offset,
            surface.transform.rotation);
        try
        {
            var filter = new NavMeshQueryFilter { agentTypeID = surface.agentTypeID, areaMask = NavMesh.AllAreas };
            if (!instance.valid || !NavMesh.SamplePosition(m_playerSpawn.position + offset, out var player, 0.8f, filter))
                throw new InvalidOperationException($"{Root.name}: player spawn is off NavMesh.");

            var path = new NavMeshPath();
            foreach (var marker in m_spawnPoints)
            {
                bool connected = NavMesh.SamplePosition(marker.position + offset, out var start, 0.8f, filter) &&
                    NavMesh.CalculatePath(start.position, player.position, filter, path) &&
                    path.status == NavMeshPathStatus.PathComplete;
                if (!connected)
                    throw new InvalidOperationException($"{Root.name}: no complete route from {marker.name} at {marker.position}.");
            }
        }
        finally
        {
            if (instance.valid)
                instance.Remove();
        }
    }
}
