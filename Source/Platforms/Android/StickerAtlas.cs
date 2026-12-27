using UnityEngine;

// Bake the ordered layers only when they change. The race samples one texture per painted car.
public sealed class StickerAtlas
{
    const int Size=1024;
    const int FontSize=96;
    readonly Material brush=new Material(Resources.Load<Shader>("Stickers/Ink"));
    public readonly RenderTexture Texture=new RenderTexture(Size,Size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)
    {
        name="Car stickers",useMipMap=true,autoGenerateMips=false,
        wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=2
    };

    static readonly Vector4[] panels={
        new Vector4(512,120,508,116),new Vector4(512,360,508,116),
        new Vector4(512,650,508,166),new Vector4(256,922,252,98),new Vector4(768,922,252,98)
    };
    public static void Decode(Vector2 uv,out int face,out Vector2 point)
    {
        var pixel=uv*Size;
        face=pixel.y<240 ? 0 : pixel.y<480 ? 1 : pixel.y<820 ? 2 : pixel.x<512 ? 3 : 4;
        var d=pixel-(Vector2)panels[face];
        point=face==2 ? new Vector2(-d.y/150,d.x/190) :
            new Vector2(d.x/190,d.y/150+(face<2?.22f:0));
    }
    static Vector3 Pixel(int face,Vector3 position)
    {
        var panel=panels[face];
        return face==2 ? new Vector3(panel.x+position.y*190,panel.y-position.x*150,0) :
            new Vector3(panel.x+position.x*190,panel.y+(position.y-(face<2?.22f:0))*150,0);
    }
    public void Print(CarStickers design)
    {
        var before=RenderTexture.active;
        bool srgb=GL.sRGBWrite;
        GL.PushMatrix();
        try
        {
            RenderTexture.active=Texture;
            GL.sRGBWrite=false;
            GL.Clear(false,true,Color.clear);
            GL.LoadPixelMatrix(0,Size,0,Size);
            foreach(var layer in design.layers)Draw(layer);
        }
        finally
        {
            GL.PopMatrix();
            RenderTexture.active=before;
            GL.sRGBWrite=srgb;
        }
        Texture.GenerateMips();
    }

    void Draw(Sticker layer)
    {
        var panel=panels[layer.zone];
        var rotation=Quaternion.Euler(0,0,layer.angle);
        float pixels=layer.scale;
        Vector3 TransformPoint(float x,float y,float unit)=>
            Pixel(layer.zone,(Vector3)layer.position+rotation*new Vector3(x*layer.scaleX,y*layer.scaleY,0)*unit);
        brush.SetVector("_Panel",panel);
        Color color=layer.ink;
        brush.SetVector("_Ink",QualitySettings.activeColorSpace==ColorSpace.Linear ? color.linear : color);
        if(layer.kind==6)
        {
            if(string.IsNullOrWhiteSpace(layer.text))return;
            var font=StickerFonts.ForText(layer.font,layer.text);
            var style=layer.Style;
            font.RequestCharactersInTexture(layer.text,FontSize,style);
            float width=0,low=FontSize,high=-FontSize;
            foreach(char c in layer.text)
            {
                if(!font.GetCharacterInfo(c,out var ch,FontSize,style))continue;
                width+=ch.advance;
                low=Mathf.Min(low,ch.minY);
                high=Mathf.Max(high,ch.maxY);
            }
            if(width<=0 || high<=low)return;
            float factor=pixels*Mathf.Min(.31f/(high-low),1.52f/width);
            brush.mainTexture=font.material.mainTexture;
            brush.SetPass(0);
            float left=-width*.5f,baseline=-(high+low)*.5f;
            void Vertex(int x,int y,Vector2 uv)
            {
                GL.TexCoord2(uv.x,uv.y);
                GL.Vertex(TransformPoint(left+x,baseline+y,factor));
            }
            GL.Begin(GL.QUADS);
            foreach(char c in layer.text)
            {
                if(!font.GetCharacterInfo(c,out var ch,FontSize,style))continue;
                Vertex(ch.minX,ch.minY,ch.uvBottomLeft);
                Vertex(ch.minX,ch.maxY,ch.uvTopLeft);
                Vertex(ch.maxX,ch.maxY,ch.uvTopRight);
                Vertex(ch.maxX,ch.minY,ch.uvBottomRight);
                left+=ch.advance;
            }
            GL.End();
            return;
        }

        brush.mainTexture=Texture2D.whiteTexture;
        brush.SetPass(0);
        GL.Begin(GL.TRIANGLES);
        void Point(float x,float y)=>GL.Vertex(TransformPoint(x,y,pixels*.23f));
        void Strip(float offset,float half,float skew)
        {
            Point(offset-half-skew,-1);
            Point(offset+half-skew,-1);
            Point(offset+half+skew,1);
            Point(offset+half+skew,1);
            Point(offset-half+skew,1);
            Point(offset-half-skew,-1);
        }
        switch(layer.kind)
        {
            case 0: Strip(0,1,0);break;
            case 1: Point(0,.866f);Point(-1,-.866f);Point(1,-.866f);break;
            case 2:
            case 3:
                int count=layer.kind==2?56:10;
                void Radial(int index)
                {
                    float radius=count==10 && index%2!=0 ? .43f:1;
                    float a=index*(Mathf.PI*2/count);
                    Point(radius*Mathf.Sin(a),radius*Mathf.Cos(a));
                }
                for(int i=0;i<count;i++){Point(0,0);Radial(i);Radial(i+1);}
                break;
            case 4:
                Point(-.20f,1);Point(.66f,1);Point(.10f,.24f);
                Point(-.20f,1);Point(.10f,.24f);Point(-.74f,-.12f);
                Point(-.74f,-.12f);Point(.10f,.24f);Point(-.22f,-.12f);
                Point(-.22f,-.12f);Point(.10f,.24f);Point(.70f,.24f);
                Point(-.22f,-.12f);Point(.70f,.24f);Point(-.56f,-1);
                break;
            case 5:
                if(layer.legacyGroup)
                    for(int i=-1;i<=1;i++)Strip(.57f*i,.209f,.42f);
                else Strip(0,.29f,.57f);
                break;
        }
        GL.End();
    }

    public void Dispose()
    {
        Texture.Release();
        if(Application.isPlaying){Object.Destroy(Texture);Object.Destroy(brush);}
        else {Object.DestroyImmediate(Texture);Object.DestroyImmediate(brush);}
    }
}
