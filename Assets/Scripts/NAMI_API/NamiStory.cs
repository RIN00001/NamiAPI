using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// NamiCampaign and EndingManager own the original scripts in both languages.
// The illustrated stage only changes how those scripts are presented.
public partial class UIManager
{
    static readonly Color StoryNight = new Color32(13, 22, 41, 255);
    static readonly Color StoryGold = new Color32(255, 200, 99, 255);
    static readonly Color StoryMist = new Color32(189, 213, 229, 255);

    string StoryLine(string english, string indonesian) => useIndonesian ? indonesian : english;
    string StoryDay => StoryLine("DAY ", "HARI ") + game.CurrentDay.ToString("00");

    void DrawVisualNovel()
    {
        PrepareFullScreen("Before opening", StoryNight);
        StoryRiver(0, 0, 1400, 548);
        Box(sheet, "Window tint", 0, 0, 1400, 548, new Color(.03f, .09f, .19f, .25f));
        Image nami = StoryPortrait(true, 300, 548);
        bool bossPresent = false;
        for (int i = 0; i < NamiCampaign.DialogueCount(game.CurrentDay, useIndonesian); ++i)
        {
            string name = NamiCampaign.LocalizedDialogue(game.CurrentDay, i, useIndonesian).speaker;
            if (name == "Boss") bossPresent = true;
        }
        Image boss = bossPresent ? StoryPortrait(false, 1100, 548) : null;
        var intercom = Box(sheet, "Intercom", 1010, 246, 175, 94, StoryNight);
        for (int i = 0; i < 11; ++i)
        {
            int h = 12 + (i * 17 % 49);
            Box(intercom, "Signal", 24 + i * 12, 47 - h * .5f, 7, h, StoryGold);
        }

        var day = Box(sheet, "Day marker", 0, 44, 218, 56, StoryNight);
        Box(day, "Trim", 210, 0, 8, 56, StoryGold);
        StoryText(day, StoryDay + " / " + game.days.MaxDays.ToString("00"), 28, 0, 175, 56, 23, Cream, true);
        StoryButton("Menu", 1034, 42, 152, game.BackToMainMenu);
        StoryButton(StoryLine("Skip", "Lewati"), 1196, 42, 152, SkipMorning);
        Box(sheet, "Voice", 0, 548, 1400, 252, StoryNight);
        RectTransform marker = Box(sheet, "Speaker mark", 213, 544, 174, 8, Cyan);
        TMP_Text speaker = StoryText(sheet, "", 76, 574, 690, 40, 26, Cyan, true);
        TMP_Text dialogue = StoryText(sheet, "", 76, 616, 920, 155, 28, Cream);
        TMP_Text counter = StoryText(sheet, "", 1060, 575, 268, 38, 21, StoryMist);
        counter.alignment = TextAlignmentOptions.Center;
        int dayNumber = game.CurrentDay;
        int count = NamiCampaign.DialogueCount(dayNumber, useIndonesian);
        int index = 0;
        Button previous = null;

        // The page belongs to this scene instance. Restarting a run or loading a
        // checkpoint always opens with the first original line for that day.
        void ShowLine()
        {
            DialogueLine line = NamiCampaign.LocalizedDialogue(dayNumber, index, useIndonesian);
            bool isNami = line.speaker.StartsWith("Nami");
            bool isBoss = line.speaker.StartsWith("Boss");
            intercom.gameObject.SetActive(isBoss && !bossPresent);
            Color dim = new Color(.54f, .62f, .73f);
            if (nami != null) nami.color = isNami ? Color.white : dim;
            if (boss != null) boss.color = isBoss ? Color.white : dim;
            speaker.color = isBoss ? StoryGold : isNami ? Cyan : StoryMist;
            marker.GetComponent<Image>().color = speaker.color;
            Position(marker, isBoss ? 1013 : isNami ? 213 : 613, 544, 174, 8);
            speaker.text = line.speaker;
            dialogue.text = line.text;
            counter.text = (index + 1) + " / " + count;
            previous.interactable = index > 0;
        }

        void Next()
        {
            if (game.Phase != GamePhase.VisualNovel) return;
            if (index + 1 == count) { game.OpenBriefing(); return; }
            index++;
            ShowLine();
        }

        void Back()
        {
            if (index == 0) return;
            index--;
            ShowLine();
        }

        StoryButton(StoryLine("Next", "Lanjut"), 1060, 620, 268, Next, true);
        previous = StoryButton(StoryLine("Back", "Kembali"), 1060, 700, 268, Back);
        backAction = () => { if(index>0) Back(); else game.BackToMainMenu(); };
        ShowLine();
    }

    void SkipMorning()
    {
        if (game.Phase != GamePhase.VisualNovel) return;
        game.OpenBriefing(); // Apply the scheduled refill exactly once, even when skipped.
        game.StartShift();
    }

    void DrawBriefing()
    {
        PrepareFullScreen("Shift briefing", StoryNight);
        StoryRiver(760, 0, 640, 800);
        StoryHeading(StoryDay, StoryLine("Shift briefing", "Pengantar shift"));
        string briefing = NamiCampaign.LocalizedBriefing(game.CurrentDay, useIndonesian);
        StoryText(sheet, briefing, 72, 199, 616, 248, 26, Cream);
        StoryResults();
        StoryButton(StoryLine("Start shift", "Mulai shift"), 72, 658, 244, game.StartShift, true);
        StoryButton("Menu", 332, 658, 168, game.BackToMainMenu);
    }

    void DrawSummary()
    {
        PrepareFullScreen("After closing", StoryNight);
        StoryRiver(760, 0, 640, 800);
        StoryHeading(StoryDay, StoryLine("Shift summary", "Ringkasan shift"));
        bool last = game.days.IsLastDay;
        string headline = NamiCampaign.LocalizedHeadline(game.CurrentDay, useIndonesian);
        StoryText(sheet, headline, 72, 213, 616, 99, 32, Cyan, true);
        if (!last)
        {
            var before = game.ShiftStartStats;
            int change = game.resources.Social - before.social;
            int morale = game.resources.Happiness - before.happiness;
            ImageArt(sheet, "Happiness", happinessIcon, 75, 347, 45, 45);
            StoryText(sheet, morale.ToString("+0;-0;0"), 137, 347, 134, 45, 29, morale < 0 ? StoryGold : Green, true);
            ImageArt(sheet, "Community", socialIcon, 286, 347, 45, 45);
            StoryText(sheet, change.ToString("+0;-0;0"), 348, 347, 134, 45, 29, change < 0 ? StoryGold : Green, true);
        }
        if (last)
        {
            string line = StoryLine(
                "[SHIFT COMPLETE]: Calculating the impact of 7 operational days... Evaluating Water, User Happiness, and Social Progress...",
                "[SHIFT SELESAI]: Menghitung dampak 7 hari operasional... Mengevaluasi Air, Kebahagiaan Pengguna, dan Kemajuan Sosial...");
            StoryText(sheet, line, 72, 321, 616, 136, 23, Cream);
        }

        StoryResult(72, game.ShiftCompleted, StoryLine("Delivered", "Terkirim"));
        StoryResult(282, game.resources.WaterUsedTotal - game.ShiftStartStats.waterUsedTotal, StoryLine("Water used", "Air terpakai"));
        StoryResult(492, game.resources.Water, StoryLine("Water left", "Sisa air"));
        string next = last ? StoryLine("See ending", "Lihat akhir") : StoryLine("Tomorrow", "Besok");
        StoryButton(next, 72, 658, 244, game.NextDayOrEnding, true);
        StoryButton(StoryLine("Details", "Rincian"), 330, 658, 174, DrawShiftLedger);
        if (!last) StoryButton("Menu", 518, 658, 164, game.BackToMainMenu);
    }

    void DrawShiftLedger()
    {
        if (game.Phase != GamePhase.ShiftSummary) return;
        PrepareFullScreen("Shift log", StoryNight);
        backAction=DrawSummary;
        PromptEfficiencyStats s = game.prompts.ShiftStats;
        int total = s.TotalSent;
        float score = total == 0 ? (s.junkDeclined > 0 ? 1f : 0f) : (float)s.clearSent / total;
        score -= s.redos * .15f + s.junkProcessed * .25f;
        string grade = total == 0 && s.junkDeclined == 0 ? "-" : score >= .85f ? "A" : score >= .6f ? "B" : score >= .35f ? "C" : "D";
        StoryHeading(StoryDay, StoryLine("Shift log", "Catatan kerja"));
        StoryButton(StoryLine("Back", "Kembali"), 1120, 94, 182, DrawSummary);
        ResourceSnapshot then = game.ShiftStartStats, now = game.resources.Snapshot();
        StoryRow(80, 228, StoryLine("Accepted", "Diterima"), game.ShiftAccepted);
        StoryRow(80, 284, StoryLine("Delivered", "Terkirim"), game.ShiftCompleted);
        StoryRow(80, 340, StoryLine("Declined", "Ditolak"), game.ShiftRejected);
        StoryRow(80, 396, StoryLine("Left waiting", "Kehabisan waktu"), game.ShiftTimedOut);
        StoryRow(80, 452, StoryLine("Water used", "Air terpakai"), now.waterUsedTotal - then.waterUsedTotal);
        StoryRow(80, 548, StoryLine("Water", "Air"), then.water + "  >  " + now.water);
        StoryRow(80, 604, StoryLine("Happiness", "Kebahagiaan"), then.happiness + "  >  " + now.happiness);
        StoryRow(80, 660, StoryLine("Community", "Sosial"), then.social + "  >  " + now.social);
        StoryRow(750, 228, StoryLine("Prompt efficiency", "Efisiensi prompt"), grade);
        StoryRow(750, 284, StoryLine("Clear", "Jelas"), s.clearSent + " / " + total);
        StoryRow(750, 340, StoryLine("Rambling", "Bertele-tele"), s.ramblingSent);
        StoryRow(750, 396, StoryLine("Vague", "Samar"), s.vagueSent);
        StoryRow(750, 452, StoryLine("Retries", "Pengulangan"), s.redos);
        StoryRow(750, 548, StoryLine("Junk declined", "Permintaan iseng ditolak"), s.junkDeclined);
        StoryRow(750, 604, StoryLine("Junk processed", "Permintaan iseng diproses"), s.junkProcessed);
        StoryRow(750, 660, StoryLine("Water wasted", "Air terbuang"), s.waterWasted);
    }

    // Preserve the original localized UI titles alongside EndingManager's text.
    string StoryEndingTitle(EndingType ending)
    {
        if (!useIndonesian) return game.endings.GetTitle(ending);
        switch (ending)
        {
            case EndingType.Drought: return "AKHIR DINI - Kekeringan";
            case EndingType.ThirstyWorld: return "AKHIR - Dunia Kehausan";
            case EndingType.FrustratedUsers: return "AKHIR - Pengguna Kecewa";
            case EndingType.WastedPotential: return "AKHIR - Potensi Terbuang";
            default: return "AKHIR - Masa Depan Seimbang";
        }
    }

    void DrawEnding()
    {
        PrepareFullScreen("Epilogue", StoryNight);
        StoryRiver(760, 0, 640, 800);
        StoryHeading(StoryDay, StoryEndingTitle(game.CurrentEnding));

        // TMP paginates the original string at the rendered width. Long localized
        // endings keep every word and the player can turn back a page.
        string original = game.endings.GetDescription(game.CurrentEnding, useIndonesian);
        TMP_Text body = StoryText(sheet, original, 72, 220, 615, 332, 27, Cream);
        body.enableAutoSizing = false;
        body.fontSize = 27;
        body.alignment = TextAlignmentOptions.TopLeft;
        body.overflowMode = TextOverflowModes.Page;
        body.pageToDisplay = 1;
        body.ForceMeshUpdate(true);
        int pages = Mathf.Max(1, body.textInfo.pageCount);
        TMP_Text counter = StoryText(sheet, "", 72, 570, 300, 36, 21, StoryMist);
        int current = 1;
        Button previous = null;
        void ShowPage()
        {
            body.pageToDisplay = current;
            counter.text = pages > 1 ? current + " / " + pages : "";
            if (previous != null) previous.interactable = current > 1;
        }
        void Forward()
        {
            if (current == pages) { DrawFinalStats(); return; }
            current++;
            ShowPage();
        }
        void Back()
        {
            current = Mathf.Max(1, current - 1);
            ShowPage();
        }
        StoryButton(StoryLine("Next", "Lanjut"), 72, 658, 244, Forward, true);
        if (pages > 1) previous = StoryButton(StoryLine("Back", "Kembali"), 332, 658, 168, Back);
        ShowPage();
    }

    void DrawFinalStats()
    {
        PrepareFullScreen("Final stats", StoryNight);
        backAction=DrawEnding;
        StoryRiver(760, 0, 640, 800);
        StoryHeading(StoryLine("Your final stats", "Statistik akhir"), StoryLine("Game over.", "Permainan berakhir."));
        StoryText(sheet, StoryLine("DID YOU KNOW?", "TAHUKAH KAMU?"), 72, 225, 615, 38, 22, Cyan, true);
        string fact = StoryLine(
            "Training AI can use substantial freshwater for cooling data centers.\nSource: Li et al. (2023), arXiv:2304.03211",
            "Pelatihan AI dapat memakai banyak air tawar untuk mendinginkan pusat data.\nSumber: Li dkk. (2023), arXiv:2304.03211");
        StoryText(sheet, fact, 72, 271, 615, 157, 25, Cream);
        StoryResults();
        StoryButton(StoryLine("Play again", "Main lagi"), 72, 658, 244, game.NewRun, true);
        StoryButton("Menu", 332, 658, 168, game.BackToMainMenu);
        StoryButton(StoryLine("Back", "Kembali"), 514, 658, 168, DrawEnding);
    }

    void StoryResults()
    {
        StoryResult(72, game.resources.Water, StoryLine("Water", "Air"), waterIcon);
        StoryResult(282, game.resources.Happiness, StoryLine("Happiness", "Kebahagiaan"), happinessIcon);
        StoryResult(492, game.resources.Social, StoryLine("Community", "Sosial"), socialIcon);
    }

    void StoryHeading(string caption, string title)
    {
        Box(sheet, "Gold marker", 72, 72, 35, 5, StoryGold);
        StoryText(sheet, caption, 126, 55, 554, 38, 22, StoryGold, true);
        StoryText(sheet, title, 70, 103, 626, 78, 52, Cream, true);
    }

    void StoryRow(float x, float y, string name, object value)
    {
        StoryText(sheet, name, x, y, 365, 46, 23, StoryMist);
        var result = StoryText(sheet, value.ToString(), x + 368, y, 179, 46, 24, Cream, true);
        result.alignment = TextAlignmentOptions.MidlineRight;
        Box(sheet, "Rule", x, y + 48, 548, 2, new Color32(36, 52, 72, 255));
    }

    void StoryResult(float x, int value, string caption, Sprite icon = null)
    {
        float offset = icon == null ? 0 : 48;
        if (icon != null) ImageArt(sheet, caption, icon, x, 495, 36, 40);
        StoryText(sheet, value.ToString(), x + offset, 480, 182 - offset, 66, 42, Cream, true);
        StoryText(sheet, caption, x, 548, 206, 44, 22, StoryMist);
    }

    TMP_Text StoryText(Transform parent, string text, float x, float y, float width, float height, int size,
        Color color, bool bold = false)
    {
        TMP_Text label = Label(parent, text, x, y, width, height, size, color, bold ? FontStyle.Bold : FontStyle.Normal);
        label.characterSpacing = 0;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.enableAutoSizing = true;
        label.fontSizeMin = 19;
        label.fontSizeMax = size;
        return label;
    }

    Button StoryButton(string text, float x, float y, float width, UnityEngine.Events.UnityAction callback, bool primary = false)
    {
        Button action = Action(sheet, text, x, y, width, primary ? 72 : 64,
            primary ? Blue : new Color32(31, 52, 79, 255), callback);
        TMP_Text label = action.GetComponentInChildren<TMP_Text>(true);
        if (primary) FocusFirst(action);
        if (label == null) return action;
        label.characterSpacing = 0;
        label.fontSize = primary ? 26 : 22;
        label.enableAutoSizing = true;
        label.fontSizeMin = 19;
        label.fontSizeMax = primary ? 26 : 22;
        return action;
    }

    // Both splash paintings are square with different amounts of transparent padding.
    // Place the visible bust on the dialogue edge without modifying the source sprite.
    Image StoryPortrait(bool nami, float center, float baseline)
    {
        string who = nami ? "Nami" : "Boss";
        Sprite art = StoryArt(who);
        bool splash = art != null;
        if (!splash) art = nami ? NamiWorld.namiPortrait : NamiWorld.bossPortrait;
        if (art == null) return null;

        float aspect = art.rect.width / Mathf.Max(1, art.rect.height);
        Rect crop = new Rect(0, 0, 1, 1);
        if (splash && Mathf.Abs(aspect - 1f) < .02f)
            crop = nami ? new Rect(441f / 1050, 217f / 1050, 252f / 1050, 427f / 1050)
                        : new Rect(203f / 700, 238f / 700, 301f / 700, 329f / 700);
        float height = (nami ? 416 : 382) / crop.height;
        float width = aspect * height;
        float left = center - width * crop.center.x;
        float top = baseline - height * crop.yMax;
        var portrait = Box(sheet, who, left, top, width, height, Color.white);
        var image = portrait.GetComponent<Image>();
        image.sprite = art;
        image.raycastTarget = false;
        if (isActiveAndEnabled) StartCoroutine(StoryEnter(portrait, nami ? -22 : 22));
        return image;
    }

    IEnumerator StoryEnter(RectTransform actor, float distance)
    {
        Vector2 destination = actor.anchoredPosition;
        for (float time = 0; actor != null && time < .25f; time += Time.unscaledDeltaTime)
        {
            float offset = Mathf.SmoothStep(distance, 0, time / .25f);
            actor.anchoredPosition = destination + new Vector2(offset, 0);
            yield return null;
        }
        if (actor != null) actor.anchoredPosition = destination;
    }

    // Keep the waterline in view at either aspect ratio. The ripple/dust frames use
    // the same coordinates as the river texture, so they share the exact crop.
    void StoryRiver(float x, float y, float width, float height)
    {
        Sprite art = CurrentRiverSnapshot();
        if (art == null) art = riverSnapshot != null ? riverSnapshot : officePreview;
        if (art == null) return;
        RectTransform window = Box(sheet, "Veridian", x, y, width, height, StoryNight);
        window.gameObject.AddComponent<RectMask2D>();
        float aspect = art.rect.width / Mathf.Max(1, art.rect.height);
        float w = Mathf.Max(width, height * aspect), h = w / aspect;
        float left = (width - w) / 2;
        float top = Mathf.Clamp(height * .5f - h * .465f, height - h, 0f);
        ImageArt(window, "Riverbank", art, left, top, w, h);
        if (art == officePreview || NamiArt.Frames == null) return;
        Sprite[] fx = art == riverSnapshot ? NamiArt.Frames.riverShimmer : NamiArt.Frames.riverDust;
        if (fx == null || fx.Length == 0) return;
        var layer = Box(window, "River motion", left, top, w, h, Color.white);
        var image = layer.GetComponent<Image>();
        image.raycastTarget = false;
        var animator = layer.gameObject.AddComponent<SpriteAnimator>();
        animator.unscaledTime = true;
        animator.Play(fx, 5, true);
        if (image.sprite == null) image.enabled = false;
    }
}
