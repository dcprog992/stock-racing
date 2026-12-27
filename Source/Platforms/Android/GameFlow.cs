using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public static class GameFlow
{
    public const string MenuScene="MainMenu",VelaScene="YoylelandSpeedway",RivetScene="RivetOval";
    const string TrackKey="StockRacing.Track";
    public static bool RivetSelected=>PlayerPrefs.GetInt(TrackKey,0)==1;
    public static string RaceScene=>RivetSelected?RivetScene:VelaScene;
    public static string TrackName=>RivetSelected?"RIVET OVAL":"VELA SPEEDWAY";
    public static void SelectTrack(bool rivet){PlayerPrefs.SetInt(TrackKey,rivet?1:0);PlayerPrefs.Save();}
    public static bool Pending,Training;
    internal static bool OpenRepairs, Loaner;
    public const int MaxLaps = 10;
    public const int MaxRivals = 10;
    public const int DefaultRivals = 3;
    public static int RivalCount = DefaultRivals;
    public static int Laps=1;
    public static bool Loading;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){Pending=false;OpenRepairs=Loaner=false;Training=false;Laps=1;RivalCount = DefaultRivals;Loading=false;SceneManager.sceneLoaded-=Loaded;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void InitialScene()=>Loaded(SceneManager.GetActiveScene(),LoadSceneMode.Single);
    static void Loaded(Scene scene,LoadSceneMode mode)
    {
        if(Object.FindAnyObjectByType<GameMenu>())return;
        Loading=false;Time.timeScale=1;AudioListener.pause=false;
        if(!Object.FindAnyObjectByType<EventSystem>())new GameObject("UI EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        new GameObject("Game front end").AddComponent<GameMenu>();
        GameGraphics.Apply();
        GameAudio.Apply();
    }
    public static void Play(bool training,int laps,GameMenu menu,int rivals=DefaultRivals)
    {
        if(Loading)return;
        Training = training;
        Laps = Mathf.Clamp(laps, 1, MaxLaps);
        RivalCount = Mathf.Clamp(rivals, 1, MaxRivals);
        Pending = true;
        menu.StartCoroutine(Load(RaceScene,menu));
    }
    public static void Home(GameMenu menu)
    {
        if(Loading)return;
        Pending=false;Loaner=false;menu.StartCoroutine(Load(MenuScene,menu));
    }
    static IEnumerator Load(string scene,GameMenu menu)
    {
        Loading=true;Time.timeScale=1;AudioListener.pause=false;menu.ShowLoading(0);
        yield return null;
        var op=SceneManager.LoadSceneAsync(scene);op.allowSceneActivation=false;
        while(op.progress<.9f){menu.ShowLoading(Mathf.Clamp01(op.progress/.9f));yield return null;}
        menu.ShowLoading(1);yield return null;op.allowSceneActivation=true;
    }
}
