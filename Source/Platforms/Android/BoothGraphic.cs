using UnityEngine;
using UnityEngine.UI;

// One UI material for all icons, paint previews and palette chips.
// Top-down design frames: 28x28 icons, 124x72 paint samples and 124x48 body parts.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class BoothGraphic : MaskableGraphic
{
    public enum Part { Camera, Reset, Paint, Wheel, Vinyl, Livery, Chip, Gloss, Metal, Matte,
                       Focus, Stock, Pulse, Fork, Vector, Aero, Tire,
                       Square, Triangle, Circle, Star, Bolt, Stripe, Width, Height, Scale, Rotate,
                       Spoiler, FactoryTail, Apex, Lip, Bridge, GT,
                       PlainArch, BoltArch, WideArch, PlainFront, Splitter, Canards,
                       EmptyMirror, Dice, Tree }
    public Part part;
    bool selected;
    public bool Selected
    {
        set
        {
            if(selected==value)return;
            selected=value;
            SetVerticesDirty();
        }
    }

    VertexHelper mesh;
    Vector2 origin;
    float scale;
    Vector2 P(float x,float y)=>origin+new Vector2(x,-y)*scale;
    void Vertex(Vector2 point,Color ink)=>mesh.AddVert(point,ink,Vector2.zero);
    void Pair(int i)
    {
        mesh.AddTriangle(i,i+1,i+2);
        mesh.AddTriangle(i+2,i+1,i+3);
    }
    void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ink)
    {
        int start=mesh.currentVertCount;
        Vertex(a,ink);Vertex(b,ink);Vertex(d,ink);Vertex(c,ink);
        Pair(start);
    }
    void Line(float x,float y,float a,float b,float w=2)
    {
        var p=P(x,y);var q=P(a,b);
        var tangent=(q-p).normalized*(scale*w*.5f);
        var normal=Vector2.Perpendicular(tangent);
        p-=tangent*.41f;q+=tangent*.41f;
        Quad(p-normal,p+normal,q+normal,q-normal,color);
    }

    void Ring(float x,float y,float radius,float thickness,Color ink,float start=0,float span=360)
    {
        int n=radius>7?32:16;
        Vector2 centre=P(x,y);
        for(int i=0;i<=n;i++)
        {
            float angle=(start+span*i/n)*Mathf.Deg2Rad;
            var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*scale;
            Vertex(centre+direction*radius,ink);
            Vertex(centre+direction*(radius-thickness),ink);
            if(i>0)Pair(mesh.currentVertCount-4);
        }
    }

    void Chip()
    {
        int first=mesh.currentVertCount;
        Vertex(P(14,14),color);
        for(int i=0;i<=36;i++)
        {
            float a=i*Mathf.PI/18f,x=Mathf.Cos(a),y=Mathf.Sin(a);
            float light=.08f*y-.06f*x;
            Vertex(P(14+x*10.8f,14-y*10.8f),Color.Lerp(color,light>0?Color.white:Color.black,Mathf.Abs(light)));
            if(i>0)mesh.AddTriangle(first,first+i+1,first+i);
        }
        Ring(14,14,10.8f,.55f,new Color(1,1,1,.28f));
        if(selected)
        {
            Ring(14,14,12.1f,1.3f,new Color32(11,12,17,255));
            Ring(14,14,13.55f,1.45f,Color.white);
        }
    }

    // Horizontal sections through the paint sample. Each row is left x,
    // right x and height. Sharing strip vertices keeps recolouring cheap.
    static readonly Vector3[] Rows={
        new Vector3(71,89,5.6f),new Vector3(58,103,6.8f),new Vector3(49,111,8.6f),
        new Vector3(44,115,12),new Vector3(39,118,16),new Vector3(34,119,20),
        new Vector3(29,119,24),new Vector3(24,117,28),new Vector3(19,113,32),
        new Vector3(14,108,36),new Vector3(9,103,40),new Vector3(5,98,44),
        new Vector3(3.5f,93,48),new Vector3(4,88,52),new Vector3(6,83,56),
        new Vector3(10,78,60),new Vector3(16,73,62.5f),new Vector3(23,66,64),
        new Vector3(47,58,65)
    };

    // Gamma-space contrast for the small UI paint chips only.
    Color Shade(float t)
    {
        float a;
        if(part==Part.Matte)
            a=Mathf.Lerp(.33f,-.5f,Mathf.SmoothStep(0,1,t*1.24f))+.11f*Mathf.Clamp01((t-.75f)*5);
        else if(t<.09f)a=Mathf.Lerp(.57f,.015f,t/.09f);
        else if(t<.26f)a=Mathf.Lerp(.015f,-.07f,(t-.09f)/.17f);
        else if(t<.43f)a=Mathf.Lerp(-.07f,.19f,(t-.26f)/.17f);
        else if(t<.73f)a=Mathf.Lerp(.19f,-.81f,(t-.43f)/.3f);
        else if(t<.92f)a=Mathf.Lerp(-.81f,.25f,(t-.73f)/.19f);
        else a=Mathf.Lerp(.25f,-.86f,(t-.92f)/.08f);
        return Color.Lerp(color,a>0 ? Color.white : (Color)new Color32(2,7,18,255),Mathf.Abs(a));
    }

    void Sample()
    {
        // Contact shadow behind the painted plate.
        for(int i=0;i<Rows.Length;i++)
        {
            var row=Rows[i];
            var shadow=new Color(0,0,0,.49f);
            Vertex(P(row.x+1,row.z+4),shadow);Vertex(P(row.y+1,row.z+4),shadow);
            if(i>0)Pair(mesh.currentVertCount-4);
        }
        const int slices=6;
        for(int i=0;i<Rows.Length;i++)
        {
            var row=Rows[i];
            for(int j=0;j<=slices;j++)
            {
                float x=Mathf.Lerp(row.x,row.y,j/(float)slices);
                float t=(row.z-5.6f)/59.4f+(x-62)*.0019f;
                int v=mesh.currentVertCount;
                Vertex(P(x,row.z),Shade(t));
                if(i==0||j==0)continue;
                int above=v-slices-1;
                mesh.AddTriangle(above-1,above,v);
                mesh.AddTriangle(above-1,v,v-1);
            }
        }
        if(part==Part.Matte)return;
        if(part==Part.Metal)
        {
            // Fixed sparkle positions, independent of the game's random generator.
            for(int i=2;i<Rows.Length-2;i++)
            {
                var row=Rows[i];
                for(int j=0;j<12;j++)
                {
                    float x=Mathf.Lerp(row.x+3,row.y-3,(j+.25f+(i%2)*.5f)/12);
                    float y=row.z+((i+j*7)%3-1)*.92f;
                    float r=(j*3+i*5)%4==0?.79f:.48f;
                    var ink=new Color(1,1,1,(i+j)%3==0?.61f:.28f);
                    Quad(P(x-r,y),P(x,y-r),P(x+r,y),P(x,y+r),ink);
                }
            }
        }
        float gloss=part==Part.Metal?.56f:.92f;
        void Glint(float x,float y,float a,float b,float c,float d,float e,float f,float alpha)
        {
            Quad(P(x,y),P(a,b),P(c,d),P(e,f),new Color(1,1,1,alpha*gloss));
        }
        Glint(8,54,56,17,72,16,30,42,.61f);
        Glint(56,17,79,7,91,7,72,16,.39f);
        Glint(19,58,39,39,76,16,25,56,1);
        Glint(60,64,76,52,111,31,78,59,.93f);
        Glint(9,42,45,12,50,11,11,42,.78f);
        Glint(45,12,57,8,105,8,50,11,.59f);
        Glint(105,9,114,12,117,20,110,12,.81f);
    }

    // A compact, front-on rim in the same 28 unit square as the other icons.
    // The light stays top left as the spokes rotate around the hub.
    static Vector2 Axis(float angle)=>new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
    Color Alloy(float value)=>Color.Lerp(color,value<0?Color.black:Color.white,Mathf.Abs(value));

    void Bevel(float outside,float inside,float outerShade,float innerShade,float reflection)
    {
        int n=outside>4?40:18;
        var center=P(14,14);
        for(int i=0;i<=n;i++)
        {
            var d=Axis(i*(2*Mathf.PI/n));
            float light=d.y*.76f-d.x*.58f;
            float shine=reflection*(light+.4f*Mathf.Max(0,light*light*5-3.7f));
            Vertex(center+d*(outside*scale),Alloy(outerShade+shine));
            Vertex(center+d*(inside*scale),Alloy(innerShade+shine));
            if(i>0)Pair(mesh.currentVertCount-4);
        }
    }

    void Spoke(Vector2 a,Vector2 b,float startWidth,float endWidth)
    {
        var side=Vector2.Perpendicular((b-a).normalized);
        float light=side.y*.78f-side.x*.62f;
        var p=P(14,14)+a*scale;
        var q=P(14,14)+b*scale;
        var u=side*(startWidth*scale*.5f);
        var v=side*(endWidth*scale*.5f);
        // Deep side wall, two sloping faces and a narrow machined edge.
        var offset=new Vector2(.24f,-.41f)*scale;
        Quad(p-u+offset,p+u+offset,q+v+offset,q-v+offset,Alloy(-.83f));
        int first=mesh.currentVertCount;
        Vertex(p-u,Alloy(-.49f-.23f*light));Vertex(q-v,Alloy(-.22f-.29f*light));
        Vertex(p-u*.25f,Alloy(-.05f));Vertex(q-v*.25f,Alloy(.53f));
        Vertex(p+u*.71f,Alloy(-.29f+.23f*light));Vertex(q+v*.71f,Alloy(.12f+.17f*light));
        Vertex(p+u,Alloy(.16f+.28f*light));Vertex(q+v,Alloy(.4f+.32f*light));
        Pair(first);Pair(first+2);Pair(first+4);
    }

    void AeroSlot(Vector2 d)
    {
        var cross=Vector2.Perpendicular(d);
        var center=P(14,14)+d*(8.44f*scale);
        int start=mesh.currentVertCount;
        Vertex(center,new Color32(10,12,16,255));
        for(int i=0;i<=12;i++)
        {
            var axis=Axis(i*(Mathf.PI/6));
            var normal=d*axis.y+cross*axis.x;
            var edge=center+(d*(axis.y*1.03f-.23f*axis.x*axis.x)+cross*(axis.x*2.35f))*scale;
            Vertex(edge,new Color32(16,18,24,255));
            Vertex(edge+normal*(.42f*scale),Alloy(-.16f+.66f*(normal.x*.5f-normal.y*.84f)));
            if(i==0)continue;
            int previous=mesh.currentVertCount-4;
            mesh.AddTriangle(start,previous,previous+2);
            Pair(previous);
        }
    }

    void Rim()
    {
        var recess=new Color32(8,10,14,255);
        Ring(14,14,13.85f,13.85f,recess);
        Ring(14,14,13.7f,1.3f,new Color32(22,25,30,255));
        Ring(14,14,13.55f,.39f,new Color32(76,80,87,255),39,110);
        Ring(14,14,12.9f,.21f,new Color32(51,55,62,255),8,165);
        if(part==Part.Aero)
        {
            Bevel(10.9f,8.4f,.22f,-.19f,.32f);
            Bevel(8.42f,5.2f,-.19f,-.31f,.32f);
            Bevel(5.22f,2.1f,-.31f,-.65f,.32f);
            for(int i=0;i<8;i++)AeroSlot(Axis(i*(Mathf.PI/4)));
        }
        else
        {
            Ring(14,14,8.74f,4.7f,new Color32(47,51,60,255));
            Ring(14,14,8.74f,.25f,new Color32(78,83,91,255));
            Ring(14,14,6.52f,.25f,new Color32(34,37,44,255));
            Bevel(11.25f,9.88f,-.34f,-.82f,-.24f);
            int count=part==Part.Pulse?5:part==Part.Fork?6:part==Part.Vector?10:7;
            for(int i=0;i<count;i++)
            {
                float a=i*(Mathf.PI*2/count);
                var axis=Axis(a);
                if(part==Part.Fork)
                {
                    Spoke(axis*1.9f,axis*5.87f,2.15f,1.42f);
                    Spoke(axis*5.35f,Axis(a-.235f)*11.25f,1.22f,1.04f);
                    Spoke(axis*5.35f,Axis(a+.235f)*11.25f,1.22f,1.04f);
                }
                else if(part==Part.Vector)
                {
                    var bend=Axis(a+.14f)*6.67f;
                    Spoke(axis*1.98f,bend*1.045f,1.33f,1.65f);
                    Spoke(bend*.967f,Axis(a+.45f)*11.22f,1.66f,1.08f);
                }
                else if(part==Part.Pulse)Spoke(axis*1.96f,axis*11.18f,3.54f,2.53f);
                else Spoke(axis*1.9f,Axis(a+.09f)*11.22f,1.5f,2.4f);
            }
        }
        Bevel(11.88f,11.31f,-.15f,.44f,.42f);
        Bevel(11.33f,10.72f,.08f,-.35f,-.46f);
        Bevel(3.21f,2.64f,-.42f,.07f,.39f);
        Bevel(2.66f,1.12f,.07f,-.49f,.31f);
        for(int i=0;i<5;i++)
        {
            var d=Axis(i*(Mathf.PI*.4f))*2.18f;
            Ring(14+d.x,14-d.y,.39f,.39f,recess);
        }
        Ring(14,14,1.46f,1.46f,recess);
        Bevel(1.47f,1.08f,.22f,-.25f,.54f);
    }

    // Rear profiles in a common 124 x 48 frame. The support spacing and blade
    // shapes distinguish the options without textures or a second camera.
    void SpoilerProfile()
    {
        var shade=Color.Lerp(color,Color.black,.38f);
        var edge=Color.Lerp(color,Color.white,.32f);
        if(part==Part.FactoryTail)
        {
            // Rear glass, trunk and lamps of the original car.
            Line(28,21,39,9,3);
            Line(39,9,85,9,3);
            Line(85,9,96,21,3);
            Quad(P(13,20),P(111,20),P(106,25),P(18,25),color);
            Quad(P(18,25),P(106,25),P(102,40),P(22,40),shade);
            Quad(P(22,28),P(46,28),P(42,32),P(24,32),edge);
            Quad(P(78,28),P(102,28),P(100,32),P(82,32),edge);
            return;
        }
        if(part==Part.Lip)
        {
            Quad(P(6,15),P(27,21),P(27,32),P(13,28),color);
            Quad(P(27,21),P(97,21),P(97,32),P(27,32),color);
            Quad(P(97,21),P(118,15),P(111,28),P(97,32),color);
            Quad(P(13,28),P(111,28),P(97,34),P(27,34),shade);
            return;
        }
        if(part==Part.Bridge)
        {
            Quad(P(2,39),P(18,15),P(30,18),P(19,39),shade);
            Quad(P(122,39),P(106,15),P(94,18),P(105,39),shade);
            for(int i=0;i<12;i++)
            {
                float x=14+8*i;
                float Rise(float u)=>8+.005f*(u-62)*(u-62);
                float left=Rise(x),right=Rise(x+8);
                Quad(P(x,left),P(x+8,right),P(x+8,right+8),P(x,left+8),color);
            }
            return;
        }
        if(part==Part.Apex)
        {
            for(int x=30;x<=84;x+=54)
            {
                Quad(P(x+3,16),P(x+8,16),P(x,41),P(x-5,41),shade);
                Quad(P(x+11,16),P(x+14,16),P(x+6,41),P(x+3,41),color);
                Line(x-7,41,x+7,41,3);
            }
            Quad(P(7,8),P(32,12),P(32,19),P(7,15),color);
            Quad(P(32,12),P(92,12),P(92,19),P(32,19),color);
            Quad(P(92,12),P(117,8),P(117,15),P(92,19),color);
            Quad(P(2,4),P(12,6),P(12,22),P(4,19),edge);
            Quad(P(112,6),P(122,4),P(120,19),P(112,22),edge);
            return;
        }
        // Twin GT blades, tall endplates and closely spaced pylons.
        Quad(P(41,10),P(48,10),P(42,43),P(34,43),shade);
        Quad(P(76,10),P(83,10),P(90,43),P(82,43),shade);
        Quad(P(6,6),P(118,6),P(114,12),P(10,12),color);
        Quad(P(8,19),P(116,19),P(111,26),P(13,26),color);
        Quad(P(1,2),P(12,2),P(15,32),P(7,28),edge);
        Quad(P(112,2),P(123,2),P(117,28),P(109,32),edge);
    }

    void KitProfile()
    {
        var shade=Color.Lerp(color,Color.black,.39f);
        var dark=new Color32(17,21,28,255);
        var edge=Color.Lerp(color,Color.white,.4f);
        if(part<=Part.WideArch)
        {
            Ring(62,43,22,5,shade,0,180);
            Ring(62,43,part==Part.WideArch?42:38,part==Part.PlainArch?5:12,color,0,180);
            if(part==Part.BoltArch)
            {
                for(int i=0;i<7;i++)
                {
                    float angle=(10+160*i/6f)*Mathf.Deg2Rad;
                    Ring(62+32*Mathf.Cos(angle),43-32*Mathf.Sin(angle),2.6f,2.6f,dark);
                }
            }
            if(part==Part.WideArch)
            {
                Quad(P(20,33),P(31,35),P(31,43),P(7,43),color);
                Quad(P(104,33),P(93,35),P(93,43),P(117,43),color);
                Ring(62,43,34,4,shade,0,180);
            }
            return;
        }
        if(part<=Part.Canards)
        {
            Quad(P(17,7),P(107,7),P(113,33),P(11,33),color);
            Quad(P(28,13),P(96,13),P(86,28),P(38,28),dark);
            Quad(P(17,22),P(28,22),P(32,28),P(15,28),shade);
            Quad(P(96,22),P(107,22),P(109,28),P(92,28),shade);
            if(part!=Part.PlainFront)
                Quad(P(8,35),P(116,35),P(122,42),P(2,42),edge);
            if(part==Part.Canards)
            {
                for(int y=4;y<=18;y+=14)
                {
                    Quad(P(1,y),P(23,y+8),P(22,y+13),P(4,y+9),edge);
                    Quad(P(123,y),P(101,y+8),P(102,y+13),P(120,y+9),edge);
                }
            }
            return;
        }
        if(part==Part.EmptyMirror)
        {
            Line(62,5,62,15,4);
            Quad(P(25,13),P(99,13),P(94,33),P(30,33),color);
            Quad(P(30,17),P(94,17),P(91,29),P(33,29),dark);
            return;
        }
        if(part==Part.Dice)
        {
            Line(62,1,49,22,2.5f);
            Line(62,1,76,15,2.5f);
            Quad(P(33,24),P(54,18),P(60,39),P(39,45),color);
            Quad(P(68,10),P(90,16),P(84,38),P(62,32),edge);
            Ring(41,28,2.5f,2.5f,dark);
            Ring(52,35,2.5f,2.5f,dark);
            Ring(72,17,2.4f,2.4f,dark);
            Ring(76,24,2.4f,2.4f,dark);
            Ring(80,31,2.4f,2.4f,dark);
            return;
        }
        Line(62,1,62,10,2);
        for(int i=0;i<3;i++)
        {
            float radius=10+5*i,y=6+9*i;
            Quad(P(62,y),P(62+radius,y+15),P(62-radius,y+15),P(62-radius,y+15),color);
        }
        Line(62,38,62,45,7);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        mesh=vh;
        mesh.Clear();
        Rect r=rectTransform.rect;
        if(r.width<=0 || r.height<=0)return;
        bool sample=part==Part.Gloss || part==Part.Metal || part==Part.Matte;
        bool bodyPart=part>=Part.FactoryTail && part<=Part.Tree;
        Vector2 size=bodyPart?new Vector2(124,48):sample?new Vector2(124,72):new Vector2(28,28);
        scale=Mathf.Min(r.width/size.x,r.height/size.y);
        origin=r.center+new Vector2(-size.x,size.y)*(.5f*scale);
        if(sample){Sample();return;}
        if(bodyPart)
        {
            if(part<=Part.GT)SpoilerProfile();
            else KitProfile();
            return;
        }
        switch(part)
        {
            case Part.Chip: Chip();break;
            case Part.Stock: case Part.Pulse: case Part.Fork: case Part.Vector: case Part.Aero:
                Rim();break;
            case Part.Focus:
                Ring(11.6f,11.6f,10.4f,2.2f,color);
                Line(18.5f,18.5f,25.1f,25.1f,3.4f);
                for(int i=0;i<5;i++)
                {
                    var d=Axis(i*Mathf.PI*.4f)*6.9f;
                    Line(11.6f,11.6f,11.6f+d.x,11.6f-d.y,1.95f);
                }
                break;
            case Part.Camera:
                Line(3,8,8,8);Line(8,8,10,5);Line(10,5,18,5);Line(18,5,20,8);
                Line(20,8,25,8);Line(25,8,25,23);Line(25,23,3,23);Line(3,23,3,8);
                Ring(14,15,5.9f,2.1f,color);break;
            case Part.Reset:
                Ring(14,14,10,2.3f,color,-151,297);
                Line(5,5,5,11);Line(5,11,11,11);break;
            case Part.Paint:
                Line(2,14,12,4);Line(12,4,22,14);Line(12,2,12,12);
                Quad(P(1,14),P(23,14),P(12,25),P(12,25),color);
                Quad(P(24,16),P(27,22),P(21,22),P(21,22),color);
                Ring(24,22,3,3,color);break;
            case Part.Wheel:
                Ring(14,14,13,2,color);Ring(14,14,9.3f,1.3f,color);Ring(14,14,2.6f,2.6f,color);
                for(int i=0;i<5;i++)
                {
                    float a=i*Mathf.PI*.4f;
                    Line(14,14,14+Mathf.Sin(a)*8.55f,14-Mathf.Cos(a)*8.55f,2.35f);
                }
                break;
            case Part.Tire:
                Ring(14,14,13,2,color);
                Ring(14,14,7,2,color);
                for(int i=0;i<12;i++)
                {
                    float angle=i*Mathf.PI/6;
                    var a=Axis(angle)*11.3f;
                    var b=Axis(angle+.28f)*7;
                    Line(14+a.x,14-a.y,14+b.x,14-b.y,1.5f);
                }
                break;
            case Part.Square:
                Quad(P(3,3),P(25,3),P(25,25),P(3,25),color);
                break;
            case Part.Triangle:
                Quad(P(14,2),P(27,25),P(1,25),P(1,25),color);
                break;
            case Part.Circle:
                Ring(14,14,12,12,color);
                break;
            case Part.Star:
                Vector2 Tip(float angle,float radius)=>P(14,15)+Axis(angle)*radius*scale;
                for(int i=0;i<5;i++)
                {
                    float angle=i*Mathf.PI*.4f;
                    Quad(Tip(angle,14),Tip(angle+Mathf.PI*.2f,6),P(14,15),Tip(angle-Mathf.PI*.2f,6),color);
                }
                break;
            case Part.Bolt:
                var topLeft=P(11.2f,0);
                var upperNotch=P(15.4f,10.64f);
                var lowerNotch=P(10.92f,15.68f);
                var lowerLeft=P(3.64f,15.68f);
                var tip=P(6.16f,28);
                Quad(topLeft,P(23.24f,0),upperNotch,lowerLeft,color);
                Quad(lowerLeft,upperNotch,lowerNotch,lowerNotch,color);
                Quad(upperNotch,P(23.8f,10.64f),tip,lowerNotch,color);
                break;
            case Part.Stripe:
                Quad(P(17.92f,0),P(26.04f,0),P(10.08f,28),P(1.96f,28),color);
                break;
            case Part.Width:
                Line(2,14,26,14);Line(2,14,9,7);Line(2,14,9,21);
                Line(26,14,19,7);Line(26,14,19,21);
                break;
            case Part.Height:
                Line(14,2,14,26);Line(14,2,7,9);Line(14,2,21,9);
                Line(14,26,7,19);Line(14,26,21,19);
                break;
            case Part.Scale:
                Line(4,24,24,4);Line(4,14,4,24);Line(4,24,14,24);
                Line(24,14,24,4);Line(24,4,14,4);
                break;
            case Part.Rotate:
                Ring(14,14,11,2.4f,color,-45,284);
                Line(23,6,23,14);Line(15,13,23,14);
                break;
            case Part.Vinyl:
                Line(4,4,24,4);Line(24,4,24,15);Line(24,15,14,25);Line(14,25,4,25);Line(4,25,4,4);
                Line(14,25,14,15);Line(14,15,24,15);Line(7,13,13,7,1.6f);Line(11,13,17,7,1.6f);break;
            case Part.Spoiler:
                // Front view with flared arches and a splitter for the body-kit tab.
                Line(5,12,8,5);Line(8,5,20,5);Line(20,5,23,12);
                Line(2,11,26,11,2.4f);
                Line(3,12,2,22,2.4f);Line(25,12,26,22,2.4f);
                Line(3,15,8,16,2.1f);Line(25,15,20,16,2.1f);
                Line(7,22,10,17);Line(10,17,18,17);Line(18,17,21,22);
                Line(1,23,27,23,2.5f);
                break;
            case Part.Livery:
                Line(4,3,4,26);
                for(int row=0;row<3;row++)
                for(int column=0;column<4;column++)
                {
                    if((row+column)%2!=0)continue;
                    float x=5+column*5, y=3+row*5;
                    Quad(P(x,y),P(x+5,y),P(x+5,y+5),P(x,y+5),color);
                }
                Line(4,3,25,3,1.4f);Line(25,3,25,18,1.4f);Line(25,18,4,18,1.4f);break;
        }
    }
}
