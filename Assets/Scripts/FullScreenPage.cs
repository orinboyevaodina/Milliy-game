using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Bosh menyu pastidagi bo'limlar (Yutuqlar, Do'kon, ...) uchun umumiy to'liq ekranli sahifa.
// Orqa fonda bosh sahifaning rasmi, tepada orqaga tugmasi, sarlavha va tangalar,
// pastda Sozlamalar uslubidagi katta karta. Yangi bo'lim uchun shu klassdan meros olib,
// Title va BuildContent ni yozish kifoya.
public abstract class FullScreenPage : MonoBehaviour
{
    static FullScreenPage current;

    protected static void OpenPage<T>() where T : FullScreenPage
    {
        if (current != null) return;
        current = new GameObject(typeof(T).Name).AddComponent<T>();
    }

    protected abstract string Title { get; }
    protected abstract void BuildContent();
    // false bo'lsa karta chizilmaydi: sahifa butun ekran bo'ylab o'z rasmini ko'rsatadi (masalan, xarita)
    protected virtual bool UseCard { get { return true; } }

    protected static readonly Color TitleGold = Hex("E8B84B");
    protected static readonly Color ButtonInk = Hex("0F2A4A");
    protected static readonly Color Gold = Hex("F2B33D");
    protected static readonly Color DarkGold = Hex("C98A1B");
    protected static readonly Color Turquoise = Hex("23A9B5");
    protected static readonly Color Green = Hex("3E9B5A");
    protected static readonly Color Pomegranate = Hex("C8343A");
    protected static readonly Color Soft = new Color(1f, 1f, 1f, 0.72f);
    protected static readonly Color TealFace = Hex("0E3B4A");

    protected const float CardW = 1000f, CardH = 1500f;
    // 1920 balandlikdagi ekranda karta tepasi va pastidan qoladigan joy
    const float CardTop = 380f, CardBottom = 40f;

    protected Sprite cardSprite, ornamentSprite, buttonSprite, bgSprite;
    protected float cardPpum = 1f;
    protected TMP_FontAsset titleFont, bodyFont;
    protected Material titleMat, bodyMat;
    protected Texture2D bgTexture;

    protected Sprite sRound, sStar;
    protected RectTransform root, safe, header, card, content, toast;
    protected TextMeshProUGUI balanceText, toastText;
    protected readonly List<RectTransform> animRows = new List<RectTransform>();
    CanvasGroup group;
    bool closing, built;

    protected virtual void Start()
    {
        if (!built) BuildPage();
        Coins.Changed += OnCoins;
        BackButton.Push(OnBack);
        StartCoroutine(Intro());
    }

    protected virtual void OnDestroy()
    {
        Coins.Changed -= OnCoins;
        BackButton.Pop(OnBack);
        if (root != null) Destroy(root.gameObject);
        if (current == this) current = null;
    }

    void OnCoins(int v) { if (balanceText != null) balanceText.text = v.ToString(); }

    void LoadTheme()
    {
        var mainBg = GameObject.Find("Canvas/background");
        if (mainBg != null && mainBg.GetComponent<Image>() != null) bgSprite = mainBg.GetComponent<Image>().sprite;

        var sp = FindFirstObjectByType<SettingsPanel>(FindObjectsInactive.Include);
        if (sp == null || sp.panel == null) return;
        if (bgSprite == null && sp.panel.GetComponent<Image>() != null) bgSprite = sp.panel.GetComponent<Image>().sprite;
        var bb = sp.panel.GetComponentInChildren<BlurBackdrop>(true);
        if (bb != null) bgTexture = bb.source;
        var cardT = sp.panel.transform.Find("card");
        if (cardT == null) return;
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
            var bt = btn.GetComponentInChildren<TMP_Text>(true);
            if (bt != null) { bodyFont = bt.font; bodyMat = bt.fontSharedMaterial; }
        }
    }

    // ───────────────────────── Sahifa qolipi ─────────────────────────
    protected void BuildPage()
    {
        built = true;
        LoadTheme();
        sRound = RoundedSprite(48);
        sStar = StarSprite(128);

        var cgo = new GameObject(GetType().Name + "Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        var canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;
        var scaler = cgo.GetComponent<CanvasScaler>();
        ScreenFit.Setup(scaler);
        root = (RectTransform)cgo.transform;
        group = cgo.GetComponent<CanvasGroup>();
        group.alpha = 0f;

        // 1. bosh sahifa foni (butun ekran, bosilganda orqadagi tugmalar ishlamaydi)
        Graphic bg;
        if (bgSprite != null) bg = NewImage("Background", root, bgSprite, Color.white, Vector2.zero, Vector2.zero, false);
        else
        {
            var raw = NewRect("Background", root, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
            raw.texture = bgTexture;
            if (bgTexture == null) raw.color = TealFace;
            bg = raw;
        }
        Stretch(bg.rectTransform);
        bg.raycastTarget = true;
        // rasm cho'zilmasin: ekranni to'liq qoplasin
        if (bg is Image) ScreenFit.Envelope((Image)bg);
        else if (bgTexture != null && bgTexture.height > 0)
        {
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = bgTexture.width / (float)bgTexture.height;
        }

        // 2. tepada matn o'qilishi uchun yengil qoramtir soya
        var shade = NewImage("TopShade", root, GradientSprite(), new Color(0.02f, 0.06f, 0.1f, 0.75f), Vector2.zero, Vector2.zero, false);
        shade.rectTransform.anchorMin = new Vector2(0, 1); shade.rectTransform.anchorMax = new Vector2(1, 1);
        shade.rectTransform.pivot = new Vector2(0.5f, 1); shade.rectTransform.sizeDelta = new Vector2(0, 460);
        shade.rectTransform.anchoredPosition = Vector2.zero;

        // 3. telefonning xavfsiz hududi (kamera kesigi va pastki chiziqdan tashqari)
        safe = NewRect("Safe", root, Vector2.zero, Vector2.zero);
        Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();

        // sarlavha qatori: doim ekran tepasida
        header = NewRect("Header", safe, new Vector2(1080, 300), Vector2.zero);
        header.anchorMin = header.anchorMax = new Vector2(0.5f, 1f);
        header.anchoredPosition = new Vector2(0, -(960f - 760f));
        MakeBackButton(header, new Vector2(-445, 60));
        var title = NewText(Title, header, 92, TitleGold, new Vector2(620, 110), new Vector2(0, 60), TextAlignmentOptions.Center, true);
        title.fontSizeMin = 60;
        if (ornamentSprite != null) NewImage("ornament", header, ornamentSprite, Color.white, new Vector2(560, 64), new Vector2(0, -32), false);
        var pill = NewImage("CoinPill", header, sRound, new Color(0.03f, 0.12f, 0.16f, 0.85f), new Vector2(230, 86), new Vector2(390, 60), true).rectTransform;
        var pillRim = pill.gameObject.AddComponent<Outline>();
        pillRim.effectColor = new Color(TitleGold.r, TitleGold.g, TitleGold.b, 0.8f); pillRim.effectDistance = new Vector2(2, -2);
        MakeCoin(pill, 62f, new Vector2(-72, 0));
        balanceText = NewText(Coins.Balance.ToString(), pill, 42, TitleGold, new Vector2(130, 70), new Vector2(30, 0), TextAlignmentOptions.Center, true);

        // 4. katta karta (Sozlamalar uslubida)
        if (!UseCard)
        {
            card = NewRect("Area", safe, new Vector2(CardW, CardH), new Vector2(0, -170));
        }
        else
        {
            Image frame;
            if (cardSprite != null)
            {
                frame = NewImage("Card", safe, cardSprite, Color.white, new Vector2(CardW, CardH), new Vector2(0, -170), true);
                frame.pixelsPerUnitMultiplier = cardPpum;
            }
            else frame = NewImage("Card", safe, sRound, TealFace, new Vector2(CardW, CardH), new Vector2(0, -170), true);
            frame.raycastTarget = true;
            card = frame.rectTransform;
            var sh = frame.gameObject.AddComponent<SoftShadow>();
            sh.color = new Color(0.02f, 0.05f, 0.08f, 0.55f); sh.blur = 80f; sh.offset = new Vector2(0, -26); sh.inset = 0f;
        }
        // karta sarlavha ostidan ekran pastigacha cho'ziladi (1920 balandlikda aynan 1500)
        card.anchorMin = new Vector2(0.5f, 0f); card.anchorMax = new Vector2(0.5f, 1f);
        card.sizeDelta = new Vector2(CardW, -(CardTop + CardBottom));
        card.anchoredPosition = new Vector2(0, (CardBottom - CardTop) / 2f);

        BuildContent();

        // xabar (toast)
        var tImg = NewImage("Toast", card, sRound, Green, new Vector2(820, 90), new Vector2(0, -640), true);
        toast = tImg.rectTransform;
        var tsh = tImg.gameObject.AddComponent<SoftShadow>();
        tsh.color = new Color(0, 0, 0, 0.35f); tsh.blur = 18f; tsh.offset = new Vector2(0, -6);
        toastText = NewText("", toast, 34, Color.white, new Vector2(780, 80), Vector2.zero, TextAlignmentOptions.Center, false);
        toast.gameObject.SetActive(false);

        ReanchorCard();
    }

    // Karta ichidagi narsalar 1500 balandlik uchun markazga nisbatan joylashtirilgan.
    // Karta uzunroq bo'lsa ham to'g'ri turishi uchun: tepadagilar tepaga, pastdagilar pastga
    // yopishtiriladi, ro'yxat (List) esa oradagi butun joyni egallaydi.
    void ReanchorCard()
    {
        float half = CardH / 2f;
        foreach (Transform ch in card)
        {
            var rt = ch as RectTransform;
            if (rt == null || rt.anchorMin != new Vector2(0.5f, 0.5f) || rt.anchorMax != new Vector2(0.5f, 0.5f)) continue;
            var pos = rt.anchoredPosition;
            if (ch.name == "List")
            {
                float h = rt.sizeDelta.y;
                float top = half - (pos.y + h / 2f), bottom = (pos.y - h / 2f) + half;
                rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, -(top + bottom));
                rt.anchoredPosition = new Vector2(pos.x, (bottom - top) / 2f);
            }
            else if (pos.y >= 0f)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(pos.x, pos.y - half);
            }
            else
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(pos.x, pos.y + half);
            }
        }
    }

    // Karta ichida aylantiriladigan ro'yxat. top/bottom: karta markaziga nisbatan.
    protected RectTransform MakeList(float top, float bottom)
    {
        float h = top - bottom;
        var view = NewRect("List", card, new Vector2(900, h), new Vector2(0, (top + bottom) / 2f));
        view.gameObject.AddComponent<RectMask2D>();
        var hit = view.gameObject.AddComponent<Image>();
        hit.color = new Color(0, 0, 0, 0);
        content = NewRect("Content", view, new Vector2(860, 0), Vector2.zero);
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.content = content; scroll.horizontal = false; scroll.vertical = true;
        scroll.scrollSensitivity = 30f;
        return content;
    }

    void MakeBackButton(RectTransform parent, Vector2 pos)
    {
        var rim = NewImage("BackButton", parent, sRound, DarkGold, new Vector2(110, 110), pos, false);
        rim.raycastTarget = true;
        var s = rim.gameObject.AddComponent<SoftShadow>();
        s.color = new Color(0, 0, 0, 0.45f); s.blur = 18f; s.offset = new Vector2(0, -8);
        NewImage("Gold", rim.rectTransform, sRound, Gold, new Vector2(100, 100), Vector2.zero, false);
        NewImage("Face", rim.rectTransform, sRound, TealFace, new Vector2(84, 84), Vector2.zero, false);
        // "<" belgisi: ikkita qiya chiziq
        var a = NewImage("ArrowUp", rim.rectTransform, sRound, TitleGold, new Vector2(40, 11), new Vector2(-4, 12), true).rectTransform;
        a.localEulerAngles = new Vector3(0, 0, 45);
        var b = NewImage("ArrowDown", rim.rectTransform, sRound, TitleGold, new Vector2(40, 11), new Vector2(-4, -12), true).rectTransform;
        b.localEulerAngles = new Vector3(0, 0, -45);
        foreach (var img in rim.GetComponentsInChildren<Image>()) if (img.type == Image.Type.Sliced) img.pixelsPerUnitMultiplier = 48f / 5f;
        var btn = rim.gameObject.AddComponent<Button>();
        btn.targetGraphic = rim;
        btn.onClick.AddListener(Close);
    }

    // ───────────────────────── Animatsiya ─────────────────────────
    IEnumerator Intro()
    {
        var hp = header.anchoredPosition;
        var cp = card.anchoredPosition;
        card.localScale = Vector3.one * 0.9f;
        StartCoroutine(Tween(0.3f, t => group.alpha = t));
        StartCoroutine(Tween(0.45f, t => header.anchoredPosition = hp + new Vector2(0, (1f - OutCubic(t)) * 80f)));
        yield return Tween(0.45f, t =>
        {
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, OutBack(t));
            card.anchoredPosition = cp + new Vector2(0, (1f - OutCubic(t)) * -120f);
        });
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

    // Android "orqaga": avval sahifa ichidagi oyna, keyin sahifaning o'zi yopiladi
    protected virtual bool OnBack() { Close(); return true; }

    public void Close()
    {
        if (closing) return;
        closing = true;
        StartCoroutine(Outro());
    }

    IEnumerator Outro()
    {
        var cp = card.anchoredPosition;
        yield return Tween(0.25f, t =>
        {
            group.alpha = 1f - t;
            card.localScale = Vector3.one * Mathf.Lerp(1f, 0.92f, t);
            card.anchoredPosition = cp + new Vector2(0, -80f * t);
        });
        Destroy(gameObject);
    }

    // ───────────────────────── Umumiy bo'laklar ─────────────────────────
    protected RectTransform Row(string name, float width, float h, ref float y, Color color)
    {
        var bg = NewImage(name, content, sRound, color, new Vector2(width, h), new Vector2(0, y - h / 2f), true).rectTransform;
        bg.anchorMin = bg.anchorMax = new Vector2(0.5f, 1f);
        y -= h + 14f;
        return bg;
    }

    protected float Header(string text, float y)
    {
        var t = NewText(text, content, 42, TitleGold, new Vector2(840, 60), new Vector2(0, y - 32), TextAlignmentOptions.Left, true);
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        return y - 70f;
    }

    protected void Bar(RectTransform parent, Vector2 size, Vector2 pos, float value, Color fill)
    {
        var back = NewImage("Bar", parent, sRound, new Color(0, 0, 0, 0.3f), size, pos, true);
        back.pixelsPerUnitMultiplier = 48f / (size.y * 0.5f);
        if (value <= 0f) return;
        float w = Mathf.Max(size.y, size.x * Mathf.Clamp01(value));
        var f = NewImage("Fill", back.rectTransform, sRound, fill, new Vector2(w, size.y), new Vector2(-(size.x - w) / 2f, 0), true);
        f.pixelsPerUnitMultiplier = back.pixelsPerUnitMultiplier;
    }

    protected RectTransform MakeCoin(Transform parent, float size, Vector2 pos)
    {
        var outer = NewImage("Coin", parent, sRound, DarkGold, Vector2.one * size, pos, false).rectTransform;
        NewImage("Face", outer, sRound, Gold, Vector2.one * (size * 0.8f), Vector2.zero, false);
        NewImage("Star", outer, sStar, Hex("FFE08A"), Vector2.one * (size * 0.5f), Vector2.zero, false);
        return outer;
    }

    protected RectTransform Pill(RectTransform row, string label, Color bgCol, Color textCol, Vector2 pos, UnityAction onClick)
    {
        var img = NewImage("Pill", row, sRound, bgCol, new Vector2(210, 84), pos, true);
        var s = img.gameObject.AddComponent<SoftShadow>();
        s.color = new Color(0, 0, 0, 0.3f); s.blur = 14f; s.offset = new Vector2(0, -6);
        if (onClick != null)
        {
            img.raycastTarget = true;
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
        }
        NewText(label, img.transform, 34, textCol, new Vector2(190, 76), Vector2.zero, TextAlignmentOptions.Center, false);
        return img.rectTransform;
    }

    Coroutine toastAnim;
    protected void Toast(string msg, Color c)
    {
        toastText.text = msg;
        toast.GetComponent<Image>().color = c;
        toast.SetAsLastSibling();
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

    // ───────────────────────── Yordamchilar ─────────────────────────
    protected static RectTransform NewRect(string name, Transform parent, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return rt;
    }

    protected static Image NewImage(string name, Transform parent, Sprite sp, Color c, Vector2 size, Vector2 pos, bool sliced)
    {
        var rt = NewRect(name, parent, size, pos);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sp;
        img.color = c;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

    protected TextMeshProUGUI NewText(string txt, Transform parent, float size, Color c, Vector2 box, Vector2 pos, TextAlignmentOptions align, bool titleStyle)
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

    protected static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    protected static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }

    protected IEnumerator Tween(float dur, Action<float> f)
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

    protected static IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }

    protected static float OutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
    }

    protected static float OutCubic(float t) { return 1f - Mathf.Pow(1f - t, 3); }

    static Texture2D NewTex(int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        return t;
    }

    // tepadan pastga qarab so'nadigan soya
    static Sprite GradientSprite()
    {
        var tex = NewTex(4, 64);
        var px = new Color32[4 * 64];
        for (int y = 0; y < 64; y++)
        {
            float a = Mathf.SmoothStep(0f, 1f, y / 63f);
            for (int x = 0; x < 4; x++) px[y * 4 + x] = new Color32(255, 255, 255, (byte)(a * 255));
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0.5f), 100f);
    }

    protected static Sprite RoundedSprite(int r)
    {
        int s = r * 2 + 2;
        var tex = NewTex(s, s);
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

    protected static Sprite StarSprite(int s)
    {
        var tex = NewTex(s, s);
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
