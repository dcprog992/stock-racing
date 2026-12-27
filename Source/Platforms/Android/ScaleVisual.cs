using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Art=BoothGraphic.Part;
using Mark=GridGraphic.Symbol;

public sealed partial class GameMenu
{
    BoothGraphic scaleSymbol;
    TextMeshProUGUI scaleText,scaleTextShade;

    void BuildScaleVisual(RectTransform host)
    {
        var ink=new Color32(5,8,13,215);
        void Shade(Graphic symbol,bool rotated=false)
        {
            var shade=symbol.gameObject.AddComponent<Shadow>();
            shade.effectColor=ink;
            shade.effectDistance=rotated?new Vector2(2,1.5f):new Vector2(1.5f,-2);
        }
        var guides=Rect(host,"Scale guides",0,0,1,1).gameObject.AddComponent<ScaleVisual>();
        guides.raycastTarget=false;
        Shade(guides);
        var hub=Rect(host,"Scale symbol",.087f,.567f,.433f,.913f);
        scaleSymbol=BoothArt(hub,Art.Vinyl,BoothGold,.218f,.218f,.782f,.782f);
        Shade(scaleSymbol);
        scaleTextShade=Type(hub,"T",78,.16f,.16f,.84f,.84f,ink,true);
        scaleTextShade.rectTransform.anchoredPosition=new Vector2(1.5f,-2);
        scaleText=Type(hub,"T",78,.16f,.16f,.84f,.84f,BoothGold,true);
        scaleText.fontStyle=scaleTextShade.fontStyle=FontStyles.Italic;
        scaleText.enabled=scaleTextShade.enabled=false;

        void Handle(string name,int axis,Art icon,float x,float y)
        {
            const float radius=.136f;
            // The touch target stays large while the visible arrow takes only half its width.
            var face=Shape(host,Mark.Card,Color.clear,x-radius,y-radius,x+radius,y+radius);
            face.name=name;
            face.raycastTarget=true;
            var arrow=BoothArt(face.transform,icon,White,.2365f,.2365f,.7635f,.7635f);
            if(axis==2)arrow.rectTransform.localRotation=Quaternion.Euler(0,0,-90);
            Shade(arrow,axis==2);
            BindScaleHandle(face.rectTransform,axis);
        }

        Handle("Sticker X",0,Art.Width,.74f,.74f);
        Handle("Sticker Y",1,Art.Height,.26f,.26f);
        Handle("Sticker scale",2,Art.Scale,.64f,.36f);
    }

    void RefreshScaleVisual(Sticker sticker)
    {
        bool text=sticker.kind==6;
        scaleText.enabled=scaleTextShade.enabled=text;
        scaleSymbol.enabled=!text;
        if(text || scaleSymbol.part==StickerSymbols[sticker.kind])return;
        scaleSymbol.part=StickerSymbols[sticker.kind];
        scaleSymbol.SetVerticesDirty();
    }
}

// Draw the rails in panel space so the diagonal meets the handle on narrow screens too.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ScaleVisual : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect bounds=rectTransform.rect;
        float size=Mathf.Min(bounds.width,bounds.height);
        if(size<=0)return;
        Vector2 At(float x,float y)=>bounds.min+Vector2.Scale(bounds.size,new Vector2(x,y));
        Vector2 hub=At(.26f,.74f);
        void Guide(Vector2 end)
        {
            var direction=(end-hub).normalized;
            var start=hub+direction*(.116f*size);
            var normal=Vector2.Perpendicular(direction)*(.0038f*size);
            int first=mesh.currentVertCount;
            var bright=new Color32(236,240,246,196);
            var dim=new Color32(226,233,242,118);
            mesh.AddVert(start-normal,bright,Vector2.zero);
            mesh.AddVert(start+normal,bright,Vector2.zero);
            mesh.AddVert(end+normal,dim,Vector2.zero);
            mesh.AddVert(end-normal,dim,Vector2.zero);
            mesh.AddTriangle(first,first+1,first+2);
            mesh.AddTriangle(first+2,first+3,first);
        }
        Guide(At(.626f,.74f));
        Guide(At(.26f,.374f));
        Guide(At(.558f,.442f));
    }
}
