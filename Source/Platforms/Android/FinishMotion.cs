using UnityEngine;

// Visuals only. SpeedwayRace has already settled the run and committed the new balance.
public sealed partial class SpeedwayFinishOverlay
{
    const float Launch = .50f, Interval = .072f, Duration = .82f;
    RectTransform hero, board, award, actions, prize, sourceCoin, targetCoin;
    FinishArtwork burst;
    Material trophy, glow;
    void OnDestroy()
    {
        if (trophy) Destroy(trophy);
        if (glow) Destroy(glow);
    }
    RectTransform[] coins;
    Vector2 origin, destination, boardRest;
    CanvasGroup heroFade, boardFade, prizeFade;
    int finishBalance, landed, displayed = -1;
    float elapsed, pulse;
    bool hasIcon, complete;

    void BuildFlight()
    {
        boardRest = board.anchoredPosition;
        heroFade = hero.gameObject.AddComponent<CanvasGroup>();
        boardFade = board.gameObject.AddComponent<CanvasGroup>();
        if (prize) prizeFade = prize.gameObject.AddComponent<CanvasGroup>();
        if (race.IsTraining || !hasIcon || race.Reward<=0)
        {
            ShowBalance(finishBalance);
            return;
        }
        // Both endpoints are centres expressed in the stage's top-left coordinate system.
        origin = hero.anchoredPosition - new Vector2(hero.sizeDelta.x,-hero.sizeDelta.y)*.5f
            + prize.anchoredPosition - new Vector2(prize.sizeDelta.x,-prize.sizeDelta.y)*.5f
            + sourceCoin.anchoredPosition;
        destination = targetCoin.anchoredPosition;
        int count = Mathf.Min(race.Reward, race.PlayerDNF ? 4 : Mathf.Clamp(5+race.Reward/30,5,10));
        coins = new RectTransform[count];
        for (int i=0;i<count;i++)
        {
            var coin = Box(stage,"Flying SR",0,0,49,49);
            EconomyIcon.Add(coin,0,0,1,1);
            coin.gameObject.SetActive(false);
            coins[i] = coin;
        }
        ShowBalance(finishBalance-race.Reward);
    }

    void ShowBalance(int value)
    {
        if (displayed == value) return;
        displayed = value;
        wallet.text = value.ToString() + (hasIcon ? "" : " SR");
    }

    static float Ease(float t)
    {
        float s = 1-Mathf.Clamp01(t);
        return 1-s*s*s;
    }

    void Animate()
    {
        if (complete) return;
        elapsed += Time.unscaledDeltaTime;
        float t = elapsed;
        curtain.alpha = Ease(t/.27f);
        float intro = Ease(t/.42f);
        hero.anchoredPosition = new Vector2(360-95*(1-intro),-435);
        heroFade.alpha = intro;
        float pop = Mathf.Clamp01((t-.05f)/.48f)-1;
        award.localScale = Vector3.one*(1+.58f*pop*pop*(3*pop+2));
        if (trophy && t - Time.unscaledDeltaTime < 1.3f)
            trophy.SetFloat("_Glint", Mathf.Lerp(-.6f,1.3f,(t-.4f)/.85f));
        if (burst) burst.Burst(Mathf.Clamp01((t-.12f)/1.31f));
        float reveal = Ease((t-.065f)/.38f);
        board.anchoredPosition = boardRest + Vector2.right*(68*(1-reveal));
        boardFade.alpha = reveal;
        if (rows != null && t-Time.unscaledDeltaTime < 1.15f)
        {
            for (int i=0;i<rows.Length;i++)
            {
                float show = Ease((t-.13f-i*.031f)/.26f);
                rows[i].group.alpha = show;
                rows[i].root.anchoredPosition = rows[i].home + Vector2.right*(48*(1-show));
            }
        }
        if (prize)
        {
            float show = Ease((t-.19f)/.30f);
            prize.localScale = Vector3.one*(.84f+.16f*show);
            prizeFade.alpha = show;
        }
        actions.anchoredPosition = new Vector2(362,-799-38*(1-Ease(t/.4f)));
        if (coins != null) Fly(t);
        complete = t>=2.28f;
    }

    // Curve around the text and across the gap above the standings.
    static Vector2 Arc(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float t)
    {
        float s = 1-t;
        return s*s*s*a + 3*s*s*t*b + 3*s*t*t*c + t*t*t*d;
    }

    void Fly(float now)
    {
        int arrived = landed;
        for (int i=landed;i<coins.Length;i++)
        {
            float u = (now-Launch-Interval*i)/Duration;
            if (u<0) break;
            var coin = coins[i];
            if (u>=1)
            {
                coin.gameObject.SetActive(false);
                arrived++;
                continue;
            }
            if (!coin.gameObject.activeSelf) coin.gameObject.SetActive(true);
            float lane = ((i*5)%7-3)*10;
            var bend = new Vector2(698+lane*.45f,-235+lane*.4f);
            Vector2 rail = new Vector2(900,-119);
            if (u < .40f)
                coin.anchoredPosition = Arc(origin,new Vector2(727+lane*.6f,-639),new Vector2(715+lane*.5f,-412),bend,u/.40f);
            else if (u < .64f)
                coin.anchoredPosition = Arc(bend,new Vector2(681+lane*.35f,-97),new Vector2(740,-119),rail,(u-.40f)/.24f);
            else
                coin.anchoredPosition = Arc(rail,new Vector2(1170,-120+lane*.05f),new Vector2(1370,-145),destination,(u-.64f)/.36f);
            float size = (.84f+.32f*Mathf.Sin(u*Mathf.PI)) * Mathf.Clamp01(u*9f);
            size *= 1-.19f*Mathf.Clamp01((u-.4f)/.15f);
            float turn = .32f+.68f*Mathf.Abs(Mathf.Cos(u*2*Mathf.PI));
            coin.localScale = new Vector3(size*turn,size,1);
            coin.localRotation = Quaternion.Euler(0,0,Mathf.Sin(u*6.28f)*(16+lane*.3f));
        }
        pulse = Mathf.Max(0,pulse-Time.unscaledDeltaTime*7);
        if (arrived != landed)
        {
            landed = arrived;
            // Each landing credits its share of the display, including any rounding remainder.
            ShowBalance(finishBalance-race.Reward+(int)((long)race.Reward*landed/coins.Length));
            if (Application.isPlaying) UiSounds.Slider(0);
            pulse = now<2.1f ? 1 : 0;
        }
        targetCoin.localScale = Vector3.one*(1+.19f*pulse);
        wallet.color = Color.Lerp(Gold,White,pulse);
    }
}
