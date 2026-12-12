using System;
using System.Collections.Generic;
using UnityEngine;

// Butun o'yin uchun yagona tanga hisobi.
// Hamma sahnalar tangani shu yerdan oladi va o'zgarsa Changed hodisasi orqali darhol yangilanadi.
public static class Coins
{
    public const int StartCoins = 245;
    public const int LevelReward = 20;       // levelni birinchi marta tugatish
    public const int ReplayReward = 5;       // tugatilgan levelni qayta bo'yash
    public const int HintPrice = 30;         // 1 ta maslahat narxi

    const string Key = "coins";
    const string HistoryKey = "coins_history";
    const int HistoryMax = 20;

    public static event Action<int> Changed;      // yangi balans
    public static event Action HintsChanged;
    // har bir tanga o'zgarishi: miqdor va sabab (bonuslarni ekranda ko'rsatish uchun)
    public static event Action<int, string> Added;

    [Serializable] public class Entry { public string text; public int amount; public long time; }
    [Serializable] class EntryList { public List<Entry> items = new List<Entry>(); }

    public static int Balance { get { return PlayerPrefs.GetInt(Key, StartCoins); } }

    // Jami yig'ilgan tangalar (sarflanganlar ayrilmaydi) — yutuqlar uchun
    public static int Earned { get { return PlayerPrefs.GetInt("coins_earned", 0); } }

    public static void Add(int amount, string reason)
    {
        if (amount == 0) return;
        int v = Mathf.Max(0, Balance + amount);
        PlayerPrefs.SetInt(Key, v);
        if (amount > 0) PlayerPrefs.SetInt("coins_earned", Earned + amount);
        Log(reason, amount);
        PlayerPrefs.Save();
        if (Changed != null) Changed(v);
        if (Added != null) Added(amount, reason);
        Achievements.CheckAll();
    }

    public static bool TrySpend(int amount, string reason)
    {
        if (Balance < amount) return false;
        Add(-amount, reason);
        return true;
    }

    // ── Maslahatlar ──
    public static int Hints { get { return PlayerPrefs.GetInt("hints", 3); } }
    public static int HintsBought { get { return PlayerPrefs.GetInt("hints_bought", 0); } }

    public static void SetHints(int n)
    {
        PlayerPrefs.SetInt("hints", Mathf.Max(0, n));
        PlayerPrefs.Save();
        if (HintsChanged != null) HintsChanged();
    }

    public static bool BuyHint()
    {
        if (Balance < HintPrice) return false;
        PlayerPrefs.SetInt("hints_bought", HintsBought + 1);
        TrySpend(HintPrice, "Maslahat sotib olindi");
        SetHints(Hints + 1);
        return true;
    }

    // ── Levellar ──
    // Level tugaganda chaqiriladi. Berilgan tangalar sonini qaytaradi.
    public static int CompleteLevel(string levelName)
    {
        string k = "done_" + levelName;
        bool first = PlayerPrefs.GetInt(k, 0) == 0;
        int reward = first ? LevelReward : ReplayReward;
        PlayerPrefs.SetInt(k, 1);
        if (first) PlayerPrefs.SetInt("levels_done", LevelsDone + 1);
        else PlayerPrefs.SetInt("replays", Replays + 1);
        Add(reward, (first ? "Level tugatildi: " : "Qayta bo'yaldi: ") + Pretty(levelName));
        return reward;
    }

    public static int LevelsDone { get { return PlayerPrefs.GetInt("levels_done", 0); } }
    public static int Replays { get { return PlayerPrefs.GetInt("replays", 0); } }

    static string Pretty(string levelName)
    {
        // "Level01" -> "Level 1"
        string digits = "";
        foreach (char c in levelName) if (char.IsDigit(c)) digits += c;
        int n;
        return int.TryParse(digits, out n) ? "Level " + n : levelName;
    }

    // ── Tarix ──
    static void Log(string text, int amount)
    {
        var list = Load();
        list.items.Insert(0, new Entry { text = text, amount = amount, time = DateTime.Now.Ticks });
        if (list.items.Count > HistoryMax) list.items.RemoveRange(HistoryMax, list.items.Count - HistoryMax);
        PlayerPrefs.SetString(HistoryKey, JsonUtility.ToJson(list));
    }

    public static List<Entry> History()
    {
        return Load().items;
    }

    static EntryList Load()
    {
        var json = PlayerPrefs.GetString(HistoryKey, "");
        if (string.IsNullOrEmpty(json)) return new EntryList();
        var l = JsonUtility.FromJson<EntryList>(json);
        return l ?? new EntryList();
    }
}

// Yutuqlar: har biri bitta ko'rsatkichga (levellar, maslahatlar...) bog'liq.
// Maqsadga yetganda o'zi ochiladi va bir marta tanga beradi.
public static class Achievements
{
    public enum Stat { Levels, Replays, HintsBought, Earned }

    public class Def
    {
        public string id, title, desc;
        public int reward, target;
        public Stat stat;
        public Def(string id, string title, string desc, Stat stat, int target, int reward)
        { this.id = id; this.title = title; this.desc = desc; this.stat = stat; this.target = target; this.reward = reward; }
    }

    // Yangi yutuq qo'shish uchun shu ro'yxatga bitta qator qo'shish kifoya.
    public static readonly Def[] All =
    {
        new Def("first_level", "Birinchi naqsh", "Birinchi levelni tugating", Stat.Levels, 1, 50),
        new Def("levels_5", "Yosh usta", "5 ta levelni tugating", Stat.Levels, 5, 100),
        new Def("levels_10", "Mohir rassom", "10 ta levelni tugating", Stat.Levels, 10, 150),
        new Def("levels_25", "Naqsh ustasi", "25 ta levelni tugating", Stat.Levels, 25, 250),
        new Def("levels_50", "Atlas bilimdoni", "50 ta levelni tugating", Stat.Levels, 50, 400),
        new Def("levels_100", "Meros posboni", "100 ta levelni tugating", Stat.Levels, 100, 1000),
        new Def("replay_3", "Takror — ilm onasi", "3 ta levelni qayta bo'yang", Stat.Replays, 3, 30),
        new Def("first_hint", "Aqlli yordam", "Birinchi maslahatni sotib oling", Stat.HintsBought, 1, 10),
        new Def("earned_500", "Tanga yig'uvchi", "Jami 500 ta tanga yig'ing", Stat.Earned, 500, 75),
    };

    public static event Action<Def> Unlocked;

    public static bool IsUnlocked(string id) { return PlayerPrefs.GetInt("ach_" + id, 0) == 1; }

    public static int UnlockedCount
    {
        get { int n = 0; foreach (var d in All) if (IsUnlocked(d.id)) n++; return n; }
    }

    public static int Value(Stat s)
    {
        switch (s)
        {
            case Stat.Levels: return Coins.LevelsDone;
            case Stat.Replays: return Coins.Replays;
            case Stat.HintsBought: return Coins.HintsBought;
            default: return Coins.Earned;
        }
    }

    // 0..target oralig'ida joriy natija
    public static int Progress(Def d) { return IsUnlocked(d.id) ? d.target : Mathf.Min(Value(d.stat), d.target); }

    public static void Unlock(string id)
    {
        if (IsUnlocked(id)) return;
        Def def = null;
        foreach (var d in All) if (d.id == id) def = d;
        if (def == null) return;
        PlayerPrefs.SetInt("ach_" + id, 1);
        // mukofot darhol qo'shilmaydi: bonus oynasi chiqadi, "Olish" bosilganda qo'shiladi
        Rewards.Grant(def.reward, "Yangi yutuq!", def.title);
        if (Unlocked != null) Unlocked(def);
    }

    public static void CheckAll()
    {
        foreach (var d in All)
            if (!IsUnlocked(d.id) && Value(d.stat) >= d.target) Unlock(d.id);
    }

    // eski chaqiruvlar uchun
    public static void CheckLevels(int done) { CheckAll(); }
}
