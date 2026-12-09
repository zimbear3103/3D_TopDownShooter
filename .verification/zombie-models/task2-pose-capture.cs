#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

public class CarrierPoseCapture : ScopeBTestFixture
{
    private const int Width = 1152, Height = 648, Slice = 206, Samples = 24;

    [UnityTest]
    public IEnumerator RecordRunAndMeleeAtGameplayScale()
    {
        string images = Path.GetFullPath("Library/CarrierFrames");
        Directory.CreateDirectory(images);
        var camera = Camera.main;
        Assert.That(camera, Is.Not.Null);
        var vcam = GameObject.Find("CinemachineCamera");
        var composer = vcam.GetComponents<MonoBehaviour>().First(x => x.GetType().Name == "CinemachinePositionComposer");
        var lens = vcam.GetComponents<MonoBehaviour>().First(x => x.GetType().Name == "CinemachineCamera");
        float distance = new SerializedObject(composer).FindProperty("CameraDistance").floatValue;
        float fov = new SerializedObject(lens).FindProperty("Lens.FieldOfView").floatValue;
        var angle = vcam.transform.rotation;
        Assert.That(fov, Is.GreaterThan(0));
        foreach (var b in camera.GetComponents<MonoBehaviour>()) if (b.GetType().Name == "CinemachineBrain") b.enabled = false;
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) canvas.enabled = false;
        Vector3 center = new Vector3(1200, 10, 1200);
        camera.fieldOfView = fov;
        camera.orthographic = false;
        camera.transform.SetPositionAndRotation(center + Vector3.up * .85f - angle * Vector3.forward * distance, angle);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.235f,.254f,.26f);
        RenderSettings.fog = false;
        var stage = GameObject.CreatePrimitive(PrimitiveType.Cube);
        stage.transform.position = center - Vector3.up * .10f;
        stage.transform.localScale = new Vector3(40f, .2f, 28f);
        var ground = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ground.color = new Color(.34f,.375f,.36f);
        ground.SetFloat("_Smoothness", .05f);
        stage.GetComponent<MeshRenderer>().sharedMaterial = ground;
        var actors = new List<GameObject>();
        var anims = new List<Animator>();
        var names = new[] { "Walker", "Runner", "RifleCarrier", "RifleCarrier", "Tank", "ShotgunCarrier", "ShotgunCarrier" };
        var metrics = new List<string> { "phase,clip,WalkerLean,RunnerLean,WalkerElbowSpan,RunnerElbowSpan" };
        var inactive = new GameObject("Capture setup");
        inactive.SetActive(false);
        for (int i=0; i<names.Length; i++)
        {
            bool original = i == 2 || i == 5;
            var path = "Assets/ZombieWar/Prefabs/" + (original ? "Ingame/Enemies/" : "Tests/ZombieModels/") + names[i] + ".prefab";
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), inactive.transform);
            foreach (var b in actor.GetComponentsInChildren<MonoBehaviour>(true)) b.enabled = false;
            foreach (var nav in actor.GetComponentsInChildren<NavMeshAgent>(true)) nav.enabled = false;
            foreach (var p in actor.GetComponentsInChildren<ParticleSystemRenderer>(true)) p.enabled = false;
            foreach (var col in actor.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            actor.transform.position = center + Vector3.right * (i - 3) * 1.85f;
            actor.transform.SetParent(null, true);
            var animator = actor.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;
            animator.enabled = true;
            animator.Rebind();
            animator.fireEvents = false;
            actors.Add(actor);
            anims.Add(animator);
        }
        var target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        var sheet = new Texture2D(Width, Slice * 3, TextureFormat.RGB24, false);
        var full = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        var prev = RenderTexture.active;
        var prevTarget = camera.targetTexture;
        camera.targetTexture = target;
        try
        {
            foreach (var motion in new[] { "run", "attack" })
            {
                Vector3 firstHand = Vector3.zero;
                float handTravel = 0;
                for (int frame = 0; frame < Samples; frame++)
                {
                    float phase = (float)frame / Samples;
                    string state = motion == "run" ? "Base Layer.Moving" : "Base Layer.attack";
                    for (int view=0; view<3; view++)
                    {
                        var facing = Quaternion.Euler(0, new[] {180,90,0}[view], 0);
                        for (int i=0; i<actors.Count; i++)
                        {
                            var animator = anims[i];
                            actors[i].transform.rotation = facing;
                            animator.SetFloat("locomotion", 1f);
                            animator.SetFloat("movementPlaybackSpeed", 1f);
                            animator.SetBool("move", motion == "run");
                            animator.Play(state, 0, phase);
                            animator.Update(0f);
                            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName(state), Is.True, state);
                        }
                        if (view == 0)
                        {
                            var p = actors[1].transform.InverseTransformPoint(anims[1].GetBoneTransform(HumanBodyBones.RightHand).position);
                            if (frame == 0) firstHand = p;
                            handTravel = Mathf.Max(handTravel, (p-firstHand).magnitude);
                            metrics.Add(string.Format(CultureInfo.InvariantCulture, "{0:F3},{1},{2:F2},{3:F2},{4:F3},{5:F3}",
                                phase,motion,Lean(0),Lean(1),ElbowSpan(0),ElbowSpan(1)));
                        }
                        camera.Render();
                        RenderTexture.active = target;
                        sheet.ReadPixels(new Rect(0, (Height-Slice)/2, Width, Slice), 0, Slice*(2-view), false);
                        if (view == 2 && frame == 6)
                        {
                            full.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                            full.Apply(false);
                            File.WriteAllBytes(Path.Combine(images, motion+"-rear.png"), full.EncodeToPNG());
                        }
                    }
                    sheet.Apply(false);
                    File.WriteAllBytes(Path.Combine(images,motion+"-"+frame.ToString("00")+".png"),sheet.EncodeToPNG());
                }
                Assert.That(handTravel, Is.GreaterThan(.1f), motion + " animated hand travel");
            }
            File.WriteAllLines(Path.Combine(images,"metrics.csv"),metrics);
            File.WriteAllText(Path.Combine(images,"camera.txt"),"ScopeBTest.unity Main Camera, FOV="+fov+" distance="+distance+" euler="+angle.eulerAngles);
        }
        finally
        {
            camera.targetTexture = prevTarget;
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(sheet); Object.Destroy(full); Object.Destroy(ground); Object.Destroy(stage); Object.Destroy(inactive);
            foreach(var actor in actors) Object.Destroy(actor);
        }
        yield return null;

        float Lean(int i)
        {
            Vector3 chest = anims[i].GetBoneTransform(HumanBodyBones.Chest).position;
            Vector3 hips = anims[i].GetBoneTransform(HumanBodyBones.Hips).position;
            Vector3 v = Quaternion.Inverse(actors[i].transform.rotation) * (chest-hips);
            return Mathf.Atan2(v.z, v.y)*Mathf.Rad2Deg;
        }
        float ElbowSpan(int i)
        {
            var left = anims[i].GetBoneTransform(HumanBodyBones.LeftLowerArm).position;
            var right = anims[i].GetBoneTransform(HumanBodyBones.RightLowerArm).position;
            return Mathf.Abs(Vector3.Dot(left-right,actors[i].transform.right));
        }
    }
}
#endif