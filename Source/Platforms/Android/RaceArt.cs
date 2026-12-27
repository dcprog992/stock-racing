using UnityEngine;
using UnityEngine.UI;

public static class RaceArt
{
    public enum Icon { Logo, Cup, Finish, Timer, Retirement, Hand, Vorlan, Kessler, Rivant, Senra, Priora, Draft, Slingshot, NearMiss, Bump }

    static readonly Sprite[] sprites = new Sprite[(int)Icon.Bump + 1];

    // The source atlases use top-left coordinates. Imported textures can be scaled by Android.
    static Sprite Slice(string name, int width, int height, int left, int top, int right, int bottom)
    {
        var texture = Resources.Load<Texture2D>("UI/" + name);
        if (!texture) return null;
        float sx = (float)texture.width / width;
        float sy = (float)texture.height / height;
        var rect = new Rect(left*sx, (height-bottom)*sy, (right-left)*sx, (bottom-top)*sy);
        return Sprite.Create(texture, rect, Vector2.one*.5f, 100, 0, SpriteMeshType.FullRect);
    }

    public static Sprite Get(Icon icon)
    {
        int i = (int)icon;
        if (sprites[i]) return sprites[i];
        sprites[i] = icon switch
        {
            Icon.Logo => Slice("StockRacingMark",1536,1024,16,408,1524,628),
            Icon.Cup => Slice("PodiumCup",1610,977,46,46,1564,950),
            Icon.Finish => Slice("FinishIcons",2172,724,46,70,708,690),
            Icon.Timer => Slice("FinishIcons",2172,724,785,4,1382,718),
            Icon.Retirement => Slice("FinishIcons",2172,724,1454,72,2124,688),
            Icon.Hand => Slice("TutorialGlove",1024,1536,0,0,1024,1536),
            Icon.Vorlan => Slice("CarBadges",2172,724,20,242,436,482),
            Icon.Kessler => Slice("CarBadges",2172,724,441,242,857,482),
            Icon.Rivant => Slice("CarBadges",2172,724,864,242,1280,482),
            Icon.Senra => Slice("CarBadges",2172,724,1304,242,1720,482),
            Icon.Priora => Slice("CarBadges",2172,724,1732,242,2148,482),
            Icon.Draft => Slice("RaceFeedbackAtlas",2,2,0,0,1,1),
            Icon.Slingshot => Slice("RaceFeedbackAtlas",2,2,1,0,2,1),
            Icon.NearMiss => Slice("RaceFeedbackAtlas",2,2,0,1,1,2),
            Icon.Bump => Slice("RaceFeedbackAtlas",2,2,1,1,2,2),
            _ => null
        };
        return sprites[i];
    }

    public static Image Place(RectTransform holder, Icon icon)
    {
        var image = holder.gameObject.AddComponent<Image>();
        image.sprite = Get(icon);
        image.enabled = image.sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }
}
