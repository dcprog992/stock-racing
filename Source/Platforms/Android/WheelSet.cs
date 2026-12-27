using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Stored independently from body finish so either tab can restore factory settings.
public readonly struct RimChoice
{
    const int Custom=1<<24;
    readonly int value;
    public const int MaxSpacer=200;
    public readonly int Spacer;
    RimChoice(int value,int spacer)
    {
        this.value=value;
        Spacer=Mathf.Clamp(spacer,0,MaxSpacer);
    }
    public int Design=>value>>25;
    public bool Painted=>(value&Custom)!=0;
    public RimChoice WithDesign(int style)=>new RimChoice((value&0x1ffffff)|(Mathf.Clamp(style,0,WheelSet.LastDesign)<<25),Spacer);
    public RimChoice WithColor(Color32 c)=>new RimChoice((Design<<25)|Custom|(c.r<<16)|(c.g<<8)|c.b,Spacer);
    public RimChoice WithSpacer(int mm)=>new RimChoice(value,mm);
    public Color32 DisplayColor(int id)
    {
        if(Painted)return new Color32((byte)(value>>16),(byte)(value>>8),(byte)value,255);
        if(Design>=5)return new Color32(231,235,240,255);
        if(Design!=0)return new Color32(203,210,220,255);
        if(id==DriverGarage.Senra)return new Color32(151,115,74,255);
        return new Color32(137,146,156,255);
    }
    static string Key(int id)=>"StockRacing.Rims."+id;
    static string SpacerKey(int id)=>"StockRacing.Spacer."+id;
    public static RimChoice Read(int id)
    {
        int n=PlayerPrefs.GetInt(Key(id),0);
        return new RimChoice(n>=0 && (n>>25)<=WheelSet.LastDesign?n:0,PlayerPrefs.GetInt(SpacerKey(id),0));
    }
    public void Store(int id)
    {
        if(value==0)PlayerPrefs.DeleteKey(Key(id));
        else PlayerPrefs.SetInt(Key(id),value);
        if(Spacer==0)PlayerPrefs.DeleteKey(SpacerKey(id));
        else PlayerPrefs.SetInt(SpacerKey(id),Spacer);
    }
}

// Replace only the visual underneath each original wheel pivot. LODGroups, colliders,
// calipers, axle animation and the detached-wheel reference stay on the original rig.
public sealed class WheelSet:MonoBehaviour
{
    static readonly string[] styles={"","Pulse5","Fork6","Vector10","Aero8","Rally16","Split5","Mesh7","Tour12"};
    public static int LastDesign=>styles.Length-1;
    sealed class Part
    {
        public MeshFilter filter;
        public MeshRenderer renderer;
        public Material[] materials;
        public Mesh mesh;
        public ReflectionProbeUsage probes;
        public Vector3 position,scale,customPosition,customScale,outwardPerMm;
        public int level;
        public Material printedRubber;
    }
    readonly List<Part> parts=new List<Part>(16);
    readonly Mesh[] levels=new Mesh[3];
    int id,shown=-1,shownTire=-1,shownSpacer;
    Material alloy,stock;
    bool bonus;
    public Vector3 FrontFace{get;private set;}
    public float ViewDistance{get;private set;}
    internal void InspectWheels(GarageRepairs state)
    {
        foreach(var part in parts)
        {
            if(!part.renderer)continue;
            var center=transform.InverseTransformPoint(part.renderer.bounds.center);
            int i=(center.z>=0?0:2)+(center.x<0?0:1);
            part.renderer.forceRenderingOff=state!=null && (state.Critical & (1<<(2+i)))!=0;
        }
    }

    public static WheelSet Bind(GameObject root,int id)
    {
        if(root.TryGetComponent<WheelSet>(out var existing))return existing;
        var set=root.AddComponent<WheelSet>();
        set.id=id;
        set.bonus=id==DriverGarage.Priora;
        set.Capture();
        return set;
    }
    void Capture()
    {
        float nearest=float.NegativeInfinity;
        // The studio normalizes vehicle length. Its Priora model also has 1.89 units per metre.
        // In the race Bind runs on the car root, whose local units are metres.
        float mm=bonus && !GetComponent<CarController>() ? .00189f : .001f;
        Vector3 step=transform.TransformVector(Vector3.right*mm);
        foreach(var f in GetComponentsInChildren<MeshFilter>(true))
        {
            string key=f.name;
            if(bonus ? !key.StartsWith("wheel_03a_") : !key.StartsWith("Wheel_") || !key.Contains("_L"))continue;
            var r=f.GetComponent<MeshRenderer>();
            if(!r || !f.sharedMesh)continue;
            var t=f.transform;
            var b=f.sharedMesh.bounds;
            var center=t.TransformPoint(b.center);
            var point=transform.InverseTransformPoint(center);
            var p=new Part{filter=f,renderer=r,materials=r.sharedMaterials,probes=r.reflectionProbeUsage,
                mesh=f.sharedMesh,position=t.localPosition,scale=t.localScale,
                level=bonus?0:Mathf.Clamp(key[key.Length-1]-'0',0,2)};
            float sign=Vector3.Dot(t.TransformVector(Vector3.right),transform.right)*point.x<0 ? -1:1;
            p.customPosition=bonus?t.parent.InverseTransformPoint(center):p.position;
            p.outwardPerMm=t.parent.InverseTransformVector(point.x<0?-step:step);
            p.customScale=Vector3.Scale(p.scale,bonus ? new Vector3(sign*b.size.x/.316f,b.size.y/.714f,b.size.z/.714f) : new Vector3(sign,1,1));
            parts.Add(p);
            if(p.level!=0 || point.z-point.x<=nearest)continue;
            nearest=point.z-point.x;
            float radius=t.TransformVector(Vector3.up*b.extents.y).magnitude;
            FrontFace=center-transform.right*t.TransformVector(Vector3.right*b.extents.x).magnitude;
            ViewDistance=radius*5.63f;
        }
    }
    public static int ReadTire(int id)=>Mathf.Clamp(PlayerPrefs.GetInt("StockRacing.Tire."+id),0,4);
    public static void StoreTire(int id,int tire)=>PlayerPrefs.SetInt("StockRacing.Tire."+id,tire);

    public static void ApplyPrint(Material material,int tire,int design)
    {
        material.SetTexture("_Print",tire==0 ? null : Resources.Load<Texture2D>("Tires/Print"+tire));
        if(design==0)material.SetFloat("_Printed",tire==0?0:1);
        else
        {
            // The larger outer lips leave less space between the bead and the shoulder.
            float centre=design==6?.310f:design==8?.306f:design==7?.303f:.296f;
            float stretch=design==6?1.52f:design==8?1.33f:design==7?1.2f:1;
            material.SetVector("_Profile",new Vector4(centre,stretch,tire,0));
        }
    }

    public void Show(RimChoice choice,int tire=0)
    {
        if(parts.Count==0)return;
        int style=choice.Design;
        int state=style==0 && choice.Painted?-2:style;
        Material active=null;
        if(style>0)
        {
            if(!alloy)
            {
                alloy=new Material(Resources.Load<Shader>("Rims/Alloy"));
                alloy.SetFloat("_Studio",gameObject.layer==31?1:0);
            }
            active=alloy;
        }
        else if(choice.Painted || tire!=0)
        {
            if(!stock)
            {
                stock=new Material(Resources.Load<Shader>("Rims/StockAlloy"));
                if(bonus)stock.SetFloat("_Solid",1);
                else
                {
                    var src=parts[0].materials[0];
                    stock.SetTexture("_MainTex",src.GetTexture("_MainTex"));
                    stock.SetTexture("_Finish",src.GetTexture("_Finish"));
                    stock.SetColor("_Marks",src.GetColor("_Marks"));
                }
            }
            stock.SetFloat("_Painted",choice.Painted?1:0);
            active=stock;
        }
        if(active)active.SetColor("_RimColor",choice.DisplayColor(id));
        if(shownSpacer!=choice.Spacer || state!=shown)
        {
            // Work from the captured centres so repeated drags never accumulate error.
            foreach(var p in parts)
                p.filter.transform.localPosition=(style>0?p.customPosition:p.position)+p.outwardPerMm*choice.Spacer;
            shownSpacer=choice.Spacer;
        }
        if(state==shown && shownTire==tire)return;
        if(active)ApplyPrint(active,tire,style);
        if(active && bonus && style==0)stock.SetFloat("_Printed",0);
        if(style>0)
        {
            for(int i=0;i<(bonus?1:3);i++)
            {
                levels[i]=Resources.Load<Mesh>("Rims/"+styles[style]+"_L"+i);
                if(!levels[i]){Debug.LogError("Missing rim mesh "+styles[style]+" L"+i);return;}
            }
        }
        foreach(var p in parts)
        {
            var t=p.filter.transform;
            p.filter.sharedMesh=style>0?levels[p.level]:p.mesh;
            t.localScale=style>0?p.customScale:p.scale;
            p.renderer.reflectionProbeUsage=active?ReflectionProbeUsage.Simple:p.probes;
            if(!active)p.renderer.sharedMaterials=p.materials;
            else if(style==0 && bonus)
            {
                var m=(Material[])p.materials.Clone();
                for(int i=0;i<m.Length;i++)
                {
                    if(!m[i])continue;
                    if(m[i].name.StartsWith("priora_wheel5"))
                    {
                        if(choice.Painted)m[i]=stock;
                    }
                    else if(tire!=0 && m[i].name.StartsWith("priora_wheel2"))
                    {
                        if(!p.printedRubber)
                        {
                            var bounds=p.mesh.bounds;
                            var c=bounds.center;
                            p.printedRubber=new Material(stock);
                            p.printedRubber.SetVector("_WheelBounds",new Vector4(c.x,c.y,c.z,.714f/bounds.size.y));
                            p.printedRubber.SetFloat("_Painted",0);
                            p.printedRubber.SetColor("_Marks",Color.black);
                            p.printedRubber.SetTexture("_MainTex",Texture2D.blackTexture);
                        }
                        ApplyPrint(p.printedRubber,tire,0);
                        m[i]=p.printedRubber;
                    }
                }
                p.renderer.sharedMaterials=m;
            }
            else p.renderer.sharedMaterials=new[]{active};
        }
        shown=state;
        shownTire=tire;
    }
    void OnDestroy()
    {
        foreach(var part in parts)
            if(part.printedRubber)
            {
                if(Application.isPlaying)Destroy(part.printedRubber);
                else DestroyImmediate(part.printedRubber);
            }
        foreach(var m in new[]{alloy,stock})if(m)
        {
            if(Application.isPlaying)Destroy(m);
            else DestroyImmediate(m);
        }
    }
}
