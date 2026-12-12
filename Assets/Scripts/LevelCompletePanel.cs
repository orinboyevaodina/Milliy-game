using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Level tugaganda chiqadigan "Tabriklaymiz, siz yutdingiz!" oynasi.
// Butun dizayn (karta, lenta, yulduzlar, konfetti) kod bilan yasaladi,
// sahnada qo'lda UI yig'ish shart emas.
public class LevelCompletePanel : MonoBehaviour
{
    [Header("Matnlar")]
    public string title = "Tabriklaymiz,\nsiz yutdingiz!";
    public string subtitle = "Naqsh to'liq bo'yaldi!";

    [Header("Ixtiyoriy")]
    public RectTransform board;          // bo'yalgan mato: oyna chiqishidan oldin "quvonib" silkinadi
    public AudioClip winSound;           // g'alaba ovozi (bo'sh qolsa ovozsiz)
    public string homeScene = "MainMenu";

    // Milliy ranglar: lojuvard, firuza, oltin, anor, krem
    static readonly Color Lapis = Hex("1E4D8C");
    static readonly Color Turquoise = Hex("23A9B5");
    static readonly Color Gold = Hex("F2B33D");
    static readonly Color DarkGold = Hex("C98A1B");
    static readonly Color Pomegranate = Hex("C8343A");
    static readonly Color Orange = Hex("E8892B");
    static readonly Color Cream = Hex("FFF7E6");
    static readonly Color[] Confetti = { Lapis, Turquoise, Gold, Pomegranate, Orange, Hex("7BC043") };

    Sprite sRound, sStar, sRays;
    RectTransform root, card, rays, ribbon, coinPill, coinIcon, confettiLayer;
    Image overlay, raysImg;
    TextMeshProUGUI coinText;
    RectTransform[] stars;
    RectTransform[] buttons;
    bool shown;

    // Sozlamalar oynasidan olinadigan uslub (hamma oynalar bir xil ko'rinishi uchun)
    static readonly Color TitleGold = Hex("E8B84B");
    static readonly Color ButtonInk = Hex("0F2A4A");
    static readonly Color Soft = new Color(1f, 1f, 1f, 0.8f);
    Sprite cardSprite, ornamentSprite, buttonSprite;
    float cardPpum = 1f;
    TMP_FontAsset titleFont, bodyFont;
    Material titleMat, bodyMat;

    void LoadTheme()
    {
        var sp = FindFirstObjectByType<SettingsPanel>(FindObjectsInactive.Include);
        if (sp == null || sp.panel == null) return;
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


    public void Show(int reward)
    {
        if (shown) return;
        shown = true;
        BackButton.Push(() => { GoHome(); return true; });
        StartCoroutine(Play(reward));
    }

    [ContextMenu("Sinab ko'rish (Play rejimida)")]
    void TestShow() { Show(20); }

    // ───────────────────────── Animatsiya ketma-ketligi ─────────────────────────
    IEnumerator Play(int reward)
    {
        if (board != null) yield return Pulse(board);

        Build();
        if (winSound != null) { if (Sfx.On) gameObject.AddComponent<AudioSource>().PlayOneShot(winSound); }
        else Sfx.Play(Sfx.Kind.Win);
#if UNITY_ANDROID || UNITY_IOS
        if (PlayerPrefs.GetInt("vibration", 1) == 1) Handheld.Vibrate();
#endif

        // 1. Orqa fon qorayadi
        StartCoroutine(Tween(0.35f, t => overlay.color = new Color(0.05f, 0.07f, 0.16f, 0.7f * t)));

        // 2. Karta sakrab chiqadi
        yield return Tween(0.5f, t => card.localScale = Vector3.one * OutBack(t));

        // 3. Orqadagi nurlar va konfetti
        StartCoroutine(Tween(0.6f, t => raysImg.color = new Color(Gold.r, Gold.g, Gold.b, 0.45f * t)));
        StartCoroutine(SpinRays());
        StartCoroutine(ConfettiRain());

        // 4. Lenta yoyiladi
        yield return Tween(0.35f, t => ribbon.localScale = new Vector3(OutBack(t), 1f, 1f));

        // 5. Yulduzlar birma-bir
        for (int i = 0; i < stars.Length; i++)
        {
            var s = stars[i];
            StartCoroutine(Sparkle(s.parent as RectTransform));
            yield return Tween(0.3f, t =>
            {
                s.localScale = Vector3.one * OutBack(t);
                s.localEulerAngles = new Vector3(0, 0, (1f - t) * 90f);
            });
        }

        // 6. Tangalar sanaladi
        yield return Tween(0.3f, t => coinPill.localScale = Vector3.one * OutBack(t));
        yield return Tween(0.7f, t =>
        {
            coinText.text = "+" + Mathf.RoundToInt(reward * t);
            coinIcon.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(t * Mathf.PI * 6f));
        });
        coinIcon.localScale = Vector3.one;

        // 7. Tugmalar
        foreach (var b in buttons)
        {
            var bb = b;
            StartCoroutine(Tween(0.4f, t => bb.localScale = Vector3.one * OutBack(t)));
            yield return Wait(0.12f);
        }

        // 8. Yulduzlar sekin "nafas oladi"
        StartCoroutine(Idle());
    }

    IEnumerator Pulse(RectTransform rt)
    {
        Vector3 s0 = rt.localScale;
        yield return Tween(0.18f, t => rt.localScale = s0 * (1f + 0.06f * t));
        yield return Tween(0.25f, t => rt.localScale = s0 * (1.06f - 0.06f * OutBack(t)));
        rt.localScale = s0;
        yield return Wait(0.25f);
    }

    IEnumerator SpinRays()
    {
        while (rays != null)
        {
            rays.Rotate(0, 0, -12f * Time.unscaledDeltaTime);
            yield return null;
        }
    }

    IEnumerator Idle()
    {
        float t = 0;
        while (true)
        {
            t += Time.unscaledDeltaTime;
            for (int i = 0; i < stars.Length; i++)
                stars[i].localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t * 2.5f + i * 0.8f));
            yield return null;
        }
    }

    IEnumerator Sparkle(RectTransform at)
    {
        int n = 8;
        var dots = new RectTransform[n];
        var imgs = new Image[n];
        for (int i = 0; i < n; i++)
        {
            imgs[i] = NewImage("Spark", card, sRound, i % 2 == 0 ? Gold : Color.white, new Vector2(22, 22), at.anchoredPosition, false);
            dots[i] = imgs[i].rectTransform;
        }
        yield return Tween(0.45f, t =>
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                dots[i].anchoredPosition = at.anchoredPosition + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (40f + 130f * OutCubic(t));
                var c = imgs[i].color; c.a = 1f - t; imgs[i].color = c;
                dots[i].localScale = Vector3.one * (1f - 0.5f * t);
            }
        });
        foreach (var d in dots) Destroy(d.gameObject);
    }

    IEnumerator ConfettiRain()
    {
        int n = 90;
        var rts = new RectTransform[n];
        var speed = new float[n];
        var spin = new float[n];
        var phase = new float[n];
        for (int i = 0; i < n; i++)
        {
            var size = new Vector2(UnityEngine.Random.Range(14f, 24f), UnityEngine.Random.Range(24f, 40f));
            var pos = new Vector2(UnityEngine.Random.Range(-560f, 560f), UnityEngine.Random.Range(1000f, 2000f));
            rts[i] = NewImage("Confetti", confettiLayer, null, Confetti[i % Confetti.Length], size, pos, false).rectTransform;
            rts[i].localEulerAngles = new Vector3(0, 0, UnityEngine.Random.Range(0f, 360f));
            speed[i] = UnityEngine.Random.Range(380f, 680f);
            spin[i] = UnityEngine.Random.Range(-300f, 300f);
            phase[i] = UnityEngine.Random.Range(0f, 10f);
        }
        float time = 0;
        while (time < 7f)
        {
            float dt = Time.unscaledDeltaTime;
            time += dt;
            for (int i = 0; i < n; i++)
            {
                var p = rts[i].anchoredPosition;
                p.y -= speed[i] * dt;
                p.x += Mathf.Sin(time * 3f + phase[i]) * 70f * dt;
                rts[i].anchoredPosition = p;
                rts[i].Rotate(0, 0, spin[i] * dt);
                // qog'oz aylanayotgandek ko'rinishi uchun
                rts[i].localScale = new Vector3(Mathf.Cos(time * 6f + phase[i]), 1f, 1f);
            }
            yield return null;
        }
        Destroy(confettiLayer.gameObject);
    }

    // ───────────────────────── Dizayn (UI kod bilan) ─────────────────────────
    void Build()
    {
        sRound = RoundedSprite(48);
        sStar = StarSprite(256);
        sRays = RaysSprite(512);

        var cgo = new GameObject("LevelCompleteCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = cgo.GetComponent<CanvasScaler>();
        ScreenFit.Setup(scaler);

        root = (RectTransform)cgo.transform;

        // Qoraytiruvchi fon (orqadagi matoni bosib bo'lmaydi)
        overlay = NewImage("Overlay", root, null, new Color(0, 0, 0, 0), Vector2.zero, Vector2.zero, false);
        Stretch(overlay.rectTransform);
        overlay.raycastTarget = true;

        // Aylanuvchi oltin nurlar
        raysImg = NewImage("Rays", root, sRays, new Color(Gold.r, Gold.g, Gold.b, 0), new Vector2(1600, 1600), new Vector2(0, 220), false);
        rays = raysImg.rectTransform;

        // Karta: Sozlamalar oynasidagi panel_card (to'q firuza + oltin hoshiya)
        LoadTheme();
        Image cardImg;
        if (cardSprite != null)
        {
            cardImg = NewImage("Card", root, cardSprite, Color.white, new Vector2(880, 1060), new Vector2(0, -20), true);
            cardImg.pixelsPerUnitMultiplier = cardPpum;
        }
        else cardImg = NewImage("Card", root, sRound, Hex("0E3B4A"), new Vector2(880, 1060), new Vector2(0, -20), true);
        card = cardImg.rectTransform;
        card.localScale = Vector3.zero;
        var csh = card.gameObject.AddComponent<SoftShadow>();
        csh.color = new Color(0.02f, 0.05f, 0.08f, 0.55f); csh.blur = 80f; csh.offset = new Vector2(0, -26); csh.inset = 0f;

        // Sarlavha (oltin shrift) + naqsh — yoyilib chiqadi
        ribbon = NewRect("Ribbon", card, new Vector2(840, 200), new Vector2(0, 380));
        ribbon.localScale = new Vector3(0, 1, 1);
        var tt = NewText(title, ribbon, 70, TitleGold, new Vector2(800, 170), new Vector2(0, 15), true);
        tt.lineSpacing = -12;
        if (ornamentSprite != null) NewImage("ornament", ribbon, ornamentSprite, Color.white, new Vector2(600, 70), new Vector2(0, -95), false);

        // Yulduzlar
        stars = new RectTransform[3];
        float[] xs = { -230, 0, 230 };
        float[] ys = { 100, 130, 100 };
        float[] sz = { 170, 215, 170 };
        for (int i = 0; i < 3; i++)
        {
            var slot = NewImage("StarSlot" + i, card, sStar, new Color(0f, 0f, 0f, 0.28f), Vector2.one * sz[i], new Vector2(xs[i], ys[i]), false).rectTransform;
            var outline = NewImage("Star", slot, sStar, DarkGold, Vector2.one * sz[i], Vector2.zero, false).rectTransform;
            NewImage("Fill", outline, sStar, Gold, Vector2.one * (sz[i] * 0.84f), new Vector2(0, 2), false);
            NewImage("Shine", outline, sRound, new Color(1, 1, 1, 0.7f), Vector2.one * (sz[i] * 0.12f), new Vector2(-sz[i] * 0.12f, sz[i] * 0.12f), false);
            outline.localScale = Vector3.zero;
            stars[i] = outline;
        }

        NewText(subtitle, card, 42, Soft, new Vector2(760, 64), new Vector2(0, -45), false);

        // Tanga mukofoti (tangalar oynasidagi qatorlar uslubida)
        coinPill = NewImage("CoinPill", card, sRound, new Color(1, 1, 1, 0.1f), new Vector2(340, 110), new Vector2(0, -165), true).rectTransform;
        coinPill.localScale = Vector3.zero;
        coinIcon = NewImage("Coin", coinPill, sRound, DarkGold, new Vector2(80, 80), new Vector2(-100, 0), false).rectTransform;
        NewImage("CoinFace", coinIcon, sRound, Gold, new Vector2(64, 64), Vector2.zero, false);
        NewImage("CoinStar", coinIcon, sStar, Hex("FFE08A"), new Vector2(40, 40), Vector2.zero, false);
        coinText = NewText("+0", coinPill, 62, TitleGold, new Vector2(190, 100), new Vector2(45, 0), true);

        // Tugmalar (Sozlamalardagi oltin tugma)
        // Keyingi level bo'lsa "Keyingi", bo'lmasa "Xarita" (yangi levellar keyin qo'shiladi)
        bool hasNext = WorldMap.HasNext(GameMode.LevelName);
        buttons = new[]
        {
            MakeButton(hasNext ? "Keyingi level" : "Xarita", Gold, new Vector2(0, -290), hasNext ? (UnityAction)NextLevel : OpenMap),
            MakeButton("Qayta", Turquoise, new Vector2(-200, -405), Restart),
            MakeButton("Bosh sahifa", Orange, new Vector2(200, -405), GoHome),
        };


        // Konfetti hammadan ustida
        confettiLayer = NewRect("ConfettiLayer", root, Vector2.zero, Vector2.zero);
        Stretch(confettiLayer);
    }

    RectTransform MakeButton(string label, Color c, Vector2 pos, UnityAction onClick)
    {
        var size = new Vector2(380, 101);
        var holder = NewRect(label + "Button", card, size, pos);
        holder.localScale = Vector3.zero;
        Image face = buttonSprite != null
            ? NewImage("Face", holder, buttonSprite, Color.white, size, Vector2.zero, false)
            : NewImage("Face", holder, sRound, c, size, Vector2.zero, true);
        face.raycastTarget = true;
        var s = face.gameObject.AddComponent<SoftShadow>();
        s.shape = SoftShadow.Shape.Silhouette;
        s.color = new Color(0.18f, 0.10f, 0.03f, 0.45f); s.blur = 18f; s.offset = new Vector2(0, -10);
        var btn = face.gameObject.AddComponent<Button>();
        btn.targetGraphic = face;
        btn.onClick.AddListener(onClick);
        NewText(label, face.transform, 40, buttonSprite != null ? ButtonInk : Color.white, new Vector2(300, 90), Vector2.zero, false);
        return holder;
    }


    public void Restart() { SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
    public void GoHome() { SceneManager.LoadScene(homeScene); }

    public void NextLevel()
    {
        GameMode.LevelName = WorldMap.NextName(GameMode.LevelName);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void OpenMap()
    {
        MapWindow.OpenOnStart = true;
        SceneManager.LoadScene(homeScene);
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

    TextMeshProUGUI NewText(string txt, Transform parent, float size, Color c, Vector2 box, Vector2 pos, bool titleStyle)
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
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.enableAutoSizing = true;
        t.fontSizeMin = size * 0.55f;
        t.fontSizeMax = size;
        return t;
    }


    static void AddSoftShadow(GameObject go, Vector2 offset, float blur, float alpha)
    {
        var s = go.AddComponent<SoftShadow>();
        s.color = new Color(0.08f, 0.05f, 0.02f, alpha);
        s.offset = offset;
        s.blur = blur;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Color Hex(string h)
    {
        Color c;
        ColorUtility.TryParseHtmlString("#" + h, out c);
        return c;
    }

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

    // ───────────────────────── Kod bilan chiziladigan rasmlar ─────────────────────────
    static Texture2D NewTex(int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        return t;
    }

    // Yumaloq burchakli to'rtburchak (Sliced) — Simple holatda esa doira
    static Sprite RoundedSprite(int r)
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

    static Sprite StarSprite(int s)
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
                    dist = Mathf.Min(dist, SegDist(p, v[i], v[j]));
                }
                float a01 = inside ? Mathf.Clamp01(0.5f + dist) : Mathf.Clamp01(0.5f - dist);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a01 * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
    }

    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return (p - (a + ab * t)).magnitude;
    }

    static Sprite RaysSprite(int s)
    {
        var tex = NewTex(s, s);
        var px = new Color32[s * s];
        float half = s / 2f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x + 0.5f - half, dy = y + 0.5f - half;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / half;
                float ang = Mathf.Atan2(dy, dx);
                float ray = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.5f, Mathf.Cos(ang * 12f)));
                float fade = Mathf.Clamp01(1f - r) * Mathf.Clamp01(r * 4f);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(ray * fade * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
    }
}
