using System;
using System.Collections.Generic;
using UnityEngine;

public static class StickerFonts
{
    public static readonly string[] Names={"Exo 2","Russo One","Lobster","PT Mono",
        "Pacifico","Pirata One","Bangers","EMILIO 19","EMILIO 20","NORWESTER","Audiowide","Liberation Sans"};
    static readonly string[] Paths={"ExoHeavy","Stickers/RussoOne","Stickers/Lobster","Stickers/PTMono",
        "Stickers/Pacifico","Stickers/PirataOne","Stickers/Bangers","Stickers/Emilio19",
        "Stickers/Emilio20","Stickers/Norwester","Stickers/Audiowide","Stickers/LiberationSans"};
    static readonly Font[] cache=new Font[Paths.Length];
    public static Font Get(int index)
    {
        if(!cache[index])cache[index]=Resources.Load<Font>(Paths[index]);
        return cache[index];
    }
    public static FontStyle Style(int index)=>index==0?FontStyle.Italic:FontStyle.Normal;
    public static Font ForText(int index,string value)
    {
        var face=Get(index);
        if(!string.IsNullOrEmpty(value))
            foreach(char c in value)
            {
                // Unity may report glyphs from the system font, which varies by phone.
                if(index>=5 && index<=10 && (c>='\u0400' && c<='\u04ff' || c=='№'))
                    return Get(index==5?2:index==6 || index==9?0:index==7 || index==8?3:1);
                if(!face.HasCharacter(c))return Get(11);
            }
        return face;
    }
    public static bool Allows(char c)=>c>=' ' && c<='~' || c>='А' && c<='я' || "ЁёІіЇїЄєҐґ№".Contains(c);
    public static string Clean(string value)
    {
        if(string.IsNullOrEmpty(value))return "";
        var text=new System.Text.StringBuilder(24);
        foreach(char c in value)
        {
            if(Allows(c))text.Append(c);
            if(text.Length==24)break;
        }
        return text.ToString();
    }
}

[Serializable]
public sealed class Sticker
{
    public int zone,kind,font;
    public string text="";
    public Color32 ink=new Color32(255,255,255,255);
    public float scale=1,angle,scaleX=1,scaleY=1;
    // Preserve the effective size of old saves, which combined two multipliers.
    public const float MinAxis=.015f,MaxAxis=32f;
    public Vector2 Dimensions=>new Vector2(scale*scaleX,scale*scaleY);
    public bool bold,italic,legacyGroup;
    public FontStyle Style=>bold ? (italic?FontStyle.BoldAndItalic:FontStyle.Bold)
                                 : (italic?FontStyle.Italic:FontStyle.Normal);
    // Offsets are measured in metres on the selected panel, with +X to the viewer's right.
    public Vector2 position;
    public Sticker Copy()=>(Sticker)MemberwiseClone();
    public void Move(Vector2 point)
    {
        var limit=zone<2 ? new Vector2(2.66f,1.0f) :
            zone==2 ? new Vector2(1.10f,2.66f) : new Vector2(1.30f,.65f);
        position=Vector2.Min(limit,Vector2.Max(-limit,point));
    }
}

[Serializable]
public sealed class CarStickers
{
    public const int Limit=48;
    public bool livery;
    public int version;
    public List<Sticker> layers=new();
    static string Key(int id)=>"StockRacing.Stickers."+id;

    public static CarStickers Read(int id)
    {
        string json=PlayerPrefs.GetString(Key(id),"");
        if(string.IsNullOrEmpty(json))return new CarStickers();
        CarStickers result;
        try {result=JsonUtility.FromJson<CarStickers>(json);}
        catch(ArgumentException){return new CarStickers();}
        if(result?.layers==null)return new CarStickers();
        bool legacy=result.version<2;
        result.layers.RemoveAll(s=>s==null || s.zone<0 || s.zone>(result.version<3?3:4) || s.kind<0 || s.kind>6 ||
            !float.IsFinite(s.angle) || !float.IsFinite(s.scale) || !float.IsFinite(s.position.sqrMagnitude));
        if(result.layers.Count>Limit)result.layers.RemoveRange(Limit,result.layers.Count-Limit);
        foreach(var s in result.layers)
        {
            if(legacy)
            {
                s.scaleX=s.scaleY=1;
                s.italic=s.font==0;
                // Preserve existing three-stripe groups as one legacy layer.
                s.legacyGroup=s.kind==5;
            }
            s.scale=Mathf.Clamp(s.scale,.15f,2.5f);
            float ReadAxis(float axis)=>float.IsFinite(axis) && axis>0
                ?Mathf.Clamp(axis,Sticker.MinAxis/s.scale,Sticker.MaxAxis/s.scale):1;
            s.scaleX=ReadAxis(s.scaleX);
            s.scaleY=ReadAxis(s.scaleY);
            if(result.version<3 && s.zone>=2)
            {
                s.position.y+=s.zone==2?-1.67f:.32f;
                s.zone=2;
            }
            s.Move(s.position);
            s.angle=Mathf.Clamp(s.angle,-180,180);
            s.font=Mathf.Clamp(s.font,0,StickerFonts.Names.Length-1);
            s.text=StickerFonts.Clean(s.text);
            s.ink.a=255;
        }
        return result;
    }
    public void Store(int id)
    {
        version=3;
        layers.RemoveAll(s=>s.kind==6 && string.IsNullOrWhiteSpace(s.text));
        if(layers.Count==0 && !livery)PlayerPrefs.DeleteKey(Key(id));
        else PlayerPrefs.SetString(Key(id),JsonUtility.ToJson(this));
    }
}
