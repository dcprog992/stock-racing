using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class EconomyIcon
{
    // Assets/Resources/UI/CurrencyIcon.png, Texture Type Sprite, Sprite Mode Single.
    // Keep a single square sprite over the original texture; the file itself is unmodified.
    static Sprite coin;
    static Sprite Load()
    {
        if (coin) return coin;
        var source = Resources.Load<Sprite>("UI/CurrencyIcon");
        if (!source) return null;
        var texture = source.texture;
        if (Mathf.Abs((float)texture.width / texture.height - 1.5f) > .02f) return coin = source;
        // The SR ring is centred at (761,507) from the top left on the 1536 x 1024 canvas.
        float side = texture.height * (804f / 1024f);
        var area = new Rect(texture.width * (761f / 1536f) - side * .5f,
                            texture.height * (517f / 1024f) - side * .5f, side, side);
        coin = Sprite.Create(texture, area, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        return coin;
    }

    internal static bool Add(Transform parent, float x, float y, float right, float top)
    {
        var sprite = Load();
        if (!sprite) return false;
        var image = new GameObject("Currency", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        var r = image.rectTransform;
        r.SetParent(parent, false);
        r.anchorMin = new Vector2(x, y);
        r.anchorMax = new Vector2(right, top);
        r.offsetMin = r.offsetMax = Vector2.zero;
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return true;
    }
}

public sealed partial class GameMenu
{
    readonly GarageCatalog quote = new();
    GridGraphic checkout;
    TextMeshProUGUI checkoutTitle, checkoutCost, balanceNote;
    bool committing;
    int shownCost, shownItems, shownCars, shownBalance;

    TextMeshProUGUI garageBalance;
    TextMeshProUGUI InlineFunds(Transform holder)
    {
        bool icon = EconomyIcon.Add(holder, 0, .13f, .32f, .87f);
        var amount = Type(holder, PlayerWallet.Balance.ToString() + (icon ? "" : " SR"), 32,
            icon ? .34f : 0f, .07f, 1, .93f, Gold, true, TextAlignmentOptions.Left);
        amount.fontSizeMin = 11;
        amount.overflowMode = TextOverflowModes.Ellipsis;
        return amount;
    }

    void BuildGarageCheckout(GridGraphic apply)
    {
        checkout = apply;
        var line = Rect(page,"Driver and funds",.458f,.908f,.608f,.976f);
        string name = string.IsNullOrWhiteSpace(DriverGarage.Nick) ? HudLayout.T("ВЫ","YOU") : DriverGarage.Nick;
        var nick = Type(line,"",24,0,.03f,.477f,.97f,White,true,TextAlignmentOptions.Right);
        nick.richText = false;
        nick.overflowMode = TextOverflowModes.Ellipsis;
        nick.text = name;
        garageBalance=InlineFunds(Rect(line,"Garage funds",.498f,0,1,1));
        balanceNote = Type(page,"",18,.722f,.871f,.985f,.895f,Silver,true,TextAlignmentOptions.Right);
        checkoutTitle = Type(apply.transform, "", 29, .025f, 0, .975f, 1, BoothInk, true);
        checkoutCost = Type(apply.transform, "", 32, .025f, .02f, .975f, .56f, BoothInk, true);
        shownCost = -1;
    }

    // Rebuild from final drafts, not the history of clicks. Visit() always loads the layers.
    void UpdateQuote()
    {
        quote.Clear();
        for (int id = 0; id < boothDrafts.Length; ++id)
            quote.QuoteCar(id, boothDrafts[id], rimDrafts[id], tireDrafts[id],
                           spoilerDrafts[id], kitDrafts[id], stickerDrafts[id]);

        int balance = PlayerWallet.Balance;
        if (shownCost == quote.Total && shownItems == quote.Items &&
            shownCars == quote.Cars && shownBalance == balance) return;
        shownCost = quote.Total;
        shownItems = quote.Items;
        shownCars = quote.Cars;
        shownBalance = balance;
        bool paid = shownCost > 0;
        bool enough = shownCost <= balance;
        var title = checkoutTitle.rectTransform;
        title.anchorMin = new Vector2(.025f, paid ? .51f : 0f);
        checkoutTitle.fontSizeMax = paid ? 23 : 29;
        checkoutTitle.text = paid ? HudLayout.T("КУПИТЬ ЗА", "BUY FOR") : boothTab==6 ? HudLayout.T("ГОТОВО","DONE") : HudLayout.T("УСТАНОВИТЬ", "EQUIP");
        if (shownCars > 1) checkoutTitle.text = HudLayout.T("АВТО ", "CARS ") + shownCars +
            HudLayout.T("  /  КУПИТЬ", "  /  BUY");
        checkoutCost.text = paid ? shownCost + " SR" : "";
        checkout.GetComponent<Button>().interactable = enough;
        balanceNote.color = enough ? Silver : (Color)new Color32(255,129,104,255);
        if (!enough)
            balanceNote.text = HudLayout.T("НЕ ХВАТАЕТ ", "SHORT BY ") + (shownCost - balance) + " SR";
        else
            balanceNote.text = "";
    }
}
