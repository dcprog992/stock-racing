using UnityEngine;
using UnityEngine.UI;

// Shared menu surfaces and navigation glyphs.
[ExecuteAlways, RequireComponent(typeof(CanvasRenderer))]
public sealed class GridGraphic : MaskableGraphic
{
    public enum Symbol { Card, Flag, Drivers, Ghost, User, Gear, Exit, Lap, Bars, Plus, Minus, Left, Right, Stripes, Garage, Tick, Dot, Arc = 21, Cup = 24 }
    public Symbol symbol;
    public Color upper=Color.white, outline=Color.clear;
    public float radius=17, skew, stroke=2;
    public Texture picture;
    public override Texture mainTexture=>picture?picture:base.mainTexture;

    VertexHelper mesh;
    Color ink;
    float scale;
    Vector2 origin;
    Vector2 P(float x,float y)=>origin+new Vector2(x,y)*scale;
    void V(Vector2 point,Color tint, Vector2 uv=default)=>mesh.AddVert(point,tint,uv);
    void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d)
    {
        int n=mesh.currentVertCount;
        V(a,ink);V(b,ink);V(c,ink);V(d,ink);
        mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
    }
    void Line(float x,float y,float a,float b,float w=7)
    {
        var p=P(x,y);var q=P(a,b);var side=Vector2.Perpendicular((q-p).normalized)*scale*w*.5f;
        Quad(p-side,p+side,q+side,q-side);
    }
    void Ring(float x,float y,float rx,float ry,float width,float start=0,float end=360)
    {
        Vector2 At(float t,float inset)=>P(x+Mathf.Cos(t)*(rx-inset),y+Mathf.Sin(t)*(ry-inset));
        for(int i=0;i<36;i++){
            float a=Mathf.Lerp(start,end,i/36f)*Mathf.Deg2Rad,b=Mathf.Lerp(start,end,(i+1)/36f)*Mathf.Deg2Rad;
            Quad(At(a,0),At(b,0),At(b,width),At(a,width));
        }
    }
    void Disc(float x,float y,float r)=>Ring(x,y,r,r,r);
    void Card(Rect r)
    {
        float cut=Mathf.Clamp(skew*r.height,0,r.width*.65f);
        float round=Mathf.Min(radius,Mathf.Min(r.width-cut,r.height)*.5f);
        bool edge=outline.a>0;
        var centre=r.center;
        Color Tone(float y)=>Color.Lerp(color,upper,(y-r.yMin)/r.height);
        V(centre,Tone(centre.y),Vector2.one*.5f);
        const int steps=8, count=(steps+1)*4;
        for(int i=0;i<count;i++){
            int side=i/(steps+1);
            float a=(side+(i%(steps+1))/(float)steps)*Mathf.PI*.5f;
            var direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            Vector2 point=centre+new Vector2((side==0 || side==3?1:-1)*((r.width-cut)*.5f-round),(side<2?1:-1)*(r.height*.5f-round))+direction*round;
            point.x+=(point.y-centre.y)*cut/r.height;
            var uv=Rect.PointToNormalized(r,point);
            V(point,Tone(point.y),uv);
            if(edge){V(point,outline);V(point-direction*stroke,outline);}
        }
        for(int i=0;i<count;i++){
            int a=1+i*(edge?3:1),b=1+(i+1)%count*(edge?3:1);
            mesh.AddTriangle(0,b,a);
        }
        if(edge)for(int i=0;i<count;i++){
            int a=2+i*3,b=2+(i+1)%count*3;
            mesh.AddTriangle(a,b,a+1);mesh.AddTriangle(a+1,b,b+1);
        }
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        mesh=vh;mesh.Clear();
        Rect r=rectTransform.rect;
        if(r.width<=0 || r.height<=0)return;
        ink=color;scale=Mathf.Min(r.width,r.height)*.01f;origin=r.center-Vector2.one*scale*50;
        switch(symbol){
            case Symbol.Card:Card(r);break;
            case Symbol.Flag:
                Line(8,4,30,94,6);
                Vector2 F(int x,int y)=>P(29+12*x-3*y,90-12*y+4*Mathf.Sin(x*1.1f));
                for(int y=0;y<4;y++)for(int x=0;x<5;x++)if((x+y)%2==0)Quad(F(x,y),F(x+1,y),F(x+1,y+1),F(x,y+1));
                for(int i=0;i<=4;i+=4)for(int x=0;x<5;x++)Quad(F(x,i),F(x+1,i),F(x+1,i)+Vector2.up*scale*3,F(x,i)+Vector2.up*scale*3);
                Line(89,87,77,39,3);break;
            case Symbol.User:Disc(50,67,18);Ring(50,21,31,21,20,0,180);Line(19,20,81,20,6);break;
            case Symbol.Drivers:
                Disc(50,65,16);Disc(19,60,11);Disc(81,60,11);Ring(50,18,26,25,25,0,180);
                Line(3,27,19,27,21);Line(81,27,97,27,21);break;
            case Symbol.Ghost:
                Ring(50,56,35,35,8,0,180);Line(19,57,19,14,8);Line(81,57,81,14,8);
                for(int i=0;i<4;i++)Line(18+16*i,13+(i%2)*12,34+16*i,25-(i%2)*12,8);
                Disc(39,54,5);Disc(61,54,5);break;
            case Symbol.Gear:
                Ring(50,50,35,35,18);
                for(int i=0;i<8;i++){float a=i*Mathf.PI/4;float x=Mathf.Cos(a),y=Mathf.Sin(a);Line(50+31*x,50+31*y,50+44*x,50+44*y,17);}break;
            case Symbol.Exit:Line(62,86,13,86);Line(14,86,14,14);Line(13,14,62,14);Line(38,50,91,50);Line(69,72,91,49);Line(69,28,91,51);break;
            case Symbol.Lap:Ring(50,50,39,39,7,60,360);Quad(P(73,39),P(89,64),P(100,38),P(73,39));break;
            case Symbol.Bars:for(int i=0;i<4;i++)Line(17+22*i,13,17+22*i,33+i*19,14);break;
            case Symbol.Plus:Line(50,17,50,83,8);goto case Symbol.Minus;
            case Symbol.Minus:Line(17,50,83,50,8);break;
            case Symbol.Left:Line(66,84,31,48,10);Line(31,52,66,16,10);break;
            case Symbol.Right:Line(34,84,69,48,10);Line(69,52,34,16,10);break;
            case Symbol.Stripes:
                for(int i=0;i<3;i++){float x=i*.26f;Vector2 At(float u,float v)=>r.min+Vector2.Scale(new Vector2(u+x,v),r.size);Quad(At(0,0),At(.3f,1),At(.48f,1),At(.18f,0));}break;
            case Symbol.Garage:Line(6,63,51,89);Line(49,89,94,63);Line(15,66,15,12);Line(85,66,85,12);for(int i=0;i<3;i++)Line(29,20+i*15,71,20+i*15);break;
            case Symbol.Tick:Line(13,50,42,21,11);Line(39,22,88,78,11);break;
            case Symbol.Dot:Disc(50,50,49);break;
            case Symbol.Arc:Ring(50,50,48,22,4,190,350);Line(91,46,99,36,4);Line(91,46,78,41,4);break;
        }
    }
}
