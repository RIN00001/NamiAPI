// The customer supplies the goal. A focused prompt adds the two relevant details.
// The last two chips are optional distractions. Display order is shuffled separately.
using static NamiStamps.Icon;

internal sealed class NamiOrder
{
    internal readonly struct Chip
    {
        public readonly NamiStamps.Icon icon;
        readonly string en, id;
        public Chip(NamiStamps.Icon icon, string en, string id)
        { this.icon = icon; this.en = en; this.id = id; }
        public string Text(bool indonesian) => indonesian ? id : en;
    }
    static Chip C(NamiStamps.Icon icon, string en, string id) => new Chip(icon, en, id);
    readonly string title, judul, line, pesan;
    public readonly Chip[] chips;
    NamiOrder(string title, string judul, string line, string pesan, params Chip[] chips)
    {
        this.title = title; this.judul = judul; this.line = line; this.pesan = pesan;
        this.chips = chips;
    }
    public string Title(bool indonesian) => indonesian ? judul : title;
    public string Line(bool indonesian) => indonesian ? pesan : line;

    public static NamiOrder For(PromptData p)
    {
        if (PromptCraft.TryGetIndex(p, out int day, out int slot)) return orders[day, slot];
        string title = p != null ? p.title : "Order";
        return new NamiOrder(title, title, "Make a short checklist with examples.", "Buat daftar singkat beserta contoh.",
            C(List, "Checklist", "Daftar"), C(Book, "Examples", "Contoh"), C(Star, "Trivia", "Trivia"), C(Chat, "Jokes", "Lelucon"));
    }

    static readonly NamiOrder[,] orders = {
        {
            new NamiOrder("Biology", "Biologi",
                "My biology test is tomorrow! Fit five key terms on one page.",
                "Besok ujian biologi! Ringkas lima istilah dalam satu halaman.",
                C(Book, "5 key terms", "5 istilah"), C(Page, "One page", "1 halaman"),
                C(Chat, "Add jokes", "Tambah lelucon"), C(Chart, "Class grades", "Nilai kelas")),
            new NamiOrder("Garden", "Kebun",
                "Plan six crops for our garden. We only get four hours of sun.",
                "Rancang kebun untuk enam tanaman. Matahari cuma empat jam.",
                C(Plant, "6 crops", "6 tanaman"), C(Sun, "4 hours of sun", "4 jam cahaya"),
                C(Star, "Garden awards", "Piala kebun"), C(Book, "Recipe book", "Buku resep")),
            new NamiOrder("Lunch post", "Status makan",
                "Post one line about my noodles. I could type it myself...",
                "Buat status sebaris tentang mi. Bisa kutulis sendiri sih...",
                C(Meal, "Noodles", "Mi"), C(Chat, "One line", "1 baris"),
                C(Book, "Food history", "Sejarah kuliner"), C(Star, "Ten hashtags", "10 tagar")),
            new NamiOrder("Research", "Riset",
                "For our town meeting, explain what this study found and missed.",
                "Untuk rapat warga, jelaskan temuan dan kekurangan riset ini.",
                C(Lens, "Key findings", "Temuan utama"), C(Warning, "Limitations", "Keterbatasan"),
                C(Star, "Author awards", "Gelar peneliti"), C(Chart, "Citation count", "Jumlah kutipan"))
        },
        {
            new NamiOrder("Barista", "Barista",
                "I'm applying as a barista. Mention my two years in a cafe.",
                "Aku melamar jadi barista. Ceritakan dua tahun kerjaku di kafe.",
                C(Mail, "Cover letter", "Surat lamaran"), C(Clock, "2 years in cafe", "2 tahun di kafe"),
                C(Meal, "Cafe menu", "Menu kafe"), C(Chart, "Coffee prices", "Harga kopi")),
            new NamiOrder("School", "Sekolah",
                "Translate the school notice. Keep the return date and phone number.",
                "Terjemahkan pengumuman sekolah. Jaga tanggal masuk dan nomor telepon.",
                C(Calendar, "Return date", "Tanggal masuk"), C(Chat, "Phone number", "Nomor telepon"),
                C(Book, "Exam tips", "Tips ujian"), C(Chart, "Class grades", "Nilai kelas")),
            new NamiOrder("Lunch guess", "Tebak menu",
                "Guess my lunch for a silly post. No clues!",
                "Tebak menu siangku untuk status lucu. Tanpa petunjuk!",
                C(Meal, "Guess a dish", "Tebak hidangan"), C(Chat, "Funny post", "Status lucu"),
                C(Book, "Full recipe", "Resep lengkap"), C(Map, "Cafe map", "Peta kafe")),
            new NamiOrder("Pipe leaks", "Pipa bocor",
                "Our pipes are leaking. Rank the three worst and explain why.",
                "Pipa kami bocor. Urutkan tiga yang terparah beserta alasannya.",
                C(Chart, "Top 3 risks", "3 risiko utama"), C(Lens, "Reasons", "Alasan"),
                C(Star, "Pipe brands", "Merek pipa"), C(Map, "City landmarks", "Ikon kota"))
        },
        {
            new NamiOrder("Food bank", "Bank pangan",
                "Make a food bank flyer. Tell donors when to come and what to bring.",
                "Buat selebaran donasi pangan. Kapan buka dan apa yang diterima?",
                C(Clock, "Opening hours", "Jam buka"), C(Meal, "Food list", "Daftar pangan"),
                C(Star, "Donor awards", "Hadiah donatur"), C(Book, "Recipes", "Resep")),
            new NamiOrder("Study plan", "Jadwal ujian",
                "Plan my revision around exam dates and the hours I have free.",
                "Susun jadwal belajar sesuai tanggal ujian dan waktu luangku.",
                C(Calendar, "Exam dates", "Tanggal ujian"), C(Clock, "Free hours", "Waktu luang"),
                C(Chart, "Class rank", "Ranking kelas"), C(Meal, "Study snacks", "Camilan")),
            new NamiOrder("Excuse", "Alasan bolos",
                "Make up a reason to skip class tomorrow. I'm just lazy.",
                "Karang alasan bolos besok. Aku cuma malas.",
                C(Chat, "Fake excuse", "Alasan palsu"), C(Calendar, "Tomorrow", "Besok"),
                C(Chart, "Grade report", "Rapor"), C(Star, "Add drama", "Tambah drama")),
            new NamiOrder("Crops", "Lahan",
                "Use our crop survey to rank the five fields we should inspect first.",
                "Pakai survei tanaman untuk mengurutkan lima lahan prioritas.",
                C(Plant, "Crop data", "Data tanaman"), C(List, "5 priorities", "5 prioritas"),
                C(Chart, "Market prices", "Harga pasar"), C(Book, "Farm history", "Sejarah kebun"))
        },
        {
            new NamiOrder("Water tip", "Hemat air",
                "Give families a two-sentence tip on saving water at home.",
                "Beri keluarga tips hemat air di rumah dalam dua kalimat.",
                C(Home, "For families", "Untuk keluarga"), C(Chat, "2 sentences", "2 kalimat"),
                C(Chart, "Factory usage", "Data pabrik"), C(Map, "River map", "Peta sungai")),
            new NamiOrder("Grant letter", "Surat hibah",
                "Check my grant letter for grammar and budget mistakes.",
                "Cek tata bahasa dan hitungan anggaran di surat hibahku.",
                C(Book, "Grammar", "Tata bahasa"), C(Chart, "Check totals", "Cek total"),
                C(Star, "Add a slogan", "Buat slogan"), C(Mail, "Extra letters", "Surat lain")),
            new NamiOrder("Gossip", "Gosip",
                "Invent celebrity gossip for my thread. Nobody will check.",
                "Karang gosip artis untuk utasku. Siapa yang mau cek?",
                C(Star, "Celebrities", "Artis"), C(Chat, "Thread", "Utas"),
                C(Map, "Tour map", "Peta tur"), C(Meal, "Diet tips", "Tips diet")),
            new NamiOrder("Drought", "Kemarau",
                "Forecast dry-season water demand. Which three areas are at risk?",
                "Prediksi kebutuhan air musim kemarau. Tiga daerah mana rawan?",
                C(Drop, "Water demand", "Kebutuhan air"), C(Map, "3 risk areas", "3 area rawan"),
                C(Star, "Tourist stops", "Lokasi wisata"), C(Plant, "Tree guide", "Jenis pohon"))
        },

        {
            new NamiOrder("Fractions", "Pecahan",
                "My students need five fraction problems with worked answers.",
                "Muridku perlu lima soal pecahan lengkap dengan pembahasan.",
                C(List, "5 exercises", "5 soal"), C(Book, "Show steps", "Pembahasan"),
                C(Star, "Prize ideas", "Ide hadiah"), C(Map, "School map", "Peta sekolah")),
            new NamiOrder("Council", "Rapat dewan",
                "Summarize the meeting. Who owns each task and when is it due?",
                "Ringkas rapat ini. Siapa yang bertugas dan kapan tenggatnya?",
                C(Home, "Task owners", "Penanggung jawab"), C(Calendar, "Deadlines", "Tenggat"),
                C(Clock, "Meeting length", "Durasi rapat"), C(Meal, "Lunch order", "Menu rapat")),
            new NamiOrder("Fake reviews", "Ulasan palsu",
                "Write 200 fake reviews for my shop. Five stars each!",
                "Tulis 200 ulasan palsu untuk tokoku. Semuanya bintang lima!",
                C(Chat, "200 reviews", "200 ulasan"), C(Star, "5 stars", "5 bintang"),
                C(Map, "Store map", "Peta toko"), C(Mail, "Spam emails", "Spam surel")),
            new NamiOrder("Energy", "Energi",
                "Compare our solar plans by price and yearly power output.",
                "Bandingkan harga dan produksi listrik tahunan tiap panel surya.",
                C(Chart, "Cost", "Biaya"), C(Bolt, "Annual output", "Listrik tahunan"),
                C(Star, "Company logos", "Logo merek"), C(Chat, "Sales pitches", "Iklan"))
        },
        {
            new NamiOrder("Relief", "Bantuan",
                "Before flood deliveries, tell volunteers what to wear and where to go.",
                "Sebelum kirim bantuan banjir, jelaskan alat pelindung dan jalurnya.",
                C(Warning, "Safety gear", "Alat pelindung"), C(Map, "Safe route", "Jalur aman"),
                C(Star, "Team slogan", "Slogan tim"), C(Book, "Flood history", "Riwayat banjir")),
            new NamiOrder("Evacuation", "Evakuasi",
                "Translate this warning. Keep every shelter address and departure time.",
                "Terjemahkan peringatan. Jaga alamat pengungsian dan jam berangkat.",
                C(Home, "Shelter sites", "Lokasi pengungsi"), C(Clock, "Exact times", "Jam asli"),
                C(Chart, "Property prices", "Harga rumah"), C(Star, "Local legends", "Legenda lokal")),
            new NamiOrder("Memes", "Meme",
                "Make an endless feed of memes about the flood.",
                "Buat meme banjir tanpa henti untuk linimasaku.",
                C(Drop, "Flood memes", "Meme banjir"), C(Clock, "Nonstop", "Tanpa henti"),
                C(Meal, "Food memes", "Meme makanan"), C(Star, "Star ratings", "Beri bintang")),
            new NamiOrder("Clinic", "Klinik",
                "The clinic needs a flood flyer. Show escape routes and the aid post.",
                "Klinik butuh selebaran banjir. Tunjukkan jalur evakuasi dan posko.",
                C(Map, "Exit routes", "Jalur evakuasi"), C(Home, "Aid post", "Posko bantuan"),
                C(Chart, "Yearly costs", "Biaya tahunan"), C(Book, "Clinic history", "Sejarah klinik"))
        },
        {
            new NamiOrder("Watershed", "Sungai",
                "Turn this river guide into five steps. One sentence per step.",
                "Ringkas panduan sungai jadi lima langkah. Satu kalimat per langkah.",
                C(List, "5 steps", "5 langkah"), C(Chat, "1 sentence each", "1 kalimat tiap poin"),
                C(Star, "Add slogans", "Tambah slogan"), C(Meal, "Picnic ideas", "Ide piknik")),
            new NamiOrder("Water class", "Kelas air",
                "Teach families where our water comes from and how to save it.",
                "Ajari keluarga tentang sumber air kita dan cara menghematnya.",
                C(Map, "Local sources", "Sumber lokal"), C(Drop, "Saving tips", "Tips hemat air"),
                C(Star, "Brand trivia", "Trivia merek"), C(Meal, "Drink recipes", "Resep minuman")),
            new NamiOrder("Spam", "Spam",
                "Give me a thousand random prompts. I just want clicks.",
                "Buat seribu prompt acak untukku. Aku cuma mau klik.",
                C(List, "1,000 prompts", "1.000 prompt"), C(Star, "Random topics", "Topik acak"),
                C(Home, "Home repairs", "Renovasi"), C(Mail, "Mail templates", "Contoh surat")),
            new NamiOrder("Reservoir", "Waduk",
                "Build a recovery plan for the reservoir. Limit home use and protect river flow.",
                "Susun rencana pemulihan waduk. Batasi pemakaian rumah dan jaga aliran sungai.",
                C(Home, "Home limits", "Batas tiap rumah"), C(Drop, "Minimum flow", "Debit minimum"),
                C(Star, "Launch party", "Pesta pembukaan"), C(Meal, "Cafe menu", "Menu kafe"))
        }
    };
}
