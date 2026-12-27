using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class FirstRaceGuide : MonoBehaviour
{
    const string Key = "StockRacing.FirstRaceGuide.v1";
    const int Done = 1, DraftOnly = 2;
    public static bool Pending => PlayerPrefs.GetInt(Key, 0) != Done;
    SpeedwayRace race;
    SpeedwayOpponent grid;
    DraftSurfaceIndicator wake;
    RectTransform area, row, hand, accelerator, brake, start;
    RectTransform[] topControls;
    readonly Vector3[] corners = new Vector3[4];
    TextMeshProUGUI caption, skipLabel;
    Camera view;
    float elapsed, staging, draftSeen, exitTip, bonusTip;
    bool ready, resumeDraft;
    enum Tip { None, GridGas, Box, Reverse, Start, RaceGas, Draft }
    Tip pointing, waiting;
    int acknowledged;
    RectTransform layer;
    Image shade;
    TextMeshProUGUI tapLabel;

    static string T(string ru, string en) => HudLayout.T(ru,en);

    public static void Attach(SpeedwayRace race, RectTransform area, Transform controls)
    {
        if (!Pending || !race) return;
        var guide = area.gameObject.AddComponent<FirstRaceGuide>();
        guide.race = race;
        guide.area = area;
        guide.accelerator = (RectTransform)controls.Find("Accelerator");
        guide.brake = (RectTransform)controls.Find("Brake");
        guide.start = (RectTransform)controls.Find("Start countdown");
        guide.resumeDraft = PlayerPrefs.GetInt(Key,0) == DraftOnly;
        guide.topControls = new[] { (RectTransform)controls.Find("Transmission"),
            (RectTransform)controls.Find("Camera"), (RectTransform)controls.Find("Settings"),
            (RectTransform)controls.Find("Pause") };
        race.GuideOnGrid = !guide.resumeDraft;
    }

    static RectTransform Box(Transform parent, string name, float width, float height)
    {
        var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        rect.sizeDelta = new Vector2(width,height);
        return rect;
    }

    static TextMeshProUGUI Label(RectTransform parent, float from, float to, Color color)
    {
        var rect = Box(parent,"Text",0,0);
        rect.anchorMin = new Vector2(from,0);
        rect.anchorMax = new Vector2(to,1);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = GridType.Face(true);
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.enableAutoSizing = true;
        label.fontSizeMax = 25;
        label.fontSizeMin = 16;
        label.raycastTarget = false;
        return label;
    }

    void Build()
    {
        grid = race.GetComponent<SpeedwayOpponent>();
        wake = race.GetComponent<DraftSurfaceIndicator>();
        view = Camera.main;
        // Keep the glove and text together above every HUD canvas, including FPS.
        layer = Box(area,"Guide overlay",0,0);
        layer.pivot = area.pivot;
        layer.anchorMin = Vector2.zero;
        layer.anchorMax = Vector2.one;
        layer.offsetMin = layer.offsetMax = Vector2.zero;
        var canvas = layer.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 96;
        layer.gameObject.AddComponent<GraphicRaycaster>();
        var veil = Box(layer,"Guide dimmer",0,0);
        // Also cover the margins outside the phone's safe area.
        veil.anchorMin = -Vector2.one;
        veil.anchorMax = 2 * Vector2.one;
        shade = veil.gameObject.AddComponent<Image>();
        shade.color = new Color32(0,0,0,206);
        shade.raycastTarget = false;
        row = Box(layer,"Coach",810,74);
        var backdrop = row.gameObject.AddComponent<Image>();
        backdrop.color = new Color32(9,14,22,247);
        backdrop.raycastTarget = false;
        caption = Label(row,.02f,.795f,Color.white);
        var skip = Box(row,"Skip",0,0);
        skip.anchorMin = new Vector2(.8f,0);
        skip.anchorMax = Vector2.one;
        var target = skip.gameObject.AddComponent<Image>();
        target.color = new Color32(255,195,25,32);
        skip.gameObject.AddComponent<Button>().targetGraphic = target;
        skip.GetComponent<Button>().onClick.AddListener(Complete);
        skipLabel = Label(skip,.035f,.965f,new Color32(255,197,35,255));
        var tap = Box(row,"Continue hint",0,43);
        tap.anchorMin = new Vector2(.15f,0);
        tap.anchorMax = new Vector2(.85f,0);
        tap.anchoredPosition = new Vector2(0,-21.5f);
        var strip = tap.gameObject.AddComponent<Image>();
        strip.color = backdrop.color;
        strip.raycastTarget = false;
        tapLabel = Label(tap,.02f,.98f,new Color32(255,215,100,255));
        hand = Box(layer,"Point",76,114);
        RaceArt.Place(hand,RaceArt.Icon.Hand);
        // Project both the 3D target and moved controls into the same local space.
        hand.anchorMin = hand.anchorMax = area.pivot;
        hand.pivot = new Vector2(.435f,.996f);
        ready = true;
    }

    void Complete() => Close(Done);

    void Close(int progress)
    {
        race.GuideOnGrid = false;
        PlayerPrefs.SetInt(Key,progress);
        PlayerPrefs.Save();
        if (layer) Destroy(layer.gameObject);
        enabled = false;
    }

    void OnDisable()
    {
        if (race) race.HoldForGuide(false);
        if (layer) layer.gameObject.SetActive(false);
    }

    static bool Pressed()
    {
        if (Input.anyKeyDown) return true;
        for (int i=0; i<Input.touchCount; i++)
            if (Input.GetTouch(i).phase == TouchPhase.Began) return true;
        return false;
    }

    void Acknowledge()
    {
        acknowledged |= 1 << (int)waiting;
        waiting = Tip.None;
        race.HoldForGuide(false);
    }

    void ShowLesson(bool visible)
    {
        layer.gameObject.SetActive(visible);
        waiting = visible && (acknowledged & (1 << (int)pointing)) == 0 ? pointing : Tip.None;
        bool focus = waiting != Tip.None;
        race.HoldForGuide(focus);
        shade.gameObject.SetActive(focus);
        hand.gameObject.SetActive(focus);
        tapLabel.transform.parent.gameObject.SetActive(focus);
        if (focus) tapLabel.text = T("Коснись экрана, чтобы продолжить","Tap to continue");
    }

    void LateUpdate()
    {
        if (!race || race.IsReady || race.IsTraining) return;
        if (race.HasFinished) { Close(draftSeen >= 1.5f ? Done : DraftOnly); return; }
        if (!ready) Build();
        // The dimmer is transparent to input: a tap on a pedal or Start also operates it.
        if (waiting != Tip.None && Pressed()) Acknowledge();
        bool visible = !race.IsPaused && !MobileControls.Editing && !race.HudHidden &&
            ((race.IsStaging && !resumeDraft) || (race.RacingActive && !race.ShowingGreen && !race.Outside)) && !GameFlow.Loading;
        pointing = Tip.None;
        if (!visible || !grid)
        {
            ShowLesson(false);
            return;
        }
        skipLabel.text = T("ПРОПУСТИТЬ","SKIP");
        Arrange();
        if (race.IsStaging) GridLesson();
        else visible = DraftLesson();
        if (enabled) ShowLesson(visible);
    }

    void Arrange()
    {
        var bounds = area.rect;
        float y = race.IsStaging ? 180 : 68;
        float left = bounds.xMin + 235, right = bounds.xMax - 235;
        foreach (var control in topControls)
        {
            if (!control || !control.gameObject.activeInHierarchy) continue;
            control.GetWorldCorners(corners);
            float x0 = float.MaxValue, x1 = float.MinValue;
            float y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var corner in corners)
            {
                var p = area.InverseTransformPoint(corner);
                x0 = Mathf.Min(x0,p.x); x1 = Mathf.Max(x1,p.x);
                y0 = Mathf.Min(y0,p.y); y1 = Mathf.Max(y1,p.y);
            }
            if (y1 < bounds.yMax-y-45 || y0 > bounds.yMax-y+45) continue;
            if (x0+x1 > left+right) right = Mathf.Min(right,x0-16);
            else left = Mathf.Max(left,x1+16);
        }
        if (right-left < 460)
        {
            y = 188;
            left = bounds.xMin+245;
            right = bounds.xMax-245;
        }
        float width = Mathf.Min(810,right-left);
        float center = Mathf.Clamp(bounds.center.x,left+width*.5f,right-width*.5f);
        row.sizeDelta = new Vector2(width,74);
        row.anchoredPosition = new Vector2(center-bounds.center.x,bounds.height*.5f-y);
    }

    void GridLesson()
    {
        staging += Time.deltaTime;
        if (race.CanStart)
        {
            caption.text = T("Машина на месте. Нажми «Старт»","In position. Tap Start");
            Point(start,Tip.Start);
        }
        else if (grid.PlayerInSlot)
        {
            bool moving = race.car.GetSpeedKmh() > .43f;
            caption.text = moving ? T("Отпусти газ и остановись","Release the throttle and stop")
                                  : T("Подожди, пока соперники займут места","Wait for the other drivers");
        }
        else if (grid.MetresToSlot < -1.25f)
        {
            caption.text = T("Остановись. Снова нажми тормоз для заднего хода","Stop. Press brake again to reverse");
            Point(brake,Tip.Reverse);
        }
        else if (staging < 3 && grid.MetresToSlot > 4 && race.car.GetSpeedKmh() < 1)
        {
            caption.text = DrivingSettings.AnalogGas
                ? T("Проведи вверх по педали газа\nи заедь в жёлтую рамку","Slide up on the throttle\nto enter the yellow box")
                : T("Нажми на газ и заедь в жёлтую рамку","Press the throttle to enter the yellow box");
            Point(accelerator,Tip.GridGas);
        }
        else
        {
            caption.text = grid.MetresToSlot < 2.8f
                ? T("Выровняй машину в рамке и отпусти газ","Line up in the box and release the throttle")
                : T("Остановись ровно в жёлтой рамке","Stop inside the yellow box facing forward");
            Point(grid.PlayerTarget,Tip.Box);
        }
    }

    bool DraftLesson()
    {
        elapsed += Time.deltaTime;
        var aero = race.car.Aerodynamics;
        var pack = race.car.PackEffects;
        if (!resumeDraft && elapsed < 3)
        {
            caption.text = DrivingSettings.AnalogGas ? T("Веди палец вверх по газу","Slide up on the throttle")
                                                       : T("Удерживай газ для разгона","Hold the throttle to accelerate");
            Point(accelerator,Tip.RaceGas);
            return true;
        }

        bool drafting = aero && aero.Leader && aero.EffectiveDraft > .3f;
        if (draftSeen >= 1.5f)
        {
            if (pack && pack.SlingReady && exitTip < 3 && bonusTip == 0)
            {
                exitTip += Time.deltaTime;
                caption.text = T("Держи газ и сместись в сторону для рывка","Stay on the throttle and pull out to accelerate");
            }
            else
            {
                bonusTip += Time.deltaTime;
                caption.text = T("За чистые манёвры получишь бонус на финише","Clean moves earn a bonus at the finish");
                if (bonusTip > 3) { Complete(); return false; }
            }
        }
        else if (drafting)
        {
            draftSeen += Time.deltaTime;
            caption.text = T("Слипстрим! Меньше сопротивление — выше скорость","Slipstream! Less drag, more speed");
        }
        else
        {
            if ((resumeDraft || elapsed > 14) && !(wake && wake.Target)) return false;
            caption.text = T("Пристройся за соперником, чтобы набрать скорость","Follow a rival closely to gain speed");
            if (wake && wake.Target) Point(wake.Target.transform.position + Vector3.up*1.6f,Tip.Draft);
        }
        return true;
    }

    void Point(RectTransform control, Tip tip)
    {
        if (!control || !control.gameObject.activeInHierarchy) return;
        var top = control.TransformPoint(new Vector3(control.rect.center.x,control.rect.yMax,0));
        bool above = area.InverseTransformPoint(top).y < area.rect.yMax - 135;
        var edge = above ? top : control.TransformPoint(new Vector3(control.rect.center.x,control.rect.yMin,0));
        Place(layer.InverseTransformPoint(edge),above,tip);
    }

    void Point(Vector3 target, Tip tip)
    {
        if (!view) return;
        var screen = view.WorldToViewportPoint(target);
        screen.x *= Screen.width;
        screen.y *= Screen.height;
        if (screen.z <= 0 || !RectTransformUtility.ScreenPointToLocalPointInRectangle(area,screen,null,out var p)
            || !area.rect.Contains(p)) return;
        p.x = Mathf.Clamp(p.x, area.rect.xMin + 42, area.rect.xMax - 42);
        Place(p,p.y < area.rect.yMax - 220,tip);
    }

    void Place(Vector2 point, bool above, Tip tip)
    {
        pointing = tip;
        hand.localRotation = Quaternion.Euler(0,0,above ? 180 : 0);
        float offset = 12 + 6 * Mathf.Sin(Time.unscaledTime*6);
        hand.anchoredPosition = point + Vector2.up * (above ? offset : -offset);
    }
}
