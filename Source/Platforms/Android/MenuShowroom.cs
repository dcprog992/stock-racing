using UnityEngine;

// Lightweight live car view. No race scene, AI or input is started behind the menu.
public sealed class MenuShowroom : MonoBehaviour
{
    GameObject stage;Camera view;public Camera RenderCamera=>view;Material asphalt,rail,wall,trim;public bool Visible {get;set;}=true;
    GameObject model;public string SelectedModel {get;private set;}
    Light keyLight;
    public static readonly string[] ModelPaths={SR01Rig.PlayerPath,SR01Rig.KesslerPath,SR01Rig.RivantPath,SR01Rig.SenraPath,"MenuCars/Priora"};
    void Start()
    {
        stage=new GameObject("Menu car stage");stage.transform.position=new Vector3(0,-1000,0);
        view=new GameObject("Menu camera").AddComponent<Camera>();view.transform.SetParent(stage.transform,false);view.depth=100;view.cullingMask=(1<<31)|(1<<29);view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.027f,.032f,.046f);view.fieldOfView=32;
        view.nearClipPlane=.1f;view.farClipPlane=80;
        var light=new GameObject("Menu key light").AddComponent<Light>();light.transform.SetParent(stage.transform,false);light.type=LightType.Directional;light.transform.localRotation=Quaternion.Euler(38,-35,0);light.color=new Color(1f,.91f,.8f);light.intensity=.93f;light.cullingMask=1<<31;light.shadows=LightShadows.None;
        keyLight=light;
        asphalt=new Material(Resources.Load<Shader>("StudioFloor"));
        asphalt.mainTexture=Resources.Load<Texture2D>("Visuals/AsphaltGrain");
        BuildHangar();
        var rim=new GameObject("Studio rim").AddComponent<Light>();
        rim.transform.SetParent(stage.transform,false);
        rim.type=LightType.Directional;
        rim.transform.localRotation=Quaternion.Euler(26,145,0);
        rim.cullingMask=1<<31;
        rim.color=new Color(.76f,.86f,1);
        rim.intensity=.72f;
        // A single feathered contact shadow grounds the stationary display car even on Low.
        var contact = GameObject.CreatePrimitive(PrimitiveType.Quad);
        contact.name = "Car contact shadow";
        contact.transform.SetParent(stage.transform,false);
        contact.transform.localPosition = new Vector3(0,.014f,0);
        contact.transform.localRotation = Quaternion.Euler(90f,0,0);
        contact.transform.localScale = new Vector3(3.2f,6.1f,1);
        var shadow = contact.GetComponent<MeshRenderer>();
        shadow.sharedMaterial = SmokeVisuals.Material(false);
        var tint = new MaterialPropertyBlock();
        tint.SetColor("_TintColor", new Color(.015f,.021f,.029f,.87f));
        shadow.SetPropertyBlock(tint);
        shadow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        shadow.receiveShadows = false;
        foreach(var item in stage.GetComponentsInChildren<Transform>(true))item.gameObject.layer=31;
        foreach(var collider in stage.GetComponentsInChildren<Collider>())if(Application.isPlaying)Destroy(collider);else DestroyImmediate(collider);

        floor.layer=29;
        MobileVisualRuntime.ConfigureShowroom(stage,view);
        RenderSettings.ambientSkyColor=new Color(.37f,.395f,.45f);
        RenderSettings.ambientEquatorColor=new Color(.19f,.20f,.22f);
        RenderSettings.ambientGroundColor=new Color(.067f,.065f,.078f);
        ShowCar();
    }
    readonly GameObject[] cache = new GameObject[ModelPaths.Length];
    public bool Loading { get; private set; }
    public bool Garage { get; set; }
    Coroutine loader;
    const float HeroAngle=44, BoothAngle=-40;
    float orbit=HeroAngle, elevation=7, targetYaw=HeroAngle,targetPitch=7,velocity;
    bool dragging,dirty=true;
    Camera reflection;
    RenderTexture mirror;
    GameObject floor;
    TMPro.TextMeshPro lettering,reverseSign;
    internal void ShowModelName(bool visible)
    {
        if(lettering)lettering.enabled=visible;
        if(reverseSign)reverseSign.enabled=visible;
        dirty=true;
    }
    float lastAspect,lastRender;
    public void Grab(){dragging=true;velocity=0;targetYaw=orbit;targetPitch=elevation;if(Vinyl)targetZoom=zoom;}
    public void Release(){dragging=false;}
    public void OrbitBy(Vector2 delta)
    {
        float change=-delta.x*170;
        targetYaw+=change;
        targetPitch=Mathf.Clamp(targetPitch-delta.y*(Vinyl?92:48),1.8f,Vinyl?83:25);
        velocity=Mathf.Clamp(change/Mathf.Max(.008f,Time.unscaledDeltaTime),-135,135);
        lastDrag=Time.unscaledTime;
    }
    float lastDrag;
    float zoom=1, targetZoom=1;
    bool focusWheel;
    float wheelWeight;
    public void FocusWheel(bool enabled)
    {
        if(!enabled){ResetView();return;}
        focusWheel=true;
        orbit=Mathf.DeltaAngle(0,orbit);
        targetYaw=-14;
        targetPitch=5;
        velocity=0;
        targetZoom=1;
        dirty=true;
    }
    public void ZoomBy(float factor)
    {
        if(Garage)targetZoom=Mathf.Clamp(targetZoom*factor,.8f,Vinyl?3.2f:1.65f);
    }
    public void ResetView()
    {
        pan=Vector2.zero;
        view.orthographic=false;
        focusWheel=false;
        float heading=kitPart switch{0=>48,1=>-24,2=>-60,_=>Garage?BoothAngle:HeroAngle};
        targetYaw=orbit+Mathf.DeltaAngle(orbit,heading);
        targetPitch=kitPart switch{0=>12,1=>6,2=>7,_=>Garage?7.5f:7};
        if(kitPart==6){orbit=targetYaw=0;elevation=targetPitch=6;}
        targetZoom=1;
        velocity=0;
        dirty=true;
    }
    public void Focus(bool garage)
    {
        if(Garage==garage)return;
        Garage=garage;
        if(!garage){VinylMode(false);kitPart=-1;RepairView=false;}
        ResetView();
        if(keyLight)
        {
            keyLight.transform.localRotation=garage?Quaternion.Euler(42,112,0):Quaternion.Euler(38,-35,0);
            keyLight.color=garage?new Color(.97f,.99f,1):new Color(1f,.91f,.8f);
        }
        if(asphalt)asphalt.SetFloat("_Booth",garage?1:0);
        if(wall)wall.SetFloat("_Booth",garage?1:0);
    }
    MeshRenderer[] scenery;
    void ClearSightline(Vector3 target)
    {
        // Only stage geometry, captured before the car and contact shadow are created.
        // Keep the floor continuous even at shallow angles and on small displays.
        var forward=view.transform.forward;
        foreach(var part in scenery)
        {
            if(!part || part.gameObject==floor)continue;
            bool hide=Vinyl && Vector3.Dot(forward,part.transform.position-target)<-3.1f;
            if(part.forceRenderingOff!=hide)part.forceRenderingOff=hide;
        }
    }
    void BuildHangar()
    {
        var shader=Resources.Load<Shader>("HangarLight");
        rail=new Material(shader){color=Color.white*3.2f};
        wall=new Material(shader){color=Color.clear};
        trim=new Material(shader){color=new Color(.14f,.155f,.18f)};
        floor=Primitive("Polished concrete",new Vector3(0,-.106f,0),new Vector3(52,.2f,52),asphalt);
        for(int i=0;i<4;i++)
        {
            var facing=Quaternion.Euler(0,90-HeroAngle+90*i,0);
            void Place(string name,Vector3 position,Vector3 size,Material finish)
            {
                var item=Primitive(name,facing*position,size,finish);
                item.transform.localRotation=facing;
            }
            Place("Steel cladding",new Vector3(0,4,11),new Vector3(22.1f,8.2f,.15f),wall);
            Place("Kick strip",new Vector3(0,.15f,10.89f),new Vector3(22,.045f,.06f),trim);
            for(int j=-2;j<=2;j++)
            {
                float x=j*4.5f;
                Place("Column",new Vector3(x+2,3.8f,10.83f),new Vector3(.13f,7.6f,.2f),wall);
                for(int k=0;k<2;k++)
                    Place("Softbox",new Vector3(x,2.95f,8.75f+k*.76f),new Vector3(1.95f,.054f,.52f),rail);
            }
        }
        // Long overhead panels create highlights in the baked paint reflection.
        for(int bank=-1;bank<=1;bank+=2)
            for(int i=-1;i<=1;i++)
                Primitive("Overhead strip",new Vector3(bank*(2.45f+.43f*i),4.8f,0),new Vector3(.35f,.04f,6.4f),rail);
        var sign=new GameObject("Wall lettering",typeof(RectTransform));
        sign.transform.SetParent(stage.transform,false);
        var orientation=Quaternion.Euler(0,90-HeroAngle,0);
        sign.transform.localRotation=orientation;
        sign.transform.localPosition=orientation*new Vector3(-2.39f,2.01f,10.59f);
        lettering=sign.AddComponent<TMPro.TextMeshPro>();
        lettering.font=GridType.Face(true);
        lettering.rectTransform.sizeDelta=new Vector2(8,1.6f);
        lettering.alignment=TMPro.TextAlignmentOptions.Center;
        lettering.fontStyle=TMPro.FontStyles.Italic;
        lettering.fontSize=7.85f;
        lettering.color=new Color32(99,107,117,185);
        lettering.textWrappingMode=TMPro.TextWrappingModes.NoWrap;
        reverseSign=Instantiate(lettering,stage.transform,false);
        reverseSign.transform.localRotation=orientation*Quaternion.Euler(0,90,0);
        reverseSign.transform.localPosition=reverseSign.transform.localRotation*new Vector3(-.2f,1.58f,10.59f);
        scenery=stage.GetComponentsInChildren<MeshRenderer>(true);
        reflection=new GameObject("Floor reflection").AddComponent<Camera>();
        reflection.enabled=false;
        reflection.transform.SetParent(stage.transform,false);
        reflection.clearFlags=CameraClearFlags.SolidColor;
        reflection.backgroundColor=Color.black;
        reflection.cullingMask=1<<31;
        reflection.allowHDR=false;
        reflection.allowMSAA=false;
        reflection.farClipPlane=45;
    }
    void Reflect()
    {
        // Mirroring pitch and flipping screen Y keeps winding intact without GL global state.
        int width=GameGraphics.Level==0?320:640;
        int height=Mathf.RoundToInt(width/view.aspect);
        if(!mirror || mirror.width!=width || mirror.height!=height)
        {
            ClearMirror();
            mirror=new RenderTexture(width,height,16,RenderTextureFormat.ARGB32){name="Studio gloss",wrapMode=TextureWrapMode.Clamp};
            reflection.targetTexture=mirror;
            asphalt.SetTexture("_Mirror",mirror);
        }
        var p=view.transform.localPosition;p.y=-p.y;
        reflection.transform.localPosition=p;
        reflection.transform.rotation=Quaternion.LookRotation(Vector3.Reflect(view.transform.forward,Vector3.up),Vector3.up);
        var projection=view.projectionMatrix;
        projection.m12=-projection.m12;
        reflection.projectionMatrix=projection;
        reflection.Render();
        dirty=false;lastRender=Time.unscaledTime;
    }
    void ClearMirror()
    {
        if(!mirror)return;
        if(reflection)reflection.targetTexture=null;
        mirror.Release();
        if(Application.isPlaying)Destroy(mirror);else DestroyImmediate(mirror);
    }


    DriverGarage.Finish displayPaint;
    VehicleSurfaceFinish displayFinish;
    RimChoice displayRims;
    WheelSet wheels;
    int displayTire;
    int displaySpoiler;
    KitSelection displayKit;
    int kitPart=-1;
    public void KitMode(int part)
    {
        if(kitPart==part)return;
        kitPart=part;
        wheelWeight=0;
        ResetView();
    }
    CarStickers displayStickers;
    int displayId;
    public bool Vinyl { get; private set; }
    StickerPicker picker;
    Vector2 pan;
    public void VinylMode(bool value)
    {
        if(value==Vinyl)return;
        Vinyl=value;
        pan=Vector2.zero;
        velocity=0;
        focusWheel=false;
        if(value)wheelWeight=0;
        if(!value)
        {
            elevation=Mathf.Min(elevation,25);
            targetPitch=Mathf.Min(targetPitch,25);
            zoom=targetZoom=1;
            ClearSightline(stage.transform.position);
            picker?.Dispose();
            picker=null;
        }
        dirty=true;
    }
    public void PanBy(Vector2 delta)
    {
        if(!Vinyl)return;
        pan+=new Vector2(delta.x/Mathf.Max(view.pixelWidth,1),delta.y/Mathf.Max(view.pixelHeight,1));
        pan.x=Mathf.Clamp(pan.x,-.55f,.55f);
        pan.y=Mathf.Clamp(pan.y,-.75f,.75f);
        dirty=true;
    }
    public bool BodyHit(Vector2 finger,out int face,out Vector2 point)
    {
        if(!Vinyl || Loading){face=-1;point=default;return false;}
        picker??=new StickerPicker();
        return picker.Hit(model,view,displayId,displayFinish,finger,out face,out point);
    }
    public float StickerAngle(int face)
    {
        if(face!=2)return 0;
        var r=view.transform.right;
        return Mathf.Round(Mathf.Atan2(-r.z,-r.x)*Mathf.Rad2Deg);
    }

    public void ShowCar()
    {
        int id=DriverGarage.Selected;
        PreviewCar(id,DriverGarage.ReadFinish(id),RimChoice.Read(id),WheelSet.ReadTire(id),CarStickers.Read(id),SpoilerSet.Read(id),KitSelection.Read(id));
    }
    internal bool RepairView { get; set; }
    GarageRepairs inspection;
    CrashPanels previewDamage;
    void ClearPanels()
    {
        previewDamage?.Restore();
        previewDamage=null;
    }
    internal void UpdateCondition(GarageRepairs state)
    {
        if(state.CarId!=displayId || inspection==state)return;
        inspection=state;
        if(!Loading && model)
        {
            ClearPanels();
            ApplyInspection();
        }
        dirty=true;
    }
    void ApplyInspection()
    {
        picker?.Invalidate();
        if(inspection.Missing!=CrashPanels.Part.None)
        {
            previewDamage=new CrashPanels(model.transform);
            previewDamage.LoadMissing(inspection.Missing);
        }
        if(wheels)wheels.InspectWheels(inspection);
    }
    void RefreshSpoiler()
    {
        if(!model || Loading)return;
        var color=SpoilerSet.Tint(displayId,displayPaint,displayStickers);
        SpoilerSet.Preview(model,displayId,displaySpoiler,color);
        BodyKit.Preview(model,displayId,displayKit,color);
    }
    // Swapping a mesh while it is cut would replace the missing part and
    // leave the previous design in the restore cache. Colour edits need no recut.
    void RefreshGeometry()
    {
        if(!model || Loading)return;
        ClearPanels();
        RefreshSpoiler();
        ApplyInspection();
        dirty=true;
    }
    public void PreviewKit(KitSelection value)
    {
        displayKit=value;
        RefreshGeometry();
    }
    public void PreviewSpoiler(int design)
    {
        displaySpoiler=design;
        RefreshGeometry();
    }
    public void PreviewTire(int tire)
    {
        displayTire=tire;
        PreviewRim(displayRims);
    }
    public void PreviewStickers(CarStickers design)
    {

        displayStickers=design;
        if(!Loading && displayFinish)displayFinish.SetStickers(displayId,design);
        if(!Vinyl)RefreshSpoiler();
        dirty=true;
    }
    public void PreviewRim(RimChoice choice)
    {
        displayRims=choice;
        if(!Loading && wheels)wheels.Show(choice,displayTire);
        dirty=true;
    }
    public void PreviewPaint(DriverGarage.Finish choice)
    {
        displayPaint=choice;
        if(!Loading && displayFinish)displayFinish.SetFinish(choice);
        RefreshSpoiler();
        dirty=true;
    }
    public void PreviewCar(int id,DriverGarage.Finish choice,RimChoice rims,int tire=0,CarStickers design=null,int spoiler=0,KitSelection kit=default)
    {
        PreviewVehicle(GarageRepairs.Read(id),choice,rims,tire,design,spoiler,kit);
    }
    internal void PreviewVehicle(GarageRepairs state,DriverGarage.Finish choice,RimChoice rims,int tire,CarStickers design,int spoiler,KitSelection kit)
    {
        int id=state.CarId;
        ClearPanels();
        inspection=state;
        picker?.Invalidate();
        if(displayId!=id)pan=Vector2.zero;
        displayId=id;
        displayTire=tire;
        displaySpoiler=spoiler;
        displayKit=kit;
        displayStickers=design;
        if(displayFinish && model!=cache[id])displayFinish.SetStickers(id,null);
        displayPaint=choice;
        displayRims=rims;
        if(!stage)return;
        if(loader!=null){StopCoroutine(loader);loader=null;}
        if(model && model!=cache[id])model.SetActive(false);
        dirty=true;
        Loading=false;
        if (cache[id]) { Display(id); return; }
        if (!Application.isPlaying)
        {
            Prepare(id,Resources.Load<GameObject>(ModelPaths[id]));
            Display(id);
            return;
        }
        loader=StartCoroutine(LoadModel(id));
    }

    System.Collections.IEnumerator LoadModel(int id)
    {
        Loading=true;
        yield return null;
        var request=Resources.LoadAsync<GameObject>(ModelPaths[id]);
        yield return request;
        if (!request.asset)
        {
            Loading=false;
            Debug.LogError("Missing vehicle "+ModelPaths[id]);
            yield break;
        }
        Prepare(id,(GameObject)request.asset);
        yield return null;
        Display(id);
        loader=null;
    }

    void Prepare(int id,GameObject prefab)
    {
        var next=Instantiate(prefab,stage.transform);
        next.transform.localPosition=Vector3.zero;
        foreach(var child in next.GetComponentsInChildren<Transform>(true)) child.gameObject.layer=31;
        var renderers=next.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds=renderers[0].bounds;
        foreach(var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        next.transform.localScale*=4.8f/bounds.size.z;
        bounds=renderers[0].bounds;
        foreach(var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        next.transform.position+=new Vector3(-bounds.center.x,-1000-bounds.min.y,-bounds.center.z);
        next.SetActive(false);
        cache[id]=next;
    }

    void Display(int id)
    {
        if(model && model!=cache[id]) model.SetActive(false);
        model=cache[id];
        model.SetActive(true);
        // Reactivation of a cached car resets the forced level on some Unity targets.
        if(DriverGarage.UsesStockRig(id))model.GetComponent<LODGroup>().ForceLOD(0);
        SelectedModel=ModelPaths[id];
        lettering.text="<color=#AD832C>///</color> "+(Garage?"STOCK RACING":DriverGarage.Names[id].ToUpperInvariant());
        reverseSign.transform.localPosition=reverseSign.transform.localRotation*(Garage?new Vector3(0,1.64f,10.59f):new Vector3(-.2f,1.58f,10.59f));
        reverseSign.fontSize=Garage?4.6f:7.85f;
        lettering.ForceMeshUpdate();reverseSign.text=lettering.text;reverseSign.ForceMeshUpdate();
        dirty=true;
        var finish=model.GetComponent<VehicleSurfaceFinish>();
        if(!finish)
        {
            finish=model.AddComponent<VehicleSurfaceFinish>();
            finish.Apply();
        }
        displayFinish=finish;
        displayFinish.SetFinish(displayPaint);
        wheels=WheelSet.Bind(model,id);
        displayFinish.SetStickers(id,displayStickers);
        wheels.Show(displayRims,displayTire);
        Loading=false;
        RefreshSpoiler();
        ApplyInspection();
    }

    GameObject Primitive(string name,Vector3 position,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(stage.transform,false);
        go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;return go;
    }
    void LateUpdate()
    {
        if(!view)return;view.enabled=Visible;if(!Visible)return;
        float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
        if(dragging && Time.unscaledTime-lastDrag>.065f)velocity=0;
        if(!dragging){
            targetYaw+=velocity*dt;
            velocity*=Mathf.Exp(-9*dt);
            if(Mathf.Abs(velocity)<.15f)velocity=0;
        }
        float blend=1-Mathf.Exp(-(dragging?36:9)*dt);
        if(focusWheel)targetYaw=Mathf.Clamp(targetYaw,-57,57);
        if(kitPart==6){targetYaw=Mathf.Clamp(targetYaw,-24,24);targetPitch=Mathf.Clamp(targetPitch,2,18);}
        float weight=Garage && focusWheel && wheels?1:0;
        if(!Mathf.Approximately(wheelWeight,weight))dirty=true;
        wheelWeight=Application.isPlaying ? Mathf.MoveTowards(wheelWeight,weight,dt*3.4f) : weight;
        float yaw=Mathf.Lerp(orbit,targetYaw,blend),pitch=Mathf.Lerp(elevation,targetPitch,blend);
        float nextZoom=Mathf.Lerp(zoom,targetZoom,blend);
        bool changing=Mathf.Abs(yaw-orbit)+Mathf.Abs(pitch-elevation)+Mathf.Abs(nextZoom-zoom)*10f>.001f;
        zoom=nextZoom;
        if(changing || lastAspect!=view.aspect)dirty=true;
        orbit=yaw;elevation=pitch;lastAspect=view.aspect;
        float angle=orbit*Mathf.Deg2Rad;
        float radius=Mathf.Max(7.5f,16.9f/Mathf.Max(1f,view.aspect));
        // Lift the whole composition on overhead views to keep the sill clear of the selector.
        float overhead=Mathf.InverseLerp(9,25,elevation);
        radius+=overhead*1.05f;
        float aim=.84f-overhead*.27f;
        if(Garage)
        {
            // Reserve the bottom third for finish samples even at the high orbit angles.
            radius=Mathf.Max(6.48f,13.65f/Mathf.Max(1f,view.aspect))+overhead*2.35f;
            aim=.51f-overhead*.12f;
        }
        if(Vinyl)
        {
            float pitchRad=elevation*Mathf.Deg2Rad;
            float upright=Mathf.Abs(Mathf.Sin(angle))*Mathf.Sin(pitchRad);
            float distance=Mathf.Max(18.9f/view.aspect,8.4f+8.1f*upright+1.9f*Mathf.Sin(pitchRad));
            radius=distance*Mathf.Cos(pitchRad);
            aim=.64f;
        }
        Vector3 target=stage.transform.position+Vector3.up*aim;
        if(kitPart>=0)
        {
            radius=Mathf.Max(kitPart==2?5.9f:6.95f,10.6f/Mathf.Max(1f,view.aspect));
            float offset=kitPart switch{0=>-.48f,2=>1.15f,_=>0};
            target+=new Vector3(0,kitPart==0?.17f:.069f,offset);
        }
        if(wheelWeight>0 && wheels)
        {
            float t=Mathf.SmoothStep(0,1,wheelWeight);
            target=Vector3.Lerp(target,wheels.FrontFace,t);
            radius=Mathf.Lerp(radius,wheels.ViewDistance,t);
        }
        // On tablets the desired distance can put the camera behind the 11 m wall.
        // Match the horizontal framing by widening the lens from inside the room.
        float distanceScale=Mathf.Max(1f,radius/10.25f);
        radius/=distanceScale;
        view.fieldOfView=distanceScale>1?2f*Mathf.Atan(Mathf.Tan(16f*Mathf.Deg2Rad)*distanceScale)*Mathf.Rad2Deg:32f;
        view.transform.position=target+new Vector3(-radius*Mathf.Cos(angle),radius*Mathf.Tan(elevation*Mathf.Deg2Rad),-radius*Mathf.Sin(angle));
        view.transform.LookAt(target);
        bool cabin=kitPart==6 && model && !Loading;
        view.nearClipPlane=cabin?.025f:.1f;
        if(cabin)
        {
            // Look at the actual mirror mount in each rig. Orbit within the front seats.
            bool bonus=displayId==DriverGarage.Priora;
            Vector3 pivot=bonus?new Vector3(.309f,1.98f,.235f):new Vector3(-.085f,1.045f,.184f);
            Vector3 eye=bonus?new Vector3(-.43f,1.70f,-.84f):new Vector3(-.377f,1.003f,-.41f);
            var turn=Quaternion.Euler(elevation-6,orbit,0);
            view.transform.position=model.transform.TransformPoint(pivot+turn*(eye-pivot));
            view.transform.LookAt(model.transform.TransformPoint(pivot));
        }
        if(Vinyl && (changing || dirty || !Application.isPlaying))ClearSightline(target);
        view.ResetProjectionMatrix();
        var projection=view.projectionMatrix;
        if(Garage)
        {
            projection.m00*=zoom;
            projection.m11*=zoom;
            var safe=Screen.safeArea;
            float x=kitPart>=0?.5f:Vinyl?.47f:RepairView?.342f:.398f,y=.603f;
            if(Screen.width>0 && Screen.height>0 && safe.width>0 && safe.height>0)
            {
                x=(safe.xMin+x*safe.width)/Screen.width;
                y=(safe.yMin+y*safe.height)/Screen.height;
            }
            projection.m02=1-2*(x+pan.x);
            projection.m12=1-2*(y+pan.y);
        }
        else projection.m02=-.36f;
        view.projectionMatrix=projection;
        // The car responds immediately. Limit the extra floor pass during continuous edits.
        if(!Application.isPlaying || (dirty && (!mirror || Time.unscaledTime-lastRender>.046f)))Reflect();
    }
    void OnDestroy()
    {
        previewDamage?.Restore();
        ClearMirror();
        picker?.Dispose();
        foreach(var asset in new Object[]{stage,asphalt,rail,wall,trim})
            if(asset){if(Application.isPlaying)Destroy(asset);else DestroyImmediate(asset);}
    }
}
