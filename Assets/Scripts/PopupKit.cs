using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Kichik oynalar uchun umumiy yordamchi: Sozlamalar uslubini (karta, oltin shrift, tugma) oladi.
public static class PopupKit
{
    public static readonly Color TitleGold = Hex("E8B84B");
    public static readonly Color Ink = Hex("0F2A4A");
    public static readonly Color Gold = Hex("F2B33D");
    public static readonly Color DarkGold = Hex("C98A1B");
    public static readonly Color Teal = Hex("0E3B4A");

    public class Theme
    {
        public Sprite card, ornament, button;
        public float cardPpum = 1f;
        public TMP_FontAsset titleFont, bodyFont;
        public Material titleMat, bodyMat;
    }

    public static Theme LoadTheme()
    {
        var th = new Theme();
        var sp = UnityEngine.Object.FindFirstObjectByType<SettingsPanel>(FindObjectsInactive.Include);
        if (sp == null || sp.panel == null) return th;
        var cardT = sp.panel.transform.Find("card");
        if (cardT == null) return th;
        var img = cardT.GetComponent<Image>();
        if (img != null) { th.card = img.sprite; th.cardPpum = img.pixelsPerUnitMultiplier; }
        var orn = cardT.Find("SettingsTitle/ornament");
        if (orn != null && orn.GetComponent<Image>() != null) th.ornament = orn.GetComponent<Image>().sprite;
        var title = cardT.Find("SettingsTitle");
        if (title != null && title.GetComponent<TMP_Text>() != null)
        { th.titleFont = title.GetComponent<TMP_Text>().font; th.titleMat = title.GetComponent<TMP_Text>().fontSharedMaterial; }
        var btn = cardT.Find("CloseButton");
        if (btn != null)
        {
            if (btn.GetComponent<Image>() != null) th.button = btn.GetComponent<Image>().sprite;
            var bt = btn.GetComponentInChildren<TMP_Text>(true);
            if (bt != null) { th.bodyFont = bt.font; th.bodyMat = bt.fontSharedMaterial; }
        }
        return th;
    }

    public static RectTransform NewCanvas(string name, int order, bool keep)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        ScreenFit.Setup(go.GetComponent<CanvasScaler>());
        if (keep) UnityEngine.Object.DontDestroyOnLoad(go);
        return (RectTransform)go.transform;
    }

    public static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size; rt.anchoredPosition = pos;
        return rt;
    }

    public static Image Img(string name, Transform parent, Sprite s, Color c, Vector2 size, Vector2 pos, bool sliced)
    {
        var img = Rect(name, parent, size, pos).gameObject.AddComponent<Image>();
        img.sprite = s; img.color = c; img.raycastTarget = false;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        return img;
    }

    public static TextMeshProUGUI Text(string txt, Transform parent, float size, Color c, Vector2 box, Vector2 pos, TMP_FontAsset f, Material m)
    {
        var t = Rect("Text", parent, box, pos).gameObject.AddComponent<TextMeshProUGUI>();
        if (f != null) { t.font = f; if (m != null) t.fontSharedMaterial = m; }
        t.text = txt; t.fontSize = size; t.fontStyle = FontStyles.Bold; t.color = c;
        t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        t.enableAutoSizing = true; t.fontSizeMin = size * 0.55f; t.fontSizeMax = size;
        return t;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    public static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }

    static Sprite round;
    public static Sprite Round()
    {
        if (round != null) return round;
        int r = 48, s = r * 2 + 2;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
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
        tex.SetPixels32(px); tex.Apply();
        round = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        return round;
    }

    // Tanga belgisi (oltin doira + yulduzcha o'rnida yorug' nuqta)
    public static RectTransform Coin(Transform parent, float size, Vector2 pos)
    {
        var o = Img("Coin", parent, Round(), DarkGold, Vector2.one * size, pos, false).rectTransform;
        Img("Face", o, Round(), Gold, Vector2.one * size * 0.8f, Vector2.zero, false);
        Img("Shine", o, Round(), new Color(1f, 0.9f, 0.55f), Vector2.one * size * 0.36f, Vector2.zero, false);
        return o;
    }

    public static Button GoldButton(Theme th, Transform parent, string label, Vector2 pos, Action onClick)
    {
        var size = new Vector2(340, 100);
        Image face = th.button != null
            ? Img(label + "Button", parent, th.button, Color.white, size, pos, false)
            : Img(label + "Button", parent, Round(), Gold, size, pos, true);
        face.raycastTarget = true;
        var b = face.gameObject.AddComponent<Button>();
        b.targetGraphic = face;
        b.onClick.AddListener(() => onClick());
        Text(label, face.transform, 40, Ink, new Vector2(280, 86), Vector2.zero, th.bodyFont, th.bodyMat);
        return b;
    }

    public static IEnumerator Tween(float dur, Action<float> f)
    {
        float t = 0;
        while (t < dur) { t += Time.unscaledDeltaTime; f(Mathf.Clamp01(t / dur)); yield return null; }
        f(1f);
    }

    public static float OutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
    }
}

// "O'yindan chiqasizmi?" oynasi (bosh sahifada orqaga bosilganda)
public class ExitDialog : MonoBehaviour
{
    static ExitDialog open;
    RectTransform root, card;

    public static void Show()
    {
        if (open != null) return;
        open = new GameObject("ExitDialog").AddComponent<ExitDialog>();
    }

    void Start()
    {
        var th = PopupKit.LoadTheme();
        root = PopupKit.NewCanvas("ExitDialogCanvas", 900, false);
        var dim = PopupKit.Img("Dim", root, null, new Color(0.02f, 0.05f, 0.08f, 0.7f), Vector2.zero, Vector2.zero, false);
        PopupKit.Stretch(dim.rectTransform);
        dim.raycastTarget = true;
        dim.gameObject.AddComponent<Button>().onClick.AddListener(Close);

        Image c = th.card != null
            ? PopupKit.Img("Card", root, th.card, Color.white, new Vector2(820, 560), Vector2.zero, true)
            : PopupKit.Img("Card", root, PopupKit.Round(), PopupKit.Teal, new Vector2(820, 560), Vector2.zero, true);
        if (th.card != null) c.pixelsPerUnitMultiplier = th.cardPpum;
        c.raycastTarget = true;
        card = c.rectTransform;
        PopupKit.Text("Chiqasizmi?", card, 76, PopupKit.TitleGold, new Vector2(700, 100), new Vector2(0, 170), th.titleFont, th.titleMat);
        if (th.ornament != null) PopupKit.Img("ornament", card, th.ornament, Color.white, new Vector2(500, 56), new Vector2(0, 100), false);
        PopupKit.Text("Bo'yashni keyin davom ettirish mumkin", card, 36, new Color(1, 1, 1, 0.8f), new Vector2(720, 60), new Vector2(0, 20), th.bodyFont, th.bodyMat);
        PopupKit.GoldButton(th, card, "Ha, chiqish", new Vector2(-185, -150), Quit);
        PopupKit.GoldButton(th, card, "Qolaman", new Vector2(185, -150), Close);

        BackButton.Push(OnBack);
        StartCoroutine(PopupKit.Tween(0.3f, t => card.localScale = Vector3.one * PopupKit.OutBack(t)));
    }

    bool OnBack() { Close(); return true; }

    void Close() { Destroy(gameObject); }

    void Quit()
    {
        PlayerPrefs.Save();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    void OnDestroy()
    {
        BackButton.Pop(OnBack);
        if (root != null) Destroy(root.gameObject);
        if (open == this) open = null;
    }
}
