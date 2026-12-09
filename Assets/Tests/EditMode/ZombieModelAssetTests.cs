using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

public class ZombieModelAssetTests
{
    private const string m_modelPath = "Assets/ZombieWar/Model/Zombie/";
    private const string m_prototypePath = "Assets/ZombieWar/Prefabs/Tests/ZombieModels/";

    [Test]
    public void Tank_Rebake_PreservesAssetAndBindPose()
    {
        var published = AssetDatabase.LoadAssetAtPath<Mesh>(m_modelPath + "Baked/Tank.asset");
        Assert.That(published, Is.Not.Null, "The baked Tank mesh is missing.");
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(m_modelPath + "Zombie.fbx")
            .GetComponentInChildren<SkinnedMeshRenderer>();
        var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(source.sharedMesh));
        string importSettings = EditorJsonUtility.ToJson(importer);
        var walker = AssetDatabase.LoadAssetAtPath<GameObject>(m_prototypePath + "Walker.prefab");
        Assert.That(walker.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh, Is.SameAs(source.sharedMesh));
        var armor = AssetDatabase.LoadAssetAtPath<GameObject>(m_modelPath + "Authoring/TankArmor.prefab");
        Assert.That(armor, Is.Not.Null);
        string scratch = "Assets/TankRebake-" + Guid.NewGuid().ToString("N") + ".asset";
        var instance = PrefabUtility.LoadPrefabContents(m_prototypePath + "Tank.prefab");
        try
        {
            var target = instance.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.That(target.sharedMesh, Is.SameAs(published));
            var author = (GameObject)PrefabUtility.InstantiatePrefab(armor, instance.scene);
            author.transform.SetParent(target.transform, false);
            AssertBody(source.sharedMesh, published);
            AssertAttachments(target, author, source.sharedMesh);

            // Exercise a rotated, non-uniform authoring frame as well as the scaled Tank rig.
            author.transform.localRotation = Quaternion.Euler(8f, 0f, -4f);
            author.transform.localScale = new Vector3(1.1f, .96f, 1.15f);
            var baker = Type.GetType("ZombieVisualBaker, Assembly-CSharp-Editor", true);
            var bake = baker.GetMethod("Bake");
            bake.Invoke(null, new object[] { target, author, true, scratch });
            string guidBefore = AssetDatabase.AssetPathToGUID(scratch);
            Assert.That(guidBefore, Is.Not.Empty);
            int attachmentStart = source.sharedMesh.vertexCount;
            Vector3 before = target.sharedMesh.vertices[attachmentStart];
            author.transform.localPosition += new Vector3(.08f, 0f, 0f);
            bake.Invoke(null, new object[] { target, author, true, scratch });
            Assert.That(Vector3.Distance(before, target.sharedMesh.vertices[attachmentStart]), Is.GreaterThan(.001f));
            string guidAfter = AssetDatabase.AssetPathToGUID(scratch);
            Assert.That(guidAfter, Is.EqualTo(guidBefore));
            AssetDatabase.ImportAsset(scratch, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            Assert.That(target.sharedMesh, Is.SameAs(AssetDatabase.LoadAssetAtPath<Mesh>(scratch)));
            AssertBody(source.sharedMesh, target.sharedMesh);
            AssertAttachments(target, author, source.sharedMesh);
            Assert.That(EditorJsonUtility.ToJson(importer), Is.EqualTo(importSettings));
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(instance);
            AssetDatabase.DeleteAsset(scratch);
        }
    }

    [Test]
    public void RunnerAndRifleCarrier_RunOverride_PreservesOtherClips()
    {
        const string animationPath = "Assets/ZombieWar/Animation/Zombie/";
        var original = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(animationPath + "ZombieAnimation.controller");
        var run = AssetDatabase.LoadAssetAtPath<AnimationClip>(animationPath + "run.anim");
        var runner = AssetDatabase.LoadAssetAtPath<GameObject>(m_prototypePath + "Runner.prefab");
        var rifle = AssetDatabase.LoadAssetAtPath<GameObject>(m_prototypePath + "RifleCarrier.prefab");
        var controller = runner.GetComponentInChildren<Animator>().runtimeAnimatorController as AnimatorOverrideController;
        Assert.That(controller, Is.Not.Null, "Runner is missing its dedicated run pose.");
        Assert.That(rifle.GetComponentInChildren<Animator>().runtimeAnimatorController, Is.SameAs(controller));
        Assert.That(controller.runtimeAnimatorController, Is.SameAs(original));
        var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        controller.GetOverrides(overrides);
        var active = overrides.Where(pair => pair.Value && pair.Value != pair.Key).ToArray();
        Assert.That(active.Length, Is.EqualTo(1), "Only the run clip should differ.");
        Assert.That(active[0].Key, Is.SameAs(run));
        Assert.That(active[0].Value.length, Is.EqualTo(run.length).Within(.0001f));
        Assert.That(active[0].Value.isLooping, Is.EqualTo(run.isLooping));
        var body = AssetDatabase.LoadAssetAtPath<GameObject>(m_modelPath + "Zombie.fbx").GetComponentInChildren<SkinnedMeshRenderer>();
        Assert.That(runner.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh, Is.SameAs(body.sharedMesh));
    }

    [TestCase("RifleCarrier", "RiflePack", false)]
    [TestCase("ShotgunCarrier", "ShotgunPack", true)]
    public void Carriers_BakedMesh_KeepsOriginalBodyAndBackAttachment(string carrier, string pack, bool hasArmor)
    {
        var published = AssetDatabase.LoadAssetAtPath<Mesh>(m_modelPath + "Baked/" + carrier + ".asset");
        Assert.That(published, Is.Not.Null, "The baked " + carrier + " mesh is missing.");
        var body = AssetDatabase.LoadAssetAtPath<GameObject>(m_modelPath + "Zombie.fbx")
            .GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
        Assert.That(published, Is.Not.SameAs(body));
        var instance = PrefabUtility.LoadPrefabContents(m_prototypePath + carrier + ".prefab");
        try
        {
            var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.That(skin.sharedMesh, Is.SameAs(published));
            AssertBody(body, published);
            var attachments = new GameObject("Attachments");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(attachments, instance.scene);
            attachments.transform.SetParent(skin.transform, false);
            if (hasArmor) AddAuthoringSource("TankArmor", attachments);
            var model = AddAuthoringSource(pack, attachments);
            var pieces = model.GetComponentsInChildren<MeshFilter>(true);
            Assert.That(pieces, Is.Not.Empty);
            foreach (var piece in pieces)
                Assert.That(piece.transform.parent.name, Is.EqualTo("Zombie_Spine2"), piece.name);
            AssertAttachments(skin, attachments, body);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(instance);
        }
    }

    private static GameObject AddAuthoringSource(string name, GameObject parent)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(m_modelPath + "Authoring/" + name + ".prefab");
        Assert.That(asset, Is.Not.Null, name);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent.scene);
        instance.transform.SetParent(parent.transform, false);
        return instance;
    }

    private static void AssertBody(Mesh body, Mesh combined)
    {
        Assert.That(combined.bindposes, Is.EqualTo(body.bindposes));
        using (var snapshot = MeshUtility.AcquireReadOnlyMeshData(body))
        using (var positions = new NativeArray<Vector3>(body.vertexCount, Allocator.Temp))
        using (var uv = new NativeArray<Vector2>(body.vertexCount, Allocator.Temp))
        {
            snapshot[0].GetVertices(positions);
            snapshot[0].GetUVs(0, uv);
            Assert.That(combined.vertices.Take(body.vertexCount), Is.EqualTo(positions.ToArray()));
            Assert.That(combined.uv.Take(body.vertexCount), Is.EqualTo(uv.ToArray()));
        }
        Assert.That(combined.GetBonesPerVertex().ToArray().Take(body.vertexCount),
            Is.EqualTo(body.GetBonesPerVertex().ToArray()));
        var originalWeights = body.GetAllBoneWeights().ToArray();
        var bakedWeights = combined.GetAllBoneWeights().ToArray();
        for (int i = 0; i < originalWeights.Length; i++)
        {
            Assert.That(bakedWeights[i].boneIndex, Is.EqualTo(originalWeights[i].boneIndex), "Bone index, influence " + i);
            Assert.That(bakedWeights[i].weight, Is.EqualTo(originalWeights[i].weight), "Weight, influence " + i);
        }
    }

    private static void AssertAttachments(SkinnedMeshRenderer target, GameObject author, Mesh body)
    {
        var mesh = target.sharedMesh;
        var materials = target.sharedMaterials;
        var parts = author.GetComponentsInChildren<MeshFilter>(true);
        Assert.That(parts.Length, Is.GreaterThanOrEqualTo(3));
        Assert.That(mesh.subMeshCount, Is.EqualTo(materials.Length));
        var vertices = mesh.vertices;
        var normals = mesh.normals;
        var weights = mesh.boneWeights;
        var bones = target.bones;
        var bindposes = mesh.bindposes;
        int offset = body.vertexCount;
        var triangles = new Dictionary<Material, List<int>>();
        foreach (var part in parts)
        {
            var geometry = part.sharedMesh;
            Assert.That(geometry, Is.Not.Null, part.name);
            var bone = part.transform.parent;
            int index = Array.FindIndex(bones, item => item.name == bone.name);
            Assert.That(index, Is.GreaterThanOrEqualTo(0), bone.name);
            var skinToWorld = bones[index].localToWorldMatrix * bindposes[index];
            var posedNormals = skinToWorld.inverse.transpose;
            var sourceNormals = part.transform.worldToLocalMatrix.transpose;
            var points = geometry.vertices;
            var localNormals = geometry.normals;
            for (int i = 0; i < geometry.vertexCount; i++)
            {
                int v = offset + i;
                Assert.That(weights[v].boneIndex0, Is.EqualTo(index));
                Assert.That(weights[v].weight0, Is.EqualTo(1f));
                Vector3 world = skinToWorld.MultiplyPoint3x4(vertices[v]);
                Assert.That(Vector3.Distance(world, part.transform.TransformPoint(points[i])), Is.LessThanOrEqualTo(.001f), part.name);
                Assert.That(Vector3.Dot(posedNormals.MultiplyVector(normals[v]).normalized,
                    sourceNormals.MultiplyVector(localNormals[i]).normalized), Is.GreaterThan(.999f), part.name);
                Assert.That(target.localBounds.SqrDistance(target.rootBone.InverseTransformPoint(world)), Is.LessThan(.000001f));
            }
            var palette = part.GetComponent<MeshRenderer>().sharedMaterials;
            for (int slot = 0; slot < geometry.subMeshCount; slot++)
            {
                if (!triangles.TryGetValue(palette[slot], out var expected))
                    triangles.Add(palette[slot], expected = new List<int>());
                expected.AddRange(geometry.GetTriangles(slot).Select(i => i + offset));
            }
            offset += geometry.vertexCount;
        }
        Assert.That(offset, Is.EqualTo(mesh.vertexCount), "Duplicate or missing armor/body geometry.");
        foreach (var pair in triangles)
        {
            int slot = Array.IndexOf(materials, pair.Key);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0));
            Assert.That(mesh.GetTriangles(slot).Where(i => i >= body.vertexCount), Is.EqualTo(pair.Value));
        }
    }
}
