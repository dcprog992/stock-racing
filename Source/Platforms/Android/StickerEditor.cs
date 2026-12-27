using System.Collections.Generic;
using UnityEngine;

public sealed partial class GameMenu
{
    readonly int?[] tireDrafts=new int?[DriverGarage.Names.Length];
    readonly CarStickers[] stickerDrafts=new CarStickers[DriverGarage.Names.Length];
    List<Sticker> zoneLayers=>stickerDrafts[boothCar].layers;
    int stickerIndex,pendingKind=-1;
    Sticker draggedSticker;
    Vector2 grip;
    int StickerCount=>zoneLayers.Count;
    Sticker CurrentSticker=>pendingKind<0 && stickerIndex>=0 && stickerIndex<StickerCount ? zoneLayers[stickerIndex]:null;

    void LoadLayers()
    {
        pendingKind=-1;
        draggedSticker=null;
        stickerIndex=StickerCount-1;
    }
    void SelectSticker(int index)
    {
        if(index<0 || index>=StickerCount)return;
        pendingKind=-1;
        stickerIndex=index;
        RenderChoice();
    }
    void CancelPlacement()
    {
        pendingKind=-1;
        RenderChoice();
    }
    void AddSticker(int kind)
    {
        if(pendingKind==kind){CancelPlacement();return;}
        if(Full())return;
        pendingKind=kind;
        draggedSticker=null;
        RenderChoice();
    }
    bool Full()
    {
        if(StickerCount<CarStickers.Limit)return false;
        BoothToast(L10n.English?"48 LAYERS PER CAR":"ДО 48 СЛОЁВ НА МАШИНУ");
        return true;
    }
    int LayerAt(int face,Vector2 point)
    {
        for(int i=StickerCount-1;i>=0;i--)
        {
            var layer=zoneLayers[i];
            if(layer.zone!=face)continue;
            var d=Quaternion.Euler(0,0,-layer.angle)*(Vector3)(point-layer.position);
            float sx=layer.scale*layer.scaleX,sy=layer.scale*layer.scaleY;
            const float pad=.035f;
            if(layer.kind==6)
            {
                float w=Mathf.Min(.76f,.145f*Mathf.Max(1,layer.text.Length));
                if(Mathf.Abs(d.x)<=w*sx+pad && Mathf.Abs(d.y)<=.155f*sy+pad)return i;
                continue;
            }
            float x=d.x/(.23f*sx),y=d.y/(.23f*sy);
            float tolerance=pad/(.23f*sx);
            if(Mathf.Abs(d.y)>.23f*sy+pad)continue;
            if(layer.kind==5 && !layer.legacyGroup)
            {
                if(Mathf.Abs(x-y*.57f)<=.29f+tolerance)return i;
                continue;
            }
            if(layer.kind==2)
            {
                // Padding a compressed ellipse must not extend its long axis by metres.
                float u=d.x/(.23f*sx+pad),v=d.y/(.23f*sy+pad);
                if(u*u+v*v<=1)return i;
                continue;
            }
            if(layer.kind==1 && Mathf.Abs(x)>.5f-y*.577f+tolerance)continue;
            if(Mathf.Abs(x)<=(layer.legacyGroup?1.22f:1)+tolerance)return i;
        }
        return -1;
    }
    void TapBody(Vector2 finger)
    {
        if(boothTab!=3 || showroom.Loading)return;
        if(!showroom.BodyHit(finger,out int face,out var point))
        {
            if(pendingKind>=0)BoothToast(L10n.English?"TAP THE PAINTED BODY":"КОСНИСЬ ОКРАШЕННОЙ ЧАСТИ");
            return;
        }
        if(pendingKind<0){SelectSticker(LayerAt(face,point));return;}
        int kind=pendingKind;
        string text=StickerFonts.Clean(DriverGarage.Nick);
        if(string.IsNullOrWhiteSpace(text))text=L10n.English?"DRIVER":"ПИЛОТ";
        var item=new Sticker{kind=kind,zone=face,text=kind==6?text:"",italic=kind==6,angle=showroom.StickerAngle(face)};
        Color baseColor=boothLivery?(Color)RaceLivery.Primary[boothCar]:boothPaint.Paint;
        if(baseColor.grayscale>.74f)item.ink=BoothColors[5];
        item.Move(point);
        InsertSticker(item);
    }
    bool GrabSticker(Vector2 finger)
    {
        draggedSticker=null;
        if(pendingKind>=0 || StickerCount==0 || !showroom.BodyHit(finger,out var face,out var point))return false;
        int hit=LayerAt(face,point);
        if(hit<0)return false;
        if(hit!=stickerIndex)SelectSticker(hit);
        draggedSticker=CurrentSticker;
        grip=draggedSticker.position-point;
        return true;
    }
    void MoveSticker(Vector2 finger)
    {
        if(draggedSticker==null || CurrentSticker!=draggedSticker ||
            !showroom.BodyHit(finger,out var face,out var point))return;
        if(face!=draggedSticker.zone)
        {
            draggedSticker.zone=face;
            grip=Vector2.zero;
        }
        draggedSticker.Move(point+grip);
        showroom.PreviewStickers(stickerDrafts[boothCar]);
    }
    void DuplicateSticker()
    {
        if(CurrentSticker==null || Full())return;
        var copy=CurrentSticker.Copy();
        float shift=copy.position.x>0?-.2f:.2f;
        copy.Move(copy.position+new Vector2(shift,.07f));
        InsertSticker(copy);
    }
    void InsertSticker(Sticker layer)
    {
        pendingKind=-1;
        zoneLayers.Add(layer);
        stickerIndex=StickerCount-1;
        UpdateSticker();
    }
    void DeleteSticker()
    {
        if(CurrentSticker==null)return;
        zoneLayers.RemoveAt(stickerIndex);
        stickerIndex=Mathf.Min(stickerIndex,StickerCount-1);
        UpdateSticker();
    }
    void SetStickerText(string value)
    {
        if(CurrentSticker?.kind!=6)return;
        CurrentSticker.text=StickerFonts.Clean(value);
        UpdateSticker();
    }
    void SetStickerFont(int index)
    {
        if(CurrentSticker?.kind!=6)return;
        CurrentSticker.font=index;
        CurrentSticker.italic=StickerFonts.Style(index)==FontStyle.Italic;
        UpdateSticker();
    }
    void ToggleStickerItalic()
    {
        if(CurrentSticker?.kind!=6)return;
        CurrentSticker.italic=!CurrentSticker.italic;
        UpdateSticker();
    }
    void ToggleStickerBold()
    {
        if(CurrentSticker?.kind!=6)return;
        CurrentSticker.bold=!CurrentSticker.bold;
        UpdateSticker();
    }
    StickerHandle activeHandle;
    void BindScaleHandle(RectTransform hit,int axis)
    {
        var handle=hit.gameObject.AddComponent<StickerHandle>();
        handle.axis=(StickerHandle.Axis)axis;
        handle.activeColor=BoothGold;
        handle.capture=()=>{
            if(activeHandle || CurrentSticker==null)return null;
            activeHandle=handle;
            return CurrentSticker;
        };
        handle.preview=layer=>showroom.PreviewStickers(stickerDrafts[boothCar]);
        handle.release=()=>activeHandle=null;
    }
    void SetStickerAngle(float value)
    {
        if(CurrentSticker==null)return;
        CurrentSticker.angle=Mathf.Round(value);
        UpdateSticker();
    }
    void UpdateSticker()
    {
        showroom.PreviewStickers(stickerDrafts[boothCar]);
        RenderChoice();
    }
}
