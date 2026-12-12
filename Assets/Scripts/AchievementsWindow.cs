using UnityEngine;
using UnityEngine.UI;
using TMPro;

// "Yutuqlar" sahifasi (butun ekran). AchievementsWindow.Open() bilan ochiladi.
// Ro'yxat Achievements.All'dan avtomatik tuziladi.
public class AchievementsWindow : FullScreenPage
{
    public static void Open() { OpenPage<AchievementsWindow>(); }

    static readonly Color[] Medal = { Hex("23A9B5"), Hex("E8892B"), Hex("C8343A"), Hex("3E9B5A"), Hex("1E4D8C"), Hex("8E44AD") };

    protected override string Title { get { return "Yutuqlar"; } }

    protected override void BuildContent()
    {
        // umumiy natija
        int done = Achievements.UnlockedCount, total = Achievements.All.Length;
        var sum = NewImage("Summary", card, sRound, new Color(1, 1, 1, 0.08f), new Vector2(860, 116), new Vector2(0, 600), true).rectTransform;
        var trophy = NewImage("Trophy", sum, sRound, DarkGold, new Vector2(84, 84), new Vector2(-365, 0), false).rectTransform;
        NewImage("Face", trophy, sRound, Gold, new Vector2(68, 68), Vector2.zero, false);
        NewImage("Star", trophy, sStar, Hex("FFE08A"), new Vector2(46, 46), Vector2.zero, false);
        NewText("Ochilgan yutuqlar", sum, 38, Color.white, new Vector2(480, 50), new Vector2(-70, 22), TextAlignmentOptions.Left, false);
        Bar(sum, new Vector2(480, 20), new Vector2(-70, -26), total == 0 ? 0 : (float)done / total, Turquoise);
        NewText(done + " / " + total, sum, 52, TitleGold, new Vector2(170, 90), new Vector2(320, 0), TextAlignmentOptions.Right, true);
        animRows.Add(sum);

        MakeList(520, -720);
        float y = -6f;
        int i = 0;
        foreach (var d in Achievements.All)
        {
            var row = AchievementRow(d, Medal[i % Medal.Length], ref y);
            if (i < 7) animRows.Add(row);
            i++;
        }
        content.sizeDelta = new Vector2(860, -y + 10f);
    }

    RectTransform AchievementRow(Achievements.Def d, Color medal, ref float y)
    {
        bool open = Achievements.IsUnlocked(d.id);
        int prog = Achievements.Progress(d);
        var bg = Row("Row_" + d.id, 860, 150, ref y, open ? new Color(0.91f, 0.72f, 0.29f, 0.16f) : new Color(1, 1, 1, 0.07f));

        var m = NewImage("Medal", bg, sRound, open ? DarkGold : new Color(1, 1, 1, 0.18f), new Vector2(104, 104), new Vector2(-360, 0), false).rectTransform;
        NewImage("Face", m, sRound, open ? medal : new Color(0.1f, 0.2f, 0.25f, 1f), new Vector2(88, 88), Vector2.zero, false);
        NewImage("Star", m, sStar, open ? Hex("FFE08A") : new Color(1, 1, 1, 0.25f), new Vector2(56, 56), Vector2.zero, false);

        NewText(d.title, bg, 38, open ? TitleGold : Color.white, new Vector2(470, 50), new Vector2(-60, 40), TextAlignmentOptions.Left, true);
        NewText(d.desc, bg, 29, Soft, new Vector2(470, 40), new Vector2(-60, -2), TextAlignmentOptions.Left, false);
        Bar(bg, new Vector2(360, 18), new Vector2(-115, -46), (float)prog / d.target, open ? Gold : Turquoise);
        NewText(prog + "/" + d.target, bg, 28, Soft, new Vector2(120, 36), new Vector2(130, -46), TextAlignmentOptions.Left, false);

        var coin = MakeCoin(bg, 46f, new Vector2(272, 20));
        NewText("+" + d.reward, bg, 38, TitleGold, new Vector2(120, 50), new Vector2(360, 20), TextAlignmentOptions.Left, true);
        NewText(open ? "Olindi" : "Mukofot", bg, 26, open ? Hex("7DDC8F") : Soft, new Vector2(170, 34), new Vector2(320, -36), TextAlignmentOptions.Center, false);
        if (!open) foreach (var g in coin.GetComponentsInChildren<Image>()) { var c = g.color; c.a *= 0.6f; g.color = c; }
        return bg;
    }
}
