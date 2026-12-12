using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Do'kon ma'lumotlari: faqat o'yin tangalari bilan, haqiqiy pul yo'q (bolalar uchun xavfsiz).
public static class Shop
{
    public class Palette
    {
        public string id, title;
        public int price;
        public string[] colors;
        public Palette(string id, string title, int price, params string[] colors) { this.id = id; this.title = title; this.price = price; this.colors = colors; }
    }

    // Yangi palitra qo'shish uchun shu ro'yxatga bitta qator yozing.
    public static readonly Palette[] Palettes =
    {
        new Palette("classic", "Milliy ranglar", 0, "23A9B5", "F2B33D", "C8343A", "1E4D8C", "3E9B5A"),
        new Palette("samarqand", "Samarqand firuzasi", 150, "0E7C86", "23A9B5", "7FD6DC", "1E4D8C", "F5E6C8"),
        new Palette("buxoro", "Buxoro oltini", 200, "8C5A12", "C98A1B", "F2B33D", "FFE08A", "5A2E0E"),
        new Palette("xiva", "Xiva anori", 200, "7A1020", "C8343A", "E8892B", "F6B2A0", "2F5D3A"),
        new Palette("fargona", "Farg'ona atlasi", 300, "6A1B9A", "D81B60", "FFC107", "00ACC1", "43A047"),
    };

    public static bool Owns(Palette p) { return p.price == 0 || PlayerPrefs.GetInt("palette_" + p.id, 0) == 1; }
    public static string Selected { get { return PlayerPrefs.GetString("palette", "classic"); } }
    public static event Action PaletteChanged;

    public static bool Buy(Palette p)
    {
        if (Owns(p)) return true;
        if (!Coins.TrySpend(p.price, "Do'kon: " + p.title)) return false;
        PlayerPrefs.SetInt("palette_" + p.id, 1);
        Select(p);
        return true;
    }

    public static void Select(Palette p)
    {
        if (!Owns(p)) return;
        PlayerPrefs.SetString("palette", p.id);
        PlayerPrefs.Save();
        if (PaletteChanged != null) PaletteChanged();
    }

    public static Color[] SelectedColors()
    {
        foreach (var p in Palettes)
            if (p.id == Selected)
            {
                var c = new Color[p.colors.Length];
                for (int i = 0; i < c.Length; i++) ColorUtility.TryParseHtmlString("#" + p.colors[i], out c[i]);
                return c;
            }
        return null;
    }

    public static bool BuyHints(int count, int price)
    {
        if (!Coins.TrySpend(price, "Do'kon: " + count + " ta maslahat")) return false;
        PlayerPrefs.SetInt("hints_bought", Coins.HintsBought + count);
        Coins.SetHints(Coins.Hints + count);
        Achievements.CheckAll();
        return true;
    }
}

// "Do'kon" sahifasi (butun ekran). ShopWindow.Open() bilan ochiladi.
public class ShopWindow : FullScreenPage
{
    public static void Open() { OpenPage<ShopWindow>(); }

    protected override string Title { get { return "Do'kon"; } }

    protected override void BuildContent()
    {
        MakeList(690, -720);
        FillList(true);
    }

    void FillList(bool forAnim)
    {
        for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
        float y = -6f;
        int n = 0;

        y = Header("Maslahatlar", y);
        Add(HintRow(1, Coins.HintPrice, ref y), forAnim, ref n);
        Add(HintRow(5, 120, ref y), forAnim, ref n);

        y -= 10f;
        y = Header("Ranglar palitrasi", y);
        foreach (var p in Shop.Palettes) Add(PaletteRow(p, ref y), forAnim, ref n);

        content.sizeDelta = new Vector2(860, -y + 10f);
    }

    void Add(RectTransform r, bool forAnim, ref int n)
    {
        if (forAnim && n < 7) animRows.Add(r);
        n++;
    }

    RectTransform HintRow(int count, int price, ref float y)
    {
        var bg = Row("Hint" + count, 860, 140, ref y, new Color(1, 1, 1, 0.07f));
        var m = NewImage("Icon", bg, sRound, DarkGold, new Vector2(100, 100), new Vector2(-360, 0), false).rectTransform;
        NewImage("Face", m, sRound, Turquoise, new Vector2(84, 84), Vector2.zero, false);
        NewText(count.ToString(), m, 48, Color.white, new Vector2(84, 84), Vector2.zero, TextAlignmentOptions.Center, true);
        NewText(count == 1 ? "1 ta maslahat" : count + " ta maslahat", bg, 38, Color.white, new Vector2(400, 50), new Vector2(-95, 24), TextAlignmentOptions.Left, true);
        NewText(count == 1 ? "Qiyin joyni ko'rsatib beradi" : "Arzonroq to'plam", bg, 28, Soft, new Vector2(400, 40), new Vector2(-95, -24), TextAlignmentOptions.Left, false);
        PriceButton(bg, price, () =>
        {
            if (Shop.BuyHints(count, price)) Toast("+" + count + " maslahat! Hozir sizda: " + Coins.Hints, Green);
            else Toast("Tanga yetarli emas. Level tugatib tanga yig'ing!", Pomegranate);
        });
        return bg;
    }

    RectTransform PaletteRow(Shop.Palette p, ref float y)
    {
        bool owns = Shop.Owns(p), selected = Shop.Selected == p.id;
        var bg = Row("Palette_" + p.id, 860, 140, ref y, selected ? new Color(0.91f, 0.72f, 0.29f, 0.16f) : new Color(1, 1, 1, 0.07f));

        NewText(p.title, bg, 36, selected ? TitleGold : Color.white, new Vector2(540, 50), new Vector2(-140, 28), TextAlignmentOptions.Left, true);
        for (int i = 0; i < p.colors.Length; i++)
        {
            var d = NewImage("Dot", bg, sRound, new Color(1, 1, 1, 0.85f), new Vector2(52, 52), new Vector2(-380 + i * 62, -26), false);
            NewImage("C", d.rectTransform, sRound, Hex(p.colors[i]), new Vector2(43, 43), Vector2.zero, false);
        }

        var pos = new Vector2(305, 0);
        if (selected) Pill(bg, "Tanlangan", new Color(1, 1, 1, 0.15f), Color.white, pos, null);
        else if (owns) Pill(bg, "Tanlash", Turquoise, Color.white, pos, () => { Shop.Select(p); Toast(p.title + " tanlandi", Green); FillList(false); });
        else PriceButton(bg, p.price, () =>
        {
            if (Shop.Buy(p)) { Toast(p.title + " sizniki!", Green); FillList(false); }
            else Toast("Tanga yetarli emas. Level tugatib tanga yig'ing!", Pomegranate);
        });
        return bg;
    }

    void PriceButton(RectTransform row, int price, UnityAction onClick)
    {
        var b = Pill(row, price.ToString(), Gold, ButtonInk, new Vector2(305, 0), onClick);
        var t = b.GetComponentInChildren<TextMeshProUGUI>().rectTransform;
        t.anchoredPosition = new Vector2(24, 0);
        t.sizeDelta = new Vector2(120, 72);
        MakeCoin(b, 44f, new Vector2(-60, 0));
        if (Coins.Balance < price) b.GetComponent<Image>().color = new Color(0.65f, 0.6f, 0.5f, 1f);
    }
}
