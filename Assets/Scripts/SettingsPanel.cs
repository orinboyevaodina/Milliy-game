using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Sozlamalar oynasi. Tangalar oynasi bilan bir xil ko'rinadi va bir xil animatsiya bilan ochiladi:
// fon asta paydo bo'ladi, karta sakrab chiqadi, qatorlar o'ngdan birma-bir kiradi.
public class SettingsPanel : MonoBehaviour
{
    public GameObject panel;
    public Toggle soundToggle, vibrationToggle;
    public GameObject homeButton;
    public BlurBackdrop blur;

    static readonly Color ButtonInk = new Color(0.059f, 0.165f, 0.290f, 1f);

    bool opening, closing;
    RectTransform card;
    CanvasGroup group;
    readonly List<RectTransform> animRows = new List<RectTransform>();
    readonly List<Vector2> rowTargets = new List<Vector2>();
    Coroutine anim;

    void Start()
    {
        bool s = PlayerPrefs.GetInt("sound", 1) == 1;
        soundToggle.isOn = s;
        AudioListener.volume = s ? 1 : 0;
        vibrationToggle.isOn = PlayerPrefs.GetInt("vibration", 1) == 1;
        bool inGame = SceneManager.GetActiveScene().name == "Game";
        if (homeButton != null) homeButton.SetActive(inGame);
        Restyle(inGame);
        panel.SetActive(false);
    }

    public void Open()
    {
        if (opening || panel.activeSelf) return;
        StartCoroutine(OpenRoutine());
    }

    IEnumerator OpenRoutine()
    {
        opening = true;
        if (blur != null) yield return blur.Capture();   // panel yopiq paytida suratga oladi
        closing = false;
        if (group != null) group.alpha = 0f;
        if (card != null) card.localScale = Vector3.zero;
        panel.SetActive(true);
        opening = false;
        BackButton.Push(BackClose);
        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(Intro());
    }

    bool BackClose() { Close(); return true; }

    public void Close()
    {
        BackButton.Pop(BackClose);
        if (!panel.activeSelf || closing) return;
        closing = true;
        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(Outro());
    }

    public void GoHome() { SceneManager.LoadScene("MainMenu"); }

    public void OnSound(bool on)
    {
        AudioListener.volume = on ? 1 : 0;
        PlayerPrefs.SetInt("sound", on ? 1 : 0);
    }

    public void OnVibration(bool on)
    {
        PlayerPrefs.SetInt("vibration", on ? 1 : 0);
    }

    // ───────── Animatsiya (Tangalar oynasi bilan bir xil) ─────────
    IEnumerator Intro()
    {
        for (int i = 0; i < animRows.Count; i++) animRows[i].localScale = Vector3.zero;
        if (group != null) StartCoroutine(Tween(0.3f, t => group.alpha = t));
        if (card != null) yield return Tween(0.45f, t => card.localScale = Vector3.one * OutBack(t));
        for (int i = 0; i < animRows.Count; i++)
        {
            var rr = animRows[i];
            var target = rowTargets[i];
            StartCoroutine(Tween(0.35f, t =>
            {
                rr.anchoredPosition = target + new Vector2((1f - OutCubic(t)) * 100f, 0);
                rr.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, OutBack(t));
            }));
            yield return new WaitForSecondsRealtime(0.05f);
        }
    }

    IEnumerator Outro()
    {
        yield return Tween(0.22f, t =>
        {
            if (card != null) card.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, t);
            if (group != null) group.alpha = 1f - t;
        });
        panel.SetActive(false);
        if (group != null) group.alpha = 1f;
        if (card != null) card.localScale = Vector3.one;
        for (int i = 0; i < animRows.Count; i++) { animRows[i].anchoredPosition = rowTargets[i]; animRows[i].localScale = Vector3.one; }
        closing = false;
    }

    // ───────── Ko'rinish: Tangalar oynasidagi qatorlar va tugmalar ─────────
    void Restyle(bool inGame)
    {
        group = panel.GetComponent<CanvasGroup>();
        if (group == null) group = panel.AddComponent<CanvasGroup>();
        var cardT = panel.transform.Find("card");
        if (cardT == null) return;
        card = (RectTransform)cardT;

        // karta biroz ixchamroq: faqat 2 ta sozlama bor
        card.sizeDelta = new Vector2(900, 860);
        var title = card.Find("SettingsTitle") as RectTransform;
        if (title != null) title.anchoredPosition = new Vector2(0, 268);

        var closeBtn = card.Find("CloseButton") as RectTransform;
        var bodyFont = closeBtn != null ? closeBtn.GetComponentInChildren<TMP_Text>(true) : null;
        var round = RoundedSprite(48);

        Row(soundToggle, "Tovush", new Vector2(0, 62), round, bodyFont);
        Row(vibrationToggle, "Vibratsiya", new Vector2(0, -60), round, bodyFont);

        // tugmalar: Tangalar oynasidagi kabi 380x101, qalin to'q ko'k yozuv
        var homeRT = homeButton != null ? homeButton.transform as RectTransform : null;
        bool two = inGame && homeRT != null;
        if (closeBtn != null)
        {
            StyleButton(closeBtn, "Yopish", null, bodyFont);
            Place(closeBtn, new Vector2(two ? 195 : 0, -265));
        }
        if (two)
        {
            if (homeRT.parent != card) homeRT.SetParent(card, false);
            StyleButton(homeRT, "Bosh sahifa", closeBtn != null ? closeBtn.GetComponent<Image>().sprite : null, bodyFont);
            Place(homeRT, new Vector2(-195, -265));
        }
    }

    void Place(RectTransform rt, Vector2 pos)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        animRows.Add(rt);
        rowTargets.Add(pos);
    }

    void StyleButton(RectTransform rt, string label, Sprite sprite, TMP_Text fontFrom)
    {
        rt.localScale = Vector3.one;
        rt.sizeDelta = new Vector2(380, 101);
        var img = rt.GetComponent<Image>();
        if (img != null && sprite != null) { img.sprite = sprite; img.type = Image.Type.Simple; img.color = Color.white; }
        var sh = rt.GetComponent<SoftShadow>();
        if (sh == null) sh = rt.gameObject.AddComponent<SoftShadow>();
        sh.shape = SoftShadow.Shape.Silhouette;
        sh.color = new Color(0.18f, 0.10f, 0.03f, 0.45f); sh.blur = 18f; sh.offset = new Vector2(0, -10);
        var txt = rt.GetComponentInChildren<TMP_Text>(true);
        if (txt == null)
        {
            var go = new GameObject("Text (TMP)", typeof(RectTransform));
            go.transform.SetParent(rt, false);
            txt = go.AddComponent<TextMeshProUGUI>();
            txt.text = label;
        }
        if (fontFrom != null && txt != fontFrom) { txt.font = fontFrom.font; txt.fontSharedMaterial = fontFrom.fontSharedMaterial; }
        var tr = txt.rectTransform;
        tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
        tr.anchoredPosition = Vector2.zero;
        tr.sizeDelta = new Vector2(300, 90);
        txt.fontSize = 38;
        txt.enableAutoSizing = true; txt.fontSizeMin = 22; txt.fontSizeMax = 38;
        txt.fontStyle = FontStyles.Bold;
        txt.color = ButtonInk;
        txt.alignment = TextAlignmentOptions.Center;
        txt.raycastTarget = false;
    }

    void Row(Toggle tg, string label, Vector2 pos, Sprite round, TMP_Text fontFrom)
    {
        if (tg == null) return;
        var bg = new GameObject(tg.name + "Row", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        bg.SetParent(card, false);
        bg.sizeDelta = new Vector2(720, 100);
        var bgImg = bg.GetComponent<Image>();
        bgImg.sprite = round; bgImg.type = Image.Type.Sliced;
        bgImg.color = new Color(1f, 1f, 1f, 0.08f);
        bgImg.raycastTarget = false;
        Place(bg, pos);

        // butun qator bosiladigan bo'ladi
        var t = (RectTransform)tg.transform;
        t.SetParent(bg, false);
        t.localScale = Vector3.one;
        t.anchorMin = t.anchorMax = t.pivot = new Vector2(0.5f, 0.5f);
        t.anchoredPosition = Vector2.zero;
        t.sizeDelta = new Vector2(720, 100);

        var back = t.Find("Background") as RectTransform;
        if (back != null)
        {
            back.localScale = Vector3.one;
            back.anchorMin = back.anchorMax = back.pivot = new Vector2(0.5f, 0.5f);
            back.anchoredPosition = new Vector2(270, 0);
            back.sizeDelta = new Vector2(130, 66);
            var bimg = back.GetComponent<Image>();
            if (bimg != null) bimg.preserveAspect = true;
            var check = back.Find("Checkmark") as RectTransform;
            if (check != null)
            {
                check.anchorMin = Vector2.zero; check.anchorMax = Vector2.one;
                check.offsetMin = check.offsetMax = Vector2.zero; check.localScale = Vector3.one;
                var cimg = check.GetComponent<Image>();
                if (cimg != null) cimg.preserveAspect = true;
            }
        }

        var lbl = t.GetComponentInChildren<TMP_Text>(true);
        if (lbl != null)
        {
            var lr = lbl.rectTransform;
            lr.localScale = Vector3.one;
            lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(0.5f, 0.5f);
            lr.anchoredPosition = new Vector2(-90, 0);
            lr.sizeDelta = new Vector2(480, 90);
            if (fontFrom != null) { lbl.font = fontFrom.font; lbl.fontSharedMaterial = fontFrom.fontSharedMaterial; }
            lbl.text = label;
            lbl.fontSize = 40;
            lbl.enableAutoSizing = false;
            lbl.fontStyle = FontStyles.Bold;
            lbl.color = Color.white;
            lbl.alignment = TextAlignmentOptions.MidlineLeft;
            lbl.raycastTarget = false;
        }
    }

    // ───────── Yordamchilar ─────────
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

    static float OutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
    }

    static float OutCubic(float t) { return 1f - Mathf.Pow(1f - t, 3); }

    static Sprite RoundedSprite(int r)
    {
        int s = r * 2 + 2;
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
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(r, r, r, r));
    }
}
