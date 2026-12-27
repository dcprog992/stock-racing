using UnityEngine;

[System.Serializable]
public class EngineRpmSample
{
    public AudioClip clip;
    [Tooltip("На каких реальных оборотах был записан этот клип")]
    public float rpm;
    [Tooltip("Компенсация громкости, если конкретная запись тише/громче остальных (1 = без изменений)")]
    public float gainMultiplier = 1f;
}

public class EngineAudioController : MonoBehaviour
{
    public CarController car;
    public AudioSource sourceA;
    public AudioSource sourceB;
    public EngineRpmSample[] samples;

    [Header("Двигатель")]
    public float minVolume = 0.25f;
    public float maxVolume = 0.70f;
    [Range(0.3f, 1f)] public float offThrottleVolume = 0.65f;
    [Range(0f, 1f)] public float pitchBendAmount = 0.85f;
    public float volumeSmoothing = 18f;

    [Header("Прямозубая коробка")]
    [Range(0f, 1f)] public float gearboxVolume = 0.46f;

    [Header("Экономия аудио-голосов")]
    [Tooltip("Петля тише этого уровня ставится на паузу (позиция клипа сохраняется). " +
             "В проекте лимит 32 реальных голоса, а у 4 машин было ~40 петель одновременно.")]
    public float silentVolume = 0.004f;

    public AudioClip limiterClip;
    [Tooltip("Обороты отсечки в записи. Ноль оставляет исходную шкалу оборотов.")]
    public float recordedLimitRPM;
    public AudioClip liftClip;
    private AudioSource liftVoice;
    private float recordedRPM, cutMix, liftCooldown, loadTime;
    private bool loaded;
    private bool Recorded => recordedLimitRPM > 0f && samples != null && samples.Length > 0;
    private AudioSource limiterVoice;
    private float limiterHold;
    private AudioSource[] voices;
    private VoiceState[] voiceStates;
    private AudioSource gearboxVoice;
    private VoiceState gearboxState;
    private VoiceState limiterState;
    public AudioClip gearboxClip;
    public AudioClip[] shiftClips;
    [Range(0f, 1f)] public float shiftVolume = .65f;
    private AudioSource shiftVoice;
    private int nextShiftClip;
    private CameraFollow cameraView;
    private float enginePerspective = 1f;
    private float gearboxPerspective = 1f;
    private int lower;
    private int upper;
    private float blend;

    private enum VoiceState : byte { Idle, Playing, Paused }

    // Один комплект записей для всех машин. По модели меняются высота тона, момент
    // перехода на более звонкие участки записи и интенсивность звука сброса.
    private readonly struct EngineTone
    {
        public readonly float idlePitch, topPitch, colour, lift;
        public EngineTone(float idlePitch, float topPitch, float colour, float lift)
        {
            this.idlePitch = idlePitch;
            this.topPitch = topPitch;
            this.colour = colour;
            this.lift = lift;
        }
    }

    private static EngineTone ToneFor(int model) => model switch
    {
        DriverGarage.Kessler => new EngineTone(.70f, .89f, -.035f, .32f),
        DriverGarage.Senra   => new EngineTone(.92f, .925f, .052f, .25f),
        DriverGarage.Rivant  => new EngineTone(1.09f, 1.15f, .08f, .32f),
        DriverGarage.Priora  => new EngineTone(.77f, .735f, .09f, .12f),
        _                    => new EngineTone(1f, 1f, 0f, .31f) // Vorlan
    };

    private int modelId = -1;
    private EngineTone tone;
    private float tonePitch = 1f;
    private float colourRPM;
    private float engineVolume;

    // Вызывается при создании соперника до Start. У игрока используется выбор из гаража.
    internal void SetRivalModel(int id) => modelId = id;

    private float rpmPerHertz = 20f; // 120 / число цилиндров четырёхтактного двигателя
    private float cutPitchScale = 1f;

    // Базовые ссылки остаются неизменными при копировании машины игрока соперникам.
    private AudioClip[] LoadEngineClips()
    {
        if (!Recorded) return null;
        string prefix;
        int cylinders;
        float limit;
        switch (modelId)
        {
            case DriverGarage.Kessler:
                prefix = "SimV8/V8_";
                cylinders = 8;
                limit = 6450f;
                break;
            case DriverGarage.Rivant:
                prefix = "SimP10/P10_";
                cylinders = 10;
                limit = 8100f;
                break;
            case DriverGarage.Senra:
                prefix = "SimV10/V10_";
                cylinders = 10;
                limit = 5760f;
                break;
            default:
                return null;
        }
        int n = samples.Length;
        var clips = new AudioClip[n + 2];
        for (int i = 0; i < n; i++)
            clips[i] = Resources.Load<AudioClip>(prefix + Mathf.RoundToInt(samples[i].rpm));
        clips[n] = Resources.Load<AudioClip>(prefix + "Cut");
        clips[n + 1] = Resources.Load<AudioClip>(prefix + "Lift");
        foreach (var clip in clips)
        {
            if (clip != null) continue;
            Debug.LogWarning("Missing audio in " + prefix + ". Using the default engine.");
            return null;
        }
        rpmPerHertz = 120f / cylinders;
        cutPitchScale = recordedLimitRPM / limit;
        if (modelId == DriverGarage.Senra)
            tone = new EngineTone(0.81f, 0.935f, 0f, .29f);
        else if (modelId == DriverGarage.Rivant)
            tone = new EngineTone(1.05f, 1.31f, 0f, .24f);
        return clips;
    }

    void Start()
    {
        if (car == null) car = GetComponent<CarController>();
        cameraView = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;

        if (modelId < 0) modelId = DriverGarage.Selected;
        tone = ToneFor(modelId);

        int count = samples?.Length ?? 0;
        var bank = LoadEngineClips();
        AudioClip cut = bank == null ? limiterClip : bank[count];
        AudioClip lift = bank == null ? liftClip : bank[count + 1];
        voices = new AudioSource[count];
        voiceStates = new VoiceState[count];
        for (int i = 0; i < count; i++)
        {
            AudioSource source = i == 0 ? sourceA : i == 1 && sourceB != sourceA ? sourceB : null;
            voices[i] = PrepareLoop(source, bank == null ? samples[i].clip : bank[i]);
        }

        bool sequential = modelId != DriverGarage.Priora;
        if (sequential) gearboxVoice = PrepareLoop(null, gearboxClip);
        if (sequential && shiftClips != null && shiftClips.Length > 0)
        {
            shiftVoice = gameObject.AddComponent<AudioSource>();
            shiftVoice.playOnAwake = false;
            shiftVoice.dopplerLevel = 0f;
            ConfigureSpatial(shiftVoice);
            shiftVoice.priority = VoicePriority();
            if (car != null) car.GearEngaged += PlayShift;
        }
        if (cut != null) limiterVoice = PrepareLoop(null, cut);
        if (lift != null)
        {
            liftVoice = PrepareLoop(null, lift);
            liftVoice.loop = false;
        }
    }

    // Игрок не должен терять голоса из-за соперников, когда их суммарно больше лимита.
    int VoicePriority() => car != null && car.IsExternallyDriven ? 140 : 80;

    // Создаёт петлю, но НЕ запускает её: запуск происходит, только когда голос слышен.
    AudioSource PrepareLoop(AudioSource source, AudioClip clip)
    {
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.Stop();                 // playOnAwake мог уже запустить клип
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.dopplerLevel = 0f;
        source.volume = 0f;
        source.priority = VoicePriority();
        ConfigureSpatial(source);
        return source;
    }

    void ConfigureSpatial(AudioSource voice)
    {
        if (car == null || !car.IsExternallyDriven) return;
        voice.spatialBlend = 1f;
        voice.rolloffMode = AudioRolloffMode.Logarithmic;
        voice.minDistance = 4f;
        voice.maxDistance = 130f;
        voice.dopplerLevel = .45f;
    }

    // Включает или ставит на паузу петлю. Возвращает true, если голос только что (пере)запущен.
    // Первый запуск идёт со случайного места клипа: одинаковые двигатели соперников
    // раньше стартовали синхронно и складывались в один "фазированный" звук.
    bool SetVoiceActive(AudioSource source, ref VoiceState state, bool active, int band = -1)
    {
        if (source == null || source.clip == null) return false;
        if (active)
        {
            if (state == VoiceState.Playing) return false;
            // Позицию меняем только у молчащего источника, до начала воспроизведения.
            source.volume = 0f;
            if (Recorded && source == limiterVoice)
                source.timeSamples = 0;
            else
            {
                if (state == VoiceState.Idle && source.clip.length > .2f)
                    source.timeSamples = Random.Range(0, source.clip.samples);
                if (Recorded && band >= 0)
                    MatchFiringPhase(source, band);
            }
            if (state == VoiceState.Paused) source.UnPause();
            else source.Play();
            state = VoiceState.Playing;
            return true;
        }

        if (state == VoiceState.Playing)
        {
            source.volume = 0f;
            source.Pause();
            state = VoiceState.Paused;
        }
        return false;
    }

    // Число вспышек за два оборота равно числу цилиндров. В WAV целое число рабочих циклов.
    void MatchFiringPhase(AudioSource source, int band)
    {
        int other = band == lower ? upper : lower;
        if (other == band || voiceStates[other] != VoiceState.Playing) return;
        AudioSource reference = voices[other];
        // У Viper интервалы между вспышками чередуются, поэтому совмещаем пары.
        float sync = modelId == DriverGarage.Senra && rpmPerHertz == 12f ? rpmPerHertz * 2f : rpmPerHertz;
        float cycles = reference.timeSamples * (samples[other].rpm / sync) / reference.clip.frequency;
        float period = source.clip.frequency * sync / Mathf.Max(1f, samples[band].rpm);
        float offset = Mathf.Floor(source.timeSamples / period) + Mathf.Repeat(cycles, 1f);
        source.timeSamples = Mathf.RoundToInt(offset * period) % source.clip.samples;
    }

    void Update()
    {
        if (car == null || voices == null) return;

        float smoothing = 1f - Mathf.Exp(-volumeSmoothing * Time.deltaTime);
        var view = cameraView == null ? CameraFollow.View.Dynamic : cameraView.CurrentView;
        float engineTarget = view == CameraFollow.View.Cockpit ? .60f : view == CameraFollow.View.Hood ? 1.12f : .88f;
        // Записи со стенда громче прежних. Дополнительный запас оставляем машине игрока.
        if (Recorded)
            engineTarget = view == CameraFollow.View.Cockpit ? 1.18f : view == CameraFollow.View.Hood ? 1.43f : 1.35f;
        float gearboxTarget = view == CameraFollow.View.Cockpit ? 1.22f : view == CameraFollow.View.Hood ? .69f : .92f;
        if (car.IsExternallyDriven)
        {
            engineTarget = view == CameraFollow.View.Cockpit ? .42f : .72f;
            if (Recorded) engineTarget *= .70f;
            gearboxTarget = view == CameraFollow.View.Cockpit ? .38f : .60f;
        }
        else if (view == CameraFollow.View.Hood)
            engineTarget *= 1.4f;
        else if (view == CameraFollow.View.Fixed || view == CameraFollow.View.Dynamic)
            gearboxTarget *= .5f;
        enginePerspective = Mathf.Lerp(enginePerspective, engineTarget, smoothing);
        gearboxPerspective = Mathf.Lerp(gearboxPerspective, gearboxTarget, smoothing);
        if (Time.deltaTime <= 0f) return;
        engineVolume = PresentationSettings.EngineVolume;
        float rpm = car.GetRPM();
        float progress = Mathf.InverseLerp(car.idleRPM, car.maxEngineRPM, rpm);
        // Keep the recorded engine orders continuous from idle through the final cut.
        float targetRPM = Recorded ? Mathf.Lerp(samples[0].rpm, recordedLimitRPM, progress) : rpm;
        // Один сглаженный тон для обеих петель, включая момент включения соседней.
        recordedRPM = Recorded && recordedRPM > 0f ? Mathf.Lerp(recordedRPM, targetRPM, smoothing) : targetRPM;
        colourRPM = recordedRPM;
        if (Recorded)
        {
            float t = Mathf.InverseLerp(samples[0].rpm, recordedLimitRPM, recordedRPM);
            tonePitch = Mathf.Lerp(tone.idlePitch, tone.topPitch, t);
            // Оба соседних клипа звучат в одном тоне, меняется только их соотношение.
            colourRPM += tone.colour * (recordedLimitRPM - samples[0].rpm) * (4f * t * (1f - t));
        }
        bool cut = car.IsRevLimiterActive();
        float hold = car.IsAutomatic() && !car.IsExternallyDriven && !car.IsLaunchStaged() ? .075f : .15f;
        limiterHold = cut ? hold : Mathf.Max(0f, limiterHold - Time.deltaTime);
        if (Recorded && !cut && !car.IsLaunchStaged() && car.GetThrottle() < .12f) limiterHold = 0f;
        cutMix = Mathf.Lerp(cutMix, limiterHold > 0f ? 1f : 0f, smoothing);
        if (liftVoice != null) UpdateLift(progress);
        UpdateEngine(smoothing);
        UpdateLimiter(smoothing);
        if (gearboxVoice != null) UpdateGearbox(smoothing);
    }

    void UpdateEngine(float smoothing)
    {
        if (voices.Length == 0) return;

        float rpm = colourRPM;
        lower = 0;
        while (lower < voices.Length - 2 && rpm >= samples[lower + 1].rpm) lower++;
        upper = Mathf.Min(lower + 1, voices.Length - 1);
        blend = Mathf.InverseLerp(samples[lower].rpm, samples[upper].rpm, rpm);
        float coast = Recorded && !car.IsExternallyDriven ? Mathf.Lerp(offThrottleVolume, 1f, .34f) : offThrottleVolume;
        float load = Mathf.Lerp(coast, 1f, car.GetThrottle());
        float gain = load * Mathf.Lerp(minVolume, maxVolume, Mathf.InverseLerp(car.idleRPM, car.maxEngineRPM, car.GetRPM()));

        if (limiterVoice != null && limiterHold > 0f)
            gain *= Recorded ? .14f : .68f;

        // Звучат только две соседние петли; остальные стоят на паузе, но не теряют позицию.
        for (int i = 0; i < voices.Length; i++)
        {
            float weight = i == lower ? Mathf.Cos(blend * Mathf.PI * 0.5f) :
                i == upper ? Mathf.Sin(blend * Mathf.PI * 0.5f) : 0f;
            AudioSource source = voices[i];
            float targetVolume = weight * gain * samples[i].gainMultiplier * enginePerspective * engineVolume;

            bool playing = voiceStates[i] == VoiceState.Playing;
            float floor = Recorded ? silentVolume * .1f : silentVolume;
            if (targetVolume <= silentVolume) targetVolume = 0f;
            bool active = targetVolume > 0f || (playing && source.volume > floor);
            if (!active)
            {
                SetVoiceActive(source, ref voiceStates[i], false);
                continue;
            }

            float ratio = recordedRPM / Mathf.Max(1f, samples[i].rpm);
            float pitch = tonePitch * Mathf.Clamp(Mathf.Lerp(1f, ratio, pitchBendAmount), .5f, 1.7f);
            source.pitch = Recorded || !playing ? pitch : Mathf.Lerp(source.pitch, pitch, smoothing);
            SetVoiceActive(source, ref voiceStates[i], true, i);
            source.volume = Mathf.Lerp(source.volume, targetVolume, smoothing);
        }
    }

    // A single short exhaust transient after a real lift. Avoid repeated triggers on a held pedal.
    void UpdateLift(float progress)
    {
        liftCooldown = Mathf.Max(0f, liftCooldown - Time.deltaTime);
        float pedal = car.GetThrottle();
        bool reset = car.IsShifting() || car.IsLaunchStaged() || progress < .47f || limiterHold > 0f;
        loadTime = !reset && pedal > .72f && progress > .63f ? loadTime + Time.deltaTime : 0f;
        if (reset) loaded = false;
        else if (loadTime >= .16f) loaded = true;
        if (loaded && pedal < .17f)
        {
            loaded = false;
            if (liftCooldown <= 0f && cutMix < .42f && engineVolume > .001f)
            {
                liftVoice.pitch = tonePitch * Mathf.Lerp(.85f, 1.03f, progress);
                liftVoice.volume = tone.lift * enginePerspective * engineVolume;
                liftVoice.Play();
                liftCooldown = .58f;
            }
        }
        if (liftVoice.isPlaying) liftVoice.volume = tone.lift * enginePerspective * engineVolume;
    }

    void UpdateLimiter(float smoothing)
    {
        if (limiterVoice == null) return;
        float target = limiterHold > 0f ? (car.IsLaunchStaged() ? .36f : .62f) : 0f;
        float volumeTarget = target * enginePerspective * engineVolume;
        bool fadingOut = limiterState == VoiceState.Playing && limiterVoice.volume > silentVolume;
        bool started = SetVoiceActive(limiterVoice, ref limiterState, volumeTarget > silentVolume || fadingOut);
        if (limiterState != VoiceState.Playing) return;

        float pitch = Recorded
            ? tonePitch * cutPitchScale * Mathf.Clamp(recordedRPM / recordedLimitRPM, .52f, 1.02f)
            : Mathf.Clamp(car.GetRPM() / 7000f, .5f, 1.3f);
        if (started) { limiterVoice.volume = 0f; limiterVoice.pitch = pitch; }
        limiterVoice.volume = Mathf.Lerp(limiterVoice.volume, volumeTarget, smoothing);
        limiterVoice.pitch = pitch;
    }

    void UpdateGearbox(float smoothing)
    {
        float shaftRPM = car.GetGearboxInputRPM();
        float audible = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(100f, 1400f, shaftRPM));
        float rise = Mathf.Pow(Mathf.Clamp01(shaftRPM / car.maxEngineRPM), .62f);
        float volume = gearboxVolume * audible * Mathf.Lerp(.26f, 1f, rise);
        if (car.IsShifting()) volume *= .58f;
        float level = PresentationSettings.GearboxVolume;
        if (shiftVoice != null) shiftVoice.volume = level;
        float volumeTarget = volume * gearboxPerspective * level;
        float pitch = Mathf.Lerp(.58f, 1.40f, Mathf.Clamp01(shaftRPM / car.maxEngineRPM));

        bool fadingOut = gearboxState == VoiceState.Playing && gearboxVoice.volume > silentVolume;
        bool started = SetVoiceActive(gearboxVoice, ref gearboxState, volumeTarget > silentVolume || fadingOut);
        if (gearboxState != VoiceState.Playing)
        {
            // Без клипа или на паузе голос не звучит, но состояние остаётся согласованным.
            if (gearboxVoice.clip == null) { gearboxVoice.volume = 0f; }
            return;
        }

        if (started) { gearboxVoice.volume = 0f; gearboxVoice.pitch = pitch; }
        gearboxVoice.volume = Mathf.Lerp(gearboxVoice.volume, volumeTarget, smoothing);
        gearboxVoice.pitch = Mathf.Lerp(gearboxVoice.pitch, pitch, smoothing);
    }

    void PlayShift()
    {
        AudioClip clip = shiftClips[nextShiftClip];
        nextShiftClip = (nextShiftClip + 1) % shiftClips.Length;
        if (!isActiveAndEnabled || clip == null) return;
        shiftVoice.volume = PresentationSettings.GearboxVolume;
        if (shiftVoice.volume > 0f)
            shiftVoice.PlayOneShot(clip, Mathf.Clamp01(shiftVolume * gearboxPerspective));
    }

    void OnDestroy()
    {
        if (car != null && shiftVoice != null) car.GearEngaged -= PlayShift;
    }

    public int GetActiveIndex() => lower;
    public float GetActiveVolume() => voices != null && voices.Length > 0 ? voices[lower].volume : 0f;
    public float GetFadingVolume() => voices != null && voices.Length > 1 ? voices[upper].volume : 0f;
    public bool IsCrossfading() => blend > 0.02f && blend < 0.98f;
}
