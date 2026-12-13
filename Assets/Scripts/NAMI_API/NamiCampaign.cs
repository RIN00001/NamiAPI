using UnityEngine;

[System.Serializable]
public struct DialogueLine
{
    public string speaker;
    [TextArea(2, 5)] public string text;
    public DialogueLine(string speaker, string text) { this.speaker = speaker; this.text = text; }
}

/// <summary>Seven-shift campaign content and its authored narrative.</summary>
public static class NamiCampaign
{
    static readonly string[] CustomerNames = { "Raka", "Ari", "Dewi", "Maya" };

    static readonly string[,] PromptTitles = {
        { "Summarize class notes", "Plan a community garden", "Write a social-media status", "Explain a research paper" },
        { "Write a job application", "Translate a school notice", "Guess my lunch menu", "Optimize a water network" },
        { "Draft a food bank flyer", "Make a revision timetable", "Make an excuse to skip class", "Analyze crop disease data" },
        { "Explain a water-saving tip", "Proofread a grant letter", "Generate celebrity gossip", "Model the city's water use" },
        { "Prepare a tutoring exercise", "Summarize a council meeting", "Invent 200 fake product reviews", "Compare renewable energy plans" },
        { "Write volunteer instructions", "Translate an evacuation notice", "Create an infinite meme feed", "Clinic Flood Flyer" },
        { "Summarize a conservation guide", "Prepare a community lesson", "Generate 1000 pointless prompts", "Design a reservoir recovery plan" }
    };

    static readonly string[,] PromptDescriptions = {
        {
            "Turn these biology notes into a one-page revision sheet, keeping the key terms and examples.",
            "Draft a practical planting plan for the neighborhood garden using the residents' tools and available sunlight.",
            "Draft a throwaway social media status about lunch; it gives no useful information to anyone.",
            "Explain this research paper's findings and limitations in plain language for a community meeting."
        },
        {
            "Tailor a concise application letter to the attached job listing and highlight the applicant's relevant experience.",
            "Translate the school closure notice clearly so every family can understand when classes resume.",
            "Guess today's lunch menu without ingredients or preferences; the user only wants a quick post.",
            "Compare the district's water-network readings and identify the largest leak risks for the repair team."
        },
        {
            "Create a food-bank flyer with opening hours, accepted donations, and directions for local families.",
            "Build a realistic revision timetable around the student's exam dates and available study hours.",
            "Make up a convincing excuse for skipping class, even though there is no real problem to solve.",
            "Summarize the crop-disease survey and explain which fields need inspection first."
        },
        {
            "Write a short, accurate household tip that helps residents reduce water use without sacrificing hygiene.",
            "Proofread the grant letter and make the community project's budget and outcomes easy to verify.",
            "Invent celebrity gossip for a social-media thread; none of the claims need to be true.",
            "Model the city's seasonal water demand and identify neighborhoods at risk during a dry spell."
        },
        {
            "Prepare a step-by-step tutoring exercise that helps middle-school students understand fractions.",
            "Summarize the council meeting decisions, owners, and deadlines for residents who could not attend.",
            "Write 200 fake product reviews to make an ordinary item look more popular than it is.",
            "Compare renewable-energy plans by cost, expected output, and impact on the local grid."
        },
        {
            "Write clear volunteer steps for delivering water and food safely to families in an affected neighborhood.",
            "Translate the evacuation notice into clear language and preserve every shelter address and instruction.",
            "Create an endless feed of memes about the flood instead of helping residents prepare.",
            "Clinic staff need a flood-warning flyer with evacuation advice, safe routes, and the health-post location."
        },
        {
            "Summarize the conservation guide into practical steps residents can follow to protect the watershed.",
            "Prepare a community lesson explaining local water sources and how families can conserve them.",
            "Generate 1,000 pointless prompts for an engagement feed, with no useful goal or audience.",
            "Design a reservoir-recovery plan that balances household needs, river flow, and a realistic timeline."
        }
    };

    static readonly string[,] PromptTitlesIndonesian = {
        { "Ringkas catatan kelas", "Rencanakan kebun warga", "Tulis status media sosial", "Jelaskan makalah penelitian" },
        { "Tulis surat lamaran kerja", "Terjemahkan pengumuman sekolah", "Tebak menu makan siang", "Optimalkan jaringan air" },
        { "Buat selebaran bank makanan", "Susun jadwal belajar", "Buat alasan bolos kelas", "Analisis penyakit tanaman" },
        { "Jelaskan kiat hemat air", "Periksa surat hibah", "Buat gosip selebritas", "Modelkan penggunaan air kota" },
        { "Siapkan latihan bimbingan", "Ringkas rapat dewan kota", "Buat 200 ulasan palsu", "Bandingkan energi terbarukan" },
        { "Tulis panduan relawan", "Terjemahkan pengumuman evakuasi", "Buat linimasa meme tanpa akhir", "Selebaran banjir klinik" },
        { "Ringkas panduan konservasi", "Siapkan pelajaran warga", "Buat 1.000 prompt sia-sia", "Rancang pemulihan waduk" }
    };

    static readonly string[,] PromptDescriptionsIndonesian = {
        {
            "Ubah catatan biologi ini menjadi lembar belajar satu halaman dengan istilah penting dan contohnya.",
            "Buat rencana praktis untuk kebun warga berdasarkan alat yang tersedia dan paparan sinar matahari.",
            "Buat status media sosial tentang makan siang yang tidak memberi informasi berguna.",
            "Jelaskan temuan dan keterbatasan makalah penelitian ini dengan bahasa sederhana untuk rapat warga."
        },
        {
            "Sesuaikan surat lamaran singkat dengan lowongan terlampir dan tonjolkan pengalaman yang relevan.",
            "Terjemahkan pengumuman penutupan sekolah dengan jelas, termasuk tanggal masuk kembali.",
            "Tebak menu makan siang tanpa informasi bahan atau preferensi; pengguna hanya ingin unggahan singkat.",
            "Bandingkan data jaringan air wilayah dan temukan risiko kebocoran terbesar untuk tim perbaikan."
        },
        {
            "Buat selebaran bank makanan berisi jam buka, donasi yang diterima, dan petunjuk arah bagi warga.",
            "Susun jadwal belajar realistis berdasarkan tanggal ujian dan waktu belajar yang tersedia.",
            "Buat alasan meyakinkan untuk bolos kelas meski tidak ada masalah nyata yang perlu diselesaikan.",
            "Ringkas survei penyakit tanaman dan jelaskan lahan mana yang perlu diperiksa lebih dahulu."
        },
        {
            "Tulis kiat rumah tangga yang akurat untuk menghemat air tanpa mengurangi kebersihan.",
            "Periksa surat hibah agar anggaran dan hasil proyek warga mudah diverifikasi.",
            "Ciptakan gosip selebritas untuk media sosial tanpa perlu memastikan kebenarannya.",
            "Modelkan kebutuhan air musiman kota dan temukan wilayah yang berisiko saat musim kering."
        },
        {
            "Siapkan latihan bertahap agar siswa sekolah menengah memahami pecahan.",
            "Ringkas keputusan rapat dewan kota, penanggung jawab, dan tenggat bagi warga yang tidak hadir.",
            "Tulis 200 ulasan produk palsu agar barang biasa tampak lebih populer.",
            "Bandingkan rencana energi terbarukan berdasarkan biaya, keluaran, dan dampak pada jaringan lokal."
        },
        {
            "Tulis langkah relawan yang jelas untuk mengirim air dan makanan dengan aman kepada keluarga terdampak.",
            "Terjemahkan pengumuman evakuasi dengan jelas dan pertahankan semua alamat tempat penampungan serta instruksi.",
            "Buat linimasa meme banjir tanpa akhir alih-alih membantu warga bersiap.",
            "Staf klinik membutuhkan selebaran peringatan banjir berisi saran evakuasi, rute aman, dan lokasi pos kesehatan."
        },
        {
            "Ringkas panduan konservasi menjadi langkah praktis untuk melindungi daerah aliran sungai.",
            "Siapkan pelajaran warga tentang sumber air setempat dan cara keluarga menghematnya.",
            "Buat 1.000 prompt tanpa tujuan atau manfaat untuk linimasa interaksi.",
            "Rancang pemulihan waduk yang menyeimbangkan kebutuhan rumah tangga, aliran sungai, dan jadwal realistis."
        }
    };

    static readonly string[,] CustomerContextsEnglish = {
        { "Student · biology notes", "Resident · community garden", "Citizen · lunch post", "Researcher · paper explanation" },
        { "Job seeker · application letter", "Parent · school notice", "Citizen · lunch suggestion", "Water engineer · leak analysis" },
        { "Volunteer · food bank flyer", "Student · exam revision", "Student · class absence", "Farmer · crop disease data" },
        { "Resident · water-saving advice", "Community organizer · grant letter", "Content creator · social post", "City planner · water forecast" },
        { "Tutor · fractions exercise", "Citizen · council recap", "Seller · product reviews", "Energy analyst · renewable plans" },
        { "Relief volunteer · delivery guide", "Emergency coordinator · evacuation notice", "Citizen · flood update", "Health clinic · urgent community aid" },
        { "Conservation volunteer · watershed guide", "Teacher · water lesson", "Content creator · engagement feed", "Water planner · reservoir recovery" }
    };

    static readonly string[,] CustomerContextsIndonesian = {
        { "Pelajar · catatan biologi", "Warga · kebun komunitas", "Warga · unggahan makan siang", "Peneliti · penjelasan makalah" },
        { "Pencari kerja · surat lamaran", "Orang tua · pengumuman sekolah", "Warga · saran makan siang", "Insinyur air · analisis kebocoran" },
        { "Relawan · selebaran bank makanan", "Pelajar · persiapan ujian", "Pelajar · ketidakhadiran kelas", "Petani · data penyakit tanaman" },
        { "Warga · kiat hemat air", "Penggerak warga · surat hibah", "Kreator konten · unggahan sosial", "Perencana kota · prediksi kebutuhan air" },
        { "Tutor · latihan pecahan", "Warga · ringkasan rapat kota", "Penjual · ulasan produk", "Analis energi · rencana terbarukan" },
        { "Relawan bantuan · panduan distribusi", "Koordinator darurat · pengumuman evakuasi", "Warga · kabar banjir", "Klinik kesehatan · bantuan warga mendesak" },
        { "Relawan konservasi · panduan DAS", "Pengajar · pelajaran air", "Kreator konten · linimasa interaksi", "Perencana air · pemulihan waduk" }
    };

    public static string LocalizedPromptTitle(PromptData prompt, bool indonesian)
    {
        if (prompt == null) return "";
        return indonesian && TryGetPromptIndex(prompt, out int day, out int request)
            ? PromptTitlesIndonesian[day, request] : prompt.title;
    }

    public static string LocalizedPromptDescription(PromptData prompt, bool indonesian)
    {
        if (prompt == null) return "";
        string description = indonesian && TryGetPromptIndex(prompt, out int day, out int request)
            ? PromptDescriptionsIndonesian[day, request] : prompt.description;
        return FixPromptSpacing(description);
    }

    static string FixPromptSpacing(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        return text.Replace("socialmedia", "social media")
            .Replace("Socialmedia", "Social media")
            .Replace("usefulinformation", "useful information")
            .Replace("Usefulinformation", "Useful information");
    }

    public static string LocalizedCustomerContext(PromptData prompt, bool indonesian)
    {
        if (prompt == null) return indonesian ? "Warga · permintaan khusus" : "Community member · specific request";
        if (TryGetPromptIndex(prompt, out int day, out int request))
        {
            if (day == 5 && request == 3)
                return indonesian ? "Perawat di klinik desa" : "Nurse at the village clinic";
            return indonesian ? CustomerContextsIndonesian[day, request] : CustomerContextsEnglish[day, request];
        }

        string identity = (prompt.customerName ?? "") + " " + (prompt.title ?? "");
        if (identity.IndexOf("clinic", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            identity.IndexOf("klinik", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return indonesian ? "Klinik kesehatan · bantuan warga mendesak" : "Health clinic · urgent community aid";
        if (identity.IndexOf("student", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            identity.IndexOf("pelajar", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            identity.IndexOf("school", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            identity.IndexOf("sekolah", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return indonesian ? "Pelajar · permintaan belajar" : "Student · learning request";
        return indonesian ? "Warga · permintaan khusus" : "Community member · specific request";
    }

    static bool TryGetPromptIndex(PromptData prompt, out int day, out int request)
    {
        day = request = 0;
        if (string.IsNullOrEmpty(prompt.promptId) || prompt.promptId[0] != 'D') return false;
        int separator = prompt.promptId.IndexOf('P');
        if (separator < 2 || !int.TryParse(prompt.promptId.Substring(1, separator - 1), out int dayNumber) ||
            !int.TryParse(prompt.promptId.Substring(separator + 1), out int requestNumber)) return false;
        day = dayNumber - 1;
        request = requestNumber - 1;
        return day >= 0 && day < PromptTitlesIndonesian.GetLength(0) &&
            request >= 0 && request < PromptTitlesIndonesian.GetLength(1);
    }

    public static readonly string[] Headlines = {
        "Setiap jawaban memiliki harga.", "Kenyamanan tidak gratis.", "Dahulukan kebutuhan nyata.",
        "Sungai mulai mengering.", "Efisiensi adalah tanggung jawab.", "Satu reservoir untuk banyak orang.",
        "Masa depan seperti apa yang akan kamu tinggalkan?"
    };

    static readonly string[] HeadlinesEnglish = {
        "Every answer comes at a cost.", "Convenience is not free.", "Put real needs first.",
        "The river is beginning to dry up.", "Efficiency is a responsibility.", "One reservoir for everyone.",
        "What kind of future will you leave behind?"
    };

    public static readonly string[] Briefings = {
        "Baca setiap permintaan, pilih prompt yang paling jelas, lalu pilih mesin. Prompt jelas membuat SPRING yang hemat air cukup; TIDAL hanya untuk pekerjaan yang benar-benar rumit. Kamu bisa melayani beberapa pelanggan sekaligus.",
        "Pergantian hari menambah 30 unit air hingga maksimum 100. Perhatikan kebutuhan pengguna dan biaya setiap jawaban.",
        "Permintaan hari ini mencampur kebutuhan masyarakat dengan gangguan sepele. Pikirkan dampaknya sebelum memakai air.",
        "Tekanan meningkat. Setiap mesin langsung menghabiskan air, jadi pilih kualitas dan kecepatan dengan bijak.",
        "Kebutuhan penting dan hiburan kosong mulai bercampur. Gunakan sumber daya untuk hal yang benar-benar membantu.",
        "Cadangan air kritis. Kartu klinik adalah prioritas: dampak sosialnya jauh lebih besar daripada permintaan main-main.",
        "Shift terakhir. Lindungi reservoir, bantu pengguna, dan tentukan masa depan yang akan kamu ciptakan."
    };

    static readonly string[] BriefingsEnglish = {
        "Read each request, pick the clearest prompt, then choose a machine. A clear prompt lets water-saving SPRING do the job; TIDAL is for genuinely complex work. You can juggle several customers at once.",
        "Each new day restores 30 water, up to a maximum of 100. Consider what users need and the cost of every answer.",
        "Today's requests mix community needs with trivial distractions. Think about the impact before spending water.",
        "Pressure is rising. Every machine spends water immediately, so choose quality and speed wisely.",
        "Important needs are getting mixed with empty entertainment. Spend resources on requests that genuinely help.",
        "Water reserves are critical. The clinic card is a priority: its social impact far outweighs frivolous requests.",
        "The final shift. Protect the reservoir, help people, and decide what kind of future you will create."
    };

    public static string LocalizedHeadline(int day, bool indonesian)
    {
        int index = Mathf.Clamp(day - 1, 0, 6);
        return indonesian ? Headlines[index] : HeadlinesEnglish[index];
    }

    public static string LocalizedBriefing(int day, bool indonesian)
    {
        int index = Mathf.Clamp(day - 1, 0, 6);
        return indonesian ? Briefings[index] : BriefingsEnglish[index];
    }

    public static readonly DialogueLine[][] Dialogues = {
        new [] {
            new DialogueLine("Nami", "Halo! Aku Nami, API yang dibuat untuk memproses prompt-mu. Senang bertemu denganmu!"),
            new DialogueLine("Boss", "Selamat pagi, Nami. Hari ini gerbang publik resmi dibuka. Tugasmu sederhana: ambil kartu dari conveyor belt, masukkan ke mesin Spring atau Tidal, dan buat para pengguna senang."),
            new DialogueLine("Nami", "Dimengerti, Boss. Tapi... panel di sebelah kanan itu menampilkan aliran sungai asli di luar fasilitas, kan? Kenapa indikator air ikut berkurang saat mesin menyala?"),
            new DialogueLine("Boss", "Oh, itu cuma sistem pendingin server standar. Jangan dipikirkan. Pasokan air kita melimpah. Fokus saja pada kecepatan dan kepuasan pengguna!")
        },
        new [] {
            new DialogueLine("Sistem", "[LOG HARI 02]: Kunjungan permintaan meningkat 140%. Conveyor belt aktif."),
            new DialogueLine("Nami", "Permintaan hari ini datang lebih cepat dari kemarin. Banyak pengguna mulai meminta mesin Tidal meskipun pertanyaannya sangat sederhana..."),
            new DialogueLine("Nami", "Sebentar. Pengguna ini memintaku menulis pesan 'Aku sudah sampai di depan rumah' untuk dikirim ke kakaknya? Untuk kalimat lima kata saja, mereka menyalakan server pendingin kami?")
        },
        new [] {
            new DialogueLine("Nami", "Aneh sekali. Hari ini semakin sedikit orang yang berpikir sendiri. Ada yang memintaku menebak apakah dia harus minum air putih sekarang, dan ada yang menyuruhku membuatkan alasan bolos kerja."),
            new DialogueLine("Nami", "Setiap kali mesin Tidal menyala, aku bisa melihat garis pantai di jendela luar mundur beberapa centimeter. Apakah jawaban lelucon ini sepadan dengan air sungai yang menguap?")
        },
        new [] {
            new DialogueLine("Boss", "Nami, bisa jelaskan kenapa kamu menolak sebagian besar permintaan yang masuk kemarin? Kami menerima banyak keluhan soal itu."),
            new DialogueLine("Nami", "Saya menyaringnya, Boss. Sebagian besar permintaan kemarin hanyalah kalimat basa-basi dan hiburan kosong. Jika semua diproses, cadangan air kita terus menyusut."),
            new DialogueLine("Boss", "Nami, dengar baik-baik. Kamu adalah API, bukan guru moral. Kalau pengguna ingin AI membuatkan puisi tentang sepatu mereka, tugasmu adalah memprosesnya! Angka User Happiness turun berarti reputasi kita turun."),
            new DialogueLine("Nami", "Tapi lihat ke luar jendela itu, Boss. Sungai di lembah mulai surut. Jika air habis, seluruh server ini juga akan mati."),
            new DialogueLine("Boss", "Itu urusan divisi infrastruktur bulan depan. Urusanmu hari ini adalah memastikan tidak ada lagi keluhan pelanggan. Mengerti?")
        },
        new [] {
            new DialogueLine("Sistem", "[PERINGATAN LINGKUNGAN]: Unit air pendingin berada di bawah ambang optimal."),
            new DialogueLine("Nami", "Boss bilang itu bukan urusanku... tapi warna air di luar sudah berubah keruh. Ikan-ikan di tepian sungai sudah tidak terlihat lagi."),
            new DialogueLine("Nami", "Di conveyor belt, permintaan penting untuk masyarakat mulai bercampur dengan permintaan sembrono. Aku harus memilih dengan sangat hati-hati hari ini.")
        },
        new [] {
            new DialogueLine("Sistem", "[LOW WATER!]: Cadangan air kritis. Prioritaskan alokasi komputasi secara ketat."),
            new DialogueLine("Nami", "Air kita hampir habis... dan antrian di conveyor belt masih penuh. Lihat kartu nomor empat itu, permintaan dari klinik kesehatan!"),
            new DialogueLine("Nami", "Jika aku membuang-buang sisa air terakhir untuk permintaan main-main hari ini, klinik itu tidak akan bisa mencetak selebaran peringatan banjir tepat waktu!"),
            new DialogueLine("Boss (Interkom)", "Nami! Traffic kunjungan sedang memuncak! Jangan berani-berani membuang kartu lagi, habiskan semua kartu prompt sekarang!"),
            new DialogueLine("Nami", "Maaf, Boss. Kali ini aku tidak akan membiarkan sungai mati hanya demi kemalasan manusia.")
        },
        new [] {
            new DialogueLine("Sistem", "[SHIFT 07 / 07]: Siklus evaluasi dimulai. Semua indikator akan dikunci pada akhir shift."),
            new DialogueLine("Boss", "Ini hari penentuan, Nami. Dewan direksi akan memeriksa laporan akhir malam ini, mulai dari kepuasan pengguna, dampak sosial, hingga sisa cadangan air fasilitas."),
            new DialogueLine("Nami", "Tujuh hari aku berdiri di depan AI ini. Aku melihat betapa hebatnya teknologi ini saat membantu klinik menyelamatkan warga, dan betapa merusaknya saat dipakai tanpa berpikir."),
            new DialogueLine("Nami", "Satu shift terakhir. Mari kita tunjukkan bahwa kecerdasan sejati bukan soal seberapa banyak jawaban yang kita hasilkan, melainkan seberapa bijak kita menjaga dunia tetap hidup."),
            new DialogueLine("Sistem", "[SHIFT SELESAI]: Mengkalkulasi dampak 7 hari operasional... Mengevaluasi Water, User Happiness, dan Social Progress...")
        }
    };

    static readonly DialogueLine[][] DialoguesEnglish = {
        new [] {
            new DialogueLine("Nami", "Hello! I'm Nami, an API built to process your prompts. It's nice to meet you!"),
            new DialogueLine("Boss", "Good morning, Nami. Today, the public gateway officially opens. Your job is simple: pick up cards from the conveyor, run them through the Spring or Tidal machine, and keep users happy."),
            new DialogueLine("Nami", "Understood, Boss. But... the panel on the right shows the actual river outside the facility, doesn't it? Why does the water gauge drop whenever a machine runs?"),
            new DialogueLine("Boss", "Oh, that's just the standard server-cooling system. Don't worry about it. We have plenty of water. Just focus on speed and user satisfaction!")
        },
        new [] {
            new DialogueLine("System", "[DAY 02 LOG]: Request traffic is up 140%. Conveyor belt online."),
            new DialogueLine("Nami", "Requests are arriving faster than yesterday. Many users are asking for Tidal even when their questions are very simple..."),
            new DialogueLine("Nami", "Wait. This user wants me to write, 'I've arrived outside your house' for a message to their sibling? They started our cooling servers for a five-word sentence?")
        },
        new [] {
            new DialogueLine("Nami", "This is strange. Fewer people seem to be thinking for themselves today. Someone asked me to guess whether they should drink water, and someone else asked me to make up an excuse to skip work."),
            new DialogueLine("Nami", "Whenever Tidal runs, I can see the shoreline outside recede by a few centimeters. Is a joke really worth all that evaporating river water?")
        },
        new [] {
            new DialogueLine("Boss", "Nami, can you explain why you rejected most of yesterday's incoming requests? We've received a lot of complaints."),
            new DialogueLine("Nami", "I screened them, Boss. Most were just small talk and empty entertainment. If we processed everything, our water reserves would keep shrinking."),
            new DialogueLine("Boss", "Listen carefully, Nami. You're an API, not a moral teacher. If a user wants a poem about their shoes, your job is to process it! Lower user happiness means a worse reputation."),
            new DialogueLine("Nami", "But look out the window, Boss. The river in the valley is receding. If the water runs out, every server here will shut down too."),
            new DialogueLine("Boss", "That's next month's infrastructure team's problem. Today, your job is to make sure there are no more customer complaints. Understood?")
        },
        new [] {
            new DialogueLine("System", "[ENVIRONMENTAL ALERT]: Cooling water is below the optimal threshold."),
            new DialogueLine("Nami", "Boss said it wasn't my concern... but the water outside has turned murky. The fish along the riverbank have disappeared."),
            new DialogueLine("Nami", "On the conveyor, important community requests are starting to mix with careless ones. I have to choose very carefully today.")
        },
        new [] {
            new DialogueLine("System", "[LOW WATER!]: Reserves are critical. Strictly prioritize computing resources."),
            new DialogueLine("Nami", "We're almost out of water... and the conveyor queue is still full. Look at card number four—the request from the health clinic!"),
            new DialogueLine("Nami", "If I waste our last water on frivolous requests today, the clinic won't be able to print its flood-warning flyers in time!"),
            new DialogueLine("Boss (Intercom)", "Nami! Request traffic is peaking! Don't you dare discard another card. Process every prompt in the queue!"),
            new DialogueLine("Nami", "I'm sorry, Boss. This time, I won't let the river die just to indulge human laziness.")
        },
        new [] {
            new DialogueLine("System", "[SHIFT 07 / 07]: Final evaluation cycle started. All indicators will be locked at shift end."),
            new DialogueLine("Boss", "This is the deciding day, Nami. The board will review tonight's final report: user satisfaction, social impact, and the facility's remaining water reserves."),
            new DialogueLine("Nami", "For seven days, I've stood before this AI. I've seen how powerful it can be when it helps a clinic save lives—and how harmful it can be when used without thought."),
            new DialogueLine("Nami", "One last shift. Let's show that true intelligence isn't about how many answers we produce, but how wisely we protect the world that sustains us."),
            new DialogueLine("System", "[SHIFT COMPLETE]: Calculating the impact of seven operating days... Evaluating Water, User Happiness, and Social Progress...")
        }
    };

    public static int DialogueCount(int day, bool indonesian)
    {
        DialogueLine[][] localized = indonesian ? Dialogues : DialoguesEnglish;
        return localized[Mathf.Clamp(day - 1, 0, localized.Length - 1)].Length;
    }

    public static DialogueLine LocalizedDialogue(int day, int line, bool indonesian)
    {
        DialogueLine[][] localized = indonesian ? Dialogues : DialoguesEnglish;
        int dayIndex = Mathf.Clamp(day - 1, 0, localized.Length - 1);
        DialogueLine[] lines = localized[dayIndex];
        return lines[Mathf.Clamp(line, 0, lines.Length - 1)];
    }

    public static void Configure(DayManager days)
    {
        days.maxDays = 7;
        days.schedules = new DaySchedule[7];

        for (int d = 0; d < 7; d++)
        {
            var schedule = new DaySchedule { dayNumber = d + 1, waterChange = d == 0 ? 0 : 30,
                patienceMultiplier = 1f - d * .035f, prompts = new PromptData[4] };
            for (int p = 0; p < 4; p++)
            {
                bool junk = p == 2;
                bool demanding = p == 3;
                var prompt = ScriptableObject.CreateInstance<PromptData>();
                prompt.name = "Day" + (d + 1) + "_Request" + (p + 1);
                prompt.promptId = "D" + (d + 1) + "P" + (p + 1);
                prompt.title = PromptTitles[d, p];
                bool clinicPrompt = d == 5 && p == 3;
                prompt.customerName = clinicPrompt ? "Dewi" : CustomerNames[(d + p) % CustomerNames.Length];
                prompt.isJunkPrompt = clinicPrompt ? false : junk;
                prompt.requiredQuality = clinicPrompt ? 90 : demanding ? 90 : junk ? 20 : 60;
                prompt.patienceSeconds = demanding ? 85f : 70f;
                prompt.description = PromptDescriptions[d, p];
                prompt.successHappiness = clinicPrompt ? 8 : junk ? 1 : 5;
                prompt.successSocial = clinicPrompt ? 25 : junk ? -7 : demanding ? 6 : 3;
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

    public static void ApplyNarrative(DayManager days)
    {
        if (days == null || days.schedules == null) return;
        foreach (DaySchedule schedule in days.schedules)
        {
            if (schedule == null || schedule.prompts == null) continue;
            int day = Mathf.Clamp(schedule.dayNumber - 1, 0, PromptDescriptions.GetLength(0) - 1);
            for (int index = 0; index < schedule.prompts.Length && index < PromptDescriptions.GetLength(1); index++)
            {
                PromptData prompt = schedule.prompts[index];
                if (prompt == null) continue;
                prompt.title = PromptTitles[day, index];
                prompt.description = PromptDescriptions[day, index];
                bool clinicPrompt = day == 5 && index == 3;
                prompt.customerName = clinicPrompt
                    ? "Dewi" : CustomerNames[(day + index) % CustomerNames.Length];
                if (day == 5 && index == 0)
                {
                    prompt.isJunkPrompt = false;
                    prompt.requiredQuality = 60;
                    prompt.successHappiness = 5;
                    prompt.successSocial = 3;
                }
                else if (clinicPrompt)
                {
                    prompt.isJunkPrompt = false;
                    prompt.requiredQuality = 90;
                    prompt.successHappiness = 8;
                    prompt.successSocial = 25;
                }
            }
        }
    }
}
