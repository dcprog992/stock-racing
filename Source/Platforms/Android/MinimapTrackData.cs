using UnityEngine;
[CreateAssetMenu(menuName="Stock Racing/Minimap Track")]
public sealed class MinimapTrackData:ScriptableObject
{
    public Vector2[] vertices=System.Array.Empty<Vector2>();
    public int[] triangles=System.Array.Empty<int>();
    public int[] borderEdges=System.Array.Empty<int>();
}
