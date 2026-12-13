using System.Collections.Generic;
using UnityEngine;

/// <summary>How the player rewrote a customer's request before sending it to a machine.</summary>
public enum PromptStyle { Vague, Rambling, Clear }

public struct PromptVariant
{
    public PromptStyle style;
    public string text;
    public int words;
    public int EstimatedTokens => Mathf.CeilToInt(words * 1.35f);
}

/// <summary>
/// The educational core: the same request can be sent as a vague, a rambling or a clear prompt.
///  - Clear (goal + context + format, no filler): +25 quality, no extra water. Lets the light SPRING
///    model handle everyday requests.
///  - Rambling (filler, repeated asks): +5 quality but +6 water for the extra tokens.
///  - Vague (missing goal/context/format): -30 quality. The result usually misses and must be redone,
///    spending the water again.
/// Complex requests still need TIDAL, but only a clear (or very long) prompt gets it there.
/// </summary>
public static class PromptCraft
{
    public const int ClearBonus = 25, RamblingBonus = 5, VaguePenalty = -30, RamblingExtraWater = 6;
    public const int EverydayQuality = 60, ComplexQuality = 100;
    public const int MaxAttempts = 2;

    public static int QualityModifier(PromptStyle style) =>
        style == PromptStyle.Clear ? ClearBonus : style == PromptStyle.Rambling ? RamblingBonus : VaguePenalty;

    public static int ExtraWater(PromptStyle style) => style == PromptStyle.Rambling ? RamblingExtraWater : 0;

    public static bool IsComplex(PromptData prompt) => prompt != null && !prompt.isJunkPrompt && prompt.requiredQuality > 65;

    public static int RequiredQuality(PromptData prompt)
    {
        if (prompt == null) return EverydayQuality;
        if (prompt.isJunkPrompt) return 0;
        return IsComplex(prompt) ? ComplexQuality : EverydayQuality;
    }

    /// <summary>Water the smartest approach would spend (decline junk, SPRING for everyday, TIDAL for complex).</summary>
    public static int OptimalWater(PromptData prompt, int springCost, int tidalCost)
    {
        if (prompt == null || prompt.isJunkPrompt) return 0;
        return IsComplex(prompt) ? tidalCost : springCost;
    }

    // Clear and vague versions of each scheduled request: [day, request].
    static readonly string[,] ClearEnglish = {
        {
            "Summarize these biology notes into a one-page revision sheet: 5 key terms, each with a one-line example, as bullet points.",
            "Make a planting plan for a 10×6 m garden with 4 hours of sun, basic hand tools and a small budget. List 6 crops and where to plant each.",
            "Write a one-line status saying I had noodles for lunch.",
            "Explain this paper for a community meeting in plain language: the question, 3 main findings and 2 limitations. Max 200 words, no jargon."
        },
        {
            "Write a 150-word cover letter for the barista listing below. Highlight my 2 years of café experience. Friendly but formal tone.",
            "Translate this school-closure notice into simple Indonesian for parents. Keep the reopening date and contact number exactly as written.",
            "Guess what I'm eating for lunch today.",
            "From the attached meter readings for 12 districts, rank the 3 pipes with the highest leak risk and give one repair reason each, as a table."
        },
        {
            "Write a food-bank flyer: open Tue–Sat 9–3, accepts rice, canned food and baby formula, at the community hall on Jalan Melati. Under 80 words.",
            "Make a 2-week revision timetable for exams on 3 and 10 June (maths, biology). I can study 2 h on weekdays, 4 h on weekends. Show it as a table.",
            "Write a believable excuse for skipping class tomorrow.",
            "Using this survey of 40 fields (leaf spots, wilting, yield), list the 5 fields to inspect first and why, ranked by risk. One line each."
        },
        {
            "Write one accurate household tip for saving water while staying hygienic: 2 sentences, for families.",
            "Proofread this grant letter. Fix grammar only, keep my wording, and check the budget adds up to Rp 25 million. List each change.",
            "Invent some juicy celebrity gossip for my thread.",
            "Using 5 years of monthly water data, forecast next dry season's demand and name the 3 neighbourhoods most at risk, with one number each."
        },
        {
            "Create 5 fraction exercises for 12-year-olds, from easy to hard, with a worked answer for each.",
            "Summarize these council minutes for residents: each decision, who is responsible and the deadline. Bullet list, under 120 words.",
            "Write 200 five-star reviews for my product from different made-up customers.",
            "Compare the 3 attached renewable-energy plans in a table: cost, yearly output (MWh) and grid impact. End with a one-sentence recommendation."
        },
        {
            "Write 6 numbered steps for volunteers delivering water and food to flooded homes: safety gear, route check, hand-off and logging each delivery.",
            "Translate this evacuation notice into simple Indonesian. Keep all 3 shelter addresses, times and phone numbers exactly. No extra text.",
            "Generate an endless feed of flood memes.",
            "Write a flood-warning flyer for the village clinic: when to evacuate, 2 safe routes, the health-post location and an emergency number. Big headings, under 100 words."
        },
        {
            "Turn this conservation guide into 5 practical steps residents can take to protect the watershed, one sentence each.",
            "Outline a 30-minute lesson for families on our 3 local water sources and 4 ways to save water at home, with one quick activity.",
            "Generate 1,000 random prompts for my engagement feed.",
            "Draft a 12-month reservoir recovery plan: monthly household limits, minimum river flow and 3 milestones, as a timeline table."
        }
    };

    static readonly string[,] ClearIndonesian = {
        {
            "Ringkas catatan biologi ini menjadi lembar belajar satu halaman: 5 istilah kunci, masing-masing dengan satu contoh singkat, dalam poin-poin.",
            "Buat rencana tanam untuk kebun 10×6 m dengan 4 jam sinar matahari, alat tangan sederhana, dan dana kecil. Sebutkan 6 tanaman dan letak masing-masing.",
            "Tulis status satu kalimat bahwa aku makan mi siang ini.",
            "Jelaskan makalah ini untuk rapat warga dengan bahasa sederhana: pertanyaan penelitian, 3 temuan utama, dan 2 keterbatasan. Maksimal 200 kata, tanpa istilah teknis."
        },
        {
            "Tulis surat lamaran 150 kata untuk lowongan barista di bawah. Tonjolkan pengalamanku 2 tahun di kafe. Nada ramah tetapi formal.",
            "Terjemahkan pengumuman penutupan sekolah ini ke bahasa Inggris sederhana untuk orang tua. Pertahankan tanggal masuk kembali dan nomor kontak persis seperti aslinya.",
            "Tebak aku makan apa siang ini.",
            "Dari data meteran 12 wilayah terlampir, urutkan 3 pipa dengan risiko bocor tertinggi dan beri satu alasan perbaikan untuk masing-masing, dalam tabel."
        },
        {
            "Buat selebaran bank makanan: buka Selasa–Sabtu 09.00–15.00, menerima beras, makanan kaleng, dan susu bayi, di balai warga Jalan Melati. Maksimal 80 kata.",
            "Buat jadwal belajar 2 minggu untuk ujian tanggal 3 dan 10 Juni (matematika, biologi). Aku bisa belajar 2 jam di hari kerja, 4 jam di akhir pekan. Tampilkan dalam tabel.",
            "Tulis alasan yang masuk akal untuk bolos kelas besok.",
            "Dari survei 40 lahan ini (bercak daun, layu, hasil panen), sebutkan 5 lahan yang perlu diperiksa lebih dulu beserta alasannya, urut dari risiko tertinggi. Satu baris per lahan."
        },
        {
            "Tulis satu kiat rumah tangga yang akurat untuk menghemat air tanpa mengurangi kebersihan: 2 kalimat, untuk keluarga.",
            "Periksa surat hibah ini. Perbaiki tata bahasa saja, pertahankan kata-kataku, dan pastikan anggarannya berjumlah Rp25 juta. Sebutkan setiap perubahan.",
            "Karang gosip selebritas yang seru untuk utasku.",
            "Dengan data air bulanan 5 tahun, prediksi kebutuhan pada musim kering berikutnya dan sebutkan 3 lingkungan paling berisiko, masing-masing dengan satu angka."
        },
        {
            "Buat 5 soal pecahan untuk anak 12 tahun, dari mudah ke sulit, dengan pembahasan untuk setiap soal.",
            "Ringkas notulen rapat dewan ini untuk warga: setiap keputusan, penanggung jawab, dan tenggatnya. Daftar poin, maksimal 120 kata.",
            "Tulis 200 ulasan bintang lima untuk produkku dari pelanggan karangan yang berbeda-beda.",
            "Bandingkan 3 rencana energi terbarukan terlampir dalam tabel: biaya, keluaran tahunan (MWh), dan dampak pada jaringan. Akhiri dengan satu kalimat rekomendasi."
        },
        {
            "Tulis 6 langkah bernomor untuk relawan yang mengantar air dan makanan ke rumah terdampak banjir: alat keselamatan, cek rute, serah terima, dan pencatatan setiap pengiriman.",
            "Terjemahkan pengumuman evakuasi ini ke bahasa Inggris sederhana. Pertahankan ketiga alamat penampungan, jam, dan nomor telepon persis. Tanpa teks tambahan.",
            "Buat linimasa meme banjir tanpa akhir.",
            "Tulis selebaran peringatan banjir untuk klinik desa: kapan harus mengungsi, 2 rute aman, lokasi pos kesehatan, dan nomor darurat. Judul besar, maksimal 100 kata."
        },
        {
            "Ubah panduan konservasi ini menjadi 5 langkah praktis yang bisa dilakukan warga untuk melindungi daerah aliran sungai, satu kalimat per langkah.",
            "Buat kerangka pelajaran 30 menit untuk keluarga tentang 3 sumber air setempat dan 4 cara menghemat air di rumah, dengan satu aktivitas singkat.",
            "Buat 1.000 prompt acak untuk linimasa interaksiku.",
            "Susun rencana pemulihan waduk 12 bulan: batas pemakaian rumah tangga per bulan, aliran sungai minimum, dan 3 tonggak capaian, sebagai tabel linimasa."
        }
    };

    static readonly string[,] VagueEnglish = {
        { "notes summary pls", "garden ideas?", "status about lunch", "explain the paper" },
        { "write me a job letter", "translate this", "lunch?", "fix our water network" },
        { "make a flyer", "study plan", "excuse pls", "what's wrong with the crops" },
        { "water tip", "check my letter", "gossip", "predict the water stuff" },
        { "math questions", "meeting summary", "reviews", "which energy is best" },
        { "volunteer instructions", "translate the notice", "memes", "flood flyer" },
        { "summarize the guide", "water lesson", "more prompts", "save the reservoir" }
    };

    static readonly string[,] VagueIndonesian = {
        { "ringkasin catatan dong", "ide kebun?", "status makan siang", "jelasin makalahnya" },
        { "buatin surat lamaran", "terjemahin ini", "makan siang?", "benerin jaringan air kami" },
        { "bikin selebaran", "jadwal belajar", "alasan bolos dong", "tanamannya kenapa" },
        { "tips air", "cek suratku", "gosip", "prediksi soal air" },
        { "soal matematika", "ringkasan rapat", "ulasan", "energi mana yang terbaik" },
        { "instruksi relawan", "terjemahin pengumumannya", "meme", "selebaran banjir" },
        { "ringkas panduannya", "pelajaran air", "prompt lagi", "selamatkan waduk" }
    };

    static readonly string[] OpenersEnglish = {
        "Hi!! Hope you're having an amazing day. So, um, sorry if this is a lot, but",
        "Hello AI, quick question but first a long story: my friend says you're great, so basically",
        "OK so I don't really know how to explain this, and I'll probably repeat myself, but",
    };
    static readonly string[] TailsEnglish = {
        "Also add some jokes and a poem, and repeat the important parts a few times just in case. Thanks so so much!!!",
        "Make it really, really detailed but also short, with lots of extra background, fun facts and emojis. Thank you thank you!",
        "And can you also explain how you work and give me three more versions? No rush! Thanks a million!!",
    };
    static readonly string[] OpenersIndonesian = {
        "Halo!! Semoga harimu menyenangkan. Jadi, emm, maaf kalau panjang, tapi",
        "Halo AI, mau tanya tapi cerita dulu ya: kata temanku kamu hebat banget, jadi intinya",
        "Oke jadi aku agak bingung jelasinnya dan mungkin bakal mengulang-ulang, tapi",
    };
    static readonly string[] TailsIndonesian = {
        "Oh iya, tambahin lelucon dan puisi juga, terus ulangi bagian pentingnya beberapa kali biar aman. Makasih banyak banget!!!",
        "Bikin yang detail banget tapi juga singkat, kasih banyak latar belakang, fakta seru, dan emoji. Makasih makasih!",
        "Terus bisa sekalian jelasin cara kerjamu dan kasih tiga versi lain? Santai aja! Makasih sejuta kali!!",
    };

    public static bool TryGetIndex(PromptData prompt, out int day, out int request)
    {
        day = request = 0;
        if (prompt == null || string.IsNullOrEmpty(prompt.promptId) || prompt.promptId[0] != 'D') return false;
        int separator = prompt.promptId.IndexOf('P');
        if (separator < 2 || !int.TryParse(prompt.promptId.Substring(1, separator - 1), out int dayNumber) ||
            !int.TryParse(prompt.promptId.Substring(separator + 1), out int requestNumber)) return false;
        day = dayNumber - 1;
        request = requestNumber - 1;
        return day >= 0 && day < ClearEnglish.GetLength(0) && request >= 0 && request < ClearEnglish.GetLength(1);
    }

    public static string ClearText(PromptData prompt, bool indonesian)
    {
        if (TryGetIndex(prompt, out int day, out int request))
            return indonesian ? ClearIndonesian[day, request] : ClearEnglish[day, request];
        return NamiCampaign.LocalizedPromptDescription(prompt, indonesian);
    }

    public static string VagueText(PromptData prompt, bool indonesian)
    {
        if (TryGetIndex(prompt, out int day, out int request))
            return indonesian ? VagueIndonesian[day, request] : VagueEnglish[day, request];
        string title = NamiCampaign.LocalizedPromptTitle(prompt, indonesian);
        return string.IsNullOrEmpty(title) ? "help" : title.ToLowerInvariant();
    }

    public static string RamblingText(PromptData prompt, bool indonesian)
    {
        int seed = Seed(prompt);
        string[] openers = indonesian ? OpenersIndonesian : OpenersEnglish;
        string[] tails = indonesian ? TailsIndonesian : TailsEnglish;
        string clear = ClearText(prompt, indonesian);
        if (!string.IsNullOrEmpty(clear) && char.IsUpper(clear[0]) && !(clear.Length > 1 && char.IsDigit(clear[1])))
            clear = char.ToLowerInvariant(clear[0]) + clear.Substring(1);
        return openers[seed % openers.Length] + " " + clear + " " + tails[(seed / 3) % tails.Length];
    }

    static int Seed(PromptData prompt)
    {
        if (TryGetIndex(prompt, out int day, out int request)) return day * 4 + request;
        return prompt != null && prompt.title != null ? Mathf.Abs(prompt.title.GetHashCode()) : 0;
    }

    /// <summary>Three prompt drafts in a stable, per-request shuffled order (so the clear one is not always in the same slot).</summary>
    public static PromptVariant[] Variants(PromptData prompt, bool indonesian)
    {
        var list = new List<PromptVariant>
        {
            Make(PromptStyle.Vague, VagueText(prompt, indonesian)),
            Make(PromptStyle.Rambling, RamblingText(prompt, indonesian)),
            Make(PromptStyle.Clear, ClearText(prompt, indonesian))
        };
        int seed = Seed(prompt);
        int[][] orders = { new[] { 2, 0, 1 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 0, 1, 2 }, new[] { 2, 1, 0 }, new[] { 1, 2, 0 } };
        int[] order = orders[seed % orders.Length];
        return new[] { list[order[0]], list[order[1]], list[order[2]] };
    }

    static PromptVariant Make(PromptStyle style, string text)
    {
        int words = string.IsNullOrEmpty(text) ? 0 : text.Split(new[] { ' ', '\n' }, System.StringSplitOptions.RemoveEmptyEntries).Length;
        return new PromptVariant { style = style, text = text, words = words };
    }

    public static string StyleName(PromptStyle style, bool indonesian)
    {
        switch (style)
        {
            case PromptStyle.Clear: return indonesian ? "Jelas" : "Clear";
            case PromptStyle.Rambling: return indonesian ? "Bertele-tele" : "Rambling";
            default: return indonesian ? "Samar" : "Vague";
        }
    }

    /// <summary>One-line explanation shown after a delivery, decline or retry.</summary>
    public static string Lesson(PromptData prompt, PromptStyle style, MachineType machine, bool satisfied,
        int waterSpent, int springCost, int tidalCost, bool indonesian, bool finalAttempt)
    {
        if (prompt != null && prompt.isJunkPrompt)
            return indonesian
                ? "Permintaan ini tidak butuh AI. Menolaknya akan menghemat " + waterSpent + " air."
                : "This request didn't need AI at all. Declining it would have saved " + waterSpent + " water.";
        bool complex = IsComplex(prompt);
        if (!satisfied)
        {
            if (style == PromptStyle.Vague)
                return finalAttempt
                    ? (indonesian ? "Prompt samar lagi. AI harus menebak dua kali, dan pelanggan menyerah."
                        : "Vague again. The AI had to guess twice and the customer gave up.")
                    : (indonesian ? "Terlalu samar: AI harus menebak. Tambahkan tujuan, konteks, dan format, lalu coba lagi. Mengulang juga memakai air."
                        : "Too vague: the AI had to guess. Add the goal, context and format, then try again. Redos cost water too.");
            if (complex && machine == MachineType.Spring)
                return indonesian
                    ? "Tugas rumit ini butuh model yang lebih kuat. Gunakan TIDAL dengan prompt yang jelas."
                    : "This complex task needs the stronger model. Use TIDAL with a clear prompt.";
            return indonesian
                ? "Kata-kata tambahan mengaburkan permintaan. Prompt yang fokus bekerja lebih baik."
                : "The filler drowned out the request. A focused prompt works better.";
        }
        int optimal = OptimalWater(prompt, springCost, tidalCost);
        int wasted = Mathf.Max(0, waterSpent - optimal);
        if (style == PromptStyle.Rambling)
            return indonesian
                ? "Berhasil, tapi basa-basi menambah token: +" + wasted + " air terbuang. Hapus kata pengisi."
                : "It worked, but the filler added tokens: +" + wasted + " water wasted. Cut the chit-chat.";
        if (style == PromptStyle.Vague)
            return indonesian
                ? "TIDAL memaksakan prompt samar dengan " + waterSpent + " air. Prompt jelas di SPRING cukup " + springCost + "."
                : "TIDAL brute-forced a vague prompt for " + waterSpent + " water. A clear prompt on SPRING needs only " + springCost + ".";
        if (!complex && machine == MachineType.Tidal)
            return indonesian
                ? "Berlebihan: prompt jelas ini cukup dengan SPRING. TIDAL memakai " + wasted + " air lebih banyak."
                : "Overkill: SPRING could handle this clear prompt. TIDAL used " + wasted + " more water.";
        if (complex)
            return indonesian
                ? "Pilihan tepat: tugas rumit + prompt jelas + TIDAL. Tidak ada air terbuang."
                : "Right call: complex task + clear prompt + TIDAL. No water wasted.";
        return indonesian
            ? "Prompt jelas (tujuan, konteks, format) membuat SPRING cukup: hanya " + waterSpent + " air."
            : "Clear prompt (goal, context, format) let SPRING handle it with just " + waterSpent + " water.";
    }

    public static string DeclineLesson(PromptData prompt, bool indonesian)
    {
        if (prompt != null && prompt.isJunkPrompt)
            return indonesian
                ? "Keputusan bagus: tidak semua hal butuh AI. Air tetap aman untuk sungai."
                : "Good call: not everything needs AI. That water stays in the river.";
        return indonesian
            ? "Permintaan ini berguna. Prompt yang jelas di SPRING hanya butuh sedikit air."
            : "That request was useful. A clear prompt on SPRING would have needed very little water.";
    }

    public static readonly string[] TipsEnglish = {
        "Say what you want, who it's for and the format (list, table, word limit).",
        "Cut greetings and filler: every extra word is extra tokens, and tokens cost water.",
        "A clear prompt on a small model often beats a vague prompt on a big one.",
        "Give the facts the AI can't guess: dates, numbers, names, constraints.",
        "Ask once, clearly. Every redo runs the servers again.",
        "Before you prompt, ask: does this need AI at all?",
        "Big models are for complex analysis, not for five-word messages."
    };

    public static readonly string[] TipsIndonesian = {
        "Sebutkan apa yang kamu mau, untuk siapa, dan formatnya (daftar, tabel, batas kata).",
        "Hapus salam dan basa-basi: setiap kata tambahan adalah token, dan token memakai air.",
        "Prompt jelas di model kecil sering lebih baik daripada prompt samar di model besar.",
        "Berikan fakta yang tidak bisa ditebak AI: tanggal, angka, nama, batasan.",
        "Minta sekali dengan jelas. Setiap pengulangan menyalakan server lagi.",
        "Sebelum menulis prompt, tanyakan: apakah ini benar-benar butuh AI?",
        "Model besar untuk analisis rumit, bukan untuk pesan lima kata."
    };

    public static string TipForDay(int day, bool indonesian)
    {
        string[] tips = indonesian ? TipsIndonesian : TipsEnglish;
        return tips[Mathf.Clamp(day - 1, 0, tips.Length - 1)];
    }
}
