using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class BlurBackdrop : MonoBehaviour
{
    [Tooltip("Shu rasm xiralashtiriladi. Bo'sh qolsa, ekran suratga olinadi")]
    public Texture2D source;
    [Tooltip("Kattaroq = kuchliroq xiralik va tezroq ishlaydi")]
    public int downscale = 8;
    [Tooltip("Xiralik takrorlari soni")]
    public int passes = 8;
    [Range(0f, 0.9f)]
    public float dim = 0.35f;

    RawImage raw;
    Texture2D result;

    public IEnumerator Capture()
    {
        if (raw == null) raw = GetComponent<RawImage>();

        if (source != null)
        {
            if (result == null) Build(source);
            raw.texture = result;
            raw.color = Color.white;
            FitCover();
            yield break;
        }

        yield return new WaitForEndOfFrame();
        Texture2D full = ScreenCapture.CaptureScreenshotAsTexture();
        Build(full);
        Destroy(full);
        raw.texture = result;
        raw.color = Color.white;
        raw.uvRect = new Rect(0, 0, 1, 1);
    }

    void Build(Texture src)
    {
        int sw = Mathf.Max(16, src.width / downscale);
        int sh = Mathf.Max(16, src.height / downscale);

        var rt = RenderTexture.GetTemporary(sw, sh, 0);
        rt.filterMode = FilterMode.Bilinear;
        Graphics.Blit(src, rt);

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var small = new Texture2D(sw, sh, TextureFormat.RGBA32, false);
        small.ReadPixels(new Rect(0, 0, sw, sh), 0, 0);
        small.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);

        var a = small.GetPixels32();
        var b = new Color32[a.Length];
        for (int p = 0; p < passes; p++)
        {
            BoxBlur(a, b, sw, sh);
            var t = a; a = b; b = t;
        }

        float k = 1f - dim;
        for (int i = 0; i < a.Length; i++)
        {
            a[i].r = (byte)(a[i].r * k);
            a[i].g = (byte)(a[i].g * k);
            a[i].b = (byte)(a[i].b * k);
            a[i].a = 255;
        }
        small.SetPixels32(a);
        small.filterMode = FilterMode.Bilinear;
        small.Apply();

        if (result != null) Destroy(result);
        result = small;
    }

    // rasm cho'zilib ketmasligi uchun ekran nisbatiga moslab kesadi
    void FitCover()
    {
        var rect = ((RectTransform)transform).rect;
        if (rect.height <= 0 || result == null) return;
        float ra = rect.width / rect.height;
        float ta = (float)result.width / result.height;
        if (ra > ta)
        {
            float h = ta / ra;
            raw.uvRect = new Rect(0, (1 - h) / 2f, 1, h);
        }
        else
        {
            float w = ra / ta;
            raw.uvRect = new Rect((1 - w) / 2f, 0, w, 1);
        }
    }

    static void BoxBlur(Color32[] src, Color32[] dst, int w, int h)
    {
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int r = 0, g = 0, bl = 0, n = 0;
                for (int dy = -1; dy <= 1; dy++)
                {
                    int yy = Mathf.Clamp(y + dy, 0, h - 1);
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = Mathf.Clamp(x + dx, 0, w - 1);
                        var c = src[yy * w + xx];
                        r += c.r; g += c.g; bl += c.b; n++;
                    }
                }
                dst[y * w + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(bl / n), 255);
            }
        }
    }

    void OnDestroy()
    {
        if (result != null) Destroy(result);
    }
}