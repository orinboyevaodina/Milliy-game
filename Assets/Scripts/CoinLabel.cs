using System.Collections;
using TMPro;
using UnityEngine;

// Istalgan matnga qo'shiladi: tanga balansini ko'rsatadi va o'zgarganda sanab, "sakrab" yangilanadi.
[RequireComponent(typeof(TMP_Text))]
public class CoinLabel : MonoBehaviour
{
    public string prefix = "";
    TMP_Text label;
    int shown;
    Coroutine anim;

    void Awake() { label = GetComponent<TMP_Text>(); }

    void OnEnable()
    {
        shown = Coins.Balance;
        label.text = prefix + shown;
        Coins.Changed += OnChanged;
    }

    void OnDisable() { Coins.Changed -= OnChanged; }

    void OnChanged(int value)
    {
        if (!isActiveAndEnabled) return;
        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(CountTo(value));
    }

    IEnumerator CountTo(int target)
    {
        int from = shown;
        float t = 0, dur = 0.6f;
        Vector3 s0 = Vector3.one;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dur);
            shown = Mathf.RoundToInt(Mathf.Lerp(from, target, 1f - Mathf.Pow(1f - k, 3)));
            label.text = prefix + shown;
            transform.localScale = s0 * (1f + 0.18f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        shown = target;
        label.text = prefix + shown;
        transform.localScale = s0;
        anim = null;
    }
}
