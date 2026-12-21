using UnityEngine;
using UnityEngine.UI;

// Mengatur jumlah peluru pistol, reload otomatis saat habis, dan tampilan bar peluru.
// Pasang di objek Player (bersama GerakKarakter).
public class MagasinPistol : MonoBehaviour
{
    [Header("Jumlah Peluru")]
    [Tooltip("Isi magasin awal. Upgrade magasin akan menaikkan nilai ini (tersimpan antar scene).")]
    public int kapasitasAwal = 6;
    [Tooltip("Lama reload (detik). Reload otomatis saat peluru habis.")]
    public float durasiReload = 1.5f;

    [Header("UI Bar Peluru")]
    [Tooltip("Image di Canvas yang menampilkan bar peluru.")]
    public Image gambarBarPeluru;
    [Tooltip("Urutan sprite dari PENUH sampai KOSONG: ammo_bar_01, 02, 03, 04, 05, 06.")]
    public Sprite[] spriteBarPeluru;
    [Tooltip("Bar hanya tampil setelah pistol diambil.")]
    public bool sembunyikanSebelumPunyaPistol = true;

    private const string KunciKapasitas = "KapasitasMagasin";

    private GerakKarakter gerak;
    private int kapasitas;
    private int sisaPeluru;
    private bool sedangReload;
    private float waktuReloadBerjalan;

    public int Kapasitas { get { return kapasitas; } }
    public int SisaPeluru { get { return sisaPeluru; } }
    public bool SedangReload { get { return sedangReload; } }
    public bool BisaTembak { get { return !sedangReload && sisaPeluru > 0; } }

    void Awake()
    {
        gerak = GetComponent<GerakKarakter>();
        kapasitas = Mathf.Max(PlayerPrefs.GetInt(KunciKapasitas, kapasitasAwal), kapasitasAwal);
        sisaPeluru = kapasitas;
    }

    void Start()
    {
        PerbaruiBar(sisaPeluru);
    }

    void Update()
    {
        if (sedangReload)
        {
            waktuReloadBerjalan += Time.deltaTime;
            float f = Mathf.Clamp01(waktuReloadBerjalan / Mathf.Max(0.01f, durasiReload));

            // Selama reload bar terisi pelan-pelan: kosong -> penuh
            PerbaruiBar(Mathf.RoundToInt(f * kapasitas));

            if (f >= 1f)
            {
                sedangReload = false;
                sisaPeluru = kapasitas;
                PerbaruiBar(sisaPeluru);
            }
        }
        else if (gambarBarPeluru != null && sembunyikanSebelumPunyaPistol && gerak != null)
        {
            gambarBarPeluru.enabled = gerak.punyaPistol;
        }
    }

    // Dipanggil GerakKarakter tepat saat peluru ditembakkan
    public void PakaiPeluru()
    {
        if (!BisaTembak) return;

        sisaPeluru--;
        PerbaruiBar(sisaPeluru);

        if (sisaPeluru <= 0) MulaiReload();
    }

    public void MulaiReload()
    {
        if (sedangReload) return;
        sedangReload = true;
        waktuReloadBerjalan = 0f;
        PerbaruiBar(0);
    }

    // Dipanggil item upgrade magasin. Kapasitas baru tersimpan dan magasin langsung terisi penuh.
    public void NaikkanKapasitas(int kapasitasBaru)
    {
        if (kapasitasBaru <= kapasitas) return;
        kapasitas = kapasitasBaru;
        PlayerPrefs.SetInt(KunciKapasitas, kapasitas);
        PlayerPrefs.Save();
        sedangReload = false;
        sisaPeluru = kapasitas;
        PerbaruiBar(sisaPeluru);
    }

    // Dipanggil GerakKarakter.ResetStatusItem (tutorial selalu mulai dari 6 peluru)
    public void ResetKapasitas()
    {
        PlayerPrefs.DeleteKey(KunciKapasitas);
        kapasitas = kapasitasAwal;
        sisaPeluru = kapasitas;
        sedangReload = false;
        PerbaruiBar(sisaPeluru);
    }

    // Jumlah sprite di bar tidak harus sama dengan jumlah peluru: dipetakan secara proporsional
    void PerbaruiBar(int jumlah)
    {
        if (gambarBarPeluru == null || spriteBarPeluru == null || spriteBarPeluru.Length == 0) return;

        int terpakai = Mathf.Clamp(kapasitas - jumlah, 0, kapasitas);
        float rasio = kapasitas > 0 ? (float)terpakai / kapasitas : 1f;
        int indeks = Mathf.Clamp(Mathf.RoundToInt(rasio * (spriteBarPeluru.Length - 1)), 0, spriteBarPeluru.Length - 1);

        gambarBarPeluru.sprite = spriteBarPeluru[indeks];
    }
}