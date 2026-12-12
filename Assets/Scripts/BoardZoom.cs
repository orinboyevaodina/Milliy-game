using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class BoardZoom : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    public RectTransform board;
    public float minScale = 1f;
    public float maxScale = 4f;

    static float busyUntil;
    // Zoom paytida tasodifan bo'lak bo'yalib ketmasligi uchun
    public static bool Busy { get { return Time.unscaledTime < busyUntil; } }

    RectTransform viewport;
    Canvas canvas;
    readonly Dictionary<int, Vector2> points = new Dictionary<int, Vector2>();

    void Awake()
    {
        viewport = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();

        // Naqsh ramka bilan kesilmasin: kattalashganda butun ekran bo'ylab ko'rinsin
        var mask = GetComponent<UnityEngine.UI.RectMask2D>();
        if (mask != null) mask.enabled = false;

        // Ikki barmoq bilan ekranning istalgan joyida kattalashtirish uchun
        // ko'rinmas katta sensor maydon (tugmalar va palitra uning ustida turadi)
        var area = new GameObject("TouchArea", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var art = (RectTransform)area.transform;
        art.SetParent(viewport, false);
        art.SetAsFirstSibling();
        art.sizeDelta = new Vector2(6000f, 8000f);
        var img = area.GetComponent<UnityEngine.UI.Image>();
        img.color = new Color(0, 0, 0, 0);
        img.raycastTarget = true;
    }

    // Kattalashganda sarlavha naqsh ustida xalaqit bermasin: sekin yo'qolib turadi
    readonly List<CanvasGroup> fade = new List<CanvasGroup>();

    void Start()
    {
        if (canvas == null) return;
        foreach (var n in new[] { "Title", "Subtitle" })
        {
            var tr = canvas.transform.Find(n);
            if (tr == null) continue;
            var g = tr.GetComponent<CanvasGroup>();
            if (g == null) g = tr.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            fade.Add(g);
        }
    }

    void Update()
    {
        if (board == null) return;
        float target = board.localScale.x > 1.02f ? 0f : 1f;
        foreach (var g in fade) g.alpha = Mathf.MoveTowards(g.alpha, target, Time.unscaledDeltaTime * 5f);
    }

    void OnDisable() { points.Clear(); }

    Camera Cam
    {
        get
        {
            return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera : null;
        }
    }

    Vector2 ToLocal(Vector2 screen)
    {
        Vector2 p;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, screen, Cam, out p);
        return p;
    }

    void Touch() { busyUntil = Time.unscaledTime + 0.25f; }

    public void OnBeginDrag(PointerEventData e)
    {
        points[e.pointerId] = e.position;
        if (points.Count >= 2) Touch();
    }

    public void OnDrag(PointerEventData e)
    {
        if (!points.ContainsKey(e.pointerId)) points[e.pointerId] = e.position;

        if (points.Count >= 2)
        {
            int a = -1, b = -1;
            foreach (var k in points.Keys)
            {
                if (a == -1) a = k;
                else if (b == -1) b = k;
            }

            Vector2 a0 = points[a], b0 = points[b];
            points[e.pointerId] = e.position;
            Vector2 a1 = points[a], b1 = points[b];

            float d0 = (a0 - b0).magnitude;
            float d1 = (a1 - b1).magnitude;
            Vector2 m0 = (a0 + b0) * 0.5f;
            Vector2 m1 = (a1 + b1) * 0.5f;

            if (d0 > 1f) ZoomAt(m1, d1 / d0);
            Pan(m0, m1);
            Touch();
        }
        else
        {
            points[e.pointerId] = e.position;
            Pan(e.position - e.delta, e.position);
        }
    }

    public void OnEndDrag(PointerEventData e)
    {
        points.Remove(e.pointerId);
        Touch();
    }

    // Kompyuterda sichqoncha g'ildiragi bilan sinash uchun
    public void OnScroll(PointerEventData e)
    {
        float f = Mathf.Clamp(1f + e.scrollDelta.y * 0.1f, 0.5f, 2f);
        ZoomAt(e.position, f);
    }

    void ZoomAt(Vector2 screenPoint, float factor)
    {
        float old = board.localScale.x;
        float s = Mathf.Clamp(old * factor, minScale, maxScale);
        if (Mathf.Approximately(s, old)) return;

        Vector2 q = ToLocal(screenPoint);
        Vector2 pos = board.anchoredPosition;
        board.localScale = new Vector3(s, s, 1f);
        board.anchoredPosition = q - (q - pos) * (s / old);
        Clamp();
    }

    void Pan(Vector2 fromScreen, Vector2 toScreen)
    {
        board.anchoredPosition += ToLocal(toScreen) - ToLocal(fromScreen);
        Clamp();
    }

    void Clamp()
    {
        float s = board.localScale.x;
        Vector2 size = board.rect.size * s;
        Vector2 view = viewport.rect.size;
        float ex = Mathf.Max(0f, (size.x - view.x) * 0.5f);
        float ey = Mathf.Max(0f, (size.y - view.y) * 0.5f);
        var p = board.anchoredPosition;
        p.x = Mathf.Clamp(p.x, -ex, ex);
        p.y = Mathf.Clamp(p.y, -ey, ey);
        board.anchoredPosition = p;
    }

    public void ResetZoom()
    {
        points.Clear();
        board.localScale = Vector3.one;
        board.anchoredPosition = Vector2.zero;
    }
}
