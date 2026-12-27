using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class SpeedwayRace : MonoBehaviour
{
    [Serializable]
    public struct Gate
    {
        public Vector3 position;
        public Vector3 forward;
        public float halfWidth;

        public bool Crossed(Vector3 from, Vector3 to)
        {
            float a = Vector3.Dot(from - position, forward);
            float b = Vector3.Dot(to - position, forward);
            if (a >= 0f || b < 0f) return false;

            Vector3 crossing = Vector3.Lerp(from, to, -a / (b - a)) - position;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            return Mathf.Abs(Vector3.Dot(crossing, right)) <= halfWidth && Mathf.Abs(crossing.y) <= 5f;
        }
    }

    public CarController car;
    public Gate[] gates;
    public Transform opponentStart;

    private enum RaceMode { Standard, Training }
    private static (RaceMode Mode, int Laps)? restartSettings;
    private int lapLimit = 1;
    private double raceStart;
    private double raceResult;
    public long RaceSessionId { get; private set; }
    public int FinalPosition { get; private set; } // 0 for DNF or training
    public bool PlayerDNF { get; private set; }
    public int Reward { get; private set; }
    public int RewardDivisor { get; private set; } = 1;
    public int ManeuverReward { get; private set; }
    readonly ManeuverBonus maneuvers = new();
    internal event Action<ManeuverBonus.Kind, int> ManeuverCompleted;
    public bool IsTraining => mode == RaceMode.Training;
    private bool settled;
    private float stranded;
    GarageRepairs condition;
    TrackLimits trackLimits;
    float nextCheckpoint;
    internal bool NeedsRepair => condition!=null && condition.Critical!=0;
    internal bool Outside => trackLimits!=null && trackLimits.Warning;
    internal bool RecordInvalid => trackLimits!=null && trackLimits.InvalidRecord;
    internal bool Borrowed {get; private set;}
    bool saving;
    void Checkpoint(bool flush)
    {
        if(!saving || condition==null)return;
        if(car)condition.Capture(car);
        if(flush)PlayerPrefs.Save();
    }
    void OnApplicationPause(bool paused){if(paused)Checkpoint(true);}
    void OnApplicationQuit()=>Checkpoint(true);
    private int startingRivals;
    private bool crossedStart;
    private Text distanceLabel;
    private Button distanceButton;
    private Button primaryButton;
    private RaceMode mode;
    private RaceDifficulty.Level selectedDifficulty;
    private TrainingGhost ghost;
    private SpeedwayOpponent opponent;
    private bool startCancelled;
    static string BestKey(string scene,int count)=>$"{scene}.StandingStart.{count}.Best";
    static string ReplayPath(string scene,int count)=>System.IO.Path.Combine(Application.persistentDataPath,$"{scene}.{count}L.standing-start.ghost");
    static double ReadBest(string scene,int count)
    {
        double.TryParse(PlayerPrefs.GetString(BestKey(scene,count)),System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture,out double seconds);
        return seconds>0 && seconds<TimeSpan.MaxValue.TotalSeconds ? seconds : 0;
    }
    public static double RecordFor(int count,bool training) => training
        ? TrainingGhost.SavedTime(ReplayPath(GameFlow.RaceScene,count)) : ReadBest(GameFlow.RaceScene,count);

    private enum State { Ready, Staging, Countdown, Driving, Paused, Finished }
    private State state;
    private State beforePause;
    private Vector3 previousPosition;
    private int nextGate;
    private int laps;
    private float countdown;
    private float greenUntil;
    private double lapStart;
    private double bestLap;
    private double lastLap;

    private Text status, heading, subheading, primaryLabel;
    private RaceReadouts instruments;
    private double fastestLap;
    private Text assist, gearboxMode, lastTime, bestTime;
    private RectTransform throttleFill, brakeFill;
    private static readonly Color PanelColor = new Color32(16, 19, 24, 237);
    private static readonly Color Recess = new Color32(31, 36, 43, 255);
    private static readonly Color Amber = new Color32(255, 184, 0, 255);
    private Rigidbody body;
    private GameObject menu;
    private Text forgivenessLabel;
    private RectTransform hudSafe;
    private Text cameraLabel;
    private CameraFollow cameraView;
    private CanvasGroup drivingHud;
    private bool hideHud;

    private Button trainingButton;
    private Button resetButton;
    private Button modeMenuButton;
    private Font font;
    private StartSignal startSignal;
    private RectTransform gridBanner;
    private Text gridLabel;
    private readonly Color ink = new Color32(18, 18, 20, 223);
    private readonly Color muted = new Color32(195, 199, 205, 255);

    void Awake()
    {
        if (car)
            car.gameObject.AddComponent<SelectedBody>().Fit(car);
    }

    void Start()
    {
        body = car.GetComponent<Rigidbody>();
        previousPosition = body.position;

        cameraView = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        car.automaticTransmission=PlayerPrefs.GetInt("Speedway.Mobile.Automatic",1)!=0;
        gameObject.AddComponent<SpeedwayFinishOverlay>();
        PackTrackSurface.Setup();
        BuildHud();gameObject.AddComponent<RaceFeedback>();gameObject.AddComponent<DraftSurfaceIndicator>();
        foreach(var legacy in FindObjectsByType<HUD>(FindObjectsSortMode.None)){legacy.enabled=false;var group=legacy.GetComponent<CanvasGroup>();if(!group)group=legacy.gameObject.AddComponent<CanvasGroup>();group.alpha=0;group.blocksRaycasts=false;}

        SetState(State.Ready);
        var requested = restartSettings;
        restartSettings = null;
        if (requested.HasValue)
        {
            lapLimit = requested.Value.Laps;
            StartRun(requested.Value.Mode);
        }
        else if(GameFlow.Pending)
        {
            lapLimit=GameFlow.Laps;GameFlow.Pending=false;
            StartRun(GameFlow.Training?RaceMode.Training:RaceMode.Standard);
        }
    }

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.I))hideHud=!hideHud;
        if(Input.GetKeyDown(KeyCode.Escape) && !GameMenu.EscapeHandled && state!=State.Ready)
        {if(state==State.Paused)SetState(beforePause);else{beforePause=state;SetState(State.Paused);}}
        if(Input.GetKeyDown(KeyCode.Return))PrimaryAction();
        if(Input.GetKeyDown(KeyCode.Backspace) && state!=State.Ready)Restart();
        if(state==State.Countdown)
        {
            if(!IsStaged()){startCancelled=true;SetState(State.Staging);}else countdown-=Time.deltaTime;
            if(state==State.Countdown && countdown<=0){if(IsInStartArea() && car.DetachedWheelCount==0)StartFromRest();else SetState(State.Staging);}
        }
        startSignal.Show(state==State.Staging && (!GuideOnGrid || IsTraining),state==State.Countdown,countdown,ShowingGreen,state==State.Paused);
        if (MobileDrivingVisible)
        {
            instruments.Show(Mathf.Clamp(laps+1, 1, lapLimit), lapLimit,
                opponent ? (FinalPosition > 0 ? FinalPosition : opponent.PlayerPosition) : 0, opponent ? opponent.VehicleCount+1 : 0,
                RacingActive ? Time.timeAsDouble - lapStart : HasFinished ? lastLap : 0, fastestLap, lastLap);
            instruments.UpdateCondition(car, RacingActive);
        }
        if(state==State.Staging && opponent)
            gridLabel.text=opponent.GridHint(L10n.English);
        status.text=state switch
        {
            State.Staging when opponent=>"",
            State.Staging=>IsStaged()?"СТАРТ":"К ЛИНИИ",
            State.Countdown=>"",
            State.Finished=>PlayerDNF ? HudLayout.T("СХОД","DNF") : "ФИНИШ",
            State.Driving when Time.time<greenUntil=>"СТАРТ",
            State.Driving when Outside=>HudLayout.T("ВНЕ ТРАССЫ  /  БЕЗ РЕКОРДА","OFF TRACK  /  NO RECORD"),
            _=>""
        };
    }

    void LateUpdate()
    {
        if(hudSafe && Screen.width>0 && Screen.height>0)
        {var area=Screen.safeArea;hudSafe.anchorMin=new Vector2(area.xMin/Screen.width,area.yMin/Screen.height);hudSafe.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);}
        bool cockpit = cameraView != null && cameraView.CurrentView == CameraFollow.View.Cockpit;
        bool hidden = hideHud || cockpit || !MobileDrivingVisible;
        drivingHud.alpha = hidden || PlayerDNF ? 0f : 1f;
        if (!hidden) instruments.Arrange(!car.automaticTransmission, MobileWaitingForStart);
        status.enabled = MobileDrivingVisible && (!hidden || state == State.Staging || state == State.Countdown || Time.time < greenUntil || Outside);
        if (state == State.Driving)
            ghost?.UpdateVisual((float)(Time.timeAsDouble - raceStart));
    }

    bool IsStaged() => (opponent == null || opponent.ReadyToStart) && IsInStartArea() && car.DetachedWheelCount == 0 &&
        body.linearVelocity.sqrMagnitude <= .12f * .12f &&
        body.angularVelocity.sqrMagnitude <= .15f * .15f;

    bool IsInStartArea()
    {
        if (gates == null || gates.Length < 2) return false;

        if(opponent)return opponent.PlayerInSlot;
        Gate start = gates[0];
        Vector3 offset = body.position - start.position;
        float distance = Vector3.Dot(offset, start.forward);
        Vector3 right = Vector3.Cross(Vector3.up, start.forward);
        return distance >= -9f && distance <= -2.6f && Mathf.Abs(offset.y) < 4f &&
            Mathf.Abs(Vector3.Dot(offset, right)) <= start.halfWidth &&
            Vector3.Dot(car.transform.forward, start.forward) >= .75f;
    }

    void StartFromRest()
    {
        if(!IsStaged()){SetState(State.Staging);return;}
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        previousPosition = body.position;
        // Финиш считается по Time.fixedTimeAsDouble (FixedUpdate), старт — по той же шкале: без случайных ±20 мс.
        fastestLap = lastLap = 0;
        raceStart = lapStart = Time.fixedTimeAsDouble;
        greenUntil = Time.time + 1f;
        ghost?.BeginRace(body.position, body.rotation);
        if (mode == RaceMode.Standard)
        {
            startingRivals = opponent.VehicleCount;
            RaceSessionId = PlayerWallet.BeginRace();
            saving=condition!=null;
            nextCheckpoint=0;
            maneuvers.RegisterRivals(FindObjectsByType<CarController>());
            if (car.PackEffects) car.PackEffects.Initiated += RecordManeuver;
        }
        opponent?.BeginRace(lapLimit);
        SetState(State.Driving);
    }

    void RecordManeuver(ManeuverBonus.Kind kind)
    {
        if (state != State.Driving || mode != RaceMode.Standard || !crossedStart || trackLimits.OffTrack ||
            settled || RaceSessionId <= 0 || laps >= lapLimit) return;
        int points = maneuvers.TryAward(kind, laps);
        ManeuverCompleted?.Invoke(kind, points);
    }

    void FixedUpdate()
    {
        Vector3 position = body.position;
        if (state == State.Driving)
        {
            trackLimits.Step(car,body,Time.fixedDeltaTime);
            if(saving && Time.fixedTime>=nextCheckpoint)
            {
                nextCheckpoint=Time.fixedTime+.25f;
                Checkpoint(false);
            }
            if (crossedStart && mode == RaceMode.Standard)
            {
                if (maneuvers.HeldDraft(trackLimits.OffTrack ? null : car.Aerodynamics, Time.fixedDeltaTime))
                    RecordManeuver(ManeuverBonus.Kind.Draft);
                if (maneuvers.CleanPass(car))
                {
                    RecordManeuver(ManeuverBonus.Kind.NearMiss);
                    car.PackEffects?.FlybyShake();
                }
            }
            double now = Time.fixedTimeAsDouble;
            if (gates[nextGate].Crossed(previousPosition, position))
            {
                if (nextGate == 0)
                {
                    if (crossedStart)
                    {
                        lastLap = now - lapStart;
                        if (fastestLap <= 0 || lastLap < fastestLap) fastestLap = lastLap;
                        lapStart = now;
                        laps++;
                        if (laps == lapLimit)
                        {
                            FinishRun(now);
                            return;
                        }
                    }
                    crossedStart = true;
                }
                nextGate = (nextGate + 1) % gates.Length;
            }
            // The finish line wins over a wreck in the same physics tick.
            if (mode == RaceMode.Standard && Wrecked())
            {
                Retire();
                return;
            }
            ghost?.Record((float)(now - raceStart), position, body.rotation);
        }
        previousPosition = position;
    }

    bool Wrecked()
    {
        var damage = car.Damage;
        if (car.DetachedWheelCount > 0 ||
            (damage && (damage.GearboxWear >= 1f || damage.EngineHealth <= 0f || (damage.Burning && damage.EngineHealth < .08f)))) return true;
        bool flipped = car.transform.up.y < .2f;
        // A damaged but driveable car should not retire for simply waiting at green.
        bool damaged = crossedStart && damage && damage.Severity > .34f;
        stranded = (flipped || damaged) && body.linearVelocity.sqrMagnitude < 1f
            ? stranded + Time.fixedDeltaTime : 0;
        return stranded >= (flipped ? 4f : 10f);
    }

    // Explicit withdrawal after the first checkpoint. Pause/retry/exit alone are not DNFs.
    public bool CanRetire => !settled && mode == RaceMode.Standard && state == State.Paused &&
        beforePause == State.Driving && crossedStart && (laps > 0 || nextGate != 1);
    public void RetireFromPause()
    {
        if (CanRetire) Retire();
    }

    void Retire()
    {
        if (settled || mode != RaceMode.Standard || (state != State.Driving && !CanRetire)) return;
        SettleRace(true);
        SetState(State.Finished);
    }

    void SettleRace(bool dnf)
    {
        if (settled || mode != RaceMode.Standard) return;
        Checkpoint(true);
        saving=false;
        settled = true;
        PlayerDNF = dnf;
        FinalPosition = dnf ? 0 : RaceRewards.PlaceAtFinish(opponent.GetResults(), (float)raceResult);
        int gross = RaceRewards.Calculate(laps, startingRivals, selectedDifficulty, FinalPosition, dnf);
        int bonus = gross > 0 ? maneuvers.Gross(dnf) : 0;
        Reward = PlayerWallet.Settle(RaceSessionId, gross + bonus, out int divisor,
            DriverRank.ForFinish(laps, FinalPosition));
        RewardDivisor = divisor;
        // Attribute only the extra SR credited after wallet rounding, caps and any daily reduction.
        int basePayout = Math.Max(1, (gross + divisor / 2) / divisor);
        ManeuverReward = Math.Max(0, Reward - basePayout);
    }

    void FinishRun(double now)
    {
        if (state != State.Driving || settled) return;
        raceResult = now - raceStart;
        if (ghost != null)
        {
            if (!RecordInvalid && ghost.FinishRace((float)raceResult, body.position, body.rotation))
                bestLap = ghost.BestTime;
            ghost.HideVisual();
        }
        else if (!RecordInvalid && (bestLap <= 0 || raceResult < bestLap))
        {
            bestLap = raceResult;
            PlayerPrefs.SetString(BestKey(gameObject.scene.name,lapLimit), bestLap.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        if (mode == RaceMode.Standard) SettleRace(false);
        SetState(State.Finished);
    }


    public bool GameplayVisible => state==State.Staging || state==State.Countdown || state==State.Driving || state==State.Finished;
    public bool FeedbackVisible => !hideHud && RacingActive;
    public bool IsStaging => state == State.Staging;
    internal bool GuideOnGrid { get; set; }
    bool guideHold;
    internal void HoldForGuide(bool hold)
    {
        if (guideHold == hold || IsPaused || GameFlow.Loading) return;
        guideHold = hold;
        Time.timeScale = hold ? 0f : 1f;
        AudioListener.pause = hold;
    }
    internal bool ShowingGreen => state == State.Driving && Time.time < greenUntil;
    public bool HudHidden => hideHud;
    public bool HudVisible => drivingHud && drivingHud.alpha>.01f;
    public bool RacingActive => state==State.Driving;
    public bool PlayerCrossedStart => crossedStart;
    public int LapLimit => lapLimit;
    public bool IsReady => state==State.Ready;
    public bool HasFinished => state==State.Finished || (state==State.Paused && beforePause==State.Finished);
    public double PlayerFinishTime=>raceResult;
    public int CompletedPlayerLaps=>laps;
    public bool IsFinished => state==State.Finished;
    public bool IsPaused => state==State.Paused;
    public string SessionDescription => (mode==RaceMode.Training?"ТРЕНИРОВКА С ПРИЗРАКОМ":"ОБЫЧНЫЙ ЗАЕЗД")+"   /   "+(lapLimit+" "+(lapLimit==1?"КРУГ":lapLimit<=4?"КРУГА":"КРУГОВ"))+(mode==RaceMode.Standard?" / "+RaceDifficulty.Name(selectedDifficulty):"");
    public string ResultTime => FormatTime(raceResult);
    public string BestTime => FormatTime(bestLap);
    public void ResumeRace(){if(state==State.Paused)SetState(beforePause);}
    public void RestartRace()=>Restart();
    public void PauseRace(){if(state==State.Paused)ResumeRace();else if(GameplayVisible){beforePause=state;SetState(State.Paused);}}

    void PrimaryAction()
    {
        if (CanStart) BeginCountdown();
        else if (state == State.Paused) SetState(beforePause);
    }

    void StartRun(RaceMode selected)
    {
        if (state != State.Ready) return;

        mode = selected;selectedDifficulty=RaceDifficulty.Current;
        trackLimits=new TrackLimits(gameObject.scene.name);
        Borrowed=selected==RaceMode.Standard && GameFlow.Loaner && GarageRepairs.LoanerAvailable();
        GameFlow.Loaner=false;
        if(selected==RaceMode.Standard && !Borrowed)
        {
            condition=GarageRepairs.Read(DriverGarage.Selected);
            if(NeedsRepair){ReturnToShop();return;}
        }
        if (mode == RaceMode.Training)
        {
            var missing=GarageRepairs.Read(DriverGarage.Selected).Missing;
            if(missing!=CrashPanels.Part.None)PlayerDamage().LoadPanels(missing,training:true);
            string replayPath = ReplayPath(gameObject.scene.name,lapLimit);
            ghost = new TrainingGhost(car, replayPath);
            bestLap = ghost.BestTime;
        }
        else bestLap=ReadBest(gameObject.scene.name,lapLimit);
        if (mode == RaceMode.Standard)
        {
            opponent = gameObject.AddComponent<SpeedwayOpponent>();
            opponent.Initialize(car, gates[0], opponentStart);
            if(condition!=null)PlayerDamage().LoadCondition(condition);
            previousPosition=body.position;
        }
        SetState(State.Staging);
    }

    VehicleDamage PlayerDamage()
    {
        var damage=car.GetComponent<VehicleDamage>();
        return damage?damage:car.gameObject.AddComponent<VehicleDamage>();
    }

    void BeginCountdown()
    {
        startCancelled = false;
        countdown = 3f;
        SetState(State.Countdown);
    }

    void ReturnToShop()
    {
        restartSettings=null;
        GameFlow.OpenRepairs=true;
        GameFlow.Home(FindAnyObjectByType<GameMenu>());
    }

    void Restart()
    {
        if(GameFlow.Loading)return;
        Checkpoint(true);
        if(NeedsRepair || Borrowed){ReturnToShop();return;}
        restartSettings = (mode, lapLimit);
        LoadRaceScene();
    }

    void LoadRaceScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameObject.scene.name);
    }

    public bool MobileDrivingVisible => GameplayVisible && !IsFinished;
    public bool CanStart => state==State.Staging && IsStaged();
    public bool MobileWaitingForStart => state==State.Staging || state==State.Countdown;
    public void MobilePrimaryAction()=>PrimaryAction();
    public void MobilePause()
    {
        if(state==State.Paused)SetState(beforePause);
        else if(MobileDrivingVisible){beforePause=state;SetState(State.Paused);}
    }

    void OnDestroy()
    {
        if (car && car.PackEffects) car.PackEffects.Initiated -= RecordManeuver;
        Checkpoint(true);
        ghost?.Dispose();
        if (state == State.Paused || guideHold) { Time.timeScale = 1f; AudioListener.pause=false; }
    }

    void SetState(State next)
    {
        if(next==State.Paused)Checkpoint(true);
        guideHold=false;
        state = next;
        bool positioning=state==State.Staging && opponent;
        gridBanner.gameObject.SetActive(positioning);
        Time.timeScale = state == State.Paused ? 0f : 1f;
        if (state == State.Finished) {MobileDriveInput.Reset();car.InfieldGrip=1;}
        car.SetRaceControls(MobileDrivingVisible);
        car.SetLaunchStaged(false);

        AudioListener.pause=state==State.Paused;
        var front=FindAnyObjectByType<GameMenu>();
        if(front){if(GameplayVisible)front.Hide();else front.ShowRace();}
    }

    public static string FormatTime(double seconds)
    {
        if (seconds <= 0) return "--:--.---";
        var time = TimeSpan.FromSeconds(seconds);
        return $"{(int)time.TotalMinutes:00}:{time.Seconds:00}.{time.Milliseconds:000}";
    }

    void BuildHud()
    {
        font=Resources.Load<Font>("ExoSemi");
        var root=new GameObject("Race HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));root.transform.SetParent(transform,false);
        root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;root.GetComponent<Canvas>().sortingOrder=10;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=1;
        hudSafe=new GameObject("Safe area",typeof(RectTransform)).GetComponent<RectTransform>();hudSafe.SetParent(root.transform,false);
        hudSafe.anchorMin=Vector2.zero;hudSafe.anchorMax=Vector2.one;hudSafe.offsetMin=hudSafe.offsetMax=Vector2.zero;
        var readout=new GameObject("Readouts",typeof(RectTransform),typeof(CanvasGroup));var rect=readout.GetComponent<RectTransform>();rect.SetParent(hudSafe,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        drivingHud=readout.GetComponent<CanvasGroup>();drivingHud.blocksRaycasts=false;drivingHud.interactable=false;
        var bold=Resources.Load<Font>("ExoHeavy");
        instruments = new RaceReadouts(rect, this);
        var gridSlot=HudLayout.GridSlot(hudSafe);
        gridBanner=Panel(gridSlot,"Grid position",new Vector2(.5f,1),Vector2.zero,new Vector2(462,60),ink);
        Frame(gridBanner);
        gridLabel=Label(gridBanner,"",26,Amber,new Vector2(.5f,.5f),Vector2.zero,gridBanner.sizeDelta);
        gridLabel.alignment=TextAnchor.MiddleCenter;
        gridLabel.font=bold;
        startSignal=new GameObject("Start lights").AddComponent<StartSignal>();startSignal.Build(HudLayout.LightsSlot(hudSafe));
        status=Label(gridSlot,"",28,Color.white,new Vector2(.5f,1),new Vector2(0,-52),new Vector2(450,45));status.alignment=TextAnchor.MiddleCenter;
        foreach(var text in gridSlot.GetComponentsInChildren<Text>()){
            text.horizontalOverflow=HorizontalWrapMode.Overflow;
            text.verticalOverflow=VerticalWrapMode.Overflow;
            text.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(1,-2);
        }
        void Frame(RectTransform rect)
        {
            rect.GetComponent<Image>().enabled=false;
            var frame=new GameObject("Instrument glass",typeof(RectTransform),typeof(GridGraphic)).GetComponent<GridGraphic>();
            var rt=frame.rectTransform;rt.SetParent(rect,false);
            rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
            frame.color=ink;frame.upper=new Color32(33,34,38,227);frame.outline=new Color(1,1,1,.21f);
            frame.stroke=1.5f;frame.radius=11;frame.raycastTarget=false;
        }
    }

    RectTransform Pedal(Transform parent, string caption, float x, Color color)
    {
        Label(parent, caption, 12, muted, new Vector2(0, 1), new Vector2(x, -176), new Vector2(130, 16));
        var rail = Panel(parent, caption + " rail", new Vector2(0, 1), new Vector2(x, -197), new Vector2(143, 6), Recess);
        return Panel(rail, caption + " fill", Vector2.zero, Vector2.zero, rail.sizeDelta, color);
    }

    Button MakeButton(Transform parent, string caption, Vector2 position, Color color)
    {
        var rect = Panel(parent, caption, new Vector2(0, 1), position, new Vector2(246, 65), color);
        rect.GetComponent<Image>().raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        var label = Label(rect, caption, 24, ink, new Vector2(.5f, .5f), Vector2.zero, rect.sizeDelta);
        label.alignment = TextAnchor.MiddleCenter;
        return button;
    }

    static RectTransform Place(GameObject item, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)item.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        var item = new GameObject(name, typeof(RectTransform), typeof(Image));
        var image = item.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return Place(item, parent, anchor, position, size);
    }

    Text Label(Transform parent, string value, int size, Color color, Vector2 anchor, Vector2 position, Vector2 bounds)
    {
        var item = new GameObject(string.IsNullOrEmpty(value) ? "Readout" : value, typeof(RectTransform), typeof(Text));
        Place(item, parent, anchor, position, bounds);
        var text = item.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.UpperLeft;
        text.raycastTarget = false;
        text.text = value;text.gameObject.AddComponent<LocalizedText>();
        return text;
    }
}



