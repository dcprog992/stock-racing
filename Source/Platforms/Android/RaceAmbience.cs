using UnityEngine;
public sealed class RaceAmbience:MonoBehaviour
{
    static RaceAmbience instance;
    AmbienceAudioConfig config;Bed music,wind;AudioSource occasionalCars;AudioClip[] carClips;double nextCar,carStart,carEnd;int carIndex;SpeedwayRace race;CameraFollow view;CarController[] rivals;
    float refresh;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if(instance)return;var go=new GameObject("Race ambience");DontDestroyOnLoad(go);instance=go.AddComponent<RaceAmbience>();
    }
    public static float MusicLevel=>Mathf.Clamp01(PlayerPrefs.GetFloat("StockRacing.Music",1));
    public static void SetMusic(float level){PlayerPrefs.SetFloat("StockRacing.Music",Mathf.Clamp01(level));PlayerPrefs.Save();}
    System.Collections.IEnumerator Start()
    {
        config=Resources.Load<AmbienceAudioConfig>("AmbienceAudioConfig");if(!config){config=ScriptableObject.CreateInstance<AmbienceAudioConfig>();config.hideFlags=HideFlags.HideAndDontSave;}
        string[] names={"Menu1","Menu2","Wind","Pack1","Pack2","Pack3","Pack4"};
        var requests=System.Array.ConvertAll(names,name=>Resources.LoadAsync<AudioClip>("Ambience/"+name));
        foreach(var request in requests) yield return request;
        var clips=System.Array.ConvertAll(requests,request=>request.asset as AudioClip);
        music=new Bed(transform,"Menu music",new[]{clips[0],clips[1]},false,config);
        wind=new Bed(transform,"Speed wind",new[]{clips[2]},false,config);
        carClips=new[]{clips[3],clips[4],clips[5],clips[6]};
        var go=new GameObject("Occasional distant cars");go.transform.SetParent(transform,false);
        occasionalCars=go.AddComponent<AudioSource>();occasionalCars.playOnAwake=false;occasionalCars.loop=false;occasionalCars.spatialBlend=0;occasionalCars.priority=210;occasionalCars.dopplerLevel=0;occasionalCars.volume=0;
        go.AddComponent<AudioLowPassFilter>().cutoffFrequency=config.carsCutoff;
        nextCar=AudioSettings.dspTime+Random.Range(8f,16f);carIndex=Random.Range(0,carClips.Length);
    }

    void Update()
    {
        if(!occasionalCars)return;
        if(Time.unscaledTime>refresh)
        {
            race=FindAnyObjectByType<SpeedwayRace>();view=Camera.main?Camera.main.GetComponent<CameraFollow>():null;
            rivals=FindObjectsByType<CarController>();refresh=Time.unscaledTime+.5f;
        }
        bool driving=race && race.GameplayVisible;
        bool cockpit=view && view.CurrentView==CameraFollow.View.Cockpit;
        float speed=driving?race.car.GetSpeedKmh():0;
        float draft=driving && race.car.Aerodynamics?race.car.Aerodynamics.EffectiveDraft:0;
        float windGain=Mathf.Clamp01(config.windBySpeed.Evaluate(speed))*config.windVolume;
        windGain+=Mathf.InverseLerp(60,180,speed)*draft*config.draftWindGain;
        if(cockpit)windGain*=config.cockpitWind;
        else if(view && view.CurrentView==CameraFollow.View.Hood)windGain*=.8f;
        music.Tick(!driving && (!race || !race.IsPaused)?config.menuVolume*MusicLevel:0,config.crossfade);
        wind.Tick((driving?Mathf.Max(config.stoppedWind,windGain):config.menuWind)*PresentationSettings.AmbienceVolume,config.crossfade);
        wind.LowPass(cockpit?config.windCutoff*.65f:config.windCutoff);
        TickDistantCars(cockpit);

    }
    void TickDistantCars(bool cockpit)
    {
        if(AudioListener.pause)return;
        double now=AudioSettings.dspTime;
        if(now>=nextCar)
        {
            carIndex=(carIndex+1)%carClips.Length;var clip=carClips[carIndex];if(!clip){nextCar=now+10;return;}
            float duration=Mathf.Min(clip.length,Random.Range(config.eventMinimumSeconds,Mathf.Max(config.eventMinimumSeconds,config.eventMaximumSeconds)));
            occasionalCars.clip=clip;occasionalCars.time=Random.Range(0,Mathf.Max(0,clip.length-duration));occasionalCars.panStereo=Random.Range(-.3f,.3f);
            carStart=now;carEnd=now+duration;nextCar=carEnd+Random.Range(config.eventMinimumGap,Mathf.Max(config.eventMinimumGap,config.eventMaximumGap));occasionalCars.Play();
        }
        if(now>=carEnd){occasionalCars.volume=0;if(occasionalCars.isPlaying)occasionalCars.Stop();return;}
        float envelope=Mathf.Clamp01((float)(now-carStart)/1.2f)*Mathf.Clamp01((float)(carEnd-now)/1.5f);
        occasionalCars.volume=config.packVolume*PresentationSettings.AmbienceVolume*envelope*(cockpit?config.cockpitPack:1);
        occasionalCars.GetComponent<AudioLowPassFilter>().cutoffFrequency=config.carsCutoff*(cockpit?.65f:1);
    }
    void OnDestroy(){if(instance==this)instance=null;}
    sealed class Bed
    {
        readonly AudioSource[] voices=new AudioSource[2];readonly AudioLowPassFilter[] filters=new AudioLowPassFilter[2];readonly AudioClip[] clips;readonly AmbienceAudioConfig config;
        int active,clipIndex;double start,nextStart;bool running,queued;float gain;
        public Vector3 Position {set{foreach(var voice in voices)voice.transform.position=value;}}
        public Bed(Transform parent,string name,AudioClip[] audio,bool spatial,AmbienceAudioConfig settings)
        {
            clips=audio;config=settings;
            for(int i=0;i<2;i++)
            {
                var go=new GameObject(name+" "+i);go.transform.SetParent(parent,false);var voice=go.AddComponent<AudioSource>();voices[i]=voice;
                voice.playOnAwake=false;voice.loop=false;voice.volume=0;voice.spatialBlend=spatial?1:0;voice.dopplerLevel=0;
                voice.rolloffMode=AudioRolloffMode.Linear;voice.minDistance=10;voice.maxDistance=settings.packDistance;voice.priority=spatial?200:180;
                filters[i]=go.AddComponent<AudioLowPassFilter>();
            }
        }
        public void LowPass(float hz){foreach(var filter in filters)filter.cutoffFrequency=hz;}
        public void Tick(float target,float fade)
        {
            gain=Mathf.MoveTowards(gain,target,Time.unscaledDeltaTime/Mathf.Max(.05f,config.fadeSeconds));
            if(target<=0 && gain<=.001f){foreach(var source in voices){if(running)source.Stop();source.volume=0;}running=queued=false;return;}
            if(clips.Length==0 || !clips[clipIndex])return;
            double now=AudioSettings.dspTime;
            if(!running)
            {
                active=0;start=now+.06;voices[active].clip=clips[clipIndex];voices[active].PlayScheduled(start);running=true;queued=false;
            }
            fade=Mathf.Min(fade,voices[active].clip.length*.25f);
            nextStart=start+voices[active].clip.length-fade;
            if(!queued && now>=nextStart-.25)
            {
                int next=(clipIndex+1)%clips.Length;
                if(clips[next]){voices[1-active].clip=clips[next];voices[1-active].PlayScheduled(System.Math.Max(nextStart,now+.03));queued=true;}
            }
            float blend=queued?Mathf.Clamp01((float)((now-nextStart)/fade)):0;
            voices[active].volume=gain*Mathf.Sqrt(1-blend);voices[1-active].volume=gain*Mathf.Sqrt(blend);
            if(queued && now>=nextStart+fade)
            {
                voices[active].Stop();active=1-active;clipIndex=(clipIndex+1)%clips.Length;start=nextStart;queued=false;
            }
        }
    }
}
