using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PaintGame : MonoBehaviour
{
    [Header("Taxta va palitra")]
    public RectTransform board;
    public RectTransform paletteRoot;
    public Sprite roundSprite;

    [Header("HUD")]
    public Image progressFill;
    public TextMeshProUGUI progressText;
    public TextMeshProUGUI coinsText;
    public TextMeshProUGUI hintCountText;

    [Header("Yakun")]
    public LevelCompletePanel completePanel;

    struct Move { public int index; public Color prevColor; public bool prevDone; }

    string levelName;
    bool numbered;
    LevelData level;
    Color[] palette;
    Color unpainted = new Color(1f, 0.992f, 0.957f);
    int selected;
    Image[] regionImages;
    List<TextMeshProUGUI>[] labels;
    Color[] current;
    bool[] done;
    Image[] rings;
    RectTransform[] swatches;
    Stack<Move> history = new Stack<Move>();
    bool finished;

    void Start()
    {
        numbered = GameMode.Numbered;
        levelName = GameMode.LevelName;

        var json = Resources.Load<TextAsset>(levelName + "/level");
        if (json == null) { Debug.LogError("level.json topilmadi: Resources/" + levelName); return; }
        level = JsonUtility.FromJson<LevelData>(json.text);

        if (!string.IsNullOrEmpty(level.unpainted)) ColorUtility.TryParseHtmlString(level.unpainted, out unpainted);
        palette = new Color[level.palette.Length];
        for (int i = 0; i < palette.Length; i++)
            ColorUtility.TryParseHtmlString(level.palette[i], out palette[i]);

        // Erkin bo'yashda do'kondan tanlangan palitra ishlatiladi.
        // Raqamli rejimda esa raqamlar levelning o'z ranglariga bog'liq, ular o'zgarmaydi.
        if (!numbered)
        {
            var shopColors = Shop.SelectedColors();
            if (shopColors != null && shopColors.Length > 0) palette = shopColors;
        }

        SetupTexts();

        BuildBoard();
        BuildPalette();
        SetupPreview();
        Select(0);
        UpdateProgress();
        UpdateHintText();
        if (coinsText != null && coinsText.GetComponent<CoinLabel>() == null) coinsText.gameObject.AddComponent<CoinLabel>();
    }

    void BuildBoard()
    {
        board.sizeDelta = new Vector2(level.width, level.height);
        int n = level.regions.Length;
        regionImages = new Image[n];
        labels = new List<TextMeshProUGUI>[n];
        current = new Color[n];
        done = new bool[n];

        for (int i = 0; i < n; i++)
        {
            var r = level.regions[i];
            var go = new GameObject(r.sprite, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(board, false);
            Stretch((RectTransform)go.transform);

            var img = go.GetComponent<Image>();
            img.sprite = Resources.Load<Sprite>(levelName + "/" + r.sprite);
            img.color = unpainted;
            img.alphaHitTestMinimumThreshold = 0.1f;
            regionImages[i] = img;
            current[i] = unpainted;

            var btn = go.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            int idx = i;
            btn.onClick.AddListener(() => Paint(idx));
        }

        var o = new GameObject("Outline", typeof(RectTransform), typeof(Image));
        o.transform.SetParent(board, false);
        Stretch((RectTransform)o.transform);
        var oi = o.GetComponent<Image>();
        oi.sprite = Resources.Load<Sprite>(levelName + "/outline");
        oi.raycastTarget = false;

        if (numbered)
        {
            var textColor = new Color(0.29f, 0.29f, 0.36f);
            for (int i = 0; i < n; i++)
            {
                var r = level.regions[i];
                labels[i] = new List<TextMeshProUGUI>();
                foreach (var p in r.labels)
                {
                    var pos = new Vector2(p.x - level.width / 2f, level.height / 2f - p.y);
                    labels[i].Add(MakeLabel(board, (r.target + 1).ToString(), r.font, textColor, pos, new Vector2(80, 80)));
                }
            }
        }
    }

    void BuildPalette()
    {
        int n = palette.Length;
        swatches = new RectTransform[n];
        rings = new Image[n];
        // 4 tadan ko'p rang bo'lsa, doirachalar kichrayib bir qatorga sig'adi
        var layout = paletteRoot.GetComponent<HorizontalLayoutGroup>();
        float avail = paletteRoot.rect.width > 0 ? paletteRoot.rect.width : 920f;
        float spacing = layout != null ? layout.spacing : 36f;
        if (n > 4) { spacing = 14f; if (layout != null) layout.spacing = spacing; }
        float slot = Mathf.Min(200f, (avail - (n - 1) * spacing) / n);
        swatchScale = slot / 200f;
        for (int i = 0; i < n; i++)
        {
            var root = new GameObject("Swatch" + i, typeof(RectTransform), typeof(Button));
            root.transform.SetParent(paletteRoot, false);
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(slot, 240);
            var btn = root.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            int idx = i;
            btn.onClick.AddListener(() => { Select(idx); Sfx.Play(Sfx.Kind.Select); });

            var ring = MakeRound(root.transform, new Color(1f, 0.84f, 0.42f), new Vector2(0, 25), new Vector2(214, 204));
            ring.raycastTarget = false;
            var border = MakeRound(root.transform, Color.white, new Vector2(0, 25), new Vector2(196, 186));
            border.raycastTarget = true;
            var sh = border.gameObject.AddComponent<SoftShadow>();
            sh.offset = new Vector2(0, -8);
            sh.blur = 18f;
            sh.color = new Color(0.30f, 0.20f, 0.08f, 0.30f);
            MakeRound(root.transform, palette[i], new Vector2(0, 25), new Vector2(180, 170)).raycastTarget = false;
            MakeLabel(root.transform, (i + 1).ToString(), 56, new Color(0.23f, 0.24f, 0.33f), new Vector2(0, -95), new Vector2(120, 70));

            rings[i] = ring;
            swatches[i] = rt;
        }
    }

    void Select(int i)
    {
        selected = i;
        for (int k = 0; k < swatches.Length; k++)
        {
            bool on = k == i;
            rings[k].enabled = on;
            swatches[k].localScale = Vector3.one * swatchScale * (on ? 1.08f : 1f);
        }
    }

    void Paint(int i)
    {
        if (finished) return;
        if (BoardZoom.Busy) return;
        var r = level.regions[i];

        if (numbered)
        {
            if (done[i]) return;
            if (r.target != selected) { Vibrate(); Sfx.Play(Sfx.Kind.Wrong); StartCoroutine(Shake(regionImages[i].rectTransform)); return; }
        }

        history.Push(new Move { index = i, prevColor = current[i], prevDone = done[i] });
        current[i] = palette[selected];
        regionImages[i].color = current[i];
        done[i] = true;
        SetLabels(i, false);
        Sfx.Play(Sfx.Kind.Pop);
        StartCoroutine(FillAnim(i));
        UpdateProgress();
        AutoAdvance();
        CheckComplete();
    }

    public void Undo()
    {
        if (finished || history.Count == 0) return;
        var m = history.Pop();
        Sfx.Play(Sfx.Kind.Undo);
        current[m.index] = m.prevColor;
        regionImages[m.index].color = m.prevColor;
        done[m.index] = m.prevDone;
        SetLabels(m.index, !m.prevDone);
        if (numbered && !m.prevDone) Select(level.regions[m.index].target);
        UpdateProgress();
    }

    public void UseHint()
    {
        if (finished) return;
        int hints = Coins.Hints;
        // maslahat tugagan bo'lsa, Tangalarim oynasi ochiladi: u yerda sotib olish mumkin
        if (hints <= 0) { Sfx.Play(Sfx.Kind.Wrong); CoinWallet.Open(); return; }
        for (int i = 0; i < done.Length; i++)
        {
            if (done[i]) continue;
            Coins.SetHints(hints - 1);
            UpdateHintText();
            if (numbered) Select(level.regions[i].target);
            Sfx.Play(Sfx.Kind.Hint);
            StartCoroutine(Flash(i));
            return;
        }
    }

    IEnumerator Flash(int i)
    {
        for (int k = 0; k < 3; k++)
        {
            if (done[i]) yield break;
            regionImages[i].color = new Color(1f, 0.84f, 0.42f);
            yield return new WaitForSeconds(0.18f);
            if (done[i]) yield break;
            regionImages[i].color = current[i];
            yield return new WaitForSeconds(0.18f);
        }
    }

    // Tanlangan rangning hamma bo'laklari bo'yalsa, keyingi rangga o'tadi
    void AutoAdvance()
    {
        if (!numbered) return;
        if (ColorRemaining(selected)) return;
        for (int k = 1; k <= palette.Length; k++)
        {
            int c = (selected + k) % palette.Length;
            if (ColorRemaining(c)) { Select(c); return; }
        }
    }

    bool ColorRemaining(int c)
    {
        for (int i = 0; i < done.Length; i++)
            if (!done[i] && level.regions[i].target == c) return true;
        return false;
    }

    void SetLabels(int i, bool visible)
    {
        if (labels[i] == null) return;
        foreach (var t in labels[i]) t.gameObject.SetActive(visible);
    }

    void UpdateProgress()
    {
        int count = 0;
        foreach (var d in done) if (d) count++;
        if (progressFill != null) progressFill.fillAmount = (float)count / done.Length;
        if (progressText != null) progressText.text = count + " / " + done.Length;
    }

    void UpdateHintText()
    {
        if (hintCountText != null) hintCountText.text = Coins.Hints.ToString();
    }

    float swatchScale = 1f;

    // ── Namuna: chapdagi kichik rasm shu levelning tayyor ko'rinishini ko'rsatadi,
    //    bosilsa katta qilib ochiladi ──
    GameObject previewOverlay;

    void SetupPreview()
    {
        var root = GameObject.Find("Canvas");
        if (root == null) return;
        var thumb = root.transform.Find("ThumbFrame");
        if (thumb == null) return;
        var old = thumb.Find("Preview") as RectTransform;
        if (old != null && Collection.HasArt(levelName))
        {
            var img = old.GetComponent<Image>();
            if (img != null) img.enabled = false;
            float size = Mathf.Min(old.rect.width, old.rect.height);
            if (size <= 0) size = 160f;
            var art = Collection.BuildArt(old, levelName, size, true);
            foreach (var g in art.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }
        var btn = thumb.GetComponent<Button>();
        if (btn != null) btn.onClick.AddListener(ShowPreview);
    }

    public void ShowPreview()
    {
        if (previewOverlay != null || !Collection.HasArt(levelName)) return;
        var root = GameObject.Find("Canvas");
        if (root == null) return;
        previewOverlay = new GameObject("PreviewOverlay", typeof(RectTransform), typeof(Image), typeof(Button));
        var rt = (RectTransform)previewOverlay.transform;
        rt.SetParent(root.transform, false);
        var settings = root.transform.Find("SettingsPanel");
        if (settings != null) rt.SetSiblingIndex(settings.GetSiblingIndex()); else rt.SetAsLastSibling();
        Stretch(rt);
        var dim = previewOverlay.GetComponent<Image>();
        dim.color = new Color(0.03f, 0.08f, 0.12f, 0.92f);
        previewOverlay.GetComponent<Button>().onClick.AddListener(HidePreview);

        var frame = MakeRound(rt, new Color(1f, 0.84f, 0.42f), new Vector2(0, 80), new Vector2(900, 900));
        var paper = MakeRound(frame.transform, Color.white, Vector2.zero, new Vector2(870, 870));
        var art = Collection.BuildArt(paper.transform, levelName, 840, true);
        foreach (var g in art.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        MakeLabel(rt, "Namuna: tayyor bo'lganda shunday ko'rinadi", 40, Color.white, new Vector2(0, -440), new Vector2(940, 70));
        MakeLabel(rt, "Yopish uchun istalgan joyga bosing", 32, new Color(1, 1, 1, 0.7f), new Vector2(0, -510), new Vector2(940, 60));
        StartCoroutine(PopIn(frame.rectTransform));
        BackButton.Push(PreviewBack);
    }

    bool PreviewBack() { HidePreview(); return true; }

    void HidePreview()
    {
        if (previewOverlay != null) Destroy(previewOverlay);
        previewOverlay = null;
        BackButton.Pop(PreviewBack);
    }

    IEnumerator PopIn(RectTransform rt)
    {
        float t = 0;
        while (t < 0.3f && rt != null)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.3f);
            float back = 1f + 2.70158f * Mathf.Pow(k - 1f, 3) + 1.70158f * Mathf.Pow(k - 1f, 2);
            rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, back);
            yield return null;
        }
        if (rt != null) rt.localScale = Vector3.one;
    }

    // Sarlavha, izoh va maslahat matni levelga va rejimga qarab
    void SetupTexts()
    {
        var cv = GetComponentInParent<Canvas>();
        Transform root = cv != null ? cv.rootCanvas.transform : null;
        if (root == null) { var c = GameObject.Find("Canvas"); if (c != null) root = c.transform; }
        if (root == null) return;
        SetText(root, "Title", string.IsNullOrEmpty(level.title) ? "Naqsh" : level.title);
        SetText(root, "PillLevel", "Level " + Mathf.Max(1, WorldMap.NumberOf(levelName)));
        SetText(root, "Subtitle", numbered
            ? "Raqamga mos rangni tanlab, mato bo'laklarini bo'yang"
            : "O'zingizga yoqqan ranglar bilan bo'yang");
        SetText(root, "Tip", numbered
            ? "Raqamli bo'yash: " + level.palette.Length + " ta rang!"
            : "Erkin bo'yash: ranglarni o'zingiz tanlang!");
    }

    static void SetText(Transform root, string name, string text)
    {
        var t = root.Find(name);
        if (t == null) return;
        var tmp = t.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null) tmp.text = text;
    }

    IEnumerator FillAnim(int i)
    {
        // rang oq yorug'likdan asta kiradi
        var img = regionImages[i];
        Color target = current[i];
        Color from = Color.Lerp(target, Color.white, 0.6f);
        float t = 0;
        while (t < 0.22f)
        {
            t += Time.unscaledDeltaTime;
            if (current[i] != target) yield break;   // shu orada orqaga qaytarildi
            img.color = Color.Lerp(from, target, Mathf.Clamp01(t / 0.22f));
            yield return null;
        }
        if (current[i] == target) img.color = target;
    }

    IEnumerator Shake(RectTransform rt)
    {
        var p0 = rt.anchoredPosition;
        float t = 0;
        while (t < 0.25f)
        {
            t += Time.unscaledDeltaTime;
            rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(t * 70f) * 6f * (1f - t / 0.25f), 0);
            yield return null;
        }
        rt.anchoredPosition = p0;
    }

    void CheckComplete()
    {
        foreach (var d in done) if (!d) return;
        finished = true;
        // oynada faqat level uchun tanga; yutuq bonuslari tepada alohida chiqadi
        int reward = Coins.CompleteLevel(levelName);
        if (completePanel != null) completePanel.Show(reward);
    }

    void OnEnable()  { Coins.HintsChanged += UpdateHintText; }
    void OnDisable() { Coins.HintsChanged -= UpdateHintText; }

    void Vibrate()
    {
        if (PlayerPrefs.GetInt("vibration", 1) == 1) Handheld.Vibrate();
    }

    void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    Image MakeRound(Transform parent, Color col, Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Round", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = roundSprite; img.type = Image.Type.Sliced; img.color = col;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size; rt.anchoredPosition = pos;
        return img;
    }

    TextMeshProUGUI MakeLabel(Transform parent, string text, float size, Color col, Vector2 pos, Vector2 box)
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center; t.color = col; t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = box; rt.anchoredPosition = pos;
        return t;
    }
}