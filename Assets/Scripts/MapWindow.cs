using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Xarita ma'lumotlari: O'zbekiston shaharlari (dunyolar), ulardagi obidalar va levellar.
// Levellar ketma-ket ochiladi. Shahar birinchi leveli ochilganda obida rangli bo'ladi.
public static class WorldMap
{
    public class World
    {
        public string id, city, monument, theme;
        public int first, count;   // birinchi level raqami va levellar soni
        public float x, y;         // xarita rasmidagi joyi: 0..1 (chapdan o'ngga, pastdan tepaga)
        public Color color;
        public World(string id, string city, string monument, string theme, int first, int count, float x, float y, string hex)
        {
            this.id = id; this.city = city; this.monument = monument; this.theme = theme;
            this.first = first; this.count = count; this.x = x; this.y = y;
            ColorUtility.TryParseHtmlString("#" + hex, out color);
        }
    }

    // Yangi shahar qo'shish uchun shu ro'yxatga bitta qator yozing.
    // Obida rasmi: Assets/Resources/Map/<id>.png, xarita foni: Assets/Resources/Map/map.png
    public static readonly World[] Worlds =
    {
        new World("margilon",   "Marg'ilon",  "Atlas ustaxonasi",     "Atlas va adras",          1, 4, 0.89f, 0.40f, "23A9B5"),
        new World("toshkent",   "Toshkent",   "Ko'kaldosh madrasasi", "Do'ppi va milliy kiyim",  5, 4, 0.80f, 0.53f, "3E9B5A"),
        new World("samarqand",  "Samarqand",  "Registon",             "Suzana va naqshlar",      9, 4, 0.64f, 0.33f, "1E4D8C"),
        new World("shahrisabz", "Shahrisabz", "Oqsaroy",              "Kashtachilik",           13, 4, 0.59f, 0.15f, "8E44AD"),
        new World("buxoro",     "Buxoro",     "Minorai Kalon",        "Zardo'zlik",             17, 4, 0.47f, 0.33f, "E8892B"),
        new World("xiva",       "Xiva",       "Ichan qal'a",          "Yog'och o'ymakorligi",   21, 4, 0.26f, 0.50f, "C8343A"),
    };

    public static int TotalLevels { get { int n = 0; foreach (var w in Worlds) n += w.count; return n; } }
    public static string LevelName(int n) { return "Level" + n.ToString("00"); }
    public static bool IsDone(int n) { return PlayerPrefs.GetInt("done_" + LevelName(n), 0) == 1; }
    public static bool IsUnlocked(int n) { return n == 1 || IsDone(n - 1); }
    public static bool Exists(int n) { return Resources.Load<TextAsset>(LevelName(n) + "/level") != null; }
    public static bool IsOpen(World w) { return IsUnlocked(w.first); }

    public static int DoneIn(World w)
    {
        int c = 0;
        for (int i = 0; i < w.count; i++) if (IsDone(w.first + i)) c++;
        return c;
    }

    public static int DoneCount
    {
        get { int c = 0; for (int i = 1; i <= TotalLevels; i++) if (IsDone(i)) c++; return c; }
    }

    // Hozir o'ynash kerak bo'lgan level (ochiq, lekin hali tugatilmagan)
    public static int Current
    {
        get { for (int i = 1; i <= TotalLevels; i++) if (!IsDone(i)) return i; return TotalLevels; }
    }

    public static World WorldOf(int level)
    {
        foreach (var w in Worlds) if (level >= w.first && level < w.first + w.count) return w;
        return Worlds[Worlds.Length - 1];
    }

    // "Level07" -> 7
    public static int NumberOf(string levelName)
    {
        string d = ""; foreach (char c in levelName) if (char.IsDigit(c)) d += c;
        int n; return int.TryParse(d, out n) ? n : 0;
    }

    public static bool HasNext(string levelName)
    {
        int n = NumberOf(levelName) + 1;
        return n <= TotalLevels && Exists(n);
    }

    public static string NextName(string levelName) { return LevelName(NumberOf(levelName) + 1); }

    // "O'yinni boshlash" uchun: birinchi tugatilmagan level, hammasi tugagan bo'lsa oxirgisi
    public static string SuggestedLevel()
    {
        int last = 1;
        for (int i = 1; i <= TotalLevels; i++)
        {
            if (!Exists(i)) continue;
            last = i;
            if (!IsDone(i) && IsUnlocked(i)) return LevelName(i);
        }
        return LevelName(last);
    }

    public static void Play(int n)
    {
        GameMode.LevelName = LevelName(n);
        SceneManager.LoadScene("ModeSelect");
    }
}

// "Xarita" sahifasi: butun ekran bo'ylab multfilm uslubidagi O'zbekiston xaritasi.
// Barmoq bilan suriladi. Yopiq shaharlar rangsiz, ochilganlari rangli.
// Shahar bosilsa pastdan uning levellari chiqadi.
public class MapWindow : FullScreenPage
{
    public static void Open() { OpenPage<MapWindow>(); }
    // Level yakunidan "Xarita" bosilganda bosh sahifa ochilishi bilan xarita ham ochiladi
    public static bool OpenOnStart;

    protected override string Title { get { return "Xarita"; } }
    protected override bool UseCard { get { return false; } }

    const float MapW = 3600f, MapH = 2420f;
    const float LandScale = 0.78f;

    RectTransform view, map, sheet;
    Shader grayShader;
    readonly System.Collections.Generic.Dictionary<string, RectTransform> landmarks = new System.Collections.Generic.Dictionary<string, RectTransform>();
    WorldMap.World revealWorld;

    protected override void BuildContent()
    {
        grayShader = Resources.Load<Shader>("Shaders/UIGrayscale");
        if (grayShader == null) grayShader = Shader.Find("UI/Grayscale");

        // xarita ko'rinadigan oyna: butun ekran, sarlavha uning ustida turadi
        view = NewRect("MapView", root, Vector2.zero, Vector2.zero);
        Stretch(view);
        view.SetSiblingIndex(1);
        view.gameObject.AddComponent<RectMask2D>();
        var hit = view.gameObject.AddComponent<Image>();
        hit.color = new Color(0, 0, 0, 0);

        map = NewRect("Map", view, new Vector2(MapW, MapH), Vector2.zero);
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.content = map; scroll.horizontal = true; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.elasticity = 0.12f;
        scroll.inertia = true; scroll.decelerationRate = 0.12f;
        scroll.scrollSensitivity = 40f;

        BuildMapBackground();
        BuildRoute();
        foreach (var w in WorldMap.Worlds) landmarks[w.id] = Landmark(w);

        // "Siz shu yerdasiz" belgisi
        var cur = WorldMap.WorldOf(WorldMap.Current);
        var pin = MakePin(Pos(cur) + new Vector2(0, 250));
        StartCoroutine(Bounce(pin));

        // yangi ochilgan shahar bo'lsa, unga borib rang kiritamiz
        foreach (var w in WorldMap.Worlds)
            if (WorldMap.IsOpen(w) && PlayerPrefs.GetInt("map_seen_" + w.id, 0) == 0) { revealWorld = w; break; }
        CenterOn(revealWorld != null ? revealWorld : cur);
        if (revealWorld != null) StartCoroutine(Reveal(revealWorld));
    }

    Vector2 Pos(WorldMap.World w) { return new Vector2((w.x - 0.5f) * MapW, (w.y - 0.5f) * MapH); }

    void CenterOn(WorldMap.World w)
    {
        var p = Pos(w);
        var cs = ScreenFit.CanvasSize();
        float maxX = Mathf.Max(0, (MapW - cs.x) / 2f), maxY = Mathf.Max(0, (MapH - cs.y) / 2f);
        map.anchoredPosition = new Vector2(Mathf.Clamp(-p.x, -maxX, maxX), Mathf.Clamp(-p.y - 150f, -maxY, maxY));
    }

    // ───────────── Xarita foni ─────────────
    void BuildMapBackground()
    {
        var art = Resources.Load<Sprite>("Map/map");
        if (art != null)
        {
            NewImage("MapArt", map, art, Color.white, new Vector2(MapW, MapH), Vector2.zero, false);
            return;
        }
        // rasm hali yo'q: vaqtincha qum rangli fon + milliy naqsh
        NewImage("Sea", map, null, Hex("2A8C99"), new Vector2(MapW, MapH), Vector2.zero, false);
        var land = NewRect("Country", map, new Vector2(MapW, MapH), Vector2.zero).gameObject.AddComponent<RawImage>();
        land.texture = CountryTexture();
        land.raycastTarget = false;
        var pat = NewRect("Pattern", map, new Vector2(MapW, MapH), Vector2.zero).gameObject.AddComponent<RawImage>();
        pat.texture = StarTile(128);
        pat.uvRect = new Rect(0, 0, MapW / 180f, MapH / 180f);
        pat.color = new Color(0.95f, 0.75f, 0.3f, 0.28f);
        pat.raycastTarget = false;
        land.transform.SetSiblingIndex(pat.transform.GetSiblingIndex()); // naqsh dengizda, mamlakat ustida emas
        NewText("Xarita rasmi qo'shilganda shu yerda ko'rinadi", map, 40, new Color(1f, 0.95f, 0.8f, 0.7f), new Vector2(1400, 60), new Vector2(0, -MapH / 2f + 90), TextAlignmentOptions.Center, false);
    }

    void BuildRoute()
    {
        var ws = WorldMap.Worlds;
        for (int i = 0; i + 1 < ws.Length; i++)
        {
            var a = Pos(ws[i]); var b = Pos(ws[i + 1]);
            bool walked = WorldMap.IsOpen(ws[i + 1]);
            int n = Mathf.Max(4, (int)(Vector2.Distance(a, b) / 70f));
            for (int k = 2; k < n - 1; k++)
            {
                var p = Vector2.Lerp(a, b, k / (float)n);
                p += new Vector2(0, Mathf.Sin(k / (float)n * Mathf.PI) * 60f); // yo'l biroz egilgan
                NewImage("Dot", map, sRound, walked ? new Color(0.95f, 0.70f, 0.24f, 1f) : new Color(0.45f, 0.32f, 0.18f, 0.45f), new Vector2(22, 22), p, false);
            }
        }
    }

    // ───────────── Obida ─────────────
    RectTransform Landmark(WorldMap.World w)
    {
        bool open = WorldMap.IsOpen(w);
        var holder = NewRect("Landmark_" + w.id, map, new Vector2(340, 380), Pos(w));
        holder.localScale = Vector3.one * LandScale;

        // soya (yerda)
        NewImage("Ground", holder, sRound, new Color(0.25f, 0.15f, 0.05f, 0.25f), new Vector2(240, 50), new Vector2(0, -130), true);

        var art = Resources.Load<Sprite>("Map/" + w.id);
        if (art != null)
        {
            var img = NewImage("Art", holder, art, Color.white, new Vector2(320, 320), new Vector2(0, 20), false);
            img.preserveAspect = true;
        }
        else PlaceholderMonument(holder, w);

        // nom lentasi
        var ribbon = NewImage("Ribbon", holder, sRound, open ? new Color(0.05f, 0.2f, 0.25f, 0.92f) : new Color(0.2f, 0.2f, 0.2f, 0.75f), new Vector2(300, 92), new Vector2(0, -165), true).rectTransform;
        var rim = ribbon.gameObject.AddComponent<Outline>();
        rim.effectColor = new Color(TitleGold.r, TitleGold.g, TitleGold.b, open ? 0.9f : 0.3f); rim.effectDistance = new Vector2(3, -3);
        NewText(w.city, ribbon, 38, open ? TitleGold : new Color(1, 1, 1, 0.7f), new Vector2(280, 46), new Vector2(0, 14), TextAlignmentOptions.Center, true);
        NewText(open ? WorldMap.DoneIn(w) + " / " + w.count : "Yopiq", ribbon, 26, Soft, new Vector2(280, 34), new Vector2(0, -22), TextAlignmentOptions.Center, false);

        if (!open) SetSaturation(holder, 0f);

        var btnImg = holder.gameObject.AddComponent<Image>();
        btnImg.color = new Color(0, 0, 0, 0);
        btnImg.raycastTarget = true;
        var btn = holder.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() =>
        {
            if (WorldMap.IsOpen(w)) ShowSheet(w);
            else Toast(w.city + " oldingi shaharni tugatganda ochiladi", Turquoise);
        });
        return holder;
    }

    // Rasm kelguncha: gumbazli bino ko'rinishidagi oddiy belgi
    RectTransform PlaceholderMonument(RectTransform parent, WorldMap.World w)
    {
        var b = NewRect("Placeholder", parent, new Vector2(300, 300), new Vector2(0, 20));
        var tile = Hex("2FA3B5");
        // asosiy bino (peshtoq)
        NewImage("Base", b, sRound, Hex("E9C48A"), new Vector2(230, 150), new Vector2(0, -50), true);
        NewImage("Portal", b, sRound, Hex("F4DDB0"), new Vector2(120, 190), new Vector2(0, -30), true);
        NewImage("Arch", b, sRound, tile, new Vector2(70, 120), new Vector2(0, -50), true);
        // gumbaz
        NewImage("Drum", b, sRound, Hex("E9C48A"), new Vector2(110, 50), new Vector2(0, 80), true);
        NewImage("Dome", b, sRound, tile, new Vector2(130, 130), new Vector2(0, 130), false);
        NewImage("Spire", b, sRound, Gold, new Vector2(14, 40), new Vector2(0, 205), true);
        // minoralar
        foreach (float x in new[] { -125f, 125f })
        {
            NewImage("Minaret", b, sRound, Hex("E9C48A"), new Vector2(34, 230), new Vector2(x, 0), true);
            NewImage("Band", b, sRound, tile, new Vector2(38, 22), new Vector2(x, 60), true);
            NewImage("Top", b, sRound, w.color, new Vector2(44, 44), new Vector2(x, 122), false);
        }
        foreach (var img in b.GetComponentsInChildren<Image>()) if (img.type == Image.Type.Sliced) img.pixelsPerUnitMultiplier = 6f;
        return b;
    }

    void SetSaturation(RectTransform t, float s)
    {
        if (grayShader == null) return;
        Material m = null;
        if (s < 1f)
        {
            m = new Material(grayShader);
            m.SetFloat("_Saturation", s);
        }
        foreach (var g in t.GetComponentsInChildren<Graphic>(true))
            if (!(g is TMP_Text)) g.material = m;
    }

    IEnumerator Reveal(WorldMap.World w)
    {
        var t = landmarks[w.id];
        SetSaturation(t, 0f);
        var first = t.GetComponentInChildren<Image>();
        var mat = first != null ? first.material : null;
        yield return Wait(0.9f);
        Toast(w.city + " ochildi! " + w.monument, Green);
        float time = 0;
        while (time < 1.4f)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / 1.4f);
            if (mat != null) mat.SetFloat("_Saturation", k);
            t.localScale = Vector3.one * LandScale * (1f + 0.15f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        SetSaturation(t, 1f);
        t.localScale = Vector3.one * LandScale;
        StartCoroutine(Sparkles(t.anchoredPosition));
        PlayerPrefs.SetInt("map_seen_" + w.id, 1);
        PlayerPrefs.Save();
    }

    IEnumerator Sparkles(Vector2 at)
    {
        int n = 14;
        var dots = new RectTransform[n];
        var imgs = new Image[n];
        for (int i = 0; i < n; i++)
        {
            imgs[i] = NewImage("Spark", map, i % 2 == 0 ? sStar : sRound, i % 2 == 0 ? Gold : Color.white, new Vector2(34, 34), at, false);
            dots[i] = imgs[i].rectTransform;
        }
        yield return Tween(0.8f, k =>
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                dots[i].anchoredPosition = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (60f + 260f * OutCubic(k));
                var c = imgs[i].color; c.a = 1f - k; imgs[i].color = c;
            }
        });
        foreach (var d in dots) Destroy(d.gameObject);
    }

    RectTransform MakePin(Vector2 pos)
    {
        var pin = NewRect("Pin", map, new Vector2(90, 120), pos);
        NewImage("Shadow", pin, sRound, new Color(0, 0, 0, 0.25f), new Vector2(50, 16), new Vector2(0, -62), true);
        var tail = NewImage("Tail", pin, sRound, Pomegranate, new Vector2(34, 34), new Vector2(0, -28), true);
        tail.pixelsPerUnitMultiplier = 8f;
        tail.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
        NewImage("Head", pin, sRound, Pomegranate, new Vector2(84, 84), new Vector2(0, 8), false);
        NewImage("Dot", pin, sRound, Color.white, new Vector2(34, 34), new Vector2(0, 8), false);
        return pin;
    }

    IEnumerator Bounce(RectTransform rt)
    {
        var p0 = rt.anchoredPosition;
        float t = 0;
        while (rt != null)
        {
            t += Time.unscaledDeltaTime;
            rt.anchoredPosition = p0 + new Vector2(0, Mathf.Abs(Mathf.Sin(t * 3f)) * 24f);
            yield return null;
        }
    }

    // ───────────── Shahar levellari (pastdan chiqadigan oyna) ─────────────
    void ShowSheet(WorldMap.World w)
    {
        if (sheet != null) Destroy(sheet.gameObject);
        sheet = NewRect("Sheet", root, Vector2.zero, Vector2.zero);
        Stretch(sheet);
        var dim = NewImage("Dim", sheet, null, new Color(0, 0, 0, 0.45f), Vector2.zero, Vector2.zero, false);
        Stretch(dim.rectTransform);
        dim.raycastTarget = true;
        dim.gameObject.AddComponent<Button>().onClick.AddListener(HideSheet);

        // panel telefonning xavfsiz hududi ichida, ekran pastiga yopishgan
        var safeArea = NewRect("Safe", sheet, Vector2.zero, Vector2.zero);
        Stretch(safeArea);
        safeArea.gameObject.AddComponent<SafeAreaFitter>();
        Image panel = cardSprite != null
            ? NewImage("Panel", safeArea, cardSprite, Color.white, new Vector2(1000, 760), new Vector2(0, 420), true)
            : NewImage("Panel", safeArea, sRound, TealFace, new Vector2(1000, 760), new Vector2(0, 420), true);
        panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        if (cardSprite != null) panel.pixelsPerUnitMultiplier = cardPpum;
        panel.raycastTarget = true;
        var p = panel.rectTransform;

        NewText(w.city, p, 72, TitleGold, new Vector2(860, 90), new Vector2(0, 280), TextAlignmentOptions.Center, true);
        if (ornamentSprite != null) NewImage("ornament", p, ornamentSprite, Color.white, new Vector2(520, 60), new Vector2(0, 205), false);
        NewText(w.monument + "  •  " + w.theme, p, 32, Soft, new Vector2(860, 50), new Vector2(0, 150), TextAlignmentOptions.Center, false);

        int current = WorldMap.Current;
        for (int i = 0; i < w.count; i++)
        {
            int n = w.first + i;
            float x = -330f + i * 220f;
            LevelNode(p, n, n == current, w.color, new Vector2(x, -20));
        }

        var close = buttonSprite != null
            ? NewImage("CloseButton", p, buttonSprite, Color.white, new Vector2(380, 101), new Vector2(0, -270), false)
            : NewImage("CloseButton", p, sRound, Gold, new Vector2(380, 101), new Vector2(0, -270), true);
        close.raycastTarget = true;
        var s = close.gameObject.AddComponent<SoftShadow>();
        s.shape = SoftShadow.Shape.Silhouette;
        s.color = new Color(0.18f, 0.10f, 0.03f, 0.45f); s.blur = 18f; s.offset = new Vector2(0, -10);
        NewText("Yopish", close.transform, 38, ButtonInk, new Vector2(300, 90), Vector2.zero, TextAlignmentOptions.Center, false);
        close.gameObject.AddComponent<Button>().onClick.AddListener(HideSheet);

        StartCoroutine(Tween(0.35f, k => { if (p != null) p.anchoredPosition = new Vector2(0, Mathf.LerpUnclamped(-400f, 420f, OutBack(k))); }));
        toast.SetParent(sheet, true);
        toast.SetAsLastSibling();
    }

    protected override bool OnBack()
    {
        if (sheet != null) { HideSheet(); return true; }
        return base.OnBack();
    }

    void HideSheet()
    {
        if (sheet == null) return;
        toast.SetParent(card, true);
        Destroy(sheet.gameObject);
        sheet = null;
    }

    void LevelNode(RectTransform parent, int n, bool isCurrent, Color worldColor, Vector2 pos)
    {
        bool done = WorldMap.IsDone(n), open = WorldMap.IsUnlocked(n), exists = WorldMap.Exists(n);
        float size = isCurrent ? 180f : 150f;

        var rim = NewImage("Level" + n, parent, sRound, open ? DarkGold : new Color(1, 1, 1, 0.18f), Vector2.one * size, pos, false).rectTransform;
        var sh = rim.gameObject.AddComponent<SoftShadow>();
        sh.color = new Color(0, 0, 0, 0.4f); sh.blur = 20f; sh.offset = new Vector2(0, -10);
        NewImage("Gold", rim, sRound, open ? Gold : new Color(1, 1, 1, 0.08f), Vector2.one * (size - 12), Vector2.zero, false);
        Color face = done ? worldColor : isCurrent ? Hex("FFF1C6") : new Color(0.06f, 0.18f, 0.22f, 1f);
        NewImage("Face", rim, sRound, face, Vector2.one * (size - 30), Vector2.zero, false);
        Color numCol = done ? Color.white : isCurrent ? ButtonInk : new Color(1, 1, 1, 0.35f);
        NewText(n.ToString(), rim, isCurrent ? 72 : 60, numCol, Vector2.one * (size - 30), new Vector2(0, 2), TextAlignmentOptions.Center, true);

        if (done)
        {
            var badge = NewImage("Badge", rim, sRound, DarkGold, new Vector2(54, 54), new Vector2(size * 0.36f, -size * 0.36f), false).rectTransform;
            NewImage("Star", badge, sStar, Hex("FFE08A"), new Vector2(40, 40), Vector2.zero, false);
        }
        if (isCurrent && exists)
        {
            var tag = NewImage("Tag", rim, sRound, Pomegranate, new Vector2(150, 50), new Vector2(0, -size / 2f - 12), true).rectTransform;
            NewText("O'yna", tag, 30, Color.white, new Vector2(140, 46), Vector2.zero, TextAlignmentOptions.Center, true);
        }
        if (isCurrent) StartCoroutine(Pulse(rim));

        rim.GetComponent<Image>().raycastTarget = true;
        var btn = rim.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(() =>
        {
            if (!open) Toast("Avval Level " + (n - 1) + " ni tugating", Turquoise);
            else if (!exists) Toast("Bu level tez orada qo'shiladi", Turquoise);
            else WorldMap.Play(n);
        });
    }

    IEnumerator Pulse(RectTransform rt)
    {
        float t = 0;
        while (rt != null)
        {
            t += Time.unscaledDeltaTime;
            rt.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * 4f));
            yield return null;
        }
    }

    // O'zbekiston chegarasi (taxminiy): uzunlik, kenglik juftliklari. Xarita: 55.5..73.7 E, 36.8..46.0 N
    static readonly float[] Border =
    {
        56.0f,41.3f, 56.0f,45.0f, 58.5f,45.6f, 59.4f,44.9f, 61.0f,44.4f, 62.0f,43.5f, 64.9f,43.7f, 65.5f,43.3f,
        66.1f,42.9f, 66.0f,42.0f, 66.5f,42.0f, 68.0f,41.0f, 68.6f,40.6f, 69.1f,41.4f, 70.0f,42.0f, 70.9f,42.3f,
        71.2f,42.0f, 70.4f,41.5f, 71.0f,41.2f, 71.9f,41.4f, 72.2f,41.1f, 73.1f,40.9f, 72.6f,40.5f, 71.7f,40.2f,
        70.6f,40.2f, 70.5f,40.9f, 69.5f,40.1f, 68.6f,39.6f, 67.4f,39.6f, 67.7f,39.0f, 68.2f,38.9f, 68.4f,38.2f,
        67.8f,37.2f, 67.0f,37.4f, 66.5f,37.4f, 66.6f,38.0f, 65.6f,38.3f, 64.2f,38.9f, 63.5f,39.4f, 62.4f,40.0f,
        61.9f,41.1f, 61.0f,41.2f, 60.1f,41.4f, 60.0f,42.2f, 58.6f,42.7f, 58.2f,42.4f, 57.0f,41.3f
    };

    static Texture2D countryTex;
    static Texture2D CountryTexture()
    {
        if (countryTex != null) return countryTex;
        int W = 1200, H = 807;
        int n = Border.Length / 2;
        var px = new Vector2[n];
        for (int i = 0; i < n; i++) px[i] = new Vector2((Border[i * 2] - 55.5f) / 18.2f * W, (Border[i * 2 + 1] - 36.8f) / 9.2f * H);
        var aral = new Vector2((59.6f - 55.5f) / 18.2f * W, (45.2f - 36.8f) / 9.2f * H);
        float sc = W / 900f;
        Color land = new Color(0.98f, 0.86f, 0.58f), land2 = new Color(0.93f, 0.75f, 0.45f);
        Color edge = new Color(0.62f, 0.38f, 0.16f), glow = new Color(1f, 0.95f, 0.78f);
        Color water = new Color(0.36f, 0.74f, 0.82f);
        var cols = new Color32[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                var q = new Vector2(x + 0.5f, y + 0.5f);
                bool inside = false; float dmin = 1e9f;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    var a = px[i]; var b = px[j];
                    if (((a.y > q.y) != (b.y > q.y)) && (q.x < (b.x - a.x) * (q.y - a.y) / (b.y - a.y) + a.x)) inside = !inside;
                    var ab = b - a; float tt = Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                    float d = (a + ab * tt - q).sqrMagnitude; if (d < dmin) dmin = d;
                }
                float dist = Mathf.Sqrt(dmin);
                Color c = new Color(0, 0, 0, 0);
                float sd = (inside ? dist : -dist) / sc;   // ishorali masofa (900 px o'lchovda)
                if (sd > -3.5f)
                {
                    // ichkarida: chetga yaqin joy biroz to'qroq, o'rtasi yorug'
                    Color inner = Color.Lerp(land2, land, Mathf.Clamp01(sd / 40f));
                    c = Color.Lerp(edge, inner, Mathf.SmoothStep(0f, 1f, (sd - 3f) / 4f));
                    c.a = Mathf.SmoothStep(0f, 1f, (sd + 3.5f) / 1.6f);
                }
                if (sd < 0 && sd > -16f)
                {
                    // tashqarida yumshoq yorug' hoshiya
                    Color g2 = glow; g2.a = 0.6f * (1f - (-sd) / 16f);
                    c = Color.Lerp(g2, new Color(c.r, c.g, c.b, 1f), c.a);
                    c.a = Mathf.Max(c.a, g2.a);
                }
                // Orol dengizi
                float ad = (Vector2.Distance(q, aral) / sc) - 34f;
                if (ad < 1.5f) { Color wc = Color.Lerp(water, new Color(0.55f, 0.85f, 0.9f), Mathf.Clamp01(-ad / 30f)); c = Color.Lerp(wc, c, Mathf.SmoothStep(0f, 1f, (ad + 1.5f) / 3f)); }
                cols[y * W + x] = c;
            }
        countryTex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        countryTex.wrapMode = TextureWrapMode.Clamp;
        countryTex.SetPixels32(cols);
        countryTex.Apply();
        return countryTex;
    }

    // 8 qirrali yulduz naqshi (takrorlanadigan plitka)
    static Texture2D StarTile(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;
        var px = new Color32[s * s];
        float c = s / 2f, R = s * 0.36f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x + 0.5f - c, dy = y + 0.5f - c;
                // ikki kvadrat (biri 45 gradusga burilgan) chegarasi = 8 qirrali yulduz
                float sq1 = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                float sq2 = (Mathf.Abs(dx) + Mathf.Abs(dy)) * 0.7071f;
                float star = Mathf.Max(sq1, sq2);
                float d = Mathf.Abs(star - R);
                float a = Mathf.Clamp01(2.2f - d);
                // burchaklarda kichik romb
                float corner = Mathf.Abs(Mathf.Abs(dx) + Mathf.Abs(dy) - s * 0.95f);
                a = Mathf.Max(a, Mathf.Clamp01(2.2f - corner));
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }
}
