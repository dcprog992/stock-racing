using UnityEngine;
using UnityEngine.UI;

public sealed class RaceReadouts
{
    readonly RectTransform parent;
    readonly MobileButtonLayout[] parts = new MobileButtonLayout[5];
    readonly Vector2[] defaults = {
        new(0, 5), new(22, -24), new(20, -176), new(-26, -120), new(-30, -271)
    };
    readonly Font medium = Resources.Load<Font>("ExoSemi");
    readonly Font heavy = Resources.Load<Font>("ExoHeavy");
    readonly Color muted = new Color32(205, 209, 218, 228);
    readonly Text lap, position, time, best, last;
    readonly RaceConditionGraphic condition;
    int previousLap = -1, previousPlace = -1, previousField = -1;
    double previousBest = -1, previousLast = -1;
    float fuel = 1;
    readonly System.Collections.Generic.List<(Text label,string ru,string en)> captions = new(5);
    bool english = L10n.English;

    public RaceReadouts(RectTransform parent, SpeedwayRace race)
    {
        this.parent = parent;
        var car = race ? race.car : null;
        var holder = Section(0, "speed", new Vector2(273, 182));
        var dial = Child(holder, "Tachometer", Vector2.zero, new Vector2(420,280));
        dial.anchorMin = dial.anchorMax = dial.pivot = new Vector2(.5f,0);
        dial.localScale = Vector3.one * .65f;
        RaceDial.Build(dial, car);
        var order = Section(1, "laps", new Vector2(152, 134));
        Caption(order, "КРУГ", "LAP", 0);
        lap = Label(order, 16, 36, 34, true);
        Separator(order, 64);
        Caption(order, "ПОЗ.", "POS", 70);
        position = Label(order, 16, 106, 34, true);

        var map = Section(2, "route", new Vector2(214, 214));
        if (race) race.gameObject.AddComponent<TrackMinimap>().InitializePanel(map, car);
        else TrackMinimap.Preview(map);

        var clock = Section(3, "times", new Vector2(158, 148));
        Caption(clock, "ВРЕМЯ", "TIME", 0);
        time = Label(clock, 9, 33, 25, true);
        Separator(clock, 53);
        Caption(clock, "ЛУЧШИЙ", "BEST", 57);
        best = Label(clock, 10, 87, 19, false);
        Separator(clock, 103);
        Caption(clock, "ПРОШЛЫЙ", "LAST", 107);
        last = Label(clock, 10, 137, 19, false);

        var status = Section(4, "condition", new Vector2(154, 126));
        var drawing = Child(status, "Fuel, coolant and damage", Vector2.zero, status.sizeDelta);
        drawing.anchorMin = drawing.anchorMax = drawing.pivot = Vector2.one * .5f;
        condition = drawing.gameObject.AddComponent<RaceConditionGraphic>();
        condition.raycastTarget = false;
        if (!race)
        {
            Show(1, 2, 2, 8, 42.317, 0, 0);
            condition.Sample();
        }
    }

    RectTransform Section(int index, string id, Vector2 size)
    {
        var anchor = index == 0 ? new Vector2(.5f, 0) :
                     index == 1 || index == 2 ? Vector2.up : Vector2.one;
        var slot = HudLayout.Slot(parent, id, anchor, defaults[index], size);
        var image = slot.gameObject.AddComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = MobileControls.Editing;
        parts[index] = slot.GetComponent<MobileButtonLayout>();
        return slot;
    }

    static RectTransform Child(RectTransform parent, string name, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    Text Label(RectTransform panel, float x, float y, int size, bool bright)
    {
        var r = Child(panel, "Readout", new Vector2(x, -y + size * .72f),
            new Vector2(panel.sizeDelta.x - x, size * 1.44f));
        var label = r.gameObject.AddComponent<Text>();
        label.font = bright ? heavy : medium;
        label.fontSize = size;
        label.fontStyle = FontStyle.Italic;
        label.supportRichText = true;
        label.color = bright ? Color.white : muted;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.alignment = TextAnchor.MiddleLeft;
        label.raycastTarget = false;
        var shade = label.gameObject.AddComponent<Shadow>();
        shade.effectColor = new Color(0,0,0,.92f);
        shade.effectDistance = new Vector2(1.2f,-1.7f);
        label.gameObject.AddComponent<LocalizedText>().UserContent = true;
        return label;
    }

    void Caption(RectTransform panel, string ru, string en, float y)
    {
        var label = Label(panel, panel.sizeDelta.x > 154 ? 11 : 17, y + 8, 15, false);
        captions.Add((label,ru,en));
        label.text = HudLayout.T(ru, en);
    }

    static void Separator(RectTransform parent, float y)
    {
        var line = Child(parent, "Separator", new Vector2(5,-y), new Vector2(parent.sizeDelta.x-10,1.3f));
        var graphic = line.gameObject.AddComponent<Image>();
        graphic.raycastTarget = false;
        graphic.color = new Color(1,1,1,.43f);
        var shade = line.gameObject.AddComponent<Shadow>();
        shade.effectDistance = new Vector2(0,-1);
    }

    static string Fraction(int current, int total) =>
        current + "<color=#B4B8C2D9><size=24> / " + total + "</size></color>";

    public void Show(int current, int laps, int place, int field, double elapsed, double fastest, double previous)
    {
        if (english != L10n.English)
        {
            english = L10n.English;
            foreach (var item in captions) item.label.text = english ? item.en : item.ru;
        }
        if (current != previousLap)
        {
            previousLap = current;
            lap.text = Fraction(current, laps);
        }
        if (place != previousPlace || field != previousField)
        {
            previousPlace = place;
            previousField = field;
            position.fontSize = field > 0 ? 34 : 21;
            position.text = field > 0 ? Fraction(place, field) : HudLayout.T("ПРИЗРАК", "GHOST");
        }
        time.text = SpeedwayRace.FormatTime(elapsed);
        if (fastest != previousBest) { best.text = SpeedwayRace.FormatTime(fastest); previousBest = fastest; }
        if (previous != previousLast) { last.text = SpeedwayRace.FormatTime(previous); previousLast = previous; }
    }

    public void UpdateCondition(CarController car, bool driving)
    {
        // Display estimate only. A 75 L tank and load-dependent burn in litres per hour.
        if (driving)
        {
            float load = car.GetThrottle() * Mathf.Clamp01(car.GetRPM() / Mathf.Max(1f, car.maxEngineRPM));
            fuel = Mathf.Max(0, fuel - (3f + 165f * load) * Time.deltaTime / (3600f * 75f));
        }
        condition.Read(car, fuel);
    }

    public void Arrange(bool manual, bool staging)
    {
        var part = parts[0];
        var dial = (RectTransform)part.transform;
        var point = part.SavedPosition;
        float scale = part.Scale;
        float width = parent.rect.width;
        float height = parent.rect.height;
        if (width <= 0 || height <= 0) return;
        // Only shrink the centred dial on tablets where the clutch would cover it.
        if (manual && point == defaults[0] && Mathf.Approximately(scale, 1f))
            scale = Mathf.Clamp((width - 2f * 555f * (900f / 1080f)) / dial.sizeDelta.x, .5f, 1f);
        float half = dial.sizeDelta.x * scale * .5f;
        float limit = Mathf.Max(0, width * .5f - half);
        point.x = Mathf.Clamp(point.x, -limit, limit);
        // Keep the original Start button in place. Drop back to the saved Y at green.
        if (staging && Mathf.Abs(point.x) < 96 + half)
        {
            bool aboveShifter = manual && point == defaults[0] && width * .5f - half < 725f * (900f / 1080f);
            point.y = Mathf.Max(point.y, aboveShifter ? 298 : 122);
        }
        point.y = Mathf.Clamp(point.y, 0, Mathf.Max(0, height - dial.sizeDelta.y * scale));
        if (dial.anchoredPosition != point) dial.anchoredPosition = point;
        if (dial.localScale.x != scale) dial.localScale = Vector3.one * scale;
    }
}