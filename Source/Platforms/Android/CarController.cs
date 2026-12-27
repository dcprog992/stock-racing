using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    // =====================================================================
    //  ДВИГАТЕЛЬ
    // =====================================================================
    [Header("Двигатель")]
    [HideInInspector] public Vector3 centerOfMassOffset = new Vector3(0f, .25f, 0f);
    public float maxEngineRPM = 8500f;
    public float idleRPM = 800f;
    public float engineTorque = 675f;

    [Tooltip("Кривая момента (X = обороты 0..1 от maxEngineRPM, Y = множитель момента 0..1)")]
    public AnimationCurve engineTorqueCurve = new AnimationCurve(
        new Keyframe(0f, 0.4f),
        new Keyframe(0.15f, 0.65f),
        new Keyframe(0.35f, 0.85f),
        new Keyframe(0.55f, 1f),
        new Keyframe(0.75f, 0.95f),
        new Keyframe(0.9f, 0.85f),
        new Keyframe(1f, 0.75f)
    );

    [Header("Инерция двигателя и сцепление")]
    [Min(0.1f)] public float engineInertia = 0.42f;
    [Min(1f)] public float clutchCapacity = 850f;
    [Min(1f)] public float clutchStiffness = 14f;
    [Min(1f)] public float revLimiterZone = 250f;
    [Min(0f)] public float engineBrakingTorque = 105f;

    // =====================================================================
    //  ТРАНСМИССИЯ
    // =====================================================================
    [Header("Трансмиссия")]
    public float[] gearRatios = { 2.75f, 1.95f, 1.48f, 1.17f, 0.96f };
    public float finalDrive = 3.7f;
    public float reverseGearRatio = 2.9f;
    [Range(0.5f, 1f)] public float drivetrainEfficiency = 0.9f;
    public float wheelRadius = 0.35f;
    [Tooltip("Время переключения: момент отсечён, двигатель без нагрузки")]
    public float shiftTime = 0.16f;

    [Header("Режим коробки")]
    public bool automaticTransmission = false;
    public KeyCode toggleTransmissionKey = KeyCode.T;
    [Tooltip("Автомат: повышающая при этих оборотах")]
    public float autoUpshiftRPM = 8100f;
    [Tooltip("Автомат: понижающая ниже этих оборотов")]
    public float autoDownshiftRPM = 4600f;
    [Tooltip("Автомат: минимальная пауза между переключениями (защита от 'качания')")]
    public float autoShiftCooldown = 0.7f;
    [Tooltip("Понижающую передачу не пускаем, если обороты на ней превысят максимум больше чем в столько раз")]
    public float downshiftOverRevMargin = 1.05f;

    [Header("Старт с места")]
    [Tooltip("Обороты, около которых автоматическое сцепление полностью включается при старте.")]
    public float launchRPM = 2700f;

    [Header("Плавный разгон")]
    [Tooltip("Как быстро нарастает газ при нажатии W (1/с). 2.5 = полный газ за 0.4 с. Меньше = плавнее")]
    public float throttleRiseRate = 2.5f;
    [Tooltip("Контроль тяги: 0 = выкл, 1 = сильно режет момент при пробуксовке")]
    [Range(0f, 1f)] public float tractionControl = 0.7f;
    [Tooltip("Продольное проскальзывание ведущих колёс, с которого начинает резаться момент")]
    public float tractionSlipLimit = 0.3f;

    // =====================================================================
    //  ТОРМОЗА / ЗАДНИЙ ХОД / УПРАВЛЕНИЕ / АЭРОДИНАМИКА
    // =====================================================================
    [Header("Тормоза и задний ход")]
    public float brakeTorque = 3000f;
    public float handbrakeTorque = 5000f;
    [Tooltip("Ниже этой скорости (м/с) S считается газом на заднем ходу, выше — тормозом")]
    public float brakeToReverseThreshold = 0.35f;
    [Tooltip("Максимальная скорость заднего хода (м/с)")]
    public float maxReverseSpeed = 15f;

    [Header("Управление")]
    public float maxSteerAngle = 30f;
    public float steerSpeed = 5f;

    [Header("Аэродинамика")]
    public float downforce = 1.8f;
    [Tooltip("Сопротивление воздуха: F = aeroDrag * v². ~0.45 для кузова NASCAR")]
    public float aeroDrag = 0.45f;
    [Tooltip("Коэффициент сопротивления качению (× вес)")]
    public float rollingResistance = 0.015f;

    [Header("Колёса (визуал)")]
    public Transform[] wheelMeshes = new Transform[4];
    public WheelCollider[] wheelColliders = new WheelCollider[4];

    [Header("Сглаживание для HUD и звука")]
    public float displaySmoothing = 40f;

    // ---------------------------------------------------------------------
    // Состояние
    // ---------------------------------------------------------------------
    private Rigidbody rb;
    private Quaternion[] wheelMeshRestRotation;

    private float engineRPM;          // реальные обороты двигателя (физика)
    private float displayRPM;         // сглаженные для HUD/звука
    private int currentGear = 0;      // индекс: 0 = 1-я передача
    private bool inReverse = false;
    private bool isShifting = false;
    public event System.Action GearEngaged;
    public AudioClip tireSquealClip;
    private float shiftTimer = 0f;
    private float sinceLastShift = 999f;
    private bool limiterCutActive = false;
    private float forwardSpeed;       // м/с вдоль кузова (со знаком)

    // Ввод
    private float throttleInput;
    private float throttleSmoothed;
    private float brakeInput;
    private float servicePedal;
    private bool brakeHeld;
    private bool reverseArmed = true;
    private int pendingGear;
    private float clutchEngagement;
    private bool clutchPedalPressed;
    private float gearboxInputRPM;
    private float drivenWheelRPM;
    private float axleTorque;
    private bool clutchLocked;
    private float brakePressure;
    private readonly float[] absPressure = { 1f, 1f, 1f, 1f };
    private bool launchStaged;
    private bool launchHeld;
    private readonly bool[] detachedWheels = new bool[4];
    public bool AbsEnabled { get; private set; } = true;
    public bool TcsEnabled { get; private set; } = true;
    public bool EspEnabled { get; private set; } = true;
    public bool EspAvailable => EspEnabled && !handbrake && DetachedWheelCount==0 && transform.up.y>.45f;

    // Keep brief interventions between physics ticks visible to both dashboards.
    internal struct AssistActivity
    {
        public const float Hold = .18f;
        public float Started { get; private set; }
        public float Last { get; private set; }
        public bool Seen { get; private set; }

        public void Record()
        {
            float now = Time.fixedTime;
            if (!Seen || now - Last > Hold) Started = now;
            Last = now;
            Seen = true;
        }
    }
    internal AssistActivity AbsActivity, TcsActivity, EspActivity;

    public void LoadDrivingAids()
    {
        AbsEnabled=externalDriver || DrivingSettings.Enabled(DrivingSettings.Aid.ABS);
        TcsEnabled=externalDriver || DrivingSettings.Enabled(DrivingSettings.Aid.TCS);
        EspEnabled=externalDriver || DrivingSettings.Enabled(DrivingSettings.Aid.ESP);
        if(!EspEnabled) EspActivity = default;
        if(!TcsEnabled)
        {
            TcsActivity = default;
            tractionFactorSmoothed=1f;
        }
        if(!AbsEnabled)
        {
            AbsActivity = default;
            absActive=false;
            for(int i=0;i<absPressure.Length;i++)absPressure[i]=1;
        }
    }
    public int DetachedWheelCount { get; private set; }
    private float launchAssistLeft;
    private bool absActive;

    private const float RpmToRadians = 2f * Mathf.PI / 60f;
    private float steerInput;
    private bool shiftUp;
    private bool shiftDown;
    private bool handbrake;
    private readonly WheelFrictionCurve[] baseForwardGrip=new WheelFrictionCurve[4];
    private readonly WheelFrictionCurve[] baseSideGrip = new WheelFrictionCurve[4];
    private readonly Transform[] replacementWheels = new Transform[4];
    private readonly GameObject[] detachedDebris = new GameObject[4];
    private readonly WheelFrictionCurve[] rearGrip = new WheelFrictionCurve[2];
    private readonly float[] rearGripScale = { 1f, 1f };

    // =====================================================================
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        motionConstraints = rb.constraints;
    }

    [System.NonSerialized] public float RivalPowerMultiplier=1f;
    public VehicleDamage Damage {get;private set;}
    public CarAerodynamics Aerodynamics {get;private set;}
    public ArcadeHandling Arcade {get;private set;}
    public PackRaceContact PackEffects {get;private set;}
    public float RacePaceMultiplier {get;set;}=1f;
    public float RacePowerMultiplier {get;set;}=1f;
    public float CatchupDraft {get;set;}
    public float TopSpeedKmh {get;set;}=450f;
    void Start()
    {
        LoadDrivingAids();
        RacePerformance.Configure(this,externalDriver?RivalPowerMultiplier:1f);
        PackEffects=GetComponent<PackRaceContact>();if(!PackEffects)PackEffects=gameObject.AddComponent<PackRaceContact>();
        if (!GetComponent<VehicleSurfaceFinish>()) gameObject.AddComponent<VehicleSurfaceFinish>();
        gameObject.AddComponent<TyreMarkEmitter>();
        gameObject.AddComponent<CollisionHaptics>();
        Arcade=GetComponent<ArcadeHandling>();if(!Arcade)Arcade=gameObject.AddComponent<ArcadeHandling>();
        Damage=GetComponent<VehicleDamage>();
        if(!Damage)Damage=gameObject.AddComponent<VehicleDamage>();
        Aerodynamics=GetComponent<CarAerodynamics>();
        if(!Aerodynamics)Aerodynamics=gameObject.AddComponent<CarAerodynamics>();
        rb.centerOfMass = centerOfMassOffset;

        foreach (WheelCollider wheel in wheelColliders)
        {
            if (wheel == null) continue;
            wheel.ConfigureVehicleSubsteps(10f, externalDriver ? 12 : 8, 6);
            break;
        }

        if (gearRatios == null || gearRatios.Length == 0) gearRatios = new[] { 1f };
        currentGear = Mathf.Clamp(currentGear, 0, gearRatios.Length - 1);

        for (int i = 0; i < 4; i++){baseSideGrip[i] = wheelColliders[i].sidewaysFriction;baseForwardGrip[i]=wheelColliders[i].forwardFriction;}
        for (int i = 0; i < rearGrip.Length; i++)
            rearGrip[i] = wheelColliders[i + 2].sidewaysFriction;
        var tireEffects = gameObject.AddComponent<SpeedwayTireSmoke>();
        tireEffects.car = this;
        tireEffects.squealClip = tireSquealClip;

        engineRPM = idleRPM;
        displayRPM = idleRPM;

        // Ориентация меша относительно оси коллайдера до начала вращения.
        int wheelCount = Mathf.Min(wheelMeshes.Length, wheelColliders.Length);
        wheelMeshRestRotation = new Quaternion[wheelCount];
        for (int i = 0; i < wheelCount; i++)
        {
            if (wheelMeshes[i] == null || wheelColliders[i] == null) continue;

            wheelMeshRestRotation[i] =
                Quaternion.Inverse(wheelColliders[i].transform.rotation) * wheelMeshes[i].rotation;
        }
    }

    void Update()
    {
        if (raceControls && !externalDriver) ReadInput();

        // Физика идёт шагами FixedUpdate — для HUD и звука сглаживаем, чтобы обороты не "ступенили"
        displayRPM = Mathf.Lerp(displayRPM, engineRPM, 1f - Mathf.Exp(-displaySmoothing * Time.deltaTime));
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        for(int i=0;i<4;i++) if(!detachedWheels[i]) wheelColliders[i].sidewaysFriction=baseSideGrip[i];
        forwardSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);
        bool launchGas=MobileDriveInput.Gas,launchBrake=MobileDriveInput.Brake,launchParking=MobileDriveInput.Handbrake;
        #if UNITY_EDITOR || !UNITY_ANDROID
        launchGas|=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow);launchBrake|=Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow);launchParking|=Input.GetKey(KeyCode.Space);
        #endif
        UpdateLaunch(Mathf.Abs(forwardSpeed),!externalDriver && launchGas,!externalDriver && launchParking,!externalDriver && launchBrake);
        UpdatePedals(dt);
        if (resting && (throttleInput > .01f || handbrake || brakeHeld || clutchPedalPressed))
        {
            rb.constraints = motionConstraints;
            resting = false;
        }

        float wheelRPM = RearAxleRPM();
        drivenWheelRPM = Mathf.Lerp(drivenWheelRPM, wheelRPM, 1f - Mathf.Exp(-22f * dt));
        HandleTransmission(dt);
        UpdatePowertrain(dt);
        ApplySteering();
        ApplyBrakes(dt);
        ApplyDownforce();
        ApplyTyreGrip(dt);
    }

    internal float InfieldGrip { get; set; } = 1f;
    internal bool GridManeuver { get; set; }
    internal bool RivalStarting { get; set; }
    private bool raceControls = true;
    private bool externalDriver;
    private float externalSteeringAngle=float.NaN;
    public void SetDriverSteeringAngle(float degrees){if(externalDriver)externalSteeringAngle=Mathf.Clamp(degrees,-maxSteerAngle,maxSteerAngle);}
    private float externalBrake;
    private bool externalReverse;
    public bool IsExternallyDriven => externalDriver;

    public void UseExternalDriver()
    {
        externalDriver = true;
        LoadDrivingAids();
        automaticTransmission = true;
        throttleInput = throttleSmoothed = steerInput = 0f;
        externalBrake = 1f;
        brakeHeld = true;
        launchHeld = launchStaged = handbrake = clutchPedalPressed = false;
    }

    public void SetDriverInputs(float throttle, float brake, float steering, bool reverse = false)
    {
        if (!externalDriver) return;
        throttleInput = Mathf.Clamp01(throttle);
        externalSteeringAngle=float.NaN;
        externalBrake = Mathf.Clamp01(brake);
        brakeHeld = externalBrake > .01f;
        steerInput = Mathf.Clamp(steering, -1f, 1f);
        externalReverse = reverse;
    }


    public void SetRaceControls(bool allowed)
    {
        raceControls = allowed;
        if (allowed) return;
        throttleInput = throttleSmoothed = steerInput = 0f;
        servicePedal = 0f;
        shiftUp = shiftDown = brakeHeld = handbrake = clutchPedalPressed = false;
    }

    public void SetLaunchStaged(bool staged) => launchStaged = staged;

    void UpdateLaunch(float speed, bool gas, bool parkingBrake, bool serviceBrake)
    {
        bool chord = gas && parkingBrake && !serviceBrake;
        bool hold = (raceControls || launchStaged) && chord && !inReverse && currentGear == 0 &&
            DetachedWheelCount == 0 && speed < 1.2f && GetSpeedKmh() < 4.5f && !isShifting;
        if (launchHeld && !hold && raceControls && gas && !parkingBrake)
            launchAssistLeft = 0.65f;

        launchHeld = hold;
        if (launchHeld) throttleSmoothed = 0f;
    }

    float RearAxleRPM()
    {
        float rpm = 0f;
        int connected = 0;
        for (int i = 2; i < 4; i++)
        {
            if (detachedWheels[i]) continue;
            rpm += wheelColliders[i].rpm;
            connected++;
        }
        return connected > 0 ? rpm / connected : 0f;
    }

    void ReadInput()
    {
        throttleInput=MobileDriveInput.Throttle;
#if UNITY_EDITOR || !UNITY_ANDROID
        throttleInput=Mathf.Max(throttleInput,Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0);
#endif
        servicePedal = MobileDriveInput.BrakePressure;
        steerInput=MobileDriveInput.Steering;
        handbrake=MobileDriveInput.Handbrake;
        clutchPedalPressed=MobileDriveInput.Clutch;
        #if UNITY_EDITOR || !UNITY_ANDROID
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) servicePedal = 1f;
        float keyboard=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
        if(keyboard!=0)steerInput=keyboard;
        handbrake|=Input.GetKey(KeyCode.Space);clutchPedalPressed|=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
        shiftUp|=Input.GetKeyDown(KeyCode.E);shiftDown|=Input.GetKeyDown(KeyCode.Q);
        if(Input.GetKeyDown(KeyCode.T))automaticTransmission=!automaticTransmission;
        #endif
        brakeHeld = servicePedal > 0f;
        if(MobileDriveInput.ConsumeUp())shiftUp=true;
        if(MobileDriveInput.ConsumeDown())shiftDown=true;
    }

    void UpdatePedals(float dt)
    {
        if (externalDriver)
        {
            if (externalReverse != inReverse && Mathf.Abs(forwardSpeed) < .5f)
            {
                inReverse = externalReverse; currentGear = pendingGear = 0;
                isShifting = false; shiftTimer = 0f; clutchEngagement = 0f;
                throttleSmoothed = 0f;
            }
            brakeInput = externalBrake;
            float demand = brakeInput > .05f ? 0f : throttleInput;
            throttleSmoothed = Mathf.MoveTowards(throttleSmoothed, demand,
                dt * (demand > throttleSmoothed ? throttleRiseRate : 10f));
            return;
        }
        bool stopped = Mathf.Abs(forwardSpeed) <= brakeToReverseThreshold;
        if (!brakeHeld) reverseArmed = true;
        if (brakeHeld && !inReverse && !stopped) reverseArmed = false;

        bool nextReverse = inReverse;
        if (stopped && throttleInput > 0f) nextReverse = false;
        else if (stopped && brakeHeld && (reverseArmed || GridManeuver) && throttleInput == 0f) nextReverse = true;

        if (nextReverse != inReverse)
        {
            inReverse = nextReverse;
            currentGear = 0;
            shiftTimer = 0f;
            isShifting = false;
            clutchEngagement = 0f;
            throttleSmoothed = 0f;
        }

        brakeInput = inReverse ? throttleInput : servicePedal;
        float pedal = brakeInput > 0f ? 0f : (inReverse ? servicePedal : throttleInput);
        if (GridManeuver && !launchHeld)
        {
            // The slot controls start eligibility only. Neither boundary blocks a pedal.
            float speed = inReverse ? -forwardSpeed : forwardSpeed;
            float limit = inReverse ? 3f : 5f;
            if (pedal == 0f)
            {
                brakeInput = Mathf.Max(brakeInput, .65f);
                throttleSmoothed = 0f;
            }
            else
            {
                pedal = Mathf.Min(pedal, Mathf.Clamp((limit - speed) * .48f, 0f, .52f));
                if (speed > limit + .2f) brakeInput = Mathf.Clamp01((speed - limit) * .36f);
            }
        }
        float rate = pedal > throttleSmoothed ? throttleRiseRate : 10f;
        throttleSmoothed = Mathf.MoveTowards(throttleSmoothed, pedal, dt * rate);
    }

    private float limiterUpshift;
    void HandleTransmission(float dt)
    {
        sinceLastShift += dt;
        if(!automaticTransmission || isShifting || inReverse || clutchPedalPressed || handbrake ||
            launchHeld || launchStaged || throttleSmoothed<.2f || brakeInput>0f)
            limiterUpshift=0f;
        if (isShifting)
        {
            shiftTimer -= dt;
            if (shiftTimer <= 0f)
            {
                currentGear = pendingGear;
                if (currentGear > 0) RivalStarting = false;
                isShifting = false;
                GearEngaged?.Invoke();
            }
            shiftUp = shiftDown = false;
            return;
        }

        int requestedGear = currentGear;
        if (!inReverse)
        {
            if (shiftUp) requestedGear++;
            else if (shiftDown) requestedGear--;
            else if (automaticTransmission && !clutchPedalPressed && sinceLastShift >= autoShiftCooldown)
            {
                float shaftRPM = Mathf.Abs(GetRoadWheelRPM() * GetTotalRatio());
                // Shift out of first before drive slip holds the engine against its limiter.
                float upshift = RivalStarting ? autoUpshiftRPM * .91f : autoUpshiftRPM;
                // Road RPM lags engine RPM during wheel slip. Acceleration fades near redline, so reduce the
                // remaining gap to the normal shift point. Avoid shifting during burnouts.
                if (!externalDriver && !launchHeld && !launchStaged && !handbrake && currentGear+1<gearRatios.Length)
                {
                    if (shaftRPM<upshift*.78f) limiterUpshift=0f;
                    else if (limiterCutActive && limiterUpshift==0f && throttleSmoothed>.2f)
                        limiterUpshift=Mathf.Lerp(shaftRPM,upshift,currentGear==0 ? .63f : .52f);
                    if (limiterUpshift>0f) upshift=Mathf.Min(upshift,limiterUpshift);
                }
                if (throttleSmoothed > 0.2f && shaftRPM >= upshift) requestedGear++;
                else if (shaftRPM < autoDownshiftRPM) requestedGear--;
            }
        }

        shiftUp = shiftDown = false;
        requestedGear = Mathf.Clamp(requestedGear, 0, gearRatios.Length - 1);
        if (requestedGear == currentGear) return;

        float targetRPM = PredictRPM(requestedGear);
        if (requestedGear < currentGear && targetRPM > maxEngineRPM * downshiftOverRevMargin) return;

        pendingGear = requestedGear;
        shiftTimer = Mathf.Max(shiftTime*(1f+1.6f*(Damage ? Damage.GearboxWear : 0f)), dt);
        sinceLastShift = 0f;
        isShifting = true;
        clutchEngagement = 0f;
    }

    float GetTotalRatio() => (inReverse ? -reverseGearRatio : gearRatios[currentGear]) * finalDrive;

    float GetRoadWheelRPM() => forwardSpeed / (Mathf.Max(wheelRadius, 0.01f) * RpmToRadians);

    float PredictRPM(int gear)
    {
        // Используем и дорожную скорость, чтобы заблокированное колесо не разрешило опасное понижение.
        float roadRPM = Mathf.Abs(GetRoadWheelRPM());
        return Mathf.Max(roadRPM, Mathf.Abs(drivenWheelRPM)) * gearRatios[gear] * finalDrive;
    }

    void UpdatePowertrain(float dt)
    {
        float ratio = GetTotalRatio();
        float shaftRPM = drivenWheelRPM * ratio;
        // Передача связывает входной вал с колёсами даже при выжатом сцеплении.
        // В промежутке между передачами вал свободно замедляется.
        gearboxInputRPM = isShifting ? gearboxInputRPM * Mathf.Exp(-2.5f * dt) : Mathf.Abs(shaftRPM);
        float throttle = brakeInput > 0f || handbrake ? 0f : throttleSmoothed;
        float draftLimit = TopSpeedKmh * RacePaceMultiplier * (Damage ? Damage.TopSpeedMultiplier : 1f) * (Aerodynamics && Aerodynamics.isActiveAndEnabled ? Aerodynamics.SpeedMultiplier : 1f);
        if(!inReverse)throttle*=Mathf.InverseLerp(draftLimit+2f,draftLimit-1f,GetSpeedKmh());
        if (inReverse) throttle *= Mathf.InverseLerp(maxReverseSpeed, maxReverseSpeed - 2f, -forwardSpeed);
        bool launching = !externalDriver && !inReverse && currentGear == 0 && throttle > .8f && forwardSpeed < 12f;
        if (launching && launchAssistLeft > 0f) launchAssistLeft -= dt;
        else if (forwardSpeed >= 12f || brakeInput > 0f || currentGear != 0) launchAssistLeft = 0f;
        float traction = GetTractionFactor();
        if (launching && TcsEnabled) traction = Mathf.Lerp(traction, 1f, launchAssistLeft > 0f ? .32f : .12f);
        bool launchRequested = launchHeld;
        float safeMaxRPM = maxEngineRPM * (Damage ? Damage.RpmMultiplier : 1f);
        float limit = launchRequested ? Mathf.Min(3650f, safeMaxRPM) : safeMaxRPM;
        float hysteresis = launchRequested ? 100f : revLimiterZone;
        bool limitEnabled = (!isShifting || clutchPedalPressed) && (throttle > 0.1f || launchRequested);
        limiterCutActive = limitEnabled && engineRPM >= (limiterCutActive ? limit - hysteresis : limit);
        float limiter = limiterCutActive ? 0f : 1f;

        float rpmFraction = Mathf.Clamp01(engineRPM / maxEngineRPM);
        float idleTorque = Mathf.Clamp((idleRPM - engineRPM) * 0.8f, 0f, 140f);
        float requestedTorque = (Damage?Damage.TorqueFactor:1f) * engineTorque * RacePowerMultiplier * (PackEffects?PackEffects.PowerMultiplier:1f) * engineTorqueCurve.Evaluate(rpmFraction) * throttle;
        float combustion = requestedTorque * traction * limiter;
        float friction = engineBrakingTorque * rpmFraction;
        float netTorque = combustion + idleTorque - friction;

        if (launchStaged || launchHeld)
        {
            netTorque = launchRequested ? (limiterCutActive ? -85f : 175f) : idleTorque - friction;
        }
        else if (isShifting && !clutchPedalPressed)
        {
            float targetRPM = Mathf.Clamp(PredictRPM(pendingGear), idleRPM, maxEngineRPM);
            // Электронное согласование оборотов при разомкнутом сцеплении.
            netTorque = Mathf.Clamp((targetRPM - engineRPM) * 0.55f, -250f, 380f);
        }

        float rollingClutch = Mathf.InverseLerp(idleRPM * 0.85f, idleRPM * 1.45f, shaftRPM);
        float launchClutch = Mathf.InverseLerp(idleRPM + 250f, launchRPM, engineRPM) * Mathf.Sqrt(throttle);
        float targetClutch = isShifting || launchStaged || launchHeld || handbrake ? 0f : Mathf.Max(rollingClutch, launchClutch);
        clutchEngagement = clutchPedalPressed ? 0f :
            Mathf.MoveTowards(clutchEngagement, targetClutch, dt * (launching ? 12f : 7f));

        if (!externalDriver && TcsEnabled && !limiterCutActive && requestedTorque - combustion > 1f &&
            !launchHeld && !launchStaged && !isShifting && clutchEngagement > .05f)
            TcsActivity.Record();

        float inertia = Mathf.Max(0.1f, engineInertia);
        float freeOmega = engineRPM * RpmToRadians + netTorque * dt / inertia;
        float coupling = clutchStiffness * clutchEngagement;
        // Неявный шаг сцепления ограничивает отдачу момента при большом перепаде оборотов.
        float slip = freeOmega - shaftRPM * RpmToRadians;
        float capacity = clutchCapacity * clutchEngagement;
        if (externalDriver && RivalStarting && !inReverse && currentGear == 0 && throttle > 0f)
        {
            // Meter clutch torque as well as gas: a spinning engine can overwhelm the tyres.
            float maxClutch = RivalGripTorque() / (ratio * drivetrainEfficiency);
            capacity = Mathf.Min(capacity, maxClutch);
            float maxNet = maxClutch + Mathf.Clamp((launchRPM - engineRPM) * .25f, 0f, 150f);
            if (netTorque > maxNet)
            {
                netTorque = maxNet;
                freeOmega = engineRPM * RpmToRadians + netTorque * dt / inertia;
                slip = freeOmega - shaftRPM * RpmToRadians;
            }
        }
        float wheelInertiaTorque = Mathf.Clamp((engineRPM - shaftRPM) * RpmToRadians * inertia / .09f, -180f, 180f);
        float lockingTorque = netTorque + wheelInertiaTorque;
        bool synchronized = Mathf.Abs(engineRPM - shaftRPM) < (clutchLocked ? 850f : 520f);
        clutchLocked = !isShifting && !launchStaged && !launchHeld && clutchEngagement >= .98f &&
            shaftRPM > idleRPM && brakeInput <= 0f && !handbrake && synchronized && Mathf.Abs(lockingTorque) <= capacity;
        float slippingTorque = slip * coupling / (1f + coupling * dt / inertia);
        float clutchTorque = clutchLocked ? lockingTorque : Mathf.Clamp(slippingTorque, -capacity, capacity);
        engineRPM = clutchLocked ? Mathf.Lerp(engineRPM, shaftRPM, 1f - Mathf.Exp(-28f * dt)) :
            Mathf.Clamp((freeOmega - clutchTorque * dt / inertia) / RpmToRadians,
            idleRPM * 0.65f, maxEngineRPM * 1.08f);

        axleTorque = clutchTorque * ratio * drivetrainEfficiency;
        if (handbrake || launchHeld) axleTorque = 0f;
        else if (brakeInput > 0f) axleTorque *= 0.18f;
        // Небольшая блокировка пластинчатого дифференциала при разнице скоростей колёс.
        float differential = handbrake || brakeInput > 0f || detachedWheels[2] || detachedWheels[3] ? 0f : Mathf.Clamp((wheelColliders[2].rpm - wheelColliders[3].rpm) * 0.30f, -95f, 95f);
        if (!detachedWheels[0]) wheelColliders[0].motorTorque = 0f;
        if (!detachedWheels[1]) wheelColliders[1].motorTorque = 0f;
        if (!detachedWheels[2]) wheelColliders[2].motorTorque = 0.5f * axleTorque - differential;
        if (!detachedWheels[3]) wheelColliders[3].motorTorque = 0.5f * axleTorque + differential;
    }

    private float rivalGripScale = 1.22f;

    float RivalGripTorque()
    {
        float grip = 0f, slip = 0f;
        for (int i = 2; i < 4; i++)
        {
            var wheel = wheelColliders[i];
            if (detachedWheels[i] || !wheel.GetGroundHit(out var hit)) return 0f;
            var curve = baseForwardGrip[i];
            grip += hit.force * wheel.radius * curve.extremumValue * curve.stiffness;
            float road = Mathf.Abs(Vector3.Dot(rb.GetPointVelocity(hit.point), hit.forwardDir));
            float tread = Mathf.Abs(wheel.rpm) * RpmToRadians * wheel.radius;
            slip = Mathf.Max(slip, (tread - road) / Mathf.Max(road, 8f));
        }
        // WheelCollider reports spring load. Tune the torque limit against measured tread speed.
        float target = Mathf.Lerp(1.475f, .82f, Mathf.InverseLerp(.117f, .265f, slip));
        rivalGripScale = Mathf.MoveTowards(rivalGripScale, target, Time.fixedDeltaTime * (target < rivalGripScale ? 9f : 1.8f));
        return grip * rivalGripScale;
    }

    private float tractionFactorSmoothed = 1f;
    readonly float[] tyreDemand = new float[4];
    float rearBreakaway;

    // Множитель момента 0.2..1 по проскальзыванию задних колёс (WheelHit.forwardSlip)
    float GetTractionFactor()
    {
        if(!TcsEnabled || handbrake || brakeInput>.01f || throttleSmoothed<.01f)
            return tractionFactorSmoothed=1f;
        // React to the faster driven tyre. Braking slip must never cut engine torque.
        float slip=0f;
        for(int i=2;i<4;i++)
        {
            if(detachedWheels[i] || !wheelColliders[i].GetGroundHit(out var hit))continue;
            var wheel=wheelColliders[i];
            float tread=Mathf.Abs(wheel.rpm)*RpmToRadians*wheel.radius;
            float road=Mathf.Abs(Vector3.Dot(rb.GetPointVelocity(hit.point),hit.forwardDir));
            float overspeed=tread-road;
            if(overspeed>.5f)
                slip=Mathf.Max(slip,overspeed/Mathf.Max(road,5f));
        }
        float threshold=externalDriver?tractionSlipLimit:Mathf.Min(.145f,tractionSlipLimit);
        float excess=Mathf.Clamp01((slip-threshold)/(externalDriver?.30f:.205f));
        float target=1f-excess*tractionControl*(externalDriver?.8f:1f);

        // Режем быстро, возвращаем мягче — чтобы момент не "дребезжал"
        float rate = target < tractionFactorSmoothed ? 12f : 4f;
        tractionFactorSmoothed = Mathf.MoveTowards(tractionFactorSmoothed, target, rate * Time.fixedDeltaTime);
        return tractionFactorSmoothed;
    }

    private bool resting;
    private RigidbodyConstraints motionConstraints;

    void ApplyBrakes(float dt)
    {
        bool noPedal = throttleInput < .01f && !brakeHeld && !handbrake && !clutchPedalPressed && !launchHeld;
        bool allGrounded = wheelColliders[0].isGrounded && wheelColliders[1].isGrounded &&
            wheelColliders[2].isGrounded && wheelColliders[3].isGrounded;
        bool canHold = !externalDriver && noPedal && allGrounded && DetachedWheelCount == 0 &&
            Vector3.Dot(transform.up, Vector3.up) > .85f;
        if (resting && (!canHold || rb.linearVelocity.sqrMagnitude > .25f))
        {
            rb.constraints = motionConstraints;
            resting = false;
        }
        if (!resting && canHold && rb.linearVelocity.sqrMagnitude < .035f * .035f &&
            rb.angularVelocity.sqrMagnitude < .04f * .04f)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.constraints = motionConstraints | RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;
            resting = true;
        }
        float target = !raceControls || launchHeld || (canHold && GetSpeedKmh() < .7f) ? 1f : brakeInput;
        brakePressure = Mathf.MoveTowards(brakePressure, target, dt * (target > brakePressure ? 14f : 18f));
        absActive = false;
        int grounded = 0;
        for (int i = 0; i < 4; i++)
        {
            if (detachedWheels[i]) continue;
            WheelCollider wheel = wheelColliders[i];
            bool contact = wheel.GetGroundHit(out WheelHit hit);
            if (contact) grounded++;
            float roadSpeed = contact ? Mathf.Abs(Vector3.Dot(rb.GetPointVelocity(hit.point), hit.forwardDir)) : 0f;
            float treadSpeed = Mathf.Abs(wheel.rpm) * RpmToRadians * wheel.radius;
            float lockup = (roadSpeed - treadSpeed) / Mathf.Max(roadSpeed, 1f);
            bool release = AbsEnabled && brakePressure > .05f && roadSpeed > 5f && lockup > (i < 2 ? .20f : .15f);
            absPressure[i] = !AbsEnabled || !contact || brakePressure<.01f ? 1f : Mathf.MoveTowards(absPressure[i], release ? FeatureConfig.Shared.absMinimumPressure : 1f, dt * (release ? 42f : 7f));
            absActive |= brakePressure > .05f && absPressure[i] < .96f;
            var forwardGrip=baseForwardGrip[i];forwardGrip.stiffness*=1f+FeatureConfig.Shared.longitudinalGripBoost*brakePressure;
            // Low-speed drive slip curve for the AI. Keep the same peak force and blend out at the top of first gear.
            if (i>=2 && externalDriver && RivalStarting && !inReverse && brakePressure<.01f)
                forwardGrip.extremumSlip *= Mathf.Lerp(.28f,1f,Mathf.InverseLerp(31f,36f,forwardSpeed));
            wheel.forwardFriction=forwardGrip;
            float service = brakeTorque * FeatureConfig.Shared.brakeMultiplier * brakePressure * (i < 2 ? 1f : FeatureConfig.Shared.rearBrakeBias) * absPressure[i];
            wheel.brakeTorque = service + (i >= 2 && handbrake ? handbrakeTorque : 0f);
            // A tyre being dragged or spun cannot provide full cornering force.
            // Use actual contact speeds so ABS/TCS work through the pedals.
            if(!externalDriver)
            {
                float locked=contact && brakePressure>.05f ?
                    Mathf.InverseLerp(.16f,.86f,lockup)*Mathf.InverseLerp(2,8,roadSpeed):0;
                float spin=contact && i>=2 && wheel.motorTorque>0 && !handbrake ?
                    Mathf.InverseLerp(.15f,.78f,(treadSpeed-roadSpeed)/Mathf.Max(5,roadSpeed)):0;
                float used=Mathf.Max(locked*.84f,spin*.54f);
                tyreDemand[i]=Mathf.MoveTowards(tyreDemand[i],used,dt*(used>tyreDemand[i]?14:7));
            }
            if (i < 2) continue;

            // Заблокированная задняя шина тратит сцепление на продольное скольжение.
            float slide = handbrake && contact ? Mathf.InverseLerp(.15f, .85f, lockup) *
                Mathf.InverseLerp(2f, 8f, roadSpeed) : 0f;
            int rear = i - 2;
            float targetGrip = Mathf.Lerp(1f, .32f, slide);
            rearGripScale[rear] = Mathf.MoveTowards(rearGripScale[rear], targetGrip, dt * (handbrake ? 14f : 4f));
            var friction = rearGrip[rear];
            friction.stiffness *= rearGripScale[rear];
            wheel.sidewaysFriction = friction;
        }

        if (!externalDriver && AbsEnabled && absActive) AbsActivity.Record();
        if(!EspAvailable || grounded<3 || forwardSpeed<6f || !raceControls)return;
        float yaw=Vector3.Dot(rb.angularVelocity,transform.up);
        float span=Mathf.Abs(wheelColliders[0].transform.localPosition.z-wheelColliders[2].transform.localPosition.z);
        float limit=ArcadeConfig.Shared.cornerAcceleration/forwardSpeed;
        float desired=Mathf.Clamp(forwardSpeed*Mathf.Tan(wheelColliders[0].steerAngle*Mathf.Deg2Rad)/Mathf.Max(span,1),-limit,limit);
        float slipAngle=Mathf.Atan2(Vector3.Dot(rb.linearVelocity,transform.right),forwardSpeed);
        float error=desired-yaw+slipAngle*1.6f;
        // In oversteer brake the outer front. In understeer brake the inner rear.
        float intervention=Mathf.InverseLerp(.15f,.72f,Mathf.Abs(error));
        if(intervention<=0 || externalDriver)return;
        bool understeer=desired*error>0f && Mathf.Abs(yaw)<Mathf.Abs(desired);
        int targetWheel=(understeer?2:0)+(error>0?1:0);
        var selected=wheelColliders[targetWheel];
        if(selected.GetGroundHit(out var patch) && patch.forwardSlip<.26f)
        {
            float torque=brakeTorque*.29f*intervention*absPressure[targetWheel];
            if (torque > selected.brakeTorque + 1f) EspActivity.Record();
            selected.brakeTorque=Mathf.Max(selected.brakeTorque,torque);
        }
        if(throttleInput>.05f)
            for(int i=2;i<4;i++)
            {
                var wheel = wheelColliders[i];
                float torque = wheel.motorTorque;
                float reduced = torque * (1f - intervention * .4f);
                if (Mathf.Abs(torque - reduced) > 1f) EspActivity.Record();
                wheel.motorTorque = reduced;
            }
    }

    void ApplyTyreGrip(float dt)
    {
        var settings=ArcadeConfig.Shared;
        float lateral=Mathf.Abs(Vector3.Dot(rb.linearVelocity,transform.right));
        float angle=Mathf.Atan2(lateral,Mathf.Max(1f,Mathf.Abs(forwardSpeed)))*Mathf.Rad2Deg;
        float speed=GetSpeedKmh();
        // Sliding tyres scrub less than tyres at peak grip. Never restore lost
        // velocity. The air and the remaining contact forces keep decelerating us.
        float broadside=Mathf.InverseLerp(18,65,angle)*Mathf.InverseLerp(140,220,speed);
        float demand=0;
        if(!externalDriver && !EspEnabled && !GridManeuver && forwardSpeed>5)
        {
            float turn=Mathf.InverseLerp(.51f,.98f,Mathf.Abs(Arcade.SmoothedInput));
            float load=Mathf.InverseLerp(40,135,speed);
            float transfer=Mathf.Clamp01(brakePressure+.35f*(1-throttleSmoothed));
            float oversteer=Mathf.InverseLerp(4,17,angle);
            // Sustained heavy lock, a lift or trail braking can break the rear
            // loose. Countersteering and easing the input let it recover.
            float counter=Arcade.SmoothedInput*Vector3.Dot(rb.angularVelocity,transform.up)<0 ? .35f:1;
            demand=load*counter*(turn*(.23f+.16f*transfer)+.21f*oversteer);
        }
        rearBreakaway=Mathf.MoveTowards(rearBreakaway,demand,dt*(demand>rearBreakaway?2.45f:1.55f));
        for(int i=0;i<4;i++)
        {
            if(detachedWheels[i])continue;
            var friction=wheelColliders[i].sidewaysFriction;
            float grip=Damage ? Mathf.Lerp(1,Damage.GripMultiplier(i),settings.damageGripScale):1;
            if(i>=2)grip*=(externalDriver || EspEnabled?settings.rearGrip:1f)*(1-rearBreakaway);
            if(!externalDriver)grip*=(1-tyreDemand[i])*InfieldGrip;
            friction.stiffness*=grip*(1-.55f*broadside);
            wheelColliders[i].sidewaysFriction=friction;
        }
    }

    void ApplySteering()
    {
        // Разворот на малой скорости и ограничение бокового ускорения на прямой.
        float speedSquared = rb.linearVelocity.sqrMagnitude;
        float wheelbase = Mathf.Abs(transform.InverseTransformPoint(wheelColliders[0].transform.position).z -
            transform.InverseTransformPoint(wheelColliders[2].transform.position).z);
        float angle;
        if (externalDriver)
        {
            float aiLimit = Mathf.Atan2(14f * wheelbase, speedSquared) * Mathf.Rad2Deg;
            angle = float.IsFinite(externalSteeringAngle) ? externalSteeringAngle :
                steerInput * Mathf.Min(maxSteerAngle, aiLimit);
        }
        else
        {
            float speed = Mathf.Abs(forwardSpeed);
            float limit = Arcade.Settings.PlayerAngleLimit(speed, wheelbase);
            angle = Arcade.Steering(steerInput, maxSteerAngle, limit, DrivingSettings.TouchWheel, DrivingSettings.AnalogWheel);
        }
        angle = Mathf.Clamp(angle + (Damage ? Damage.SteeringPull * ArcadeConfig.Shared.damagePullScale * Mathf.InverseLerp(2f, 25f, Mathf.Abs(forwardSpeed)) : 0f), -maxSteerAngle, maxSteerAngle);
        if(PackEffects)angle=PackEffects.AlignSteering(angle);
        // The local driver's axis is already rate limited. AI guidance uses its original actuator.
        if (externalDriver)
            angle = Mathf.Lerp(wheelColliders[0].steerAngle, angle, 1f - Mathf.Exp(-steerSpeed * Time.fixedDeltaTime));
        wheelColliders[0].steerAngle = angle;
        wheelColliders[1].steerAngle = angle;
    }

    Blowover blowover;
    RoofFlaps roofFlaps;
    public bool RoofFlapsOpen=>blowover.FlapsOpen;
    public float LiftAcceleration=>blowover.Lift;
    void ApplyDownforce()
    {
        float speed = rb.linearVelocity.magnitude;
        blowover.Step(rb,downforce*(Damage ? Damage.DownforceMultiplier : 1f),Time.fixedDeltaTime);
        if(RoofFlapsOpen && !roofFlaps)roofFlaps=RoofFlaps.Fit(this);
        if(roofFlaps)roofFlaps.Deploy(RoofFlapsOpen,Time.fixedDeltaTime);

        // Настоящее сопротивление: воздух растёт с квадратом скорости + сопротивление качению.
        // Раньше сопротивление было ничтожным, и машина по инерции почти не теряла скорость на отсечке.
        if (speed > 0.05f)
        {
            Vector3 dir = rb.linearVelocity / speed;
            float airDrag = aeroDrag * (Damage ? Damage.DragMultiplier : 1f) * speed * speed;
            // Only the longitudinal aerodynamic component is reduced; lateral drag and rolling resistance remain.
            if(Aerodynamics && Aerodynamics.isActiveAndEnabled)
                rb.AddForce(transform.forward * (Vector3.Dot(dir,transform.forward) * airDrag * (1f-Aerodynamics.DragMultiplier)));
            float rolling = rollingResistance * rb.mass * 9.81f * Mathf.Clamp01(speed);
            rb.AddForce(-dir * (airDrag + rolling));
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        // Припаркованная машина (resting) заморожена по X/Z и вела себя как бетонная стена:
        // не сдвигалась и принимала на себя весь импульс. При заметном ударе снимаем заморозку.
        if (resting && collision.relativeVelocity.sqrMagnitude > 1f)
        {
            rb.constraints = motionConstraints;
            resting = false;
        }
        Damage?.Impact(collision);
    }

    internal int ClosestImpactWheel(Vector3 point)
    {
        int nearest = -1;
        float distance = float.PositiveInfinity;
        for (int i = 0; i < detachedWheels.Length; i++)
        {
            if (detachedWheels[i] || wheelMeshes[i] == null) continue;
            // Render transforms can be a whole frame behind at racing speed.
            float candidate=(wheelColliders[i].transform.position-point).sqrMagnitude;
            if (candidate >= distance) continue;
            nearest = i;
            distance = candidate;
        }
        // A front-corner impact used to tear the rear wheel off on the same side.
        // Another hub needs its own nearby impact, even on a very hard crash.
        return distance>1.55f*1.55f ? -1 : nearest;
    }

    public void BreakImpactWheel(Vector3 point, Vector3 normal, float impact)
    {
        int nearest=ClosestImpactWheel(point);
        if(nearest>=0)DetachWheel(nearest,normal,impact);
    }

    public void RestoreDetachedWheels()
    {
        for(int i=0;i<4;i++)
        {
            if(!detachedWheels[i] || !replacementWheels[i])continue;
            if(detachedDebris[i])Destroy(detachedDebris[i]);
            wheelMeshes[i]=replacementWheels[i];replacementWheels[i]=null;
            wheelMeshes[i].gameObject.SetActive(true);
            wheelColliders[i].enabled=true;
            wheelColliders[i].motorTorque=wheelColliders[i].brakeTorque=0;
            detachedWheels[i]=false;DetachedWheelCount--;
        }
    }

    void DetachWheel(int index, Vector3 normal, float impact)
    {
        var wheel = wheelColliders[index];
        var mesh = wheelMeshes[index];
        var rig = mesh.GetComponentInParent<SR01Rig>();
        if (rig)
        {
            // Keep the original in its LODGroup. Only a single level becomes physical debris.
            replacementWheels[index] = mesh;
            mesh = rig.CreateDetachedWheel(mesh, index);
        }
        else
        {
            replacementWheels[index]=Instantiate(mesh,mesh.parent);
            replacementWheels[index].SetParent(transform,true);
            replacementWheels[index].gameObject.SetActive(false);
        }
        detachedDebris[index]=mesh.gameObject;
        float spin = wheel.rpm;
        wheel.GetWorldPose(out var hub,out _);
        if((hub-wheel.transform.position).sqrMagnitude<.25f)mesh.position=hub;
        Vector3 velocity = rb.GetPointVelocity(mesh.position);
        detachedWheels[index] = true;
        DetachedWheelCount++;
        wheel.motorTorque = wheel.brakeTorque = 0f;
        wheel.enabled = false;
        wheelMeshes[index] = null;

        mesh.SetParent(null, true);
        var tire=LooseWheel.Create(mesh,wheel.radius,wheel.mass);
        foreach (var chassis in GetComponentsInChildren<Collider>())
            if (chassis.enabled) Physics.IgnoreCollision(chassis,tire);
        var debris=tire.attachedRigidbody;
        // Transfer hub motion and real wheel speed. No fixed vertical kick.
        var axis=wheel.transform.rotation*Quaternion.Euler(0,wheel.steerAngle,0)*Vector3.right;
        Vector3 lateral=Vector3.ProjectOnPlane(normal,Vector3.up).normalized;
        float kick=Mathf.Clamp((impact-18)*.045f,0f,1.8f);
        debris.linearVelocity=velocity+lateral*kick;
        debris.angularVelocity=rb.angularVelocity+axis*Mathf.Clamp(spin*RpmToRadians,-300f,300f);
        Destroy(mesh.gameObject, 45f);
    }

    void LateUpdate()
    {
        for (int i = 0; i < wheelMeshRestRotation.Length; i++)
        {
            Transform mesh = wheelMeshes[i];
            if (detachedWheels[i]) continue;
            WheelCollider wheel = wheelColliders[i];
            if (mesh == null || wheel == null) continue;

            wheel.GetWorldPose(out Vector3 position, out Quaternion pose);
            Quaternion steering = wheel.transform.rotation * Quaternion.AngleAxis(wheel.steerAngle, Vector3.up);
            Quaternion spin = Quaternion.Inverse(steering) * pose;
            Quaternion rest = wheelMeshRestRotation[i];

            // Правые колёса модели развёрнуты на 180°, поэтому для них знак вращения обратный.
            float direction = Mathf.Sign(Vector3.Dot(rest * Vector3.right, Vector3.right));
            Quaternion meshSpin = new Quaternion(spin.x * direction, 0f, 0f, spin.w).normalized;
            mesh.SetPositionAndRotation(position, steering * rest * meshSpin);
        }
    }

    // =====================================================================
    //  Публичные геттеры для UI и звука
    // =====================================================================
    public float GetSpeedKmh() => Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up).magnitude * 3.6f;
    public float GetGearboxInputRPM() => gearboxInputRPM;
    public bool IsClutchPedalPressed() => clutchPedalPressed;
    public float GetDrivetrainLoad() => Mathf.Clamp01(Mathf.Abs(axleTorque) / 3000f);
    public float GetRPM() => displayRPM;
    public float GetRawRPM() => engineRPM; // для диагностики — несглаженные "реальные" обороты
    public bool InReverse => inReverse;
    public bool WheelDetached(int index) => detachedWheels[index];
    public int GetGear() => currentGear + 1;
    public string GetGearLabel() => inReverse ? "R" : (currentGear + 1).ToString();
    public bool IsAutomatic() => automaticTransmission;
    public float GetThrottle() => throttleSmoothed;
    public float GetBrakePressure() => raceControls ? brakePressure : 0f;
    public bool IsHandbrakeActive() => handbrake;
    public bool IsAbsActive() => absActive;
    public bool IsLaunchStaged() => launchHeld && engineRPM > 2100f;
    public bool IsRevLimiterActive() => limiterCutActive;
    public bool IsShifting() => isShifting;
}
