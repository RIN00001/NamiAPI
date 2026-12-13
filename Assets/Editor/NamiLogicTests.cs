using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Deterministic editor checks, callable via -executeMethod NamiLogicTests.RunAll.</summary>
public static class NamiLogicTests
{
    private static int checks;

    public static void RunAll()
    {
        checks = 0;
        var testRoot = new GameObject("NAMI logic validation");
        testRoot.SetActive(false);
        DayManager days = null;
        string savePath = Path.GetFullPath("Temp/NamiValidation-save.json");
        try
        {
            var resources = testRoot.AddComponent<ResourceManager>();
            var endings = testRoot.AddComponent<EndingManager>();
            days = testRoot.AddComponent<DayManager>();
            var saves = testRoot.AddComponent<SaveManager>();
            saves.filename = savePath;
            resources.ResetResources();
            Check(resources.Water == 100 && resources.WaterUsedTotal == 0, "Fresh reservoir");
            Check(!resources.TrySpendWater(-1) && !resources.TrySpendWater(101), "Invalid spends rejected");
            Check(resources.Water == 100 && resources.WaterUsedTotal == 0, "Rejected spends are atomic");
            Check(resources.TrySpendWater(14) && resources.Water == 86 && resources.WaterUsedTotal == 14, "Machine water payment");
            resources.ChangeWater(100);
            resources.ChangeHappiness(-1000);
            resources.ChangeSocial(1000);
            Check(resources.Water == 100 && resources.Happiness == 0 && resources.Social == 100, "Resource clamps");
            resources.Restore(new ResourceSnapshot { water = -8, happiness = 110, social = -1, waterUsedTotal = -3 });
            Check(resources.Water == 0 && resources.Happiness == 100 && resources.Social == 0 && resources.WaterUsedTotal == 0,
                "Restore rejects out-of-range resources");

            AssertEnding(resources, endings, 0, 100, 100, 20, 0, EndingType.Drought);
            AssertEnding(resources, endings, 20, 100, 100, 20, 0, EndingType.ThirstyWorld);
            AssertEnding(resources, endings, 60, 20, 100, 20, 0, EndingType.FrustratedUsers);
            AssertEnding(resources, endings, 60, 80, 80, 20, 5, EndingType.BalancedFuture);
            AssertEnding(resources, endings, 60, 80, 20, 0, 20, EndingType.WastedPotential);

            NamiCampaign.Configure(days);
            for (int day = 1; day <= 7; day++)
            {
                Check(NamiCampaign.LocalizedBriefing(day, true) == NamiCampaign.Briefings[day - 1],
                    "Indonesian briefing remains available for day " + day);
                Check(NamiCampaign.LocalizedBriefing(day, false) != NamiCampaign.Briefings[day - 1],
                    "English briefing is localized for day " + day);
                Check(NamiCampaign.DialogueCount(day, true) == NamiCampaign.DialogueCount(day, false),
                    "Both languages have complete dialogue for day " + day);
                for (int line = 0; line < NamiCampaign.DialogueCount(day, true); line++)
                    Check(NamiCampaign.LocalizedDialogue(day, line, true).text !=
                        NamiCampaign.LocalizedDialogue(day, line, false).text,
                        "Dialogue is translated for day " + day + ", line " + line);
            }
            foreach (EndingType ending in Enum.GetValues(typeof(EndingType)))
                Check(endings.GetDescription(ending, false) != endings.GetDescription(ending, true),
                    "Ending narrative is localized: " + ending);
            resources.ResetResources();
            int completed = 0, rejected = 0;
            for (int day = 1; day <= 7; day++)
            {
                days.SetDay(day);
                days.ApplyDayStart(resources);
                var prompts = days.PromptsForCurrentDay();
                Check(prompts.Length == 4, "Four scheduled requests on day " + day);
                if (day == 1)
                {
                    Check(NamiCampaign.LocalizedCustomerContext(prompts[0], false) == "Student · biology notes",
                        "Student prompt has a relevant English customer context");
                    Check(NamiCampaign.LocalizedCustomerContext(prompts[0], true) == "Pelajar · catatan biologi",
                        "Student prompt has a localized Indonesian customer context");
                }
                if (day == 6)
                {
                    Check(prompts[3].customerName == "Dewi", "Clinic prompt uses its named customer profile");
                    Check(NamiCampaign.LocalizedCustomerContext(prompts[3], false) == "Nurse at the village clinic",
                        "Clinic prompt has a specific English customer profession");
                    Check(NamiCampaign.LocalizedCustomerContext(prompts[3], true) == "Perawat di klinik desa",
                        "Clinic prompt has a localized customer profession");
                }
                if (day == 5)
                {
                    PromptData fakeReviews = prompts[2];
                    Check(fakeReviews.isJunkPrompt && fakeReviews.SocialChangeForOutcome(true) < 0,
                        "Harmful completed requests reduce social progress");
                    int configuredSocial = fakeReviews.successSocial;
                    fakeReviews.successSocial = 8;
                    Check(fakeReviews.SocialChangeForOutcome(true) == -8,
                        "Harmful prompt data cannot award positive social progress");
                    fakeReviews.successSocial = configuredSocial;
                }
                foreach (var prompt in prompts)
                {
                    Check(prompt != null && prompt.patienceSeconds * days.PatienceMultiplier > 35f,
                        "Reachable customer deadline");
                    if (prompt.isJunkPrompt)
                    {
                        resources.ChangeHappiness(prompt.rejectHappiness);
                        resources.ChangeSocial(prompt.rejectSocial);
                        rejected++;
                    }
                    else
                    {
                        int cost = prompt.requiredQuality > 65 ? 14 : 8;
                        Check(resources.TrySpendWater(cost) && resources.Water > 0, "Selective strategy retains water");
                        resources.ChangeHappiness(prompt.successHappiness);
                        resources.ChangeSocial(prompt.successSocial);
                        completed++;
                    }
                }
            }
            Check(completed == 21 && rejected == 7 && resources.Water == 70, "Seven-day campaign balance");
            CheckPromptCraft(days);
            Check(endings.Evaluate(resources, completed, rejected, 0) == EndingType.BalancedFuture, "Balanced ending attainable");
            Check(!days.MoveToNextDay(), "Day seven is terminal");

            var checkpoint = new SaveManager.SaveData { nextDay = 4, resources = resources.Snapshot(),
                promptsAccepted = completed, promptsCompleted = completed, promptsRejected = rejected };
            Check(saves.TrySave(checkpoint), "Checkpoint writes");
            Check(saves.TryLoad(out var restored) && restored.nextDay == 4 && restored.resources.water == 70,
                "Checkpoint round trip");
            checkpoint.nextDay = 5;
            Check(saves.TrySave(checkpoint) && saves.TryLoad(out restored) && restored.nextDay == 5,
                "Atomic checkpoint replacement");
            checkpoint.nextDay = 8;
            Check(!saves.TrySave(checkpoint), "Invalid checkpoint rejected");
            Check(saves.TryLoad(out restored) && restored.nextDay == 5, "Invalid save preserves previous checkpoint");
            Check(!SaveManager.IsValid(new SaveManager.SaveData { schemaVersion = 9 }), "Unsupported save version rejected");
            Check(!SaveManager.IsValid(new SaveManager.SaveData { promptsCompleted = 2, promptsAccepted = 1 }),
                "Inconsistent save counters rejected");
            Debug.Log("NAMI LOGIC TESTS PASSED: " + checks + " assertions.");
        }
        finally
        {
            if (days != null && days.schedules != null)
                foreach (var schedule in days.schedules)
                    foreach (var prompt in schedule.prompts)
                        if (prompt != null) Object.DestroyImmediate(prompt);
            Object.DestroyImmediate(testRoot);
            if (File.Exists(savePath)) File.Delete(savePath);
            if (File.Exists(savePath + ".tmp")) File.Delete(savePath + ".tmp");
        }
    }

    /// <summary>The prompt-efficiency rules that the whole lesson depends on.</summary>
    private static void CheckPromptCraft(DayManager days)
    {
        const int spring = 65, tidal = 95;
        days.SetDay(1);
        PromptData everyday = days.PromptsForCurrentDay()[0];
        PromptData complex = days.PromptsForCurrentDay()[3];
        PromptData junk = days.PromptsForCurrentDay()[2];
        bool Meets(PromptData prompt, int machine, PromptStyle style) =>
            machine + PromptCraft.QualityModifier(style) >= PromptCraft.RequiredQuality(prompt);
        Check(Meets(everyday, spring, PromptStyle.Clear), "A clear prompt lets SPRING handle an everyday request");
        Check(!Meets(everyday, spring, PromptStyle.Vague), "A vague prompt on SPRING misses an everyday request");
        Check(Meets(everyday, tidal, PromptStyle.Vague), "TIDAL can brute-force a vague everyday prompt (at a water cost)");
        Check(!Meets(complex, spring, PromptStyle.Clear), "Complex requests need TIDAL even with a clear prompt");
        Check(Meets(complex, tidal, PromptStyle.Clear), "Clear prompt on TIDAL meets a complex request");
        Check(!Meets(complex, tidal, PromptStyle.Vague), "A vague prompt fails a complex request even on TIDAL");
        Check(PromptCraft.ExtraWater(PromptStyle.Rambling) > 0 && PromptCraft.ExtraWater(PromptStyle.Clear) == 0,
            "Rambling prompts cost extra water");
        Check(PromptCraft.OptimalWater(junk, 8, 14) == 0, "The best answer to a junk request is no water at all");
        for (int day = 1; day <= 7; day++)
        {
            days.SetDay(day);
            foreach (PromptData prompt in days.PromptsForCurrentDay())
            {
                foreach (bool indonesian in new[] { false, true })
                {
                    PromptVariant[] variants = PromptCraft.Variants(prompt, indonesian);
                    Check(variants.Length == 3, "Three prompt drafts for " + prompt.promptId);
                    int clear = -1, vague = -1, rambling = -1;
                    for (int i = 0; i < 3; i++)
                    {
                        Check(!string.IsNullOrEmpty(variants[i].text), "Prompt draft has text: " + prompt.promptId);
                        if (variants[i].style == PromptStyle.Clear) clear = i;
                        if (variants[i].style == PromptStyle.Vague) vague = i;
                        if (variants[i].style == PromptStyle.Rambling) rambling = i;
                    }
                    Check(clear >= 0 && vague >= 0 && rambling >= 0, "Each style appears once: " + prompt.promptId);
                    Check(variants[vague].words < variants[clear].words && variants[clear].words < variants[rambling].words,
                        "Vague < clear < rambling in length: " + prompt.promptId + (indonesian ? " (ID)" : ""));
                }
            }
        }
    }

    private static void AssertEnding(ResourceManager resources, EndingManager endings, int water, int happiness,
        int social, int completed, int rejected, EndingType expected)
    {
        resources.Restore(new ResourceSnapshot { water = water, happiness = happiness, social = social });
        Check(endings.Evaluate(resources, completed, rejected, 0) == expected, "Ending priority: " + expected);
    }

    private static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException("NAMI validation failed: " + label);
        checks++;
    }
}
