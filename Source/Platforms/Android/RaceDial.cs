using UnityEngine;
using UnityEngine.UI;

// The race and the layout editor supply the same 420 x 280 draggable slot.
public sealed class RaceDial : MonoBehaviour
{
    const float CentreX = 210, CentreY = 203;
    static readonly string[] Numbers = MakeNumbers();
    CarController car;
    RectTransform needle;
    Text speed, units, gear;
    Image draft;
    float dialRpm, lastRpm = -1;
    int lastSpeed = -1, lastGear = -1;
    string lastUnits;

    // Keep integer formatting off the frame loop, including changes in speed.
    static string[] MakeNumbers()
    {
        var strings = new string[1000];
        for (int i = 0; i < strings.Length; i++) strings[i] = i.ToString();
        return strings;
    }

    public static RaceDial Build(RectTransform parent, CarController car)
    {
        var dial = parent.gameObject.AddComponent<RaceDial>();
        dial.car = car;
        dial.Create(parent);
        dial.enabled = car != null;
        return dial;
    }

    void Create(RectTransform parent)
    {
        var heavy = Resources.Load<Font>("ExoHeavy");
        var semi = Resources.Load<Font>("ExoSemi");
        int scale = car ? Mathf.Clamp(Mathf.CeilToInt(car.maxEngineRPM / 1000f), 8, 9) : 9;
        dialRpm = 1000f * scale;
        float shift = car ? car.autoUpshiftRPM : 7800;
        float red = Mathf.Clamp(shift / dialRpm, .76f, .94f);

        RectTransform Place(string name, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, -y);
            return rect;
        }

        Text Label(string name, string value, Font face, int size, float x, float y, float width, Color tint)
        {
            var rect = Place(name, x, y - .045f * size, width, size * 1.25f);
            var text = rect.gameObject.AddComponent<Text>();
            text.raycastTarget = false;
            text.font = face;
            text.fontSize = size;
            text.fontStyle = FontStyle.Italic;
            text.alignment = TextAnchor.MiddleCenter;
            text.alignByGeometry = true;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = tint;
            text.text = value;
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(2, 4, 8, 205);
            shadow.effectDistance = size >= 40 ? new Vector2(1.5f, -2.5f) : new Vector2(1, -1.5f);
            return text;
        }

        var scaleFrame = Place("Dial scale", CentreX, CentreY, 420, 280);
        scaleFrame.pivot = new Vector2(.5f, 1 - CentreY / 280);
        var art = scaleFrame.gameObject.AddComponent<RaceDialScale>();
        art.raycastTarget = false;
        art.Divisions = scale;
        art.Shift = red;

        // Rotation around the right edge moves just the pointer, never the printed scale.
        needle = Place("RPM needle", CentreX, CentreY, 203, 12);
        needle.pivot = new Vector2(1, .5f);
        needle.gameObject.AddComponent<RaceDialPointer>().raycastTarget = false;
        for (int i = 0; i <= scale; i++)
        {
            float t = (float)i / scale;
            Vector2 point = RaceDialScale.Direction(t) * 167;
            float y = Mathf.Min(CentreY - point.y, 198);
            Color32 tint = t >= red - .10f ? new Color32(255, 67, 74, 255) : new Color32(242, 244, 249, 255);
            Label("RPM " + i, Numbers[i], heavy, 18, CentreX + point.x, y, 28, tint);
        }

        speed = Label("Speed readout", "0", heavy, 74, CentreX, 112, 200, Color.white);
        lastUnits = SpeedUnits.Label;
        units = Label("Speed unit", lastUnits, semi, 19, CentreX, 154, 120, new Color32(182, 187, 195, 235));
        units.gameObject.AddComponent<LocalizedText>();
        gear = Label("Gear", "1", heavy, 47, CentreX, 210, 94, Color.white);
        DashboardLamps.Build(Place("Dashboard lamps", CentreX, 256, 180, 30), car);
        draft = Place("Draft", CentreX, 275, 180, 3).gameObject.AddComponent<Image>();
        draft.raycastTarget = false;
        draft.rectTransform.pivot = new Vector2(0,.5f);
        draft.rectTransform.anchoredPosition -= Vector2.right * 90f;
        draft.color = Color.clear;
        Display(car ? 0 : 142, car ? 1 : 4, car ? 0 : 5700);
    }

    void LateUpdate()
    {
        if (!car) return;
        Display(Mathf.RoundToInt(SpeedUnits.Display(car.GetSpeedKmh())),
            car.InReverse ? 0 : car.GetGear(), car.GetRPM());
        string label = SpeedUnits.Label;
        if (lastUnits != label) units.text = lastUnits = label;
        float amount = car.Aerodynamics ? car.Aerodynamics.EffectiveDraft : 0;
        draft.rectTransform.sizeDelta = new Vector2(180*Mathf.Clamp01(amount),4);
        draft.color = car.PackEffects && car.PackEffects.SlingReady ? new Color32(255,195,34,255) : new Color32(104,218,250,232);
    }

    void Display(int number, int selected, float rpm)
    {
        if (number != lastSpeed)
        {
            lastSpeed = number;
            speed.text = Numbers[Mathf.Clamp(number, 0, Numbers.Length - 1)];
        }
        if (selected != lastGear)
        {
            lastGear = selected;
            gear.text = selected == 0 ? "R" : Numbers[selected];
        }
        if (rpm == lastRpm) return;
        lastRpm = rpm;
        needle.localRotation = Quaternion.Euler(0, 0, -180 * Mathf.Clamp01(rpm / dialRpm));
    }
}

[RequireComponent(typeof(CanvasRenderer))]
public sealed class RaceDialPointer : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var dark = new Color32(39, 3, 8, 190);
        void Edge(float y, Color32 outer, Color32 inner)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(new Vector2(-198, y), outer, Vector2.zero);
            mesh.AddVert(new Vector2(-137, y * .72f), inner, Vector2.zero);
            if (i == 0) return;
            mesh.AddTriangle(i - 2, i, i + 1);
            mesh.AddTriangle(i + 1, i - 1, i - 2);
        }
        Edge(-3.3f, Color.clear, Color.clear);
        Edge(-2.2f, dark, dark);
        Edge(-1.6f, new Color32(255, 40, 58, 255), new Color32(201, 49, 56, 205));
        Edge(1.1f, new Color32(255, 77, 80, 255), new Color32(245, 69, 72, 218));
        Edge(1.8f, new Color32(255, 48, 64, 255), new Color32(222, 52, 59, 195));
        Edge(2.4f, dark, dark);
        Edge(3.2f, Color.clear, Color.clear);
    }
}

// Coordinates are relative to the centre of the semicircle. The face is a single
// static mesh, with a soft fringe on the arc and on the finer printed strokes.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class RaceDialScale : MaskableGraphic
{
    public int Divisions = 9;
    public float Shift = .8667f;
    static readonly Color32 Glass = new(7, 10, 15, 151);
    static readonly Color32 Edge = new(8, 10, 15, 191);
    static readonly Color32 Clear = new(8, 10, 15, 0);
    VertexHelper mesh;

    public static Vector2 Direction(float t)
    {
        float angle = t * Mathf.PI;
        return new Vector2(-Mathf.Cos(angle), Mathf.Sin(angle));
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        mesh = vh;
        Arc();
        BaseShade();
        Ticks();
        GearFrame();
        mesh = null;
    }

    void Vertex(Vector2 p, Color32 c) => mesh.AddVert(p, c, Vector2.zero);

    // Join adjacent cross sections without duplicating their edge vertices.
    void Join(int count)
    {
        int start = mesh.currentVertCount - 2 * count;
        for (int i = start; i < start + count - 1; i++)
        {
            mesh.AddTriangle(i, i + count, i + 1);
            mesh.AddTriangle(i + 1, i + count, i + count + 1);
        }
    }

    void Arc()
    {
        const int steps = 128, section = 12;
        Vertex(Vector2.zero, Glass);
        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            Vector2 d = Direction(t);
            float heat = Mathf.InverseLerp(Shift - .23f, Shift + .01f, t);
            float flare = Mathf.InverseLerp(Shift - .12f, Shift + .035f, t);
            var band = Color32.Lerp(new Color32(48, 51, 60, 211), new Color32(93, 26, 31, 222), heat);
            band = Color32.Lerp(band, new Color32(196, 27, 38, 243), flare);
            var rim = Color32.Lerp(new Color32(55, 58, 68, 182), new Color32(111, 18, 27, 184), heat);
            int first = mesh.currentVertCount;
            Vertex(d * 156, Glass);
            Vertex(d * 182, Edge);
            Vertex(d * 183, band);
            Vertex(d * 193, band);
            Vertex(d * 194, Color32.Lerp(band, new Color32(235, 231, 234, 241), .19f));
            Vertex(d * 194.8f, Edge);
            Vertex(d * 197.5f, Edge);
            Vertex(d * 198.2f, rim);
            Vertex(d * 201.5f, rim);
            Vertex(d * 202, new Color32(5, 6, 9, 126));
            Vertex(d * 202.5f, new Color32(5, 6, 9, 55));
            Vertex(d * 203, Clear);
            if (i == 0) continue;
            mesh.AddTriangle(0, first - section, first);
            Join(section);
        }
    }

    void BaseShade()
    {
        // Continue the translucent glass below the dial and feather it out
        // around the gear and lamps, without adding a rectangular background.
        void Row(float y, float core, float shoulder, float edge, Color32 mid, Color32 side)
        {
            Vertex(new Vector2(-edge, y), Clear);
            Vertex(new Vector2(-shoulder, y), side);
            Vertex(new Vector2(-core, y), mid);
            Vertex(new Vector2(core, y), mid);
            Vertex(new Vector2(shoulder, y), side);
            Vertex(new Vector2(edge, y), Clear);
            if (y != 0) Join(6);
        }
        Row(0, 156, 182, 203, Glass, Edge);
        Row(-8, 141, 174, 202, Glass, new Color32(7, 10, 15, 89));
        Row(-21, 74, 103, 169, Glass, new Color32(7, 10, 15, 64));
        Row(-40, 75, 96, 123, new Color32(7, 10, 15, 180), new Color32(7, 10, 15, 130));
        Row(-62, 77, 95, 117, Edge, new Color32(7, 10, 15, 113));
        Row(-77, 77, 95, 112, Clear, Clear);
    }

    void Stroke(Vector2 a, Vector2 b, float width, Color32 start, Color32 end)
    {
        Vector2 normal = Vector2.Perpendicular((b - a).normalized);
        Vector2 core = normal * (width * .5f);
        Vector2 fringe = core + normal * .8f;
        Color32 left = start, right = end;
        left.a = right.a = 0;
        Vertex(a - fringe, left); Vertex(a - core, start);
        Vertex(a + core, start); Vertex(a + fringe, left);
        Vertex(b - fringe, right); Vertex(b - core, end);
        Vertex(b + core, end); Vertex(b + fringe, right);
        Join(4);
    }

    void Ticks()
    {
        int count = Divisions * 10;
        for (int i = 0; i <= count; i++)
        {
            float t = i / (float)count;
            Vector2 d = Direction(t);
            bool major = i % 10 == 0, medium = i % 5 == 0;
            float heat = Mathf.InverseLerp(Shift - .2f, Shift - .09f, t);
            var tint = Color32.Lerp(new Color32(237, 241, 250, 255), new Color32(255, 54, 63, 255), heat);
            if (major)
            {
                Stroke(d * 178, d * 194, 2.5f, tint, tint);
            }
            else
            {
                tint.a = (byte)(medium ? 97 : 42);
                var inside = tint;
                inside.a = (byte)(medium ? 62 : 10);
                Stroke(d * (medium ? 183 : 185), d * 194, medium ? 1f : .45f, inside, tint);
            }
        }
    }

    void GearFrame()
    {
        var rim = new Color32(117, 121, 132, 174);
        var tint = new Color32(3, 5, 9, 90);
        var centre = new Vector2(0, -7);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var tip = centre + new Vector2(sign * 70, 0);
            var top = centre + new Vector2(sign * 52, 27);
            var bottom = centre + new Vector2(sign * 52, -27);
            int first = mesh.currentVertCount;
            Vertex(centre + Vector2.up * 27, tint);
            Vertex(top, tint);
            Vertex(tip, tint);
            Vertex(bottom, tint);
            Vertex(centre - Vector2.up * 27, tint);
            for (int i = 1; i < 4; i++) mesh.AddTriangle(first, first + i, first + i + 1);
            Stroke(top, tip, 1, rim, rim);
            Stroke(tip, bottom, 1, rim, rim);
            Stroke(tip, centre + new Vector2(sign * 196, 0), 1.65f, rim, new Color32(117, 121, 132, 0));
        }
        Stroke(new Vector2(-52, 20), new Vector2(52, 20), 1, rim, rim);
        Stroke(new Vector2(-52, -34), new Vector2(52, -34), 1, rim, rim);
    }
}
