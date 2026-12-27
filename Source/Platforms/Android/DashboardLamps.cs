using UnityEngine;
using UnityEngine.UI;

public sealed class DashboardLamps : MonoBehaviour
{
    static readonly Color Idle = new Color32(169, 177, 186, 184);
    static readonly Color Amber = new Color32(255, 176, 22, 255);
    static readonly Color Critical = new Color32(255, 82, 43, 255);
    static readonly string[] Names = { "Check Engine", "TCS", "ESP", "ABS" };

    readonly RawImage[] lamps = new RawImage[4];
    CarController car;

    // A null controller is the static preview in the HUD editor.
    public static void Build(RectTransform strip, CarController controller)
    {
        var atlas = Resources.Load<Texture2D>("InstrumentLamps");
        if (!atlas)
        {
            Debug.LogError("Missing Resources/InstrumentLamps", strip);
            return;
        }

        var display = strip.gameObject.AddComponent<DashboardLamps>();
        for (int i = 0; i < display.lamps.Length; i++)
        {
            var item = new GameObject(Names[i], typeof(RectTransform), typeof(RawImage));
            item.layer = strip.gameObject.layer;
            var lamp = item.GetComponent<RawImage>();
            var rect = lamp.rectTransform;
            rect.SetParent(strip, false);
            rect.anchorMin = new Vector2(i * .25f, 0f);
            rect.anchorMax = new Vector2((i + 1) * .25f, 1f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            lamp.raycastTarget = false;
            lamp.texture = atlas;
            // Each padded 128-square cell has a centered 128 x 86 display area.
            lamp.uvRect = new Rect(i * .25f, 21f / 128f, .25f, 86f / 128f);
            lamp.color = Idle;
            display.lamps[i] = lamp;
        }
        display.car = controller;
        if (controller) display.Refresh();
        else display.enabled = false;
    }

    void OnEnable() { if (car) Refresh(); }
    void LateUpdate() { if (car) Refresh(); }

    void Refresh()
    {
        float now = Time.time;
        lamps[0].color = EngineLight(car.Damage);
        lamps[1].color = car.TcsEnabled && Flash(car.TcsActivity, now) ? Amber : Idle;
        lamps[2].color = car.EspEnabled && Flash(car.EspActivity, now) ? Amber : Idle;
        lamps[3].color = car.AbsEnabled && Flash(car.AbsActivity, now) ? Amber : Idle;
    }

    static bool Flash(CarController.AssistActivity activity, float now)
    {
        // Use the physics event as phase zero, even when switching cameras mid-flash.
        return activity.Seen && now - activity.Last <= CarController.AssistActivity.Hold &&
            Mathf.Repeat(Mathf.Max(0f, now - activity.Started), .36f) < .20f;
    }

    static Color EngineLight(VehicleDamage damage)
    {
        if (!damage) return Idle;
        var settings = damage.Settings;
        float health = damage.EngineHealth;
        float temperature = damage.EngineTemperature;
        if (damage.Burning || health <= settings.smokeHealthThreshold || temperature >= settings.criticalTemperature)
            return Critical;
        return health <= .85f || temperature >= settings.warningTemperature ? Amber : Idle;
    }
}
