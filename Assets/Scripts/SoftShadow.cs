using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

// Yumshoq (xira chetli) soya. Image, tugma, karta, pill — har qanday UI elementga qo'shiladi.
// Unity'ning oddiy Shadow komponentidan farqi: chetlari yumshoq, burchaklari element shakliga mos yumaloq.
// Inspector'da rang, siljish, xiralik va burchak radiusini sozlash mumkin, Edit rejimida darhol ko'rinadi.
[ExecuteAlways]
[RequireComponent(typeof(Graphic))]
[AddComponentMenu("UI/Effects/Soft Shadow")]
public class SoftShadow : BaseMeshEffect
{
    [Tooltip("Soya rangi. Iliq jigarrang krem fonda qora rangdan chiroyliroq ko'rinadi")]
    public Color color = new Color(0.30f, 0.20f, 0.08f, 0.25f);
    [Tooltip("Soya qayerga tushadi (Y manfiy = pastga)")]
    public Vector2 offset = new Vector2(0f, -8f);
    [Tooltip("Chetlarning xiraligi (px)")]
    [Min(0f)] public float blur = 24f;
    [Tooltip("Element burchagining radiusi. -1 = avtomatik (doira va pill uchun yarim balandlik)")]
    public float radius = -1f;
    [Tooltip("Soyaning to'q qismi elementdan qancha ichkarida boshlanadi")]
    public float inset = 4f;
    [Range(3, 16)] public int cornerSteps = 8;

    public enum Shape { RoundedRect, Silhouette }
    [Tooltip("RoundedRect = karta, pill, doira tugmalar. Silhouette = ikonka, logo, naqshli tugmalar (rasm shaklida)")]
    public Shape shape = Shape.RoundedRect;

    static readonly List<UIVertex> original = new List<UIVertex>();
    static readonly List<UIVertex> stream = new List<UIVertex>();
    static readonly List<Vector2> ringA = new List<Vector2>();
    static readonly List<Vector2> ringB = new List<Vector2>();

    float minX, minY, maxX, maxY;   // ichki to'rtburchak (radius ichkarisida)

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || color.a <= 0f) return;

        original.Clear();
        vh.GetUIVertexStream(original);
        if (original.Count == 0) return;

        var g = graphic;
        Rect r = g.rectTransform.rect;
        Vector2 uv = CenterUV(g);
        float a = color.a * g.color.a;
        if (shape == Shape.Silhouette) { Silhouette(vh, a); return; }

        float half = Mathf.Min(r.width, r.height) * 0.5f;
        float R = Mathf.Min(radius >= 0f ? radius : AutoRadius(g, half), half);

        minX = r.xMin + R + offset.x; maxX = r.xMax - R + offset.x;
        minY = r.yMin + R + offset.y; maxY = r.yMax - R + offset.y;
        float solid = Mathf.Max(0f, R - inset);
        float b = Mathf.Max(0.01f, blur);

        Color32 c0 = Col(a);
        Color32 c1 = Col(a * 0.45f);
        Color32 c2 = Col(a * 0.12f);
        Color32 c3 = Col(0f);

        stream.Clear();

        // to'q markaz
        Outline(ringA, solid);
        var center = V(new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f), c0, uv);
        for (int i = 0; i < ringA.Count; i++)
        {
            int j = (i + 1) % ringA.Count;
            stream.Add(center);
            stream.Add(V(ringA[i], c0, uv));
            stream.Add(V(ringA[j], c0, uv));
        }

        // gauss'ga yaqin so'nish: 3 halqa
        Ring(solid, solid + b * 0.35f, c0, c1, uv);
        Ring(solid + b * 0.35f, solid + b * 0.7f, c1, c2, uv);
        Ring(solid + b * 0.7f, solid + b, c2, c3, uv);

        stream.AddRange(original);   // element soyaning ustidan chiziladi
        vh.Clear();
        vh.AddUIVertexTriangleStream(stream);
    }

    // Rasm (ikonka, logo, chiroyli tugma) shaklidagi soya: rasm nusxalari xira joylashtiriladi
    void Silhouette(VertexHelper vh, float a)
    {
        const int ring = 8;
        int copies = 1 + ring * 2;
        float per = 1f - Mathf.Pow(1f - Mathf.Clamp01(a), 1f / copies * 3f);
        Color32 col = Col(per);
        stream.Clear();
        AddCopy(offset, col);
        for (int k = 0; k < ring; k++)
        {
            float ang = k * Mathf.PI * 2f / ring;
            var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            AddCopy(offset + dir * blur * 0.5f, col);
            AddCopy(offset + new Vector2(Mathf.Cos(ang + 0.39f), Mathf.Sin(ang + 0.39f)) * blur, col);
        }
        stream.AddRange(original);
        vh.Clear();
        vh.AddUIVertexTriangleStream(stream);
    }

    void AddCopy(Vector2 shift, Color32 col)
    {
        for (int i = 0; i < original.Count; i++)
        {
            var v = original[i];
            v.position += (Vector3)shift;
            v.color = new Color32(col.r, col.g, col.b, (byte)(col.a * v.color.a / 255));
            stream.Add(v);
        }
    }

    // Sliced spraytda burchak radiusi chegara (border) dan olinadi, aks holda doira/pill deb hisoblanadi
    static float AutoRadius(Graphic g, float half)
    {
        var img = g as Image;
        if (img != null && img.type == Image.Type.Sliced && img.overrideSprite != null && img.overrideSprite.border.x > 0f)
        {
            float refPpu = g.canvas != null ? g.canvas.referencePixelsPerUnit : 100f;
            float scale = refPpu / img.overrideSprite.pixelsPerUnit / Mathf.Max(0.01f, img.pixelsPerUnitMultiplier);
            return img.overrideSprite.border.x * scale;
        }
        return half;
    }

    Color32 Col(float alpha) { return new Color(color.r, color.g, color.b, alpha); }

    void Ring(float d1, float d2, Color32 ca, Color32 cb, Vector2 uv)
    {
        Outline(ringA, d1);
        Outline(ringB, d2);
        int n = ringA.Count;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            var a0 = V(ringA[i], ca, uv); var a1 = V(ringA[j], ca, uv);
            var b0 = V(ringB[i], cb, uv); var b1 = V(ringB[j], cb, uv);
            stream.Add(a0); stream.Add(b0); stream.Add(b1);
            stream.Add(b1); stream.Add(a1); stream.Add(a0);
        }
    }

    // Ichki to'rtburchakdan d masofadagi yumaloq kontur
    void Outline(List<Vector2> pts, float d)
    {
        pts.Clear();
        Corner(pts, maxX, maxY, 0f, d);
        Corner(pts, minX, maxY, 90f, d);
        Corner(pts, minX, minY, 180f, d);
        Corner(pts, maxX, minY, 270f, d);
    }

    void Corner(List<Vector2> pts, float cx, float cy, float startDeg, float d)
    {
        for (int k = 0; k <= cornerSteps; k++)
        {
            float ang = (startDeg + 90f * k / cornerSteps) * Mathf.Deg2Rad;
            pts.Add(new Vector2(cx + Mathf.Cos(ang) * d, cy + Mathf.Sin(ang) * d));
        }
    }

    static UIVertex V(Vector2 p, Color32 col, Vector2 uv)
    {
        var v = UIVertex.simpleVert;
        v.position = new Vector3(p.x, p.y, 0f);
        v.color = col;
        v.uv0 = uv;
        return v;
    }

    // Spraytning o'rtasidagi to'liq ko'rinadigan nuqtadan rang olinadi
    static Vector2 CenterUV(Graphic g)
    {
        var img = g as Image;
        if (img != null && img.overrideSprite != null)
        {
            Vector4 o = DataUtility.GetOuterUV(img.overrideSprite);
            return new Vector2((o.x + o.z) * 0.5f, (o.y + o.w) * 0.5f);
        }
        var raw = g as RawImage;
        if (raw != null) return raw.uvRect.center;
        return new Vector2(0.5f, 0.5f);
    }
}
