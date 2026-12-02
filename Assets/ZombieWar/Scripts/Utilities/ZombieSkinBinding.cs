using UnityEngine;

/// <summary>Authoring data for a ProBuilder surface spanning a chain of zombie bones.</summary>
[DisallowMultipleComponent]
public sealed class ZombieSkinBinding : MonoBehaviour
{
    [SerializeField] private string[] m_boneNames;
    [SerializeField] private float[] m_vertexCoordinates;

    public string[] BoneNames => m_boneNames;
    public float[] VertexCoordinates => m_vertexCoordinates;

#if UNITY_EDITOR
    public void SetChain(string[] boneNames, float[] vertexCoordinates)
    {
        m_boneNames = boneNames;
        m_vertexCoordinates = vertexCoordinates;
    }
#endif
}
