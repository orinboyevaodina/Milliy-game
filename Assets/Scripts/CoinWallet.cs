using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// "Tangalarim" oynasi. CoinWallet.Open() bilan istalgan sahnadan ochiladi.
// Ko'rinishi Sozlamalar oynasi bilan bir xil: o'sha karta, shriftlar, oltin sarlavha, naqsh,
// tugma rasmi va xiralashtirilgan Samarqand foni sahnadagi SettingsPanel'dan olinadi.
public class CoinWallet : MonoBehaviour
{
    static CoinWallet instance;

    public static void Open()
    {
        if (instance != null) return;
        instance = new GameObject("CoinWallet").AddComponent<CoinWallet>();
    }

    // Sozlamalar oynasidagi ranglar
    static readonly Color TitleGold = Hex("E8B84B");
    static readonly Color ButtonInk = Hex("0F2A4A");
    static readonly Color Turquoise = Hex("23A9B5");
    static readonly Color Gold = Hex("F2B33D");
    static readonly Color DarkGold = Hex("C98A1B");
    static readonly Color Pomegranate = Hex("C8343A");
    static readonly Color Orange = Hex("E8892B");
    static readonly Color Green = Hex("3E9B5A");
    static readonly Color Soft = new Color(1f, 1f, 1f, 0.75f);

    // Sozlamalardan olinadigan uslub
    Sprite cardSprite, ornamentSprite, buttonSprite;
    float cardPpum = 1f;
    TMP_FontAsset titleFont, bodyFont;
    Material titleMat, bodyMat;
    Texture2D backdropSource;

    Sprite sRound, sStar;
    RectTransform root, card, coinBig, hintBtn, toast, historyRoot;
    RawImage backdrop;
    TextMeshProUGUI balanceText, toastText;
    RectTransform[] animRows;
    int shownBalance;
    bool closing;

    void Start()
    {
        LoadTheme();
        Build();
        Coins.Changed += OnCoinsChanged;
        BackButton.Push(BackClose);
        StartCoroutine(Intro());
    }

    bool BackClose() { Close(); return true; }

    void OnDestroy()
    {
        Coins.Changed -= OnCoinsChanged;
        BackButton.Pop(BackClose);
        if (root != null) Destroy(root.gameObject);
        if (instance == this) instance = null;
    }

    void LoadTheme()
    {
        var sp = FindFirstObjectByType<SettingsPanel>();
        if (sp == null || sp.panel == null) return;
        var p = sp.panel.transform;

        var cardT = p.Find("card");
        if (cardT != null)
        {
            var img = cardT.GetComponent<Image>();
            if (img != null) { cardSprite = img.sprite; cardPpum = img.pixelsPerUnitMultiplier; }
            var orn = cardT.Find("SettingsTitle/ornament");
            if (orn != null && orn.GetComponent<Image>() != null) ornamentSprite = orn.GetComponent<Image>().sprite;
            var title = cardT.Find("SettingsTitle");
            if (title != null && title.GetComponent<TMP_Text>() != null)
            {
                titleFont = title.GetComponent<TMP_Text>().font;
                titleMat = title.GetComponent<TMP_Text>().fontSharedMaterial;
            }
            var btn = cardT.Find("CloseButton");
            if (btn != null)
            {
                if (btn.GetComponent<Image>() != null) buttonSprite = btn.GetComponent<Image>().sprite;
                var bt = btn.GetComponentInChildren<TMP_Text>();
                if (bt != null) { bodyFont = bt.font; bodyMat = bt.fontSharedMaterial; }
            }
        }
        var bb = p.GetComponentInChildren<BlurBackdrop>(true);
        if (bb != null) backdropSource = bb.source;
    }

    // ───────────────────────── Animatsiya ─────────────────────────
    IEnumerator Intro()
    {
        StartCoroutine(Tween(0.3f, t => backdrop.color = new Color(1, 1, 1, t)));
        yield return Tween(0.45f, t => card.localScale = Vector3.one * OutBack(t));
        StartCoroutine(SpinCoin());
        StartCoroutine(CountBalance(0, Coins.Balance, 0.8f));
        foreach (var r in animRows)
        {
            var rr = r;
            var target = rr.anchoredPosition;
            StartCoroutine(Tween(0.35f, t =>
            {
                rr.anchoredPosition = target + new Vector2((1f - OutCubic(t)) * 100f, 0);
                rr.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, OutBack(t));
            }));
            yield return Wait(0.05f);
        }
    }

    IEnumerator SpinCoin()
    {
        float t = 0;
        float y0 = coinBig.anchoredPosition.y;
        while (coinBig != null)
        {
            t += Time.unscaledDeltaTime;
            float phase = t % 3f;
            float sx = phase < 0.8f ? Mathf.Cos(phase / 0.8f * Mathf.PI * 2f) : 1f;
            coinBig.localScale = new Vector3(Mathf.Max(0.08f, Mathf.Abs(sx)), 1f, 1f);
            coinBig.anchoredPosition = new Vector2(coinBig.anchoredPosition.x, y0 + Mathf.Sin(t * 2f) * 5f);
            yield return null;
        }
    }

    IEnumerator CountBalance(int from, int to, float dur)
    {
        yield return Tween(dur, t =>
        {
            shownBalance = Mathf.RoundToInt(Mathf.Lerp(from, to, OutCubic(t)));
            balanceText.text = shownBalance.ToString();
            balanceText.rectTransform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(t * Mathf.PI));
        });
    }

    void OnCoinsChanged(int value)
    {
        StartCoroutine(CountBalance(shownBalance, value, 0.5f));
        RebuildHistory();
        UpdateHintButton();
    }

    public void Close()
    {
        if (closing) return;
        closing = true;
        StartCoroutine(Outro());
    }

    IEnumerator Outro()
    {
        var graphics = root.GetComponentsInChildren<Graphic>();
        var alphas = new float[graphics.Length];
        for (int i = 0; i < graphics.Length; i++) alphas[i] = graphics[i].color.a;
        yield return Tween(0.22f, t =>
        {
            card.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, t);
            for (int i = 0; i < graphics.Length; i++)
            {
                var c = graphics[i].color; c.a = alphas[i] * (1f - t); graphics[i].color = c;
            }
        });
        Destroy(gameObject);
    }

    void BuyHint()
    {
        if (Coins.BuyHint())
        {
            Achievements.Unlock("first_hint");
            ShowToast("+1 maslahat! Hozir sizda: " + Coins.Hints, Green);
            StartCoroutine(Punch(hintBtn));
        }
        else
        {
            ShowToast("Tanga yetarli emas. Level tugatib tanga yig'ing!", Pomegranate);
            StartCoroutine(Shake(hintBtn));
        }
    }

    Coroutine toastAnim;
    void ShowToast(string msg, Color c)
    {
        toastText.text = msg;
        toast.GetComponent<Image>().color = c;
        if (toastAnim != null) StopCoroutine(toastAnim);
        toastAnim = StartCoroutine(ToastRoutine());
    }

    IEnumerator ToastRoutine()
    {
        toast.gameObject.SetActive(true);
        yield return Tween(0.25f, t => toast.localScale = Vector3.one * OutBack(t));
        yield return Wait(1.6f);
        yield return Tween(0.2f, t => toast.localScale = Vector3.one * (1f - t));
        toast.gameObject.SetActive(false);
    }

    IEnumerator Punch(RectTransform rt)
    {
        yield return Tween(0.3f, t => rt.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(t * Mathf.PI)));
    }

    IEnumerator Shake(RectTransform rt)
    {
        var p0 = rt.anchoredPosition;
        yield return Tween(0.35f, t => rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(t * Mathf.PI * 8f) * 16f * (1f - t), 0));
        rt.anchoredPosition = p0;
    }

    // ───────────────────────── Dizayn ─────────────────────────
    void Build()
    {
        sRound = RoundedSprite(48);
        sStar = StarSprite(128);

        var cgo = new GameObject("CoinWalletCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;
        var scaler = cgo.GetComponent<CanvasScaler>();
        ScreenFit.Setup(scaler);
        root = (RectTransform)cgo.transform;

        // orqa fon: sozlamalardagi kabi xiralashgan Samarqand (bosilsa yopiladi)
        var bgGo = new GameObject("Backdrop", typeof(RectTransform), typeof(RawImage));
        bgGo.transform.SetParent(root, false);
        backdrop = bgGo.GetComponent<RawImage>();
        Stretch(backdrop.rectTransform);
        if (backdropSource != null)
        {
            var blur = bgGo.AddComponent<BlurBackdrop>();
            blur.source = backdropSource;
            StartCoroutine(blur.Capture());
        }
        else backdrop.color = new Color(0.05f, 0.07f, 0.16f, 0.75f);
        backdrop.color = new Color(1, 1, 1, 0);
        var bgBtn = bgGo.AddComponent<Button>();
        bgBtn.transition = Selectable.Transition.None;
        bgBtn.onClick.AddListener(Close);

        // karta: sozlamalardagi panel_card
        Image frame;
        if (cardSprite != null)
        {
            frame = NewImage("Card", root, cardSprite, Color.white, new Vector2(900, 1200), Vector2.zero, true);
            frame.pixelsPerUnitMultiplier = cardPpum;
        }
        else frame = NewImage("Card", root, sRound, Hex("0E3B4A"), new Vector2(900, 1200), Vector2.zero, true);
        frame.raycastTarget = true;
        card = frame.rectTransform;
        card.localScale = Vector3.zero;
        var sh = frame.gameObject.AddComponent<SoftShadow>();
        sh.color = new Color(0.02f, 0.05f, 0.08f, 0.55f); sh.blur = 80f; sh.offset = new Vector2(0, -26); sh.inset = 0f;

        // sarlavha + naqsh (Sozlamalar bilan bir xil)
        var title = NewText("Tangalarim", card, 80, TitleGold, new Vector2(800, 90), new Vector2(0, 438), TextAlignmentOptions.Center, true);
        title.fontStyle = FontStyles.Bold;
        if (ornamentSprite != null) NewImage("ornament", card, ornamentSprite, Color.white, new Vector2(600, 70), new Vector2(0, 341), false);

        var rows = new List<RectTransform>();

        // balans
        coinBig = MakeCoin(card, 140f, new Vector2(-200, 228));
        balanceText = NewText("0", card, 110, TitleGold, new Vector2(420, 130), new Vector2(110, 240), TextAlignmentOptions.Left, true);
        rows.Add(NewText("Sizdagi tangalar", card, 34, Soft, new Vector2(420, 50), new Vector2(110, 168), TextAlignmentOptions.Left, false).rectTransform);

        // qanday yig'iladi
        rows.Add(NewText("Qanday yig'iladi?", card, 44, TitleGold, new Vector2(720, 60), new Vector2(0, 90), TextAlignmentOptions.Left, true).rectTransform);
        rows.Add(EarnRow(new Vector2(0, 22), Turquoise, "Levelni tugatish", "+" + Coins.LevelReward));
        rows.Add(EarnRow(new Vector2(0, -50), Orange, "Levelni qayta bo'yash", "+" + Coins.ReplayReward));
        var achRow = EarnRow(new Vector2(0, -122), Pomegranate,
            "Yutuqlar  (" + Achievements.UnlockedCount + "/" + Achievements.All.Length + ")", "+1000");
        // bosilsa Yutuqlar oynasi ochiladi
        var achImg = achRow.GetComponent<Image>();
        achImg.raycastTarget = true;
        achRow.gameObject.AddComponent<Button>().onClick.AddListener(() => { Close(); AchievementsWindow.Open(); });
        rows.Add(achRow);

        // oxirgi o'zgarishlar
        rows.Add(NewText("Oxirgi o'zgarishlar", card, 44, TitleGold, new Vector2(720, 60), new Vector2(0, -200), TextAlignmentOptions.Left, true).rectTransform);
        historyRoot = NewRect("History", card, new Vector2(720, 130), new Vector2(0, -290));
        rows.Add(historyRoot);
        RebuildHistory();

        // tugmalar: sozlamalardagi "Yopish" tugmasi rasmi
        hintBtn = MakeButton("Maslahat  " + Coins.HintPrice, new Vector2(380, 101), new Vector2(-195, -455), BuyHint);
        var hintLabel = hintBtn.GetComponentInChildren<TextMeshProUGUI>().rectTransform;
        hintLabel.sizeDelta = new Vector2(280, 101);
        hintLabel.anchoredPosition = new Vector2(-28, 0);
        MakeCoin(hintBtn, 36f, new Vector2(136, 2));
        UpdateHintButton();
        rows.Add(hintBtn);
        rows.Add(MakeButton("Yopish", new Vector2(380, 101), new Vector2(195, -455), Close));

        // xabar (toast)
        var tImg = NewImage("Toast", card, sRound, Green, new Vector2(740, 86), new Vector2(0, -372), true);
        toast = tImg.rectTransform;
        var tsh = tImg.gameObject.AddComponent<SoftShadow>();
        tsh.color = new Color(0f, 0f, 0f, 0.35f); tsh.blur = 18f; tsh.offset = new Vector2(0, -6);
        toastText = NewText("", toast, 32, Color.white, new Vector2(700, 76), Vector2.zero, TextAlignmentOptions.Center, false);
        toast.gameObject.SetActive(false);

        animRows = rows.ToArray();
    }

    void UpdateHintButton()
    {
        if (hintBtn == null) return;
        var img = hintBtn.GetComponent<Image>();
        img.color = Coins.Balance >= Coins.HintPrice ? Color.white : new Color(0.6f, 0.6f, 0.6f, 1f);
    }

    RectTransform EarnRow(Vector2 pos, Color iconColor, string title, string reward)
    {
        var bg = NewImage("Row", card, sRound, new Color(1, 1, 1, 0.08f), new Vector2(720, 62), pos, true).rectTransform;
        var ic = NewImage("Icon", bg, sRound, iconColor, new Vector2(46, 46), new Vector2(-325, 0), false).rectTransform;
        NewImage("Star", ic, sStar, Color.white, new Vector2(28, 28), Vector2.zero, false);
        NewText(title, bg, 32, Color.white, new Vector2(470, 60), new Vector2(-55, 0), TextAlignmentOptions.Left, false);
        MakeCoin(bg, 34f, new Vector2(215, 0));
        NewText(reward, bg, 34, TitleGold, new Vector2(120, 60), new Vector2(300, 0), TextAlignmentOptions.Left, true);
        return bg;
    }

    void RebuildHistory()
    {
        if (historyRoot == null) return;
        for (int i = historyRoot.childCount - 1; i >= 0; i--) Destroy(historyRoot.GetChild(i).gameObject);

        var items = Coins.History();
        if (items.Count == 0)
        {
            NewText("Hali o'zgarish yo'q. Birinchi levelni tugating!", historyRoot, 30, Soft,
                new Vector2(720, 60), new Vector2(0, 30), TextAlignmentOptions.Center, false);
            return;
        }
        int n = Mathf.Min(2, items.Count);
        for (int i = 0; i < n; i++)
        {
            var e = items[i];
            float y = 32 - i * 62;
            var row = NewImage("H" + i, historyRoot, sRound, new Color(1, 1, 1, 0.08f), new Vector2(720, 54), new Vector2(0, y), true).rectTransform;
            NewText(e.text, row, 30, Color.white, new Vector2(520, 52), new Vector2(-90, 0), TextAlignmentOptions.Left, false);
            bool plus = e.amount >= 0;
            NewText((plus ? "+" : "") + e.amount, row, 32, plus ? Hex("7DDC8F") : Hex("FF8A80"),
                new Vector2(140, 52), new Vector2(270, 0), TextAlignmentOptions.Right, true);
        }
    }

    RectTransform MakeCoin(Transform parent, float size, Vector2 pos)
    {
        var outer = NewImage("Coin", parent, sRound, DarkGold, Vector2.one * size, pos, false).rectTransform;
        NewImage("Face", outer, sRound, Gold, Vector2.one * (size * 0.8f), Vector2.zero, false);
        NewImage("Star", outer, sStar, Hex("FFE08A"), Vector2.one * (size * 0.5f), Vector2.zero, false);
        NewImage("Shine", outer, sRound, new Color(1, 1, 1, 0.6f), Vector2.one * (size * 0.14f), new Vector2(-size * 0.2f, size * 0.2f), false);
        return outer;
    }

    // Sozlamalardagi tugma bilan bir xil: o'sha rasm, o'sha shrift va rang
    RectTransform MakeButton(string label, Vector2 size, Vector2 pos, UnityAction onClick)
    {
        Image img;
        if (buttonSprite != null) img = NewImage(label + "Button", card, buttonSprite, Color.white, size, pos, false);
        else img = NewImage(label + "Button", card, sRound, Orange, size, pos, true);
        img.raycastTarget = true;
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        var s = img.gameObject.AddComponent<SoftShadow>();
        s.shape = SoftShadow.Shape.Silhouette;
        s.color = new Color(0.18f, 0.10f, 0.03f, 0.45f); s.blur = 18f; s.offset = new Vector2(0, -10);
        var t = NewText(label, img.transform, 38, ButtonInk, size, Vector2.zero, TextAlignmentOptions.Center, false);
        t.fontStyle = FontStyles.Bold;
        return img.rectTransform;
    }

    // ───────────────────────── Yordamchilar ─────────────────────────
    static RectTransform NewRect(string name, Transform parent, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return rt;
    }

    static Image NewImage(string name, Transform parent, Sprite sp, Color c, Vector2 size, Vector2 pos, bool sliced)
    {
        var rt = NewRect(name, parent, size, pos);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sp;
        img.color = c;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

    TextMeshProUGUI NewText(string txt, Transform parent, float size, Color c, Vector2 box, Vector2 pos, TextAlignmentOptions align, bool titleStyle)
    {
        var rt = NewRect("Text", parent, box, pos);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        var f = titleStyle ? titleFont : bodyFont;
        var m = titleStyle ? titleMat : bodyMat;
        if (f != null) { t.font = f; if (m != null) t.fontSharedMaterial = m; }
        t.text = txt;
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.color = c;
        t.alignment = align;
        t.raycastTarget = false;
        t.enableAutoSizing = true;
        t.fontSizeMin = size * 0.55f;
        t.fontSizeMax = size;
        return t;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }

    IEnumerator Tween(float dur, Action<float> f)
    {
        float t = 0;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            f(Mathf.Clamp01(t / dur));
            yield return null;
        }
        f(1f);
    }

    static IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }

    static float OutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
    }

    static float OutCubic(float t) { return 1f - Mathf.Pow(1f - t, 3); }

    static Texture2D NewTex(int s)
    {
        var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        return t;
    }

    static Sprite RoundedSprite(int r)
    {
        int s = r * 2 + 2;
        var tex = NewTex(s);
        var px = new Color32[s * s];
        float half = s / 2f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float qx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - (half - r), 0f);
                float qy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - (half - r), 0f);
                float d = Mathf.Sqrt(qx * qx + qy * qy) - r;
                px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f - d) * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(r, r, r, r));
    }

    static Sprite StarSprite(int s)
    {
        var tex = NewTex(s);
        var px = new Color32[s * s];
        var v = new Vector2[10];
        float R = s * 0.48f, ri = R * 0.5f;
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float rr = i % 2 == 0 ? R : ri;
            v[i] = new Vector2(s / 2f + Mathf.Cos(a) * rr, s / 2f + Mathf.Sin(a) * rr - s * 0.02f);
        }
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                bool inside = false;
                float dist = float.MaxValue;
                for (int i = 0, j = 9; i < 10; j = i++)
                {
                    if (((v[i].y > p.y) != (v[j].y > p.y)) &&
                        (p.x < (v[j].x - v[i].x) * (p.y - v[i].y) / (v[j].y - v[i].y) + v[i].x))
                        inside = !inside;
                    Vector2 ab = v[j] - v[i];
                    float tt = Mathf.Clamp01(Vector2.Dot(p - v[i], ab) / ab.sqrMagnitude);
                    dist = Mathf.Min(dist, (p - (v[i] + ab * tt)).magnitude);
                }
                float a01 = inside ? Mathf.Clamp01(0.5f + dist) : Mathf.Clamp01(0.5f - dist);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a01 * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
    }
}
