using UnityEngine;
using UnityEngine.UI;

// Fit at mesh generation time, even when the preview canvas is resized just before a render.
public sealed class WheelThumbnail : RawImage
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if(!texture)return;
        var bounds=rectTransform.rect;
        float side=Mathf.Min(bounds.width,bounds.height);
        if(side<=0)return;
        var start=bounds.center-Vector2.one*(side*.5f);
        Color32 tint=color;
        mesh.AddVert(start,tint,new Vector2(uvRect.xMin,uvRect.yMin));
        mesh.AddVert(start+Vector2.up*side,tint,new Vector2(uvRect.xMin,uvRect.yMax));
        mesh.AddVert(start+Vector2.one*side,tint,new Vector2(uvRect.xMax,uvRect.yMax));
        mesh.AddVert(start+Vector2.right*side,tint,new Vector2(uvRect.xMax,uvRect.yMin));
        mesh.AddTriangle(0,1,2);
        mesh.AddTriangle(2,3,0);
    }
}
