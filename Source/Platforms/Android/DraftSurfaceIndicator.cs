using UnityEngine;
using UnityEngine.Rendering;
public sealed class DraftSurfaceIndicator:MonoBehaviour
{
    static readonly RaycastHit[] groundHits=new RaycastHit[32];
    CarController player;CarAerodynamics[] cars;float refresh,brightness;LineRenderer[] arcs=new LineRenderer[3];Material material;
    public static bool Enabled=>PlayerPrefs.GetInt("StockRacing.DraftIndicator",1)!=0;
    public CarAerodynamics Target { get; private set; }

    void Start()
    {
        player=GetComponent<SpeedwayRace>().car;material=new Material(SmokeVisuals.Material(false));material.mainTexture=Texture2D.whiteTexture;
        for(int i=0;i<arcs.Length;i++)
        {
            var go=new GameObject("Draft chevron");go.transform.SetParent(transform,false);var line=go.AddComponent<LineRenderer>();arcs[i]=line;
            line.sharedMaterial=material;line.useWorldSpace=true;line.positionCount=3;line.widthCurve = new AnimationCurve(new Keyframe(0,.06f),new Keyframe(.5f,1),new Keyframe(1,.06f));
            line.numCornerVertices=3;line.numCapVertices=2;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;line.enabled=false;
        }
    }
    void LateUpdate()
    {
        if(!player)return;var race=GetComponent<SpeedwayRace>();
        if(Time.time>refresh){cars=FindObjectsByType<CarAerodynamics>();refresh=Time.time+.5f;}
        CarAerodynamics lead=player.Aerodynamics?player.Aerodynamics.Leader:null;float best=10000;
        if(race.FeedbackVisible && cars!=null && !lead)foreach(var other in cars)
        {
            if(other.gameObject==player.gameObject)continue;var body=other.GetComponent<Rigidbody>();if(body.linearVelocity.magnitude<other.Settings.minimumSpeed)continue;
            var local=other.transform.InverseTransformPoint(player.transform.position);float range=Mathf.Clamp(body.linearVelocity.magnitude*other.Settings.wakeSeconds,8,other.Settings.maximumLength)*1.25f;
            if(local.z<-3 && local.z>-range && Mathf.Abs(local.x)<5 && Vector3.Dot(player.transform.forward,other.transform.forward)>.9f && -local.z<best){best=-local.z;lead=other;}
        }
        bool show=race.FeedbackVisible && lead;
        if(show)
        {
            Vector3 from=player.GetComponent<Rigidbody>().worldCenterOfMass,delta=lead.GetComponent<Rigidbody>().worldCenterOfMass-from;
            int count=Physics.RaycastNonAlloc(from,delta.normalized,groundHits,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if(count==groundHits.Length)show=false;
            for(int i=0;i<count;i++)if(groundHits[i].rigidbody!=player.GetComponent<Rigidbody>() && groundHits[i].rigidbody!=lead.GetComponent<Rigidbody>())show=false;
        }
        Target = show ? lead : null;
        show &= Enabled;
        float draft = show && player.Aerodynamics.Leader == lead ? player.Aerodynamics.EffectiveDraft : 0f;
        brightness = Mathf.MoveTowards(brightness,draft,Time.deltaTime*3);
        Vector3 right = show ? CarAerodynamics.WakeRight(player.transform,lead.transform) : Vector3.zero;
        Vector3 behind = show ? Vector3.Cross(lead.transform.up,right).normalized : Vector3.zero;
        float distance = show ? Vector3.Distance(lead.transform.position,player.transform.position) : 0;
        for(int i=0;i<arcs.Length;i++)
        {
            var line=arcs[i];line.enabled=show;if(!show)continue;
            float phase = Mathf.Repeat(Time.time * 1.8f + i*.27f,1);
            float offset = 3.3f + i * Mathf.Clamp((distance - 5f)*.3f,1.35f,4f);
            if (offset > distance - 1.7f) { line.enabled = false; continue; }
            Vector3 centre = lead.transform.position + behind * offset;
            float width = .54f + .13f*i;
            Vector3 a = centre - right*width + behind*.48f;
            Vector3 b = centre;
            Vector3 c = centre + right*width + behind*.48f;
            bool valid=Ground(ref a)&&Ground(ref b)&&Ground(ref c);line.enabled=valid;if(!valid)continue;
            line.SetPosition(0,a);line.SetPosition(1,b);line.SetPosition(2,c);
            var color = Color.Lerp(Color.white,new Color(.3f,.82f,1),Mathf.Clamp01(brightness*2));
            float pulse = Mathf.Sin(phase*Mathf.PI);
            color.a = PackRacingConfig.Shared.indicatorAlpha*(.32f+brightness*1.6f)*(.45f+.55f*pulse);
            line.widthMultiplier = .085f + .065f*brightness;
            line.startColor = line.endColor = color;
        }
    }
    static bool Ground(ref Vector3 p)
    {
        int count=Physics.RaycastNonAlloc(p+Vector3.up*5,Vector3.down,groundHits,12,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);float best=float.PositiveInfinity;int index=-1;for(int i=0;i<count;i++)if(!groundHits[i].rigidbody && !PackTrackSurface.IsBarrier(groundHits[i].collider) && groundHits[i].normal.y>.45f && groundHits[i].distance<best){best=groundHits[i].distance;index=i;}if(index<0)return false;var hit=groundHits[index];p=hit.point+hit.normal*PackRacingConfig.Shared.groundOffset;return true;
    }
    void OnDestroy(){if(material)Destroy(material);}
}
