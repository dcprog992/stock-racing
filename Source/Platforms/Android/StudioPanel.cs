using UnityEngine;
using UnityEngine.UI;

public static class StudioPanel
{
    static Sprite panel;
    public static void Style(Image image)
    {
        if (!panel)
        {
            const int size=48;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float dx=Mathf.Max(0,Mathf.Abs(x-23.5f)-11);
                float dy=Mathf.Max(0,Mathf.Abs(y-23.5f)-11);
                float edge=13-Mathf.Sqrt(dx*dx+dy*dy);
                float value=edge<2 ? 1f : .83f+.17f*y/47f;
                texture.SetPixel(x,y,new Color(value,value,value,Mathf.Clamp01(edge)));
            }
            texture.Apply(false,true);
            panel=Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*15);
        }
        image.sprite=panel;
        image.type=Image.Type.Sliced;
    }
}
