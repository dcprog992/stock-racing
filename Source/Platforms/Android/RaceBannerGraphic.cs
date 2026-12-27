using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class RaceBannerGraphic : MaskableGraphic
{
    public enum Event { Draft, Slingshot, NearMiss, Bump }

    static readonly Color32 Gold = new(255, 191, 18, 255);
    static readonly Color32 Track = new(51, 61, 75, 255);
    static readonly Color32 FaceTop = new(35, 44, 61, 255), FaceBottom = new(9, 14, 24, 255);
    static readonly Color32 EdgeTop = new(116, 129, 150, 255), EdgeBottom = new(56, 68, 85, 255);
    const float Height = 134, Skew = .31f;

    Image symbol;
    VertexHelper mesh;
    Vector2 origin;
    float scale;

    public void SetEvent(Event kind)
    {
        if (!symbol)
        {
            var box = new GameObject("Maneuver",typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(transform,false);
            box.anchorMin = box.anchorMax = new Vector2(1,.5f);
            box.anchoredPosition = new Vector2(-53,3);
            box.sizeDelta = new Vector2(53,53);
            symbol = RaceArt.Place(box,RaceArt.Icon.Draft);
        }
        symbol.sprite = RaceArt.Get((RaceArt.Icon)((int)RaceArt.Icon.Draft + (int)kind));
        symbol.enabled = symbol.sprite;
    }

    // SVG coordinates relative to the plate's top left corner, then to the icon.
    Vector2 P(float x, float y) => origin + new Vector2(x - Skew * y, -y) * scale;
    void Vertex(Vector2 p, Color32 tint) => mesh.AddVert(P(p.x, p.y), tint, Vector4.zero);

    void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 tint)
    {
        int i = mesh.currentVertCount;
        Vertex(a, tint); Vertex(b, tint); Vertex(c, tint); Vertex(d, tint);
        mesh.AddTriangle(i, i + 1, i + 2);
        mesh.AddTriangle(i, i + 2, i + 3);
    }

    void Mark(Vector2 a, Vector2 b, Vector2 c, Vector2 d) => Quad(a, b, c, d, Gold);

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        if (r.height <= 0 || r.width < 5 * r.height) return;
        mesh = vh;
        scale = r.height / Height;
        float width = r.width / scale - Skew * Height;
        origin = new Vector2(r.xMin + Skew * r.height, r.yMax);
        Plate(width);
        for (int x = 18; x <= 66; x += 24)
            Mark(new(x, 13), new(x + 17, 13), new(x + 17, 110), new(x, 110));
        Quad(new(18, 119), new(width - 18, 119), new(width - 18, 126), new(18, 126), Track);

        mesh = null;
    }

    void Plate(float width)
    {
        // Share the boundary, but keep the rim and face colours separate.
        const int steps = 4, count = 4 * (steps + 1);
        Vertex(new(width * .5f, Height * .5f), Color32.Lerp(FaceTop, FaceBottom, .5f));
        for (int i = 0; i < count; ++i)
        {
            int corner = i / (steps + 1);
            float angle = (corner - 1 + (i % (steps + 1)) / (float)steps) * Mathf.PI * .5f;
            Vector2 centre = new(corner < 2 ? width - 8 : 8, corner == 0 || corner == 3 ? 8 : Height - 8);
            Vector2 normal = new(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 outer = centre + normal * 8, inner = centre + normal * 5.5f;
            Vertex(inner, Color32.Lerp(FaceTop, FaceBottom, inner.y / Height));
            Vertex(inner, Color32.Lerp(EdgeTop, EdgeBottom, inner.y / Height));
            Vertex(outer, Color32.Lerp(EdgeTop, EdgeBottom, outer.y / Height));
        }
        for (int i = 0; i < count; ++i)
        {
            int a = 1 + 3 * i, b = 1 + 3 * ((i + 1) % count);
            mesh.AddTriangle(0, a, b);
            mesh.AddTriangle(a + 1, a + 2, b + 2);
            mesh.AddTriangle(a + 1, b + 2, b + 1);
        }
    }


}
