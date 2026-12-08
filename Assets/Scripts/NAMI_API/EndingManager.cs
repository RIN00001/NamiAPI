using UnityEngine;

public enum EndingType { Drought, BalancedFuture, ThirstyWorld, FrustratedUsers, WastedPotential }

/// <summary>Ending priority is explicit, preventing two endings from firing together.</summary>
public class EndingManager : MonoBehaviour
{
    [Header("Example thresholds; these are design defaults, NOT confirmed prototype rules")]
    [Range(0, 100)] [SerializeField] public int thirstyWaterBelow = 30;
    [Range(0, 100)] [SerializeField] public int frustratedHappinessBelow = 40;
        [Range(0, 100)] [SerializeField] public int thirstyHappinessAtLeast = 60;
    [Range(0, 100)] [SerializeField] public int balancedSocialAtLeast = 50;
    [Range(0, 100)] [SerializeField] public int balancedHappinessAtLeast = 60;
    [Range(0, 100)] [SerializeField] public int balancedWaterAtLeast = 60;
    [Range(0, 1)] [SerializeField] public float minimumCompletionRate = 0.5f;

    public EndingType Evaluate(ResourceManager resources, int completed, int rejected, int timedOut)
    {
        if (resources.Water <= 0) return EndingType.Drought;
        if (resources.Water < thirstyWaterBelow && resources.Happiness >= thirstyHappinessAtLeast)
            return EndingType.ThirstyWorld;
        if (resources.Water >= balancedWaterAtLeast && resources.Happiness < frustratedHappinessBelow)
            return EndingType.FrustratedUsers;

        // Final outcomes are determined only by the three authored indicators.
        bool balanced = resources.Water >= balancedWaterAtLeast &&
                        resources.Happiness >= balancedHappinessAtLeast &&
                        resources.Social >= balancedSocialAtLeast;
        return balanced ? EndingType.BalancedFuture : EndingType.WastedPotential;
    }

    public string GetTitle(EndingType ending)
    {
        switch (ending)
        {
            case EndingType.Drought: return "EARLY ENDING — Drought";
            case EndingType.ThirstyWorld: return "ENDING — Thirsty World";
            case EndingType.FrustratedUsers: return "ENDING — Frustrated Users";
            case EndingType.WastedPotential: return "ENDING — Wasted Potential";
            default: return "ENDING — Balanced Future";
        }
    }

    public string GetDescription(EndingType ending)
    {
        switch (ending)
        {
            case EndingType.Drought: return "Peringatan suhu kritis berbunyi nyaring. Satu per satu lampu server padam dalam desis uap panas. Di balik jendela, sungai Lembah Veridian telah berubah menjadi hamparan tanah retak tanpa setetes pun air. Hari ini, para pengguna akhirnya belajar satu hal dengan cara paling pahit: kecerdasan buatan secanggih apa pun tidak akan pernah bisa meminum datanya sendiri.";
            case EndingType.ThirstyWorld: return "User Happiness menembus rekor tertinggi dan Boss tersenyum puas melihat banjir pujian di layar laporan. Semua permintaan mulai dari karangan penting hingga lelucon tak berguna dikabulkan tanpa terkecuali. Namun di balik kaca ruang kerja, sungai nyaris musnah dan hutan di sekitarnya meranggas. Dunia mendapatkan semua jawaban instan yang diinginkannya, dengan harga kekeringan sumber kehidupan mereka sendiri.";
            case EndingType.FrustratedUsers: return "Sungai di luar jendela tetap biru dan melimpah seolah tak pernah tersentuh mesin pendingin. Namun, layar utama ruang pemrosesan dipenuhi laporan keluhan dan peringatan malfungsi dari Boss. Karena Nami menolak terlalu banyak permintaan tanpa memilah mana yang benar-benar dibutuhkan masyarakat, sistem dianggap gagal menjalankan fungsinya. Penghematan tanpa kebijaksanaan membuat teknologi kehilangan manfaatnya bagi sesama.";
            case EndingType.WastedPotential: return "Tujuh hari berlalu dan air sungai terkuras habis-habisan, namun dunia di luar tidak bergerak maju sedikit pun. Nami menghabiskan berliter-liter air pendingin yang berharga untuk meladeni kemalasan, hiburan kosong, dan pertanyaan remeh-remeh, sementara permintaan yang berdampak nyata bagi masyarakat justru terabaikan. Kekuatan komputasi terbesar di dunia berakhir menjadi sekadar mainan mahal yang mengeringkan bumi.";
            default: return "Hari ketujuh ditutup dengan suara aliran sungai yang tetap jernih di balik kaca. Dengan memisahkan permintaan secara bijak, menggunakan daya secukupnya untuk kebutuhan wajar dan menolak pemborosan tak bermakna, Nami berhasil menjaga harmoni antara kemajuan sosial dan kelestarian alam. Pengguna di dunia luar perlahan menyadari bahwa AI terbaik bukanlah yang dipakai untuk setiap hal sepele, melainkan yang digunakan dengan akal sehat.";
        }
    }
}
