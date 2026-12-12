using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Kolleksiya ma'lumotlari. Har bir buyum bitta levelga bog'liq:
// level tugatilganda buyum ochiladi va bola o'zi bo'yagan naqshni shu yerda qayta ko'radi.
public static class Collection
{
    public class Item
    {
        public string level, title, category, fact;
        public Item(string level, string title, string category, string fact)
        { this.level = level; this.title = title; this.category = category; this.fact = fact; }
    }

    // Yangi buyum qo'shish uchun shu ro'yxatga bitta qator yozing (level papkasi nomi Resources ichida).
    public static readonly Item[] Items =
    {
        new Item("Level01", "Bodom guli", "Atlas",
            "Atlas — ipakdan to'qiladigan yorqin o'zbek matosi. Uning eng mashhur ustalari Marg'ilonda yashaydi. Bodom naqshi o'zbek bezaklarida eng ko'p uchraydigan naqshlardan biri bo'lib, to'kinlik va baraka ramzi sanaladi."),
        new Item("Level02", "Marg'ilon adrasi", "Adras",
            "Adras — ipak va paxta iplaridan to'qiladigan mato. U atlasdan qalinroq va mustahkamroq bo'lgani uchun kundalik kiyimlarga ko'p ishlatilgan."),
        new Item("Level03", "Anor", "Suzana",
            "Suzana — qo'lda kashta tikilgan katta bezak mato. Unda ko'pincha anor, gul va quyosh naqshlari bo'ladi. Anor ko'p donli bo'lgani uchun to'kinlik ramzi hisoblanadi."),
        new Item("Level04", "Chust do'ppisi", "Do'ppi",
            "Chust do'ppisi qora fonda oq qalampir naqshi bilan tanilgan. Qalampir naqshi kiyganni yomon ko'zdan asraydi, deb ishonilgan."),
        new Item("Level05", "Rishton lagani", "Kulolchilik",
            "Rishton — Farg'ona vodiysidagi kulolchilik markazi. Bu yerda yasalgan lagan va kosalar o'ziga xos firuza-ko'k sirlari bilan mashhur."),
        new Item("Level06", "Buxoro zardo'zisi", "Zardo'zlik",
            "Zardo'zlik — matoga oltin va kumush iplar bilan kashta tikish san'ati. Buxoro zardo'zlari bu hunar bilan qadimdan mashhur."),
    };

    public static bool IsOpen(Item it) { return PlayerPrefs.GetInt("done_" + it.level, 0) == 1; }

    public static int OpenCount
    {
        get { int n = 0; foreach (var it in Items) if (IsOpen(it)) n++; return n; }
    }

    public static bool HasArt(string level) { return Resources.Load<TextAsset>(level + "/level") != null; }

    // Levelning bo'yalgan holatini UI ichida chizadi (har bir bo'lak o'z rangida + kontur).
    public static RectTransform BuildArt(Transform parent, string level, float size, bool colored)
    {
        var holder = new GameObject("Art", typeof(RectTransform)).GetComponent<RectTransform>();
        holder.SetParent(parent, false);
        holder.sizeDelta = new Vector2(size, size);
        var json = Resources.Load<TextAsset>(level + "/level");
        if (json == null) return holder;
        var data = JsonUtility.FromJson<LevelData>(json.text);
        var pal = new Color[data.palette.Length];
        for (int i = 0; i < pal.Length; i++) ColorUtility.TryParseHtmlString(data.palette[i], out pal[i]);
        Color blank = Color.white;
        if (!string.IsNullOrEmpty(data.unpainted)) ColorUtility.TryParseHtmlString(data.unpainted, out blank);
        foreach (var r in data.regions)
        {
            var img = Layer(holder, r.sprite, Resources.Load<Sprite>(level + "/" + r.sprite));
            img.color = colored && r.target >= 0 && r.target < pal.Length ? pal[r.target] : blank;
        }
        Layer(holder, "Outline", Resources.Load<Sprite>(level + "/outline"));
        return holder;
    }

    static Image Layer(RectTransform parent, string name, Sprite sp)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.sprite = sp;
        img.raycastTarget = false;
        return img;
    }
}

// "Kolleksiya" sahifasi (butun ekran). CollectionWindow.Open() bilan ochiladi.
public class CollectionWindow : FullScreenPage
{
    public static void Open() { OpenPage<CollectionWindow>(); }

    protected override string Title { get { return "Kolleksiya"; } }

    RectTransform detail;

    protected override void BuildContent()
    {
        int open = Collection.OpenCount, total = Collection.Items.Length;
        var sum = NewImage("Summary", card, sRound, new Color(1, 1, 1, 0.08f), new Vector2(860, 116), new Vector2(0, 600), true).rectTransform;
        var ic = NewImage("Icon", sum, sRound, DarkGold, new Vector2(84, 84), new Vector2(-365, 0), false).rectTransform;
        NewImage("Face", ic, sRound, Turquoise, new Vector2(68, 68), Vector2.zero, false);
        NewImage("Star", ic, sStar, Hex("FFE08A"), new Vector2(46, 46), Vector2.zero, false);
        NewText("Yig'ilgan naqshlar", sum, 38, Color.white, new Vector2(480, 50), new Vector2(-70, 22), TextAlignmentOptions.Left, false);
        Bar(sum, new Vector2(480, 20), new Vector2(-70, -26), total == 0 ? 0 : (float)open / total, Turquoise);
        NewText(open + " / " + total, sum, 52, TitleGold, new Vector2(170, 90), new Vector2(320, 0), TextAlignmentOptions.Right, true);
        animRows.Add(sum);

        MakeList(520, -720);
        const float cw = 420f, ch = 540f, gap = 20f;
        float y = -6f;
        for (int i = 0; i < Collection.Items.Length; i++)
        {
            int col = i % 2;
            if (col == 0 && i > 0) y -= ch + gap;
            var c = ItemCard(Collection.Items[i], i, new Vector2(col == 0 ? -(cw + gap) / 2f : (cw + gap) / 2f, y - ch / 2f), new Vector2(cw, ch));
            if (i < 4) animRows.Add(c);
        }
        y -= ch + 10f;
        content.sizeDelta = new Vector2(860, -y);
    }

    RectTransform ItemCard(Collection.Item it, int index, Vector2 pos, Vector2 size)
    {
        bool open = Collection.IsOpen(it);
        var bg = NewImage("Item_" + it.level, content, sRound, open ? new Color(0.91f, 0.72f, 0.29f, 0.16f) : new Color(1, 1, 1, 0.07f), size, pos, true).rectTransform;
        bg.anchorMin = bg.anchorMax = new Vector2(0.5f, 1f);

        // rasm ramkasi: oltin hoshiya + krem fon
        var frame = NewImage("Frame", bg, sRound, open ? DarkGold : new Color(1, 1, 1, 0.15f), new Vector2(350, 350), new Vector2(0, 60), true).rectTransform;
        var paper = NewImage("Paper", frame, sRound, open ? Hex("FFF7E6") : new Color(0.06f, 0.18f, 0.22f, 1f), new Vector2(334, 334), Vector2.zero, true).rectTransform;
        paper.gameObject.AddComponent<RectMask2D>();
        if (open && Collection.HasArt(it.level)) Collection.BuildArt(paper, it.level, 320, true);
        else
        {
            NewImage("Star", paper, sStar, new Color(1, 1, 1, 0.12f), new Vector2(220, 220), Vector2.zero, false);
            NewText("?", paper, 120, new Color(1, 1, 1, 0.45f), new Vector2(200, 200), new Vector2(0, -6), TextAlignmentOptions.Center, true);
        }

        NewText(it.title, bg, 36, open ? TitleGold : Color.white, new Vector2(390, 50), new Vector2(0, -158), TextAlignmentOptions.Center, true);
        NewText(open ? it.category : "Level " + (index + 1) + " ni tugating", bg, 27, Soft, new Vector2(390, 40), new Vector2(0, -206), TextAlignmentOptions.Center, false);

        bg.GetComponent<Image>().raycastTarget = true;
        var btn = bg.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(() =>
        {
            if (open) ShowDetail(it);
            else Toast("Bu naqsh Level " + (index + 1) + " tugaganda ochiladi", Turquoise);
        });
        return bg;
    }

    // Bosilgan buyum haqida kattaroq rasm va qisqa ma'lumot
    void ShowDetail(Collection.Item it)
    {
        if (detail != null) Destroy(detail.gameObject);
        detail = NewRect("Detail", card, new Vector2(CardW, CardH), Vector2.zero);
        var dim = NewImage("Dim", detail, sRound, new Color(0.035f, 0.17f, 0.21f, 1f), new Vector2(CardW - 44, CardH - 44), Vector2.zero, true);
        dim.raycastTarget = true;
        // karta uzun ekranda cho'zilganda ham butun kartani yopsin
        Stretch(detail);
        Stretch(dim.rectTransform); dim.rectTransform.offsetMin = new Vector2(22, 22); dim.rectTransform.offsetMax = new Vector2(-22, -22);

        NewText(it.title, detail, 64, TitleGold, new Vector2(860, 80), new Vector2(0, 640), TextAlignmentOptions.Center, true);
        NewText(it.category, detail, 34, Soft, new Vector2(860, 50), new Vector2(0, 575), TextAlignmentOptions.Center, false);

        var frame = NewImage("Frame", detail, sRound, DarkGold, new Vector2(640, 640), new Vector2(0, 205), true).rectTransform;
        var fs = frame.gameObject.AddComponent<SoftShadow>();
        fs.color = new Color(0, 0, 0, 0.5f); fs.blur = 30f; fs.offset = new Vector2(0, -12);
        var paper = NewImage("Paper", frame, sRound, Hex("FFF7E6"), new Vector2(616, 616), Vector2.zero, true).rectTransform;
        if (Collection.HasArt(it.level)) Collection.BuildArt(paper, it.level, 590, true);

        var info = NewImage("Info", detail, sRound, new Color(1, 1, 1, 0.08f), new Vector2(860, 380), new Vector2(0, -330), true).rectTransform;
        var t = NewText(it.fact, info, 34, Color.white, new Vector2(800, 340), Vector2.zero, TextAlignmentOptions.TopLeft, false);
        t.fontStyle = FontStyles.Normal;
        t.lineSpacing = 8;

        var close = buttonSprite != null
            ? NewImage("CloseButton", detail, buttonSprite, Color.white, new Vector2(380, 101), new Vector2(0, -620), false)
            : NewImage("CloseButton", detail, sRound, Gold, new Vector2(380, 101), new Vector2(0, -620), true);
        close.raycastTarget = true;
        var s = close.gameObject.AddComponent<SoftShadow>();
        s.shape = SoftShadow.Shape.Silhouette;
        s.color = new Color(0.18f, 0.10f, 0.03f, 0.45f); s.blur = 18f; s.offset = new Vector2(0, -10);
        NewText("Yopish", close.transform, 38, ButtonInk, new Vector2(300, 90), Vector2.zero, TextAlignmentOptions.Center, false);
        close.gameObject.AddComponent<Button>().onClick.AddListener(HideDetail);

        StartCoroutine(Tween(0.35f, k => detail.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, OutBack(k))));
    }

    protected override bool OnBack()
    {
        if (detail != null) { HideDetail(); return true; }
        return base.OnBack();
    }

    void HideDetail()
    {
        if (detail != null) Destroy(detail.gameObject);
        detail = null;
    }
}
