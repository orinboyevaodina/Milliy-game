using UnityEngine;
using UnityEngine.UI;

// Har xil telefonlarga moslash.
// 1) Canvas Scaler "Expand" rejimida: 1080x1920 dizayn har qanday ekranga to'liq sig'adi,
//    hech narsa ekran chetidan chiqib ketmaydi. Uzun telefonda bo'yi, planshetda eni kengayadi.
// 2) Fon rasmi cho'zilmaydi: ekranni to'liq qoplaydi (ortiqcha joyi chetdan kesiladi).
// 3) Safe area: tepaga yopishgan narsalar kamera kesigidan, pastga yopishganlar
//    telefonning pastki chizig'idan uzoqlashtiriladi.
// 4) moveWithGap: uzun ekranda ortib qolgan bo'sh joyning yarmiga pastga suriladi
//    (masalan, o'yin sahnasidagi bo'yash taxtasi tepada yopishib qolmasligi uchun).
[DefaultExecutionOrder(-1000)]
[RequireComponent(typeof(Canvas))]
public class ScreenFit : MonoBehaviour
{
    public const float RefW = 1080f, RefH = 1920f;

    [Tooltip("Uzun ekranda bo'sh joy markaziga suriladigan elementlar")]
    public RectTransform[] moveWithGap;

    void Awake()
    {
        var scaler = GetComponent<CanvasScaler>();
        if (scaler != null) Setup(scaler);

        Vector2 size = CanvasSize();
        float top, bottom;
        SafeInsets(out top, out bottom);
        float gap = Mathf.Max(0f, size.y - RefH - top - bottom);

        foreach (Transform ch in transform)
        {
            var rt = ch as RectTransform;
            if (rt == null) continue;
            string n = ch.name.ToLowerInvariant();
            if (n == "background")
            {
                var img = ch.GetComponent<Image>();
                if (img != null) Envelope(img);
                continue;
            }
            bool stretchY = rt.anchorMin.y != rt.anchorMax.y;
            if (stretchY) continue;
            if (Mathf.Approximately(rt.anchorMin.y, 1f)) rt.anchoredPosition -= new Vector2(0, top);
            else if (Mathf.Approximately(rt.anchorMin.y, 0f)) rt.anchoredPosition += new Vector2(0, bottom);
        }

        if (moveWithGap != null)
            foreach (var rt in moveWithGap)
                if (rt != null) rt.anchoredPosition -= new Vector2(0, gap / 2f);
    }

    // ───────── Boshqa skriptlar uchun umumiy yordamchilar ─────────

    public static void Setup(CanvasScaler scaler)
    {
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(RefW, RefH);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }

    // Expand rejimida canvas o'lchami (dizayn birligida)
    public static float Scale()
    {
        return Mathf.Max(0.0001f, Mathf.Min(Screen.width / RefW, Screen.height / RefH));
    }

    public static Vector2 CanvasSize()
    {
        float s = Scale();
        return new Vector2(Screen.width / s, Screen.height / s);
    }

    // Kamera kesigi (tepa) va pastki chiziq uchun joy, dizayn birligida
    public static void SafeInsets(out float top, out float bottom)
    {
        float s = Scale();
        Rect a = Screen.safeArea;
        top = Mathf.Max(0f, Screen.height - a.yMax) / s;
        bottom = Mathf.Max(0f, a.yMin) / s;
    }

    // Rasmni cho'zmasdan butun ota-oyna bo'ylab qoplash
    public static void Envelope(Image img)
    {
        if (img == null || img.sprite == null) return;
        var r = img.sprite.rect;
        if (r.height <= 0) return;
        var fit = img.GetComponent<AspectRatioFitter>();
        if (fit == null) fit = img.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = r.width / r.height;
    }
}

// Shu RectTransform'ni telefonning xavfsiz hududiga (safe area) moslaydi.
// To'liq ekranli oynalarda sarlavha va tugmalar shu ichida turadi.
public class SafeAreaFitter : MonoBehaviour
{
    Rect last;
    Vector2Int lastScreen;

    void OnEnable() { Apply(); }
    void Update() { if (Screen.safeArea != last || lastScreen.x != Screen.width || lastScreen.y != Screen.height) Apply(); }

    void Apply()
    {
        var rt = transform as RectTransform;
        if (rt == null || Screen.width <= 0 || Screen.height <= 0) return;
        last = Screen.safeArea;
        lastScreen = new Vector2Int(Screen.width, Screen.height);
        Vector2 min = last.position, max = last.position + last.size;
        min.x /= Screen.width; min.y /= Screen.height;
        max.x /= Screen.width; max.y /= Screen.height;
        // faqat tepa va past: portret o'yinda yon tomonlarni o'zgartirmaymiz
        rt.anchorMin = new Vector2(0f, min.y);
        rt.anchorMax = new Vector2(1f, max.y);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
