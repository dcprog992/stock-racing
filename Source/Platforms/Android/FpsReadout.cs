using UnityEngine;
using UnityEngine.UI;

public sealed class FpsReadout : MonoBehaviour
{
    RectTransform safe;
    Text label;
    RectTransform box;
    SpeedwayRace race;
    double start;
    int frames;

    void Start()
    {
        race = FindAnyObjectByType<SpeedwayRace>();
    }

    void CreateLabel()
    {
        var root = new GameObject("FPS", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(transform,false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 95;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.matchWidthOrHeight = 1;

        safe = new GameObject("Safe area",typeof(RectTransform)).GetComponent<RectTransform>();
        safe.SetParent(root.transform,false);
        safe.offsetMin = safe.offsetMax = Vector2.zero;
        var panel = new GameObject("Frame rate",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        panel.raycastTarget = false;
        panel.color = new Color32(9,12,16,190);
        box = panel.rectTransform;
        box.SetParent(safe,false);
        box.anchorMin = box.anchorMax = box.pivot = Vector2.one;
        box.sizeDelta = new Vector2(108,34);
        label = new GameObject("Measured FPS",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
        label.rectTransform.SetParent(box,false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.font = Resources.Load<Font>("ExoSemi");
        label.fontSize = 25;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = "— FPS";
    }

    void LateUpdate()
    {
        if (!GameGraphics.ShowFps)
        {
            if (safe && safe.gameObject.activeSelf)
            {
                safe.gameObject.SetActive(false);
                start = 0;
            }
            return;
        }
        if (!safe) CreateLabel();
        if (!safe.gameObject.activeSelf) safe.gameObject.SetActive(true);
        HudLayout.SafeArea(safe);
        bool driving = race && race.GameplayVisible && !race.IsPaused && !race.HasFinished;
        box.anchoredPosition =
            driving ? new Vector2(-494,-34) : new Vector2(-12,-130);

        double now = Time.realtimeSinceStartupAsDouble;
        if (start == 0 || now-start > 2)
        {
            start = now;
            frames = 0;
            label.text = "— FPS";
            return;
        }
        frames++;
        if (now-start < .5) return;
        label.text = Mathf.RoundToInt((float)(frames/(now-start))) + " FPS";
        start = now;
        frames = 0;
    }
}
