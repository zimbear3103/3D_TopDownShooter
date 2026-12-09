#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;

using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class BruteFootContactTests : ScopeBTestFixture
{
    [UnityTest, Timeout(120000)]
    public IEnumerator Chase_PlantedSolesTouchTerrainAndAlternate()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out string error), Is.True, error);
        game.OnUpdate();
        yield return null;
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        var spawn = typeof(ZombieSpawner).GetMethod("TrySpawn", BindingFlags.NonPublic | BindingFlags.Instance);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ZombieWar/Prefabs/Tests/ZombieModels/BossBrute.prefab");
        var boss = (ZombieController)spawn.Invoke(spawner, new object[] {prefab, true});
        Assert.That(boss, Is.Not.Null);
        var player = game.Player;
        var agent = boss.GetComponent<NavMeshAgent>();
        var skin = boss.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh = skin.sharedMesh;
        var bones = skin.bones;
        var bind = mesh.bindposes;
        var weights = mesh.boneWeights;
        var verts = mesh.vertices;
        var ground = LevelManager.Instance.CurrentMap.GetComponentInChildren<TerrainCollider>();
        Assert.That(ground, Is.Not.Null);
        var renderer = ground.GetComponent<Terrain>();
        Assert.That(renderer.terrainData, Is.SameAs(ground.terrainData));
        var anim = boss.GetComponentInChildren<Animator>();
        var camera = Camera.main;
        Assert.That(camera, Is.Not.Null);
        var target = RenderTexture.GetTemporary(800,450,24);
        var originalTarget = camera.targetTexture;
        camera.targetTexture = target;
        try
        {
            var csv = new List<string> {"pass,phase,foot,solePointX,soleY,solePointZ,terrainY,gapMin,gapMax,oppositeGap,speed"};
            var support = new int[2];
            var swing = new int[2];
            float deepest = float.MaxValue;
            var footBones = new[] {"Zombie_LeftFoot", "Zombie_RightFoot"}.Select(n => Array.FindIndex(bones, b => b.name == n)).ToArray();
            var solePoints = footBones.Select(b => Enumerable.Range(0,verts.Length)
                .Where(i => weights[i].boneIndex0 == b && weights[i].weight0 > .999f && verts[i].y < .02f)
                .Select(i=>verts[i]).Distinct().ToArray()).ToArray();
            Assert.That(solePoints.All(ring => ring.Length >= 8), Is.True);
            const float sinkLimit = -.035f, floatLimit = .04f, swingLimit = .10f;
            for (int pass = 0; pass < 4; pass++)
            {
                Assert.That(NavMesh.SamplePosition(player.transform.position + new Vector3(2.5f,0,-5.5f),out var start,1f,NavMesh.AllAreas),Is.True);
                Assert.That(agent.Warp(start.position),Is.True);
                float elapsed = 0;
                while (elapsed < 1.8f && Vector3.Distance(boss.transform.position, player.transform.position) > 3.45f)
                {
                    game.OnUpdate();
                    yield return null;
                    elapsed += Time.deltaTime;
                    if(elapsed < .25f || agent.velocity.magnitude < .5f) continue;
                    camera.Render();
                    if(!GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(camera),skin.bounds)) continue;
                    var info = anim.GetCurrentAnimatorStateInfo(0);
                    if(!info.IsName("Base Layer.Moving")) continue;
                    var minimum = new float[2];
                    var maximum = new float[2];
                    var bottom = new Vector3[2];
                    var terrainY = new float[2];
                    for(int f=0; f<2; f++)
                    {
                        var toWorld = bones[footBones[f]].localToWorldMatrix * bind[footBones[f]];
                        minimum[f] = float.PositiveInfinity;
                        maximum[f] = float.NegativeInfinity;
                        foreach(var sole in solePoints[f])
                        {
                            var world = toWorld.MultiplyPoint3x4(sole);
                            Assert.That(ground.Raycast(new Ray(world + Vector3.up * 2f, Vector3.down), out var hit, 4f), Is.True);
                            float gap = world.y-hit.point.y;
                            maximum[f] = Mathf.Max(maximum[f],gap);
                            if(gap < minimum[f])
                            {
                                minimum[f] = gap;
                                bottom[f] = world;
                                terrainY[f] = hit.point.y;
                            }
                        }
                    }
                    for(int f=0; f<2; f++)
                    {
                        deepest = Mathf.Min(deepest,minimum[f]);
                        // Opposite boot visibly in swing makes this contact an independent support-phase check.
                        if(minimum[1-f] >= swingLimit && minimum[f] >= sinkLimit && minimum[f] <= floatLimit) support[f]++;
                        if(minimum[f] >= swingLimit) swing[f]++;
                        csv.Add(FormattableString.Invariant($"{pass},{info.normalizedTime%1:F4},{(f==0?"left":"right")},{bottom[f].x:F4},{bottom[f].y:F4},{bottom[f].z:F4},{terrainY[f]:F4},{minimum[f]:F4},{maximum[f]:F4},{minimum[1-f]:F4},{agent.velocity.magnitude:F3}"));
                    }
                }
            }
            string dir=Path.GetFullPath("../.verification/zombie-models");
            File.WriteAllLines(Path.Combine(dir,"task3-foot-contact.csv"),csv);
            string summary=$"Terrain={ground.name}, points={solePoints[0].Length}/{solePoints[1].Length}, support={support[0]}/{support[1]}, swing={swing[0]}/{swing[1]}, deepest={deepest:F4}m";
            Debug.Log(summary);
            Assert.That(deepest,Is.GreaterThanOrEqualTo(sinkLimit),summary);
            Assert.That(support.Min(),Is.GreaterThanOrEqualTo(3),summary);
            Assert.That(swing.Min(),Is.GreaterThanOrEqualTo(3),summary);
        }
        finally
        {
            camera.targetTexture = originalTarget;
            RenderTexture.ReleaseTemporary(target);
        }
    }
}
#endif
