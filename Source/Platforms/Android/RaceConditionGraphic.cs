using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class RaceConditionGraphic : MaskableGraphic
{
    static readonly Color32 Ink = new(9,12,16,197);
    static readonly Color32 White = new(244,246,250,255);
    static readonly Color32 Grey = new(192,197,208,238);
    static readonly Color32 Line = new(152,159,172,212);
    static readonly Color32 Alert = new(255,176,35,255);
    static readonly Color32 Red = new(249,56,61,255);
    int fuel = 100, heat = 50;
    Color32 coolant = White;
    readonly Color32[] zones = { Line,Line,Line,Line };
    int missing;
    VertexHelper mesh;

    public void Sample() { fuel = 68; heat = 43; SetVerticesDirty(); }

    static Color32 Severity(float amount) => amount > .6f ? Red : amount > .18f ? Alert : Line;

    public void Read(CarController car, float fraction)
    {
        var damage = car.Damage;
        if (!damage) return;
        var settings = damage.Settings;
        float temp = damage.EngineTemperature;
        int targetFuel = Mathf.RoundToInt(fraction * 100);
        int targetHeat = Mathf.RoundToInt(100 * Mathf.InverseLerp(45, settings.criticalTemperature, temp));
        Color32 tint = temp >= settings.criticalTemperature ? Red : temp >= settings.warningTemperature ? Alert : White;
        int lost = 0;
        for (int i = 0; i < 4; ++i) if (car.WheelDetached(i)) lost |= 1 << i;
        Color32 front = Severity(damage.Front), rear = Severity(damage.Rear);
        Color32 left = Severity(damage.Left), right = Severity(damage.Right);
        if (targetFuel == fuel && targetHeat == heat && tint.g == coolant.g && missing == lost &&
            front.g == zones[0].g && rear.g == zones[1].g && left.g == zones[2].g && right.g == zones[3].g) return;
        fuel = targetFuel; heat = targetHeat; coolant = tint; missing = lost;
        zones[0] = front; zones[1] = rear; zones[2] = left; zones[3] = right;
        SetVerticesDirty();
    }

    // Design units run from the top left of the 154 x 126 region.
    static Vector2 P(float x, float y) => new(x - 77, 63 - y);
    void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
    {
        int n = mesh.currentVertCount;
        mesh.AddVert(a, color, Vector2.zero); mesh.AddVert(b, color, Vector2.zero);
        mesh.AddVert(c, color, Vector2.zero); mesh.AddVert(d, color, Vector2.zero);
        mesh.AddTriangle(n,n+1,n+2); mesh.AddTriangle(n,n+2,n+3);
    }
    void Stroke(float x, float y, float u, float v, float width, Color32 color)
    {
        Vector2 a = P(x,y), b = P(u,v);
        Vector2 tangent = (b-a).normalized;
        Vector2 side = new Vector2(-tangent.y,tangent.x) * (.5f * width);
        a -= .45f * tangent; b += .45f * tangent;
        Quad(a+side,b+side,b-side,a-side,color);
    }

    void Bar(float y, int value, Color32 color)
    {
        Stroke(60,y,146,y,12,Line);
        Stroke(60,y,146,y,10,Ink);
        if (value > 0) Stroke(61,y,61+84*value/100f,y,8,color);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        mesh = vh;
        Stroke(10,9,3,28,1.4f,Line);
        Stroke(3,28,0,49,1.4f,Line);
        // Pump, window, hose.
        Stroke(36,5,36,21,11,Grey);
        Stroke(36,7,36,12,7,Ink);
        Stroke(29,21,43,21,2,Grey);
        Stroke(41,13,44,13,1.9f,Grey);
        Stroke(44,13,44,19,1.9f,Grey);
        Stroke(44,19,47,19,1.9f,Grey);
        Stroke(47,19,47,9,1.9f,Grey);
        Stroke(47,9,43,5,1.9f,Grey);
        Bar(13, fuel, fuel < 10 ? Red : fuel < 20 ? Alert : White);
        // Coolant temperature.
        Stroke(37,31,37,42,2.7f,Grey);
        Stroke(37,40,37,43,6,Grey);
        for (int i=0; i<3; ++i) Stroke(38,31+i*3,42,31+i*3,1.3f,Grey);
        for (int i=0; i<6; ++i)
            Stroke(27+i*3.5f,45+i%2*1.6f,30.5f+i*3.5f,45+(1-i%2)*1.6f,1.8f,Grey);
        Bar(39, heat, coolant);

        // Outline of the car. Four independent damage zones and wheel attachment states.
        const float cx=101;
        Quad(P(cx-15,62),P(cx+15,62),P(cx+15,118),P(cx-15,118),Ink);
        Stroke(cx-10,59,cx+10,59,2,zones[0]);
        Stroke(cx-10,121,cx+10,121,2,zones[1]);
        for (int side=0; side<2; ++side)
        {
            float s = side==0 ? -1 : 1;
            var flank = zones[2+side];
            Stroke(cx+s*10,59,cx+s*16,64,2,zones[0]);
            Stroke(cx+s*16,64,cx+s*17,78,2,zones[0]);
            Stroke(cx+s*17,78,cx+s*17,109,2,flank);
            Stroke(cx+s*17,109,cx+s*15,117,2,zones[1]);
            Stroke(cx+s*15,117,cx+s*10,121,2,zones[1]);
            Stroke(cx+s*16,81,cx+s*22,83,2,flank);
            Stroke(cx+s*14,75,cx+s*10,86,1.4f,Line);
            Stroke(cx+s*10,86,cx+s*10,104,1.4f,Line);
            Stroke(cx+s*10,104,cx+s*13,112,1.4f,Line);
            Stroke(cx+s*14,75,cx,72,1.5f,Line);
            Stroke(cx+s*10,86,cx,84,1.5f,Line);
            Stroke(cx+s*10,104,cx,105,1.5f,Line);
            Stroke(cx+s*13,112,cx,114,1.5f,Line);
            for (int axle=0; axle<2; ++axle)
            {
                float x=cx+s*31, y=71+39*axle;
                Stroke(x,y-10,x,y+10,12,Ink);
                if ((missing & (1 << (axle*2+side))) == 0)
                    Stroke(x,y-9,x,y+9,10,Grey);
                else
                {
                    Stroke(x-4,y-8,x+4,y+8,2.7f,Red);
                    Stroke(x-4,y+8,x+4,y-8,2.7f,Red);
                }
            }
        }
        mesh = null;
    }
}
