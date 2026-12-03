using UnityEngine;

/// <summary>Playable default campaign. Balance and text are editable independently of presentation.</summary>
public static class NamiCampaign
{
    public static readonly string[] Headlines = {
        "Every answer has a cost.", "Small choices, shared water.", "Useful work comes first.",
        "The city is getting thirsty.", "Efficiency is a responsibility.", "One reservoir. Many people.",
        "What future will you leave behind?"
    };
    public static readonly string[] Briefings = {
        "Welcome, operator. Read each request, choose a machine, then deliver its result. SPRING saves water; TIDAL handles demanding work. Some requests are better declined.",
        "The overnight supply restores 28 water. Keep an eye on quality: a fast answer is only helpful if it meets the customer's needs.",
        "Today brings community projects and everyday distractions. Consider who benefits before spending the city's water.",
        "Demand is rising. Each machine spends water immediately, and an impatient customer can leave before you deliver.",
        "Match the machine to the task. Save TIDAL for difficult requests and use SPRING when a simpler answer will do.",
        "Your final shifts are approaching. Water, happiness and social benefit all count toward the future you create.",
        "One last shift. Protect the reservoir, help people and decide which requests deserve your limited resources."
    };

    public static void Configure(DayManager days)
    {
        days.maxDays = 7;
        days.schedules = new DaySchedule[7];
        string[,] jobs = {
            { "Summarize class notes", "Plan a community garden", "Generate 500 cat captions", "Explain a research paper" },
            { "Write a job application", "Translate a school notice", "Rank my selfies again", "Optimize a water network" },
            { "Draft a food bank flyer", "Make a revision timetable", "Write a thousand empty slogans", "Analyze crop disease data" },
            { "Explain a water-saving tip", "Proofread a grant letter", "Generate endless celebrity gossip", "Model the city's water use" },
            { "Prepare a tutoring exercise", "Summarize a council meeting", "Invent 200 fake product reviews", "Compare renewable energy plans" },
            { "Write volunteer instructions", "Translate an evacuation notice", "Create an infinite meme feed", "Analyze a flood response plan" },
            { "Summarize a conservation guide", "Prepare a community lesson", "Generate 1000 pointless prompts", "Design a reservoir recovery plan" }
        };
        string[] names = { "Maya", "Raka", "Ari", "Dewi" };
        for (int d = 0; d < 7; d++)
        {
            var schedule = new DaySchedule { dayNumber = d + 1, waterChange = d == 0 ? 0 : 28,
                patienceMultiplier = 1f - d * .035f, prompts = new PromptData[4] };
            for (int p = 0; p < 4; p++)
            {
                bool junk = p == 2;
                bool demanding = p == 3;
                var prompt = ScriptableObject.CreateInstance<PromptData>();
                prompt.name = "Day" + (d + 1) + "_Request" + (p + 1);
                prompt.promptId = "D" + (d + 1) + "P" + (p + 1);
                prompt.title = jobs[d, p];
                prompt.customerName = names[(d + p) % names.Length];
                prompt.isJunkPrompt = junk;
                prompt.requiredQuality = demanding ? 90 : junk ? 20 : 60;
                prompt.patienceSeconds = demanding ? 85f : 70f;
                prompt.description = junk
                    ? "This request consumes water without helping the community. Is it worth processing?"
                    : demanding ? "A complex project with real community impact. This customer needs a precise, high-quality result."
                    : "A practical everyday task. A clear, simple answer will meet this customer's needs.";
                prompt.successHappiness = junk ? 1 : 5;
                prompt.successSocial = junk ? -7 : demanding ? 6 : 3;
                prompt.failureHappiness = -10;
                prompt.failureSocial = -4;
                prompt.rejectHappiness = junk ? 0 : -5;
                prompt.rejectSocial = junk ? 4 : -2;
                prompt.timeoutHappiness = -8;
                prompt.timeoutSocial = -3;
                schedule.prompts[p] = prompt;
            }
            days.schedules[d] = schedule;
        }
        days.fallbackPrompts = days.schedules[0].prompts;
    }
}
