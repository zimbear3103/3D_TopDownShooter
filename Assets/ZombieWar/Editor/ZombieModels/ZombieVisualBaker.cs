using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Bakes editable geometry into the existing zombie skin. Rigid pieces live below bone-named groups.</summary>
public static class ZombieVisualBaker
{
    private const string m_originalPath = "Assets/ZombieWar/Model/Zombie/Zombie.fbx";

    public static void Bake(SkinnedMeshRenderer target, GameObject authoringRoot, bool includeOriginalBody, string meshAssetPath)
    {
        if (!target || !authoringRoot) throw new ArgumentException("Supply a target skin and authoring hierarchy.");
        var original = AssetDatabase.LoadAssetAtPath<GameObject>(m_originalPath).GetComponentInChildren<SkinnedMeshRenderer>();
        var bindposes = original.sharedMesh.bindposes;
        var bones = target.bones;
        if (bones.Length != bindposes.Length) throw new ArgumentException("Target does not use the original zombie rig.");
        var existing = AssetDatabase.LoadMainAssetAtPath(meshAssetPath);
        if (existing && !(existing is Mesh)) throw new ArgumentException("The output path is occupied by a different asset.");
        var data = new Geometry();
        if (includeOriginalBody)
        {
            data.Append(original.sharedMesh, target.sharedMaterials, Matrix4x4.identity);
            // The imported four-influence skin can be copied bit-for-bit through BoneWeight.
            // SetBoneWeights normalizes the FBX values again and shifts the original floats.
            var sourceCounts = original.sharedMesh.GetBonesPerVertex();
            foreach (byte count in sourceCounts)
                if (count > 4) throw new InvalidOperationException("The original zombie skin exceeds four influences.");
            data.weights.AddRange(original.sharedMesh.boneWeights);
        }

        // SkinnedMeshRenderer culls in the root bone's space, independently of mesh bind space.
        Bounds coverage = original.localBounds;
        foreach (var part in authoringRoot.GetComponentsInChildren<MeshFilter>(true))
        {
            var geometry = part.sharedMesh;
            if (!geometry) throw new ArgumentException("Missing editable mesh on " + part.name);
            var group = part.transform.parent;
            int index = -1;
            while (group && group != authoringRoot.transform && index < 0)
            {
                index = Array.FindIndex(bones, bone => bone && bone.name == group.name);
                group = group.parent;
            }
            if (index < 0) throw new ArgumentException("No matching zombie bone group for " + part.name);
            Matrix4x4 toBone = bones[index].worldToLocalMatrix * part.transform.localToWorldMatrix;
            int start = data.positions.Count;
            data.Append(geometry, part.GetComponent<MeshRenderer>().sharedMaterials, bindposes[index].inverse * toBone);
            var bindToRoot = target.rootBone.worldToLocalMatrix * bones[index].localToWorldMatrix * bindposes[index];
            for (int i = start; i < data.positions.Count; i++)
            {
                data.weights.Add(new BoneWeight { boneIndex0 = index, weight0 = 1f });
                coverage.Encapsulate(bindToRoot.MultiplyPoint3x4(data.positions[i]));
            }
        }

        var result = data.CreateMesh(bindposes, Path.GetFileNameWithoutExtension(meshAssetPath));
        if (existing is Mesh output)
        {
            EditorUtility.CopySerialized(result, output);
            UnityEngine.Object.DestroyImmediate(result);
            result = output;
            EditorUtility.SetDirty(result);
            AssetDatabase.SaveAssetIfDirty(result);
        }
        else
        {
            AssetDatabase.CreateAsset(result, meshAssetPath);
        }
        target.sharedMesh = result;
        target.sharedMaterials = data.materials.ToArray();
        target.localBounds = coverage;
        PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }

    private sealed class Geometry
    {
        internal readonly List<Vector3> positions = new List<Vector3>();
        internal readonly List<BoneWeight> weights = new List<BoneWeight>();
        internal readonly List<Material> materials = new List<Material>();
        private readonly List<Vector3> m_normals = new List<Vector3>();
        private readonly List<Vector4> m_tangents = new List<Vector4>();
        private readonly List<Vector2> m_uv = new List<Vector2>();
        private readonly List<List<int>> m_triangles = new List<List<int>>();

        internal void Append(Mesh mesh, Material[] palette, Matrix4x4 toBind)
        {
            int start = positions.Count;
            bool mirrored = toBind.determinant < 0f;
            Matrix4x4 normalMatrix = toBind.inverse.transpose;
            using (var snapshot = MeshUtility.AcquireReadOnlyMeshData(mesh))
            using (var points = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp))
            using (var normals = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp))
            using (var tangents = new NativeArray<Vector4>(mesh.vertexCount, Allocator.Temp))
            using (var uv = new NativeArray<Vector2>(mesh.vertexCount, Allocator.Temp))
            {
                var source = snapshot[0];
                source.GetVertices(points);
                source.GetNormals(normals);
                if (source.HasVertexAttribute(VertexAttribute.Tangent)) source.GetTangents(tangents);
                if (source.HasVertexAttribute(VertexAttribute.TexCoord0)) source.GetUVs(0, uv);
                for (int i = 0; i < points.Length; i++)
                {
                    positions.Add(toBind.MultiplyPoint3x4(points[i]));
                    m_normals.Add(normalMatrix.MultiplyVector(normals[i]).normalized);
                    Vector4 t = tangents[i];
                    Vector3 tangent = toBind.MultiplyVector(new Vector3(t.x, t.y, t.z)).normalized;
                    m_tangents.Add(new Vector4(tangent.x, tangent.y, tangent.z, mirrored ? -t.w : t.w));
                    m_uv.Add(uv[i]);
                }
                for (int slot = 0; slot < source.subMeshCount; slot++)
                {
                    if (slot >= palette.Length || !palette[slot]) throw new ArgumentException("Missing material on " + mesh.name);
                    int output = materials.IndexOf(palette[slot]);
                    if (output < 0)
                    {
                        output = materials.Count;
                        materials.Add(palette[slot]);
                        m_triangles.Add(new List<int>());
                    }
                    using (var indices = new NativeArray<int>(source.GetSubMesh(slot).indexCount, Allocator.Temp))
                    {
                        source.GetIndices(indices, slot);
                        for (int t = 0; t < indices.Length; t += 3)
                        {
                            m_triangles[output].Add(start + indices[t]);
                            m_triangles[output].Add(start + indices[t + (mirrored ? 2 : 1)]);
                            m_triangles[output].Add(start + indices[t + (mirrored ? 1 : 2)]);
                        }
                    }
                }
            }
        }

        internal Mesh CreateMesh(Matrix4x4[] bindposes, string name)
        {
            if (positions.Count == 0) throw new InvalidOperationException("The authoring hierarchy has no geometry.");
            var mesh = new Mesh { name = name, bindposes = bindposes };
            if (positions.Count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(positions);
            mesh.SetNormals(m_normals);
            mesh.SetTangents(m_tangents);
            mesh.SetUVs(0, m_uv);
            mesh.boneWeights = weights.ToArray();
            mesh.subMeshCount = materials.Count;
            for (int i = 0; i < materials.Count; i++) mesh.SetTriangles(m_triangles[i], i, false);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
