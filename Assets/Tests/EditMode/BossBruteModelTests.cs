using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class BossBruteModelTests
{
    [Test]
    public void BossBrute_NewBody_UsesOriginalRigAndValidWeights()
    {
        const string model = "Assets/ZombieWar/Model/Zombie/";
        const string variants = "Assets/ZombieWar/Prefabs/";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(model + "Baked/BossBrute.asset");
        Assert.That(mesh, Is.Not.Null, "Missing new BossBrute body.");
        var original = AssetDatabase.LoadAssetAtPath<GameObject>(variants + "Ingame/NormalZombie.prefab");
        var instance = PrefabUtility.LoadPrefabContents(variants + "Tests/ZombieModels/BossBrute.prefab");
        string scratch = "Assets/BossRebake-" + Guid.NewGuid().ToString("N") + ".asset";
        try
        {
            var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>();
            var reference = original.GetComponentInChildren<SkinnedMeshRenderer>();
            var animator = instance.GetComponentInChildren<Animator>();
            Assert.That(animator.avatar, Is.SameAs(original.GetComponentInChildren<Animator>().avatar));
            Assert.That(animator.runtimeAnimatorController, Is.SameAs(original.GetComponentInChildren<Animator>().runtimeAnimatorController));
            Assert.That(skin.sharedMesh, Is.SameAs(mesh));
            Assert.That(mesh, Is.Not.SameAs(reference.sharedMesh));
            Assert.That(skin.rootBone, Is.SameAs(instance.transform.Find(AnimationUtility.CalculateTransformPath(reference.rootBone, original.transform))));
            CollectionAssert.AreEqual(reference.sharedMesh.bindposes, mesh.bindposes);
            CollectionAssert.AreEqual(reference.bones.Select(b => b.name), skin.bones.Select(b => b.name));
            var positions = mesh.vertices;
            var weights = mesh.boneWeights;
            Assert.That(weights.Length, Is.EqualTo(positions.Length));
            foreach (var weight in weights)
            {
                Assert.That(weight.weight0 + weight.weight1 + weight.weight2 + weight.weight3, Is.EqualTo(1f).Within(.00001f));
                foreach (int index in new[] {weight.boneIndex0, weight.boneIndex1, weight.boneIndex2, weight.boneIndex3})
                    Assert.That(index, Is.InRange(0, skin.bones.Length - 1));
            }
            Bounds Forearm(string side)
            {
                int index = Array.FindIndex(skin.bones, b => b.name == "Zombie_" + side + "ForeArm");
                Assert.That(index, Is.GreaterThanOrEqualTo(0));
                var points = positions.Where((p,i) => weights[i].boneIndex0 == index).ToArray();
                Assert.That(points, Is.Not.Empty);
                var box = new Bounds(points[0], Vector3.zero);
                foreach (var p in points) box.Encapsulate(p);
                return box;
            }
            var left = Forearm("Left");
            var right = Forearm("Right");
            Assert.That(left.size.x, Is.GreaterThan(right.size.x * 1.15f));
            Assert.That(left.size.z, Is.GreaterThan(right.size.z * 1.3f));
            foreach (string side in new[] {"Left","Right"})
                foreach (string joint in new[] {"Arm","ForeArm","UpLeg","Leg"})
                {
                    int child = Array.FindIndex(skin.bones, b => b.name == "Zombie_" + side + joint);
                    Assert.That(child, Is.GreaterThanOrEqualTo(0));
                    Assert.That(weights.Any(w => w.weight1 > .05f && (w.boneIndex0 == child || w.boneIndex1 == child)), Is.True, side + joint);
                }

            var source = AssetDatabase.LoadAssetAtPath<GameObject>(model + "Authoring/BossBruteBody.prefab");
            var author = (GameObject)PrefabUtility.InstantiatePrefab(source, instance.scene);
            author.transform.SetParent(skin.transform, false);
            var parts = author.GetComponentsInChildren<MeshFilter>(true);
            int authoredVertices = 0;
            foreach (var part in parts)
            {
                // Each faceted piece has one atlas swatch, including after a fresh prefab load.
                var serialized = new SerializedObject(part.GetComponent("ProBuilderMesh"));
                authoredVertices += serialized.FindProperty("m_Positions").arraySize;
                var uv = part.sharedMesh.uv;
                Assert.That(uv.Length, Is.EqualTo(part.sharedMesh.vertexCount));
                var swatch = Vector2Int.FloorToInt(uv[0] * 16f);
                Assert.That(uv.All(point => Vector2Int.FloorToInt(point * 16f) == swatch), Is.True, part.name);
            }
            Assert.That(authoredVertices, Is.EqualTo(mesh.vertexCount));
            var bake = Type.GetType("ZombieVisualBaker, Assembly-CSharp-Editor", true).GetMethod("Bake");
            bake.Invoke(null, new object[] { skin, author, false, scratch });
            string scratchGuid = AssetDatabase.AssetPathToGUID(scratch);
            Assert.That(scratchGuid, Is.Not.Empty);

            // Seed an obsolete atlas coordinate and skin weight on the existing asset.
            var previousBake = skin.sharedMesh;
            var oldUv = previousBake.uv;
            oldUv[0] += Vector2.one;
            previousBake.uv = oldUv;
            var oldWeights = previousBake.boneWeights;
            oldWeights[0] = new BoneWeight { boneIndex0 = (weights[0].boneIndex0 + 1) % skin.bones.Length, weight0 = 1f };
            previousBake.boneWeights = oldWeights;
            EditorUtility.SetDirty(previousBake);
            AssetDatabase.SaveAssetIfDirty(previousBake);
            const ImportAssetOptions reimport = ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport;
            AssetDatabase.ImportAsset(scratch, reimport);
            var stale = AssetDatabase.LoadAssetAtPath<Mesh>(scratch);
            Assert.That(stale.uv[0], Is.EqualTo(oldUv[0]));
            Assert.That(stale.boneWeights[0].boneIndex0, Is.EqualTo(oldWeights[0].boneIndex0));

            bake.Invoke(null, new object[] { skin, author, false, scratch });
            AssetDatabase.ImportAsset(scratch, reimport);
            var restored = AssetDatabase.LoadAssetAtPath<Mesh>(scratch);
            Assert.That(AssetDatabase.AssetPathToGUID(scratch), Is.EqualTo(scratchGuid));
            Assert.That(skin.sharedMesh, Is.SameAs(restored));
            CollectionAssert.AreEqual(mesh.vertices, restored.vertices);
            CollectionAssert.AreEqual(weights, restored.boneWeights);
            CollectionAssert.AreEqual(mesh.uv, restored.uv);
            CollectionAssert.AreEqual(mesh.normals, restored.normals);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(instance);
            AssetDatabase.DeleteAsset(scratch);
        }
    }
}
