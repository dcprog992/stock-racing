using UnityEngine;
using UnityEngine.UI;

public sealed class TrackMinimap : MonoBehaviour
{
    float size;
    RectTransform panel,roadRect;
    CanvasGroup group;
    MinimapRoadGraphic road;
    MinimapMarkerGraphic markers;
    Image mask;
    CarController player;
    CarController[] cars=System.Array.Empty<CarController>();
    Vector2 center;
    float refresh;
    bool wasRound;
    int zoom=-1;
    static Sprite circle;
    const float Rim=3f;

    public void Initialize(RectTransform parent,CarController car)
    {
        var holder = HudLayout.Slot(parent,"route",new Vector2(.5f,0),new Vector2(-304,8),Vector2.one*144);
        InitializePanel(holder,car);
    }

    public void InitializePanel(RectTransform holder,CarController car)
    {
        panel=holder;
        size=holder.sizeDelta.x;
        player=car;
        center=new Vector2(car.transform.position.x,car.transform.position.z);
        group=panel.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts=false;
        group.interactable=false;

        bool rivet=car.gameObject.scene.name==GameFlow.RivetScene;
        Build(panel,rivet,out mask,out road,out markers);
        roadRect=road.rectTransform;
        var race=GetComponent<SpeedwayRace>();
        if(race && race.gates!=null && race.gates.Length!=0)
        {
            var gate=race.gates[0];
            road.StartPoint=new Vector2(gate.position.x,gate.position.z);
            road.Direction=new Vector2(gate.forward.x,gate.forward.z).normalized;
        }
        ApplyShape();ApplyZoom();
    }

    // The layout editor can use the same artwork without a car or a race scene.
    public static void Preview(RectTransform parent)
    {
        var preview=Rect(parent,"Map sample");
        preview.sizeDelta=parent.sizeDelta;
        Build(preview,GameFlow.RivetSelected,out var viewport,out var route,out var dots);
        bool round=PresentationSettings.RoundMap;
        viewport.sprite=round?Circle:null;
        int zoom=PresentationSettings.MapZoom;
        SetMapScale(route,parent.sizeDelta.x,zoom,round);
        Vector2 start=route.FinishCenter-route.Direction*34;
        Vector2 offset=zoom==0?Vector2.zero:(start-route.WorldCenter)*route.PixelsPerMetre;
        route.rectTransform.anchoredPosition=(route.WorldCenter-start)*route.PixelsPerMetre+offset;
        dots.Sample(route.Direction,round,offset);
    }

    static void Build(RectTransform target,bool rivet,out Image clip,
                      out MinimapRoadGraphic route,out MinimapMarkerGraphic dots)
    {
        var viewport=Rect(target,"Map viewport");
        Stretch(viewport,Rim);
        clip=viewport.gameObject.AddComponent<Image>();
        clip.color=new Color32(25,29,37,255);
        clip.raycastTarget=false;
        viewport.gameObject.AddComponent<Mask>().showMaskGraphic=false;

        var surface=Rect(viewport,"Asphalt ribbon");
        surface.anchorMin=surface.anchorMax=surface.pivot=Vector2.one*.5f;
        route=surface.gameObject.AddComponent<MinimapRoadGraphic>();
        route.Data=Resources.Load<MinimapTrackData>(rivet?"RivetMinimap":"MinimapTrack");
        // Projected first gates for the menu, where there is no SpeedwayRace.
        route.StartPoint=rivet?new Vector2(0,-68):new Vector2(505.50906f,0);
        route.Direction=rivet?Vector2.right:Vector2.down;
        var racers=Rect(viewport,"Racers");
        Stretch(racers,0);
        dots=racers.gameObject.AddComponent<MinimapMarkerGraphic>();
    }

    static RectTransform Rect(Transform parent,string name)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false);
        return r;
    }
    static void Stretch(RectTransform r,float inset)
    {
        r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
        r.offsetMin=Vector2.one*inset;r.offsetMax=-Vector2.one*inset;
    }
    static Sprite Circle
    {
        get
        {
            if(circle)return circle;
            var t=new Texture2D(256,256,TextureFormat.RGBA32,false){name="Minimap circle mask",wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<256;y++)for(int x=0;x<256;x++)
            {
                float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(128,128));
                t.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(128-d)));
            }
            t.Apply(false,true);
            circle=Sprite.Create(t,new Rect(0,0,256,256),Vector2.one*.5f);
            return circle;
        }
    }
    void ApplyShape(){wasRound=PresentationSettings.RoundMap;mask.sprite=wasRound?Circle:null;}
    static void SetMapScale(MinimapRoadGraphic route,float diameter,int zoom,bool round)
    {
        route.Refresh();
        var span=route.WorldSize;
        float bounds=round?span.magnitude:Mathf.Max(span.x,span.y);
        float fit=(diameter-26f)/Mathf.Max(bounds,1f);
        route.PixelsPerMetre=zoom==0?(diameter*.5f-Rim)/PresentationSettings.MapRange:fit*(zoom==2?.82f:1f);
        route.rectTransform.sizeDelta=span*route.PixelsPerMetre+Vector2.one*24;
        route.SetVerticesDirty();
    }
    void ApplyZoom()
    {
        zoom=PresentationSettings.MapZoom;
        SetMapScale(road,size,zoom,wasRound);
    }
    void Update()
    {
        if(!player || !panel)return;
        group.alpha=PresentationSettings.Minimap?1:0;
        if(wasRound!=PresentationSettings.RoundMap){ApplyShape();ApplyZoom();}
        if(zoom!=PresentationSettings.MapZoom)ApplyZoom();
        if(group.alpha==0)return;
        if(Time.unscaledTime>=refresh)
        {
            cars=FindObjectsByType<CarController>();
            System.Array.Sort(cars,(a,b)=>string.CompareOrdinal(a.name,b.name));
            refresh=Time.unscaledTime+.5f;
        }
        var pos=player.transform.position;
        center=zoom==0
            ? Vector2.Lerp(center,new Vector2(pos.x,pos.z),1-Mathf.Exp(-12*Time.unscaledDeltaTime))
            : road.WorldCenter;
        roadRect.anchoredPosition=(road.WorldCenter-center)*road.PixelsPerMetre;
        markers.UpdateRacers(cars,player,center,road.PixelsPerMetre,wasRound);
    }
    void OnDestroy(){if(panel){if(Application.isPlaying)Destroy(panel.gameObject);else DestroyImmediate(panel.gameObject);}}
}

[RequireComponent(typeof(CanvasRenderer))]
public sealed class MinimapRoadGraphic : MaskableGraphic
{
    public MinimapTrackData Data;
    public float PixelsPerMetre=1;
    public Vector2 StartPoint,Direction;
    public Vector2 WorldCenter {get;private set;}
    public Vector2 WorldSize {get;private set;}
    public Vector2 FinishCenter {get;private set;}
    float finishWidth;
    protected override void Awake(){base.Awake();raycastTarget=false;}
    public void Refresh()
    {
        if(Data && Data.vertices.Length>0)
        {
            var min=Data.vertices[0];var max=min;
            foreach(var p in Data.vertices){min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            WorldCenter=(min+max)*.5f;WorldSize=max-min;
            FindFinish();
        }
        SetVerticesDirty();
    }

    // Gate centres can be offset from the lane. Intersect the actual road edges.
    void FindFinish()
    {
        Vector2 across=new Vector2(Direction.y,-Direction.x);
        float first=float.PositiveInfinity,second=float.PositiveInfinity;
        for(int i=0;i<Data.borderEdges.Length;i+=2)
        {
            Vector2 a=Data.vertices[Data.borderEdges[i]]-StartPoint;
            Vector2 b=Data.vertices[Data.borderEdges[i+1]]-StartPoint;
            float ax=Vector2.Dot(a,Direction),bx=Vector2.Dot(b,Direction);
            if((ax>0)==(bx>0))continue;
            float x=Vector2.Dot(a+(b-a)*(ax/(ax-bx)),across);
            if(Mathf.Abs(x-first)<.05f)continue;
            if(Mathf.Abs(x)<Mathf.Abs(first)){second=first;first=x;}
            else if(Mathf.Abs(x)<Mathf.Abs(second))second=x;
        }
        finishWidth=float.IsInfinity(second)?0:Mathf.Abs(second-first);
        FinishCenter=finishWidth>0?StartPoint+across*((first+second)*.5f):StartPoint;
    }

    static void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color32 tint)
    {
        int n=vh.currentVertCount;
        vh.AddVert(a,tint,Vector2.zero);vh.AddVert(b,tint,Vector2.zero);
        vh.AddVert(c,tint,Vector2.zero);vh.AddVert(d,tint,Vector2.zero);
        vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
    }

    Vector2 Point(int index)=>(Data.vertices[index]-WorldCenter)*PixelsPerMetre;
    // The VELA mesh also contains infield triangles. For the overview sample
    // the outer road boundary of each oval and draw one continuous centre line.
    const int Samples = 160;
    Vector2[] outline;
    void BuildOutline()
    {
        outline = new Vector2[Samples];
        for (int i = 0; i < Samples; ++i)
        {
            float angle = 2f * Mathf.PI * i / Samples;
            Vector2 ray = new(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 normal = new(-ray.y, ray.x);
            float distance = 0;
            for (int j = 0; j < Data.borderEdges.Length; j += 2)
            {
                Vector2 a = Data.vertices[Data.borderEdges[j]] - WorldCenter;
                Vector2 b = Data.vertices[Data.borderEdges[j + 1]] - WorldCenter;
                float u = Vector2.Dot(a, normal), v = Vector2.Dot(b, normal);
                if ((u > 0) == (v > 0)) continue;
                float hit = Vector2.Dot(a + (b-a) * (u / (u-v)), ray);
                if (hit > distance) distance = hit;
            }
            outline[i] = ray * Mathf.Max(0, distance - (WorldSize.x > 500 ? 13.5f : 9f));
        }
    }

    void Ribbon(VertexHelper vh, float radius, Color32 color)
    {
        int begin = vh.currentVertCount;
        for (int i=0; i<Samples; ++i)
        {
            Vector2 heading = (outline[(i+1)%Samples] - outline[(i+Samples-1)%Samples]).normalized;
            Vector2 edge = new Vector2(-heading.y, heading.x) * radius;
            Vector2 p = outline[i] * PixelsPerMetre;
            vh.AddVert(p-edge,color,Vector2.zero);
            vh.AddVert(p+edge,color,Vector2.zero);
        }
        for (int i=0; i<Samples; ++i)
        {
            int a=begin+2*i, b=begin+2*((i+1)%Samples);
            vh.AddTriangle(a,b,a+1);
            vh.AddTriangle(a+1,b,b+1);
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (!Data || Data.vertices.Length == 0) return;
        float half = 1.8f;
        if (PixelsPerMetre < .5f)
        {
            if (outline == null) BuildOutline();
            Ribbon(vh,4.7f,new Color32(9,12,16,207));
            Ribbon(vh,2.95f,new Color32(151,155,164,255));
        }
        else
        {
            // At close zoom retain the true width of the asphalt and its two edges.
            foreach (var p in Data.vertices)
                vh.AddVert((p-WorldCenter)*PixelsPerMetre,new Color32(39,44,55,208),Vector2.zero);
            for (int i=0;i<Data.triangles.Length;i+=3)
                vh.AddTriangle(Data.triangles[i],Data.triangles[i+1],Data.triangles[i+2]);
            for (int i=0;i<Data.borderEdges.Length;i+=2)
            {
                Vector2 a=Point(Data.borderEdges[i]),b=Point(Data.borderEdges[i+1]);
                Vector2 f=(b-a).normalized;
                Vector2 side=new Vector2(-f.y,f.x)*half;
                Quad(vh,a-side,b-side,b+side,a+side,new Color32(207,212,222,255));
            }
        }

        if(finishWidth<=0)return;
        float width=finishWidth*PixelsPerMetre+2*half;
        int rows=Mathf.Clamp(Mathf.RoundToInt(width/3.5f),4,10);
        float cell=width/rows;
        Vector2 x=Direction*cell,y=new Vector2(Direction.y,-Direction.x)*cell;
        Vector2 corner=(FinishCenter-WorldCenter)*PixelsPerMetre-x*1.5f-y*(rows*.5f);
        for(int i=0;i<3;i++)for(int j=0;j<rows;j++)
        {
            var p=corner+x*i+y*j;
            Quad(vh,p,p+x,p+x+y,p+y,((i+j)&1)==0?new Color32(246,248,255,255):new Color32(9,12,17,255));
        }
    }
}

[RequireComponent(typeof(CanvasRenderer))]
public sealed class MinimapMarkerGraphic : MaskableGraphic
{
    static readonly Color32[] Palette={
        new(255,87,83,255),new(255,206,49,255),new(30,223,248,255),new(182,108,255,255),
        new(61,239,166,255),new(255,124,201,255),new(255,148,52,255),new(116,166,255,255),
        new(202,239,61,255),new(255,148,126,255)
    };
    readonly Vector2[] positions=new Vector2[GameFlow.MaxRivals+1];
    readonly Vector2[] headings=new Vector2[GameFlow.MaxRivals+1];
    int count;
    bool round;
    protected override void Awake(){base.Awake();raycastTarget=false;}
    public void UpdateRacers(CarController[] racers,CarController player,Vector2 center,float ppm,bool circular)
    {
        count=0;round=circular;
        Add(player,center,ppm);
        foreach(var car in racers)
            if(car && car!=player && car.IsExternallyDriven && count<positions.Length)Add(car,center,ppm);
        SetVerticesDirty();
    }
    void Add(CarController car,Vector2 center,float ppm)
    {
        Vector3 p=car.transform.position,f=car.transform.forward;
        positions[count]=(new Vector2(p.x,p.z)-center)*ppm;
        headings[count]=new Vector2(f.x,f.z).normalized;
        count++;
    }
    public void Sample(Vector2 f,bool circular,Vector2 offset=default)
    {
        count=4;round=circular;
        for(int i=0;i<count;i++)
        {
            positions[i]=offset+f*(i*9);
            headings[i]=f;
        }
        SetVerticesDirty();
    }
    public static Vector2 ClampMarker(Vector2 p,float radius,bool circular)=>circular?Vector2.ClampMagnitude(p,radius):new Vector2(Mathf.Clamp(p.x,-radius,radius),Mathf.Clamp(p.y,-radius,radius));

    // Add an arrow contour. Reuse its indices to form a high-contrast hollow player arrow.
    static void Arrow(VertexHelper vh,Vector2 p,Vector2 f,float size,Color32 tint,bool fill)
    {
        Vector2 r=new Vector2(f.y,-f.x)*size;
        f*=size;
        int n=vh.currentVertCount;
        vh.AddVert(p+f,tint,Vector2.zero);
        vh.AddVert(p-f*.76f+r*.86f,tint,Vector2.zero);
        vh.AddVert(p-f*.42f,tint,Vector2.zero);
        vh.AddVert(p-f*.76f-r*.86f,tint,Vector2.zero);
        if(fill){vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();if(count==0)return;
        float radius=Mathf.Max(1,Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)*.5f);
        Vector2 p=ClampMarker(positions[0],radius-15,round),f=headings[0];
        float playerScale=1;
        // In a packed grid shrink each pointer to its local spacing. Keep the
        // centre anchored on the car, including at the most distant zoom.
        for(int i=count-1;i>0;i--)
        {
            Vector2 point=ClampMarker(positions[i],radius-7,round);
            float nearest=100;
            for(int j=0;j<count;j++)
                if(i!=j)nearest=Mathf.Min(nearest,(positions[j]-positions[i]).sqrMagnitude);
            float size=Mathf.Clamp(Mathf.Sqrt(nearest)*.50f,2.85f,5.2f);
            float distance=(point-p).magnitude;
            if(distance<18)playerScale=Mathf.Min(playerScale,Mathf.Clamp((distance-size)/12f,.62f,1f));
            Arrow(vh,point,headings[i],size,Palette[(i-1)%Palette.Length],true);
        }
        Arrow(vh,p,f,10.5f*playerScale,new Color32(2,5,9,230),true);
        Arrow(vh,p,f,8f*playerScale,Color.white,true);
    }
}

