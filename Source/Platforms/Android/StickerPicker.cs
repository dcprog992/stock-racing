using System.Collections.Generic;
using UnityEngine;

// A visibility map for one gesture. No colliders or CPU copies of the imported meshes.
// Read once when placing or grabbing, never every frame while orbiting or dragging.
public sealed class StickerPicker
{
    readonly Material pass=new Material(Resources.Load<Shader>("Stickers/Pick"));
    readonly List<MeshRenderer> parts=new();
    readonly List<Material> slots=new();
    readonly HashSet<Renderer> hidden=new();
    RenderTexture screen;
    Texture2D pixels;
    GameObject source;
    Matrix4x4 projection;

    public void Invalidate()=>source=null;

    void Prepare(GameObject car,Camera camera,int id,VehicleSurfaceFinish finish)
    {
        var current=camera.projectionMatrix*camera.worldToCameraMatrix;
        if(car==source && current==projection && screen && screen.IsCreated())return;
        int w=640,h=Mathf.Clamp(Mathf.RoundToInt(w/camera.aspect),192,480);
        if(!screen || screen.height!=h)
        {
            Clear();
            screen=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)
                {name="Vinyl touch map",antiAliasing=1};
            pixels=new Texture2D(w,h,TextureFormat.RGBA32,false,true);
        }
        var previous=RenderTexture.active;
        bool srgb=GL.sRGBWrite;
        try
        {
            RenderTexture.active=screen;
            GL.sRGBWrite=false;
            GL.Clear(true,true,Color.clear);
            var vp=GL.GetGPUProjectionMatrix(camera.projectionMatrix,true)*camera.worldToCameraMatrix;
            pass.SetFloat("_Model",id);
            hidden.Clear();
            foreach(var group in car.GetComponentsInChildren<LODGroup>())
            {
                var lods=group.GetLODs();
                for(int l=1;l<lods.Length;l++)
                    foreach(var renderer in lods[l].renderers)hidden.Add(renderer);
                if(lods.Length>0)foreach(var first in lods[0].renderers)hidden.Remove(first);
            }
            car.GetComponentsInChildren(false,parts);
            foreach(var renderer in parts)
            {
                if(!renderer.enabled || hidden.Contains(renderer) || !renderer.TryGetComponent<MeshFilter>(out var filter))continue;
                var mesh=filter.sharedMesh;
                if(!mesh)continue;
                renderer.GetSharedMaterials(slots);
                var t=renderer.transform;
                pass.SetMatrix("_CarClip",vp*t.localToWorldMatrix);
                pass.SetVector("_Eye",t.InverseTransformPoint(camera.transform.position));
                for(int s=0;s<mesh.subMeshCount && s<slots.Count;s++)
                {
                    if(!slots[s])continue;
                    pass.SetFloat("_CanPrint",finish.AcceptsSticker(slots[s])?1:0);
                    if(pass.SetPass(0))Graphics.DrawMeshNow(mesh,Matrix4x4.identity,s);
                }
            }
            pixels.ReadPixels(new Rect(0,0,w,h),0,0,false);
            projection=current;
            source=car;
        }
        finally
        {
            RenderTexture.active=previous;
            GL.sRGBWrite=srgb;
        }
    }

    public bool Hit(GameObject car,Camera camera,int id,VehicleSurfaceFinish finish,Vector2 position,out int face,out Vector2 point)
    {
        face=-1;point=default;
        if(!car || !camera || !finish || !camera.pixelRect.Contains(position))return false;
        Prepare(car,camera,id,finish);
        var uv=camera.ScreenToViewportPoint(position);
        Color32 c=pixels.GetPixel((int)(uv.x*screen.width),(int)(uv.y*screen.height));
        if(c.a<128)return false;
        StickerAtlas.Decode(new Vector2(c.r*16+(c.b>>4),c.g*16+(c.b&15))/4095f,out face,out point);
        return true;
    }
    static void Drop(Object obj)
    {
        if(!obj)return;
        if(Application.isPlaying)Object.Destroy(obj);else Object.DestroyImmediate(obj);
    }
    void Clear()
    {
        if(screen)screen.Release();
        Drop(screen);Drop(pixels);
        screen=null;pixels=null;source=null;
    }
    public void Dispose(){Clear();Drop(pass);}
}
