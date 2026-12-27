using UnityEngine;
using TMPro;

public static class GridType
{
    static TMP_FontAsset heavy,regular;
    public static TMP_FontAsset Face(bool bold)
    {
        ref TMP_FontAsset face = ref (bold ? ref heavy : ref regular);
        if(!face)
        {
            var font=Resources.Load<Font>(bold?"ExoHeavy":"ExoSemi");
            face=TMP_FontAsset.CreateFontAsset(font,78,8,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,1024,1024);
            face.name=font.name+" Grid";
        }
        return face;
    }
}

