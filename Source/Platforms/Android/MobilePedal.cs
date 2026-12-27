using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class MobilePedal : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IInitializePotentialDragHandler, IDragHandler, IEndDragHandler
{
    readonly HashSet<int> touches = new();
    RectTransform area;
    Image surface, fill;
    Color rest;
    bool gas, analog;
    int? finger;
    float startY;

    public void Initialize(bool accelerator)
    {
        gas = accelerator;
        area = (RectTransform)transform;
        surface = GetComponent<Image>();
        rest = surface.color;
        var icon = transform.Find("Icon").GetComponent<Image>();
        var overlay = new GameObject("Pressure", typeof(RectTransform), typeof(Image));
        fill = overlay.GetComponent<Image>();
        var r = fill.rectTransform;
        r.SetParent(icon.transform, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        fill.sprite = icon.sprite;
        fill.preserveAspect = true;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Vertical;
        fill.fillOrigin = (int)Image.OriginVertical.Bottom;
        fill.color = gas ? new Color32(255,195,22,255) : new Color32(255,96,63,255);
        fill.fillAmount = 0;
        fill.raycastTarget = false;
        ReadMode();
    }

    // The driving surface is re-enabled after leaving settings or the layout editor.
    void OnEnable()
    {
        if (area) ReadMode();
    }

    void ReadMode()
    {
        analog = gas ? DrivingSettings.AnalogGas : DrivingSettings.AnalogBrake;
        fill.enabled = analog;
    }

    public void OnInitializePotentialDrag(PointerEventData e)
    {
        if (analog && !MobileControls.Editing) e.useDragThreshold = false;
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (MobileControls.Editing || finger.HasValue) return;
        if (touches.Count == 0) ReadMode();
        if (!analog)
        {
            touches.Add(e.pointerId);
            Apply(1);
            return;
        }
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var local)) return;
        finger = e.pointerId;
        startY = local.y;
        e.useDragThreshold = false;
        Apply(0);
    }

    public void OnDrag(PointerEventData e)
    {
        if (MobileControls.Editing || finger != e.pointerId) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var local)) return;
        // The finger stays captured beyond the icon. Travel follows its saved HUD scale.
        float distance = Mathf.Max(1f, area.rect.height * .75f);
        Apply(Mathf.Clamp01((local.y - startY) / distance));
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (finger == e.pointerId || (touches.Remove(e.pointerId) && touches.Count == 0)) Cancel();
    }

    public void OnEndDrag(PointerEventData e) => OnPointerUp(e);

    void Apply(float pressure)
    {
        if (gas) MobileDriveInput.SetThrottle(pressure);
        else MobileDriveInput.SetBrake(pressure);
        fill.fillAmount = pressure;
        surface.color = analog ? Color.Lerp(rest, new Color(fill.color.r,fill.color.g,fill.color.b,.32f), pressure)
                               : pressure > 0 ? (Color)new Color32(65,160,165,190) : rest;
    }

    public void Cancel()
    {
        finger = null;
        touches.Clear();
        if (fill) Apply(0);
    }

    void OnDisable() => Cancel();
}
