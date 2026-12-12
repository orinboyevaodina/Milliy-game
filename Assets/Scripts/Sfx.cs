using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// O'yin ovozlari. Hamma ovozlar kod bilan yasaladi (alohida fayl kerak emas).
// Sozlamalardagi "Ovoz" o'chirilsa hech narsa chalinmaydi.
// Sfx.Play(Sfx.Kind.Pop) — istalgan joydan chaqirish mumkin.
// Har bir tugma bosilganda yengil "chiq" ovozi avtomatik chalinadi.
public class Sfx : MonoBehaviour
{
    public enum Kind { Click, Pop, Wrong, Select, Hint, Undo, Coin, Win, Unlock }

    static Sfx inst;
    AudioSource src;
    readonly Dictionary<Kind, AudioClip> clips = new Dictionary<Kind, AudioClip>();
    const int Rate = 44100;

    public static bool On { get { return PlayerPrefs.GetInt("sound", 1) == 1; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst != null) return;
        var go = new GameObject("Sfx");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<Sfx>();
    }

    public static void Play(Kind k, float volume = 1f)
    {
        if (!On) return;
        if (inst == null) Boot();
        AudioClip c;
        if (inst.clips.TryGetValue(k, out c)) inst.src.PlayOneShot(c, volume);
    }

    void Awake()
    {
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        clips[Kind.Click]  = Tone("click",  new[] { 1100f }, 0.05f, 0.25f, Wave.Sine, 0.004f);
        clips[Kind.Pop]    = Tone("pop",    new[] { 520f, 780f }, 0.12f, 0.45f, Wave.Sine, 0.006f, 1.6f);
        clips[Kind.Wrong]  = Tone("wrong",  new[] { 220f, 180f }, 0.22f, 0.35f, Wave.Soft, 0.01f);
        clips[Kind.Select] = Tone("select", new[] { 880f }, 0.07f, 0.3f, Wave.Sine, 0.004f, 1.2f);
        clips[Kind.Hint]   = Arp("hint",    new[] { 660f, 880f, 1320f }, 0.09f, 0.35f);
        clips[Kind.Undo]   = Tone("undo",   new[] { 700f, 450f }, 0.12f, 0.3f, Wave.Sine, 0.006f);
        clips[Kind.Coin]   = Arp("coin",    new[] { 988f, 1319f }, 0.08f, 0.35f);
        clips[Kind.Unlock] = Arp("unlock",  new[] { 523f, 659f, 784f, 1047f }, 0.1f, 0.35f);
        clips[Kind.Win]    = Arp("win",     new[] { 523f, 659f, 784f, 1047f, 784f, 1047f, 1319f }, 0.13f, 0.4f);
        SceneManager.sceneLoaded += (s, m) => hooked.Clear();
        // tanga qo'shilganda va yutuq ochilganda
        int last = Coins.Balance;
        Coins.Changed += v => { if (v > last) Play(Kind.Coin, 0.6f); last = v; };
        Achievements.Unlocked += d => Play(Kind.Unlock);
        StartCoroutine(HookButtons());
    }

    // ── Tugmalarga avtomatik "chiq" ovozi ──
    readonly HashSet<Button> hooked = new HashSet<Button>();

    IEnumerator HookButtons()
    {
        var wait = new WaitForSecondsRealtime(0.4f);
        while (true)
        {
            foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (hooked.Contains(b)) continue;
                hooked.Add(b);
                // bo'yash taxtasi va palitra o'z ovoziga ega
                if (b.GetComponentInParent<BoardZoom>() != null) continue;
                if (b.name.StartsWith("Swatch")) continue;
                b.onClick.AddListener(() => Play(Kind.Click));
            }
            yield return wait;
        }
    }

    // ── Ovoz yasash ──
    enum Wave { Sine, Soft }

    static AudioClip Tone(string name, float[] freqs, float dur, float vol, Wave w, float attack, float bend = 1f)
    {
        int n = Mathf.CeilToInt(dur * Rate);
        var data = new float[n];
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            // bir nechta chastota bo'lsa, ular orasida silliq o'tadi
            float fIdx = t * (freqs.Length - 1);
            int a = Mathf.FloorToInt(fIdx), b = Mathf.Min(a + 1, freqs.Length - 1);
            float f = Mathf.Lerp(freqs[a], freqs[b], fIdx - a) * Mathf.Lerp(1f, bend, t);
            phase += 2 * Mathf.PI * f / Rate;
            float s = Mathf.Sin((float)phase);
            if (w == Wave.Soft) s = Mathf.Clamp(s * 1.6f, -1f, 1f) * 0.8f + Mathf.Sin((float)phase * 2f) * 0.15f;
            float env = Mathf.Min(1f, i / (attack * Rate)) * Mathf.Pow(1f - t, 2.2f);
            data[i] = s * env * vol;
        }
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Ketma-ket notalar (qo'ng'iroqsimon)
    static AudioClip Arp(string name, float[] notes, float step, float vol)
    {
        float tail = 0.35f;
        int n = Mathf.CeilToInt((notes.Length * step + tail) * Rate);
        var data = new float[n];
        for (int k = 0; k < notes.Length; k++)
        {
            int start = Mathf.RoundToInt(k * step * Rate);
            int len = Mathf.RoundToInt((step + tail) * Rate);
            for (int i = 0; i < len && start + i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, i / (0.004f * Rate)) * Mathf.Exp(-t * 7f);
                float s = Mathf.Sin(2 * Mathf.PI * notes[k] * t) + 0.3f * Mathf.Sin(2 * Mathf.PI * notes[k] * 2f * t);
                data[start + i] += s * env * vol * 0.75f;
            }
        }
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
