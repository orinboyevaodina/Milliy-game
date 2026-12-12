using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Android'dagi "orqaga": pastdagi tugma ham, chetdan surish (imo-ishora) ham.
// Ikkalasi ham Unity'ga Escape tugmasi bo'lib keladi.
// Avval eng ustdagi ochiq oyna yopiladi, oyna bo'lmasa sahifa orqaga qaytadi:
//   O'yin -> Sozlamalar (pauza), Rejim tanlash -> Bosh sahifa, Bosh sahifa -> "Chiqasizmi?" savoli.
public static class BackButton
{
    // Ochiq oynalar ro'yxati: oxirgisi eng ustda turadi
    static readonly List<Func<bool>> stack = new List<Func<bool>>();

    // Oyna ochilganda chaqiriladi. handler true qaytarsa, "orqaga" shu oynada ishlatildi.
    public static void Push(Func<bool> handler) { stack.Remove(handler); stack.Add(handler); }
    public static void Pop(Func<bool> handler) { stack.Remove(handler); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("BackButton");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<Runner>();
        SceneManager.sceneLoaded += (s, m) => stack.Clear();
    }

    static bool Pressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    public static void Handle()
    {
        // 1. eng ustdagi oyna
        for (int i = stack.Count - 1; i >= 0; i--)
        {
            var h = stack[i];
            bool used = false;
            try { used = h(); } catch (Exception e) { Debug.LogException(e); }
            if (used) { Sfx.Play(Sfx.Kind.Click); return; }
        }
        // 2. sahifaning o'zi
        Sfx.Play(Sfx.Kind.Click);
        switch (SceneManager.GetActiveScene().name)
        {
            case "Game":
                var sp = UnityEngine.Object.FindFirstObjectByType<SettingsPanel>(FindObjectsInactive.Include);
                if (sp != null) sp.Open(); else SceneManager.LoadScene("ModeSelect");
                break;
            case "ModeSelect":
                SceneManager.LoadScene("MainMenu");
                break;
            default:
                ExitDialog.Show();
                break;
        }
    }

    class Runner : MonoBehaviour
    {
        void Update() { if (Pressed()) Handle(); }
    }
}
