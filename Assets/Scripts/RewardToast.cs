using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Bonuslar (yutuq mukofotlari va h.k.) darhol qo'shilmaydi:
// avval animatsiyali oyna chiqadi, "Olish" bosilganda tangalar uchib borib hisobga qo'shiladi.
// O'yin yopilib qolsa ham olinmagan bonus saqlanadi va keyingi safar chiqadi.
public static class Rewards
{
    [Serializable] public class Item { public int amount; public string title, reason; }
    [Serializable] class ItemList { public List<Item> items = new List<Item>(); }
    const string Key = "pending_rewards";

    public static void Grant(int amount, string title, string reason)
    {
        if (amount <= 0) return;
        var l = Load();
        l.items.Add(new Item { amount = amount, title = title, reason = reason });
        Save(l);
        RewardToast.Kick();
    }

    public static Item Peek() { var l = Load(); return l.items.Count > 0 ? l.items[0] : null; }

    // "Olish" bosilganda: tangalar hisobga qo'shiladi
    public static void Claim(Item it)
    {
        var l = Load();
        if (l.items.Count > 0) l.items.RemoveAt(0);
        Save(l);
        Coins.Add(it.amount, (it.title.StartsWith("Yangi yutuq") ? "Yutuq: " : "Bonus: ") + it.reason);
    }

    static ItemList Load()
    {
        var j = PlayerPrefs.GetString(Key, "");
        if (string.IsNullOrEmpty(j)) return new ItemList();
        return JsonUtility.FromJson<ItemList>(j) ?? new ItemList();
    }

    static void Save(ItemList l) { PlayerPrefs.SetString(Key, JsonUtility.ToJson(l)); PlayerPrefs.Save(); }
}

public class RewardToast : MonoBehaviour
{
    static RewardToast inst;
    bool busy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst != null) return;
        var go = new GameObject("RewardToast");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<RewardToast>();
        SceneManager.sceneLoaded += (s, m) => Kick();
        Kick();
    }

    public static void Kick()
    {
        if (inst == null || inst.busy) return;
        if (Rewards.Peek() == null) return;
        inst.StartCoroutine(inst.Run());
    }

    IEnumerator Run()
    {
        busy = true;
        yield return null;
        // level yakuni oynasi o'z animatsiyasini tugatib olsin
        if (GameObject.Find("LevelCompleteCanvas") != null) yield return new WaitForSecondsRealtime(3.2f);
        Rewards.Item it;
        while ((it = Rewards.Peek()) != null)
        {
            var popup = new GameObject("RewardPopup").AddComponent<RewardPopup>();
            popup.item = it;
            while (popup != null) yield return null;
            yield return new WaitForSecondsRealtime(0.2f);
        }
        busy = false;
    }
}

// Bonus oynasi: nurlar, sakrab chiqadigan tangalar, sanaladigan "+50", "Olish" tugmasi
public class RewardPopup : MonoBehaviour
{
    public Rewards.Item item;
    RectTransform root, card, rays, coinStack;
    Image dim;
    Button claimBtn;
    bool claiming;
    PopupKit.Theme th;

    void Start()
    {
        th = PopupKit.LoadTheme();
        root = PopupKit.NewCanvas("RewardPopupCanvas", 1000, false);

        dim = PopupKit.Img("Dim", root, null, new Color(0.02f, 0.05f, 0.08f, 0f), Vector2.zero, Vector2.zero, false);
        PopupKit.Stretch(dim.rectTransform);
        dim.raycastTarget = true;

        rays = PopupKit.Img("Rays", root, RaysSprite(), new Color(1f, 0.85f, 0.4f, 0f), new Vector2(1500, 1500), new Vector2(0, 150), false).rectTransform;

        Image c = th.card != null
            ? PopupKit.Img("Card", root, th.card, Color.white, new Vector2(840, 940), new Vector2(0, -40), true)
            : PopupKit.Img("Card", root, PopupKit.Round(), PopupKit.Teal, new Vector2(840, 940), new Vector2(0, -40), true);
        if (th.card != null) c.pixelsPerUnitMultiplier = th.cardPpum;
        c.raycastTarget = true;
        card = c.rectTransform;
        card.localScale = Vector3.zero;
        var sh = card.gameObject.AddComponent<SoftShadow>();
        sh.color = new Color(0, 0, 0, 0.5f); sh.blur = 60f; sh.offset = new Vector2(0, -20);

        PopupKit.Text(item.title, card, 74, PopupKit.TitleGold, new Vector2(740, 100), new Vector2(0, 345), th.titleFont, th.titleMat);
        if (th.ornament != null) PopupKit.Img("ornament", card, th.ornament, Color.white, new Vector2(520, 58), new Vector2(0, 278), false);
        PopupKit.Text(item.reason, card, 44, Color.white, new Vector2(740, 70), new Vector2(0, 205), th.bodyFont, th.bodyMat);

        // tangalar uyumi
        coinStack = PopupKit.Rect("CoinStack", card, new Vector2(400, 260), new Vector2(0, 20));
        float[] xs = { -95, 95, 0 }; float[] ys = { -30, -30, 30 }; float[] sz = { 150, 150, 180 };
        for (int i = 0; i < 3; i++)
        {
            var co = PopupKit.Coin(coinStack, sz[i], new Vector2(xs[i], ys[i]));
            co.localScale = Vector3.zero;
        }

        amountText = PopupKit.Text("+0", card, 96, PopupKit.Gold, new Vector2(500, 120), new Vector2(0, -175), th.titleFont, th.titleMat);
        PopupKit.Text("bonus tanga", card, 34, new Color(1, 1, 1, 0.75f), new Vector2(500, 50), new Vector2(0, -245), th.bodyFont, th.bodyMat);

        claimBtn = PopupKit.GoldButton(th, card, "Olish", new Vector2(0, -350), Claim);
        claimBtn.transform.localScale = Vector3.zero;

        BackButton.Push(OnBack);
        StartCoroutine(Intro());
    }

    TextMeshProUGUI amountText;

    bool OnBack() { Claim(); return true; }

    IEnumerator Intro()
    {
        Sfx.Play(Sfx.Kind.Unlock);
        StartCoroutine(PopupKit.Tween(0.3f, t => dim.color = new Color(0.02f, 0.05f, 0.08f, 0.75f * t)));
        yield return PopupKit.Tween(0.45f, t => card.localScale = Vector3.one * PopupKit.OutBack(t));
        StartCoroutine(PopupKit.Tween(0.5f, t => rays.GetComponent<Image>().color = new Color(1f, 0.85f, 0.4f, 0.5f * t)));
        StartCoroutine(Spin());
        for (int i = 0; i < coinStack.childCount; i++)
        {
            var co = coinStack.GetChild(i);
            StartCoroutine(PopupKit.Tween(0.35f, t => co.localScale = Vector3.one * PopupKit.OutBack(t)));
            Sfx.Play(Sfx.Kind.Select, 0.6f);
            yield return new WaitForSecondsRealtime(0.12f);
        }
        StartCoroutine(Sparkles(coinStack));
        yield return PopupKit.Tween(0.6f, t => amountText.text = "+" + Mathf.RoundToInt(item.amount * t));
        yield return PopupKit.Tween(0.35f, t => claimBtn.transform.localScale = Vector3.one * PopupKit.OutBack(t));
        StartCoroutine(Breathe());
    }

    IEnumerator Spin()
    {
        while (rays != null) { rays.Rotate(0, 0, -20f * Time.unscaledDeltaTime); yield return null; }
    }

    IEnumerator Breathe()
    {
        float t = 0;
        while (!claiming && claimBtn != null)
        {
            t += Time.unscaledDeltaTime;
            claimBtn.transform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t * 5f));
            coinStack.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 2.2f) * 3f);
            yield return null;
        }
    }

    IEnumerator Sparkles(RectTransform at)
    {
        int n = 12;
        var dots = new List<Image>();
        for (int i = 0; i < n; i++) dots.Add(PopupKit.Img("Spark", card, PopupKit.Round(), i % 2 == 0 ? PopupKit.Gold : Color.white, new Vector2(22, 22), at.anchoredPosition, false));
        yield return PopupKit.Tween(0.7f, k =>
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                dots[i].rectTransform.anchoredPosition = at.anchoredPosition + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (60f + 230f * (1f - Mathf.Pow(1f - k, 3)));
                var c = dots[i].color; c.a = 1f - k; dots[i].color = c;
            }
        });
        foreach (var d in dots) Destroy(d.gameObject);
    }

    void Claim()
    {
        if (claiming) return;
        claiming = true;
        claimBtn.interactable = false;
        StartCoroutine(Fly());
    }

    // Tangalar uchib borib tepadagi tanga hisobiga qo'shiladi
    IEnumerator Fly()
    {
        Vector2 from = Local(coinStack.position);
        Transform targetT = FindTarget();
        Vector2 to = targetT != null ? Local(targetT.position) : new Vector2(-300, 860);

        // karta yengil yo'qoladi, tangalar qoladi
        var cg = card.gameObject.AddComponent<CanvasGroup>();
        StartCoroutine(PopupKit.Tween(0.35f, t => { cg.alpha = 1f - t; card.localScale = Vector3.one * (1f - 0.15f * t); }));
        StartCoroutine(PopupKit.Tween(0.35f, t => rays.GetComponent<Image>().color = new Color(1f, 0.85f, 0.4f, 0.5f * (1f - t))));

        int n = Mathf.Clamp(item.amount / 5, 6, 14);
        int arrived = 0;
        for (int i = 0; i < n; i++)
        {
            var coin = PopupKit.Coin(root, 80, from);
            Vector2 burst = from + UnityEngine.Random.insideUnitCircle * 170f;
            StartCoroutine(FlyOne(coin, from, burst, to, i * 0.06f, () =>
            {
                arrived++;
                Sfx.Play(Sfx.Kind.Select, 0.5f);
                if (targetT != null) StartCoroutine(Punch(targetT));
            }));
        }
        while (arrived < n) yield return null;

        Rewards.Claim(item);   // hisob shu yerda yangilanadi (tanga yozuvi sanab ko'payadi)
        yield return PopupKit.Tween(0.3f, t => dim.color = new Color(0.02f, 0.05f, 0.08f, 0.75f * (1f - t)));
        Destroy(gameObject);
    }

    IEnumerator FlyOne(RectTransform coin, Vector2 a, Vector2 b, Vector2 c, float delay, Action done)
    {
        coin.localScale = Vector3.zero;
        yield return PopupKit.Tween(0.25f, t =>
        {
            coin.anchoredPosition = Vector2.Lerp(a, b, 1f - Mathf.Pow(1f - t, 3));
            coin.localScale = Vector3.one * PopupKit.OutBack(t);
        });
        if (delay > 0) yield return new WaitForSecondsRealtime(delay);
        Vector2 ctrl = new Vector2((b.x + c.x) / 2f + 200f, Mathf.Max(b.y, c.y) + 150f);
        yield return PopupKit.Tween(0.55f, t =>
        {
            float k = t * t;
            Vector2 p = (1 - k) * (1 - k) * b + 2 * (1 - k) * k * ctrl + k * k * c;
            coin.anchoredPosition = p;
            coin.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, k);
        });
        Destroy(coin.gameObject);
        done();
    }

    IEnumerator Punch(Transform t)
    {
        yield return PopupKit.Tween(0.18f, k => t.localScale = Vector3.one * (1f + 0.2f * Mathf.Sin(k * Mathf.PI)));
    }

    // Ekrandagi tanga hisobini topadi: eng ustdagi ochiq oynadagisini
    Transform FindTarget()
    {
        Transform best = null; int bestOrder = int.MinValue;
        var list = new List<Transform>();
        foreach (var l in FindObjectsByType<CoinLabel>(FindObjectsSortMode.None)) if (l.isActiveAndEnabled) list.Add(l.transform.parent != null ? l.transform.parent : l.transform);
        foreach (var r in FindObjectsByType<RectTransform>(FindObjectsSortMode.None)) if (r.name == "CoinPill" && r.gameObject.activeInHierarchy) list.Add(r);
        foreach (var tr in list)
        {
            var cv = tr.GetComponentInParent<Canvas>();
            if (cv == null || cv.rootCanvas.transform == root) continue;
            int o = cv.rootCanvas.sortingOrder;
            if (o > bestOrder) { bestOrder = o; best = tr; }
        }
        return best;
    }

    Vector2 Local(Vector3 world)
    {
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, world);
        Vector2 p;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out p);
        return p;
    }

    void OnDestroy()
    {
        BackButton.Pop(OnBack);
        if (root != null) Destroy(root.gameObject);
    }

    static Sprite raysSprite;
    static Sprite RaysSprite()
    {
        if (raysSprite != null) return raysSprite;
        int s = 256;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        var px = new Color32[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x - s / 2f, dy = y - s / 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / (s / 2f);
                float a = Mathf.Atan2(dy, dx);
                float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 6f)), 6f);
                float fade = Mathf.Clamp01(1f - r) * Mathf.Clamp01(r * 4f);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(255 * ray * fade));
            }
        tex.SetPixels32(px); tex.Apply();
        raysSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        return raysSprite;
    }
}
