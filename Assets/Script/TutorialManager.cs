using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Mengatur alur tutorial di Sceneawal:
// gerak -> ambil pistol -> pakai pistol -> ambil perisai -> pakai perisai -> latihan Tiny Api -> portal terbuka.
// Popup petunjuk dibuat otomatis di bagian bawah layar dan TIDAK menghentikan game.
[DefaultExecutionOrder(100)] // Start jalan setelah GerakKarakter
public class TutorialManager : MonoBehaviour
{
    enum Langkah { Gerak, AmbilPistol, PakaiPistol, AmbilPerisai, PakaiPerisai, LatihanMusuh, Selesai }

    [Header("Referensi Scene")]
    public GerakKarakter karakter;
    public PindahSceneLoading portal;
    [Tooltip("Kosongkan agar dicari otomatis (Canvas yang berisi PanelPetunjukPerisai).")]
    public Canvas canvasUI;

    [Header("Item Pickup (otomatis disembunyikan, muncul sesuai urutan)")]
    public GameObject pickupPistol;
    public GameObject pickupPerisai;

    [Header("Latihan Musuh (Tiny Api)")]
    [Tooltip("Seret prefab 'tiny' dari Assets/Prefab. Kosongkan kalau mau melewati langkah ini.")]
    public GameObject prefabMusuh;
    [Tooltip("Disarankan: objek kosong di ujung kanan area jalan (sebelum tembok kanan). Tiny tidak akan muncul lebih kanan dari titik ini.")]
    public Transform batasSpawnKanan;
    [Tooltip("Jarak dari tepi kanan layar tempat Tiny muncul (di luar layar).")]
    public float jarakMunculDiLuarLayar = 3f;
    [Tooltip("Jeda sebelum Tiny pertama muncul.")]
    public float jedaMunculPertama = 1.5f;
    [Tooltip("Jeda sebelum Tiny muncul lagi setelah Player kena.")]
    public float jedaMunculUlang = 2.5f;
    [Tooltip("Kalau Tiny tidak hilang dalam waktu ini (misalnya macet), Tiny diganti yang baru.")]
    public float batasWaktuMusuh = 15f;

    [Header("Pengaturan")]
    [Tooltip("Hapus status item tersimpan setiap scene ini dimulai, supaya tutorial selalu dari nol.")]
    public bool resetProgresSaatMulai = true;

    [Header("Tampilan Popup")]
    [Tooltip("Isi dengan sprite bingkai yang sama dengan PanelPetunjukPerisai (frame_transparent_0).")]
    public Sprite spriteBingkai;
    public Color warnaBingkai = Color.white;
    public TMP_FontAsset fontPopup;
    public Vector2 ukuranPopup = new Vector2(1100f, 170f);
    public float jarakDariBawah = 10f;
    public float ukuranFont = 36f;

    [Header("Teks Petunjuk")]
    [TextArea(2, 4)] public string teksGerak = "GERAK\nTekan <b>D</b> untuk maju  |  <b>A</b> untuk mundur\nTekan <b>W</b> atau <b>Space</b> untuk lompat";
    [TextArea(2, 4)] public string teksAmbilPistol = "Jalan ke kanan dan ambil <b>pistol</b>!";
    [TextArea(2, 4)] public string teksPakaiPistol = "PISTOL\nTekan <b>Q</b> untuk mengeluarkan pistol\nTekan <b>J</b> untuk menembak";
    [TextArea(2, 4)] public string teksAmbilPerisai = "Bagus! Sekarang ambil <b>perisai</b> di depan!";
    [TextArea(2, 4)] public string teksPakaiPerisai = "Tahan <b>F</b> untuk memakai perisai";
    [TextArea(2, 4)] public string teksLatihanTiny = "LATIHAN: Tiny menerjang!\nTembak (<b>J</b>) saat Tiny melompat\natau tahan <b>F</b> untuk menangkis dengan perisai";
    [TextArea(2, 4)] public string teksCobaLagi = "Kena! Coba lagi.\nTembak (<b>J</b>) saat Tiny melompat\natau tahan <b>F</b> untuk menangkis";
    [TextArea(2, 4)] public string teksSelesai = "Tutorial selesai!\nJalan terus ke kanan sampai portal.";
    [TextArea(2, 4)] public string teksPortalTerkunci = "Selesaikan tutorial dulu sebelum masuk portal!";

    private Langkah langkah;
    private bool sudahMaju, sudahMundur, sudahLompat;
    private bool sudahKeluarkanPistol, sudahTembak, sudahAngkatPerisai;

    private NyawaPlayer nyawaPlayer;
    private GameObject musuhAktif;
    private float waktuMusuhMuncul;
    private bool sedangMenungguMuncul;
    private bool pemainKenaDamage;

    private GameObject popup;
    private TextMeshProUGUI teksPopup;
    private string teksLangkah = "";
    private Coroutine pesanSementara;

    void Start()
    {
        if (karakter == null) karakter = FindAnyObjectByType<GerakKarakter>();
        if (karakter == null)
        {
            Debug.LogError("TutorialManager: GerakKarakter (Player) tidak ditemukan.");
            enabled = false;
            return;
        }

        if (canvasUI == null) canvasUI = CariCanvasPetunjuk();
        if (canvasUI == null)
        {
            Debug.LogError("TutorialManager: tidak ada Canvas di scene.");
            enabled = false;
            return;
        }

        if (resetProgresSaatMulai) karakter.ResetStatusItem();

        karakter.OnMaju += CatatMaju;
        karakter.OnMundur += CatatMundur;
        karakter.OnLompat += CatatLompat;
        karakter.OnPistolKeluar += CatatPistolKeluar;
        karakter.OnTembak += CatatTembak;
        karakter.OnPerisaiAngkat += CatatPerisaiAngkat;

        nyawaPlayer = karakter.GetComponent<NyawaPlayer>();
        if (nyawaPlayer != null) nyawaPlayer.OnKenaDamage += CatatKenaDamage;

        if (portal != null)
        {
            portal.terkunci = true;
            portal.saatDitolak += PortalDitolak;
        }

        if (pickupPistol != null) pickupPistol.SetActive(false);
        if (pickupPerisai != null) pickupPerisai.SetActive(false);

        BuatPopup();
        MasukLangkah(Langkah.Gerak);
    }

    void OnDestroy()
    {
        if (karakter != null)
        {
            karakter.OnMaju -= CatatMaju;
            karakter.OnMundur -= CatatMundur;
            karakter.OnLompat -= CatatLompat;
            karakter.OnPistolKeluar -= CatatPistolKeluar;
            karakter.OnTembak -= CatatTembak;
            karakter.OnPerisaiAngkat -= CatatPerisaiAngkat;
        }
        if (nyawaPlayer != null) nyawaPlayer.OnKenaDamage -= CatatKenaDamage;
        if (portal != null) portal.saatDitolak -= PortalDitolak;
    }

    void CatatMaju() { sudahMaju = true; }
    void CatatMundur() { sudahMundur = true; }
    void CatatLompat() { sudahLompat = true; }
    void CatatPistolKeluar() { sudahKeluarkanPistol = true; }
    void CatatTembak() { sudahTembak = true; }
    void CatatPerisaiAngkat() { sudahAngkatPerisai = true; }

    void CatatKenaDamage()
    {
        // Hanya dihitung saat latihan Tiny sedang berlangsung
        if (langkah == Langkah.LatihanMusuh && musuhAktif != null) pemainKenaDamage = true;
    }

    void Update()
    {
        switch (langkah)
        {
            case Langkah.Gerak:
                if (sudahMaju && sudahMundur && sudahLompat) MasukLangkah(Langkah.AmbilPistol);
                break;
            case Langkah.AmbilPistol:
                if (karakter.punyaPistol) MasukLangkah(Langkah.PakaiPistol);
                break;
            case Langkah.PakaiPistol:
                if (sudahKeluarkanPistol && sudahTembak) MasukLangkah(Langkah.AmbilPerisai);
                break;
            case Langkah.AmbilPerisai:
                if (karakter.punyaPerisai) MasukLangkah(Langkah.PakaiPerisai);
                break;
            case Langkah.PakaiPerisai:
                if (sudahAngkatPerisai) MasukLangkah(Langkah.LatihanMusuh);
                break;
            case Langkah.LatihanMusuh:
                UpdateLatihanMusuh();
                break;
        }
    }

    // Selesai kalau Tiny hilang karena ditembak atau ditangkis perisai.
    // Kalau Tiny menabrak Player (nyawa berkurang), Tiny muncul lagi.
    void UpdateLatihanMusuh()
    {
        if (sedangMenungguMuncul) return;
        if (nyawaPlayer != null && nyawaPlayer.nyawaSekarang <= 0) return; // Player kalah: berhenti

        if (musuhAktif != null && musuhAktif.activeInHierarchy)
        {
            // Tiny macet / tidak pernah kena: ganti dengan yang baru
            if (Time.time - waktuMusuhMuncul > batasWaktuMusuh)
            {
                Destroy(musuhAktif);
                musuhAktif = null;
                StartCoroutine(ProsesMunculkanMusuh(teksLatihanTiny, jedaMunculUlang));
            }
            return;
        }

        // Tiny sudah hilang
        if (pemainKenaDamage)
        {
            pemainKenaDamage = false;
            musuhAktif = null;
            StartCoroutine(ProsesMunculkanMusuh(teksCobaLagi, jedaMunculUlang));
        }
        else
        {
            MasukLangkah(Langkah.Selesai);
        }
    }

    void MasukLangkah(Langkah baru)
    {
        langkah = baru;

        switch (baru)
        {
            case Langkah.Gerak:
                TampilLangkah(teksGerak);
                break;

            case Langkah.AmbilPistol:
                TampilLangkah(teksAmbilPistol);
                if (pickupPistol != null) pickupPistol.SetActive(true);
                else Debug.LogWarning("TutorialManager: Pickup Pistol belum diisi di Inspector.");
                break;

            case Langkah.PakaiPistol:
                TampilLangkah(teksPakaiPistol);
                break;

            case Langkah.AmbilPerisai:
                TampilLangkah(teksAmbilPerisai);
                if (pickupPerisai != null) pickupPerisai.SetActive(true);
                else Debug.LogWarning("TutorialManager: Pickup Perisai belum diisi di Inspector.");
                break;

            case Langkah.PakaiPerisai:
                // Panel petunjuk perisai (yang menghentikan game) sedang tampil. Popup menunggu sampai game lanjut.
                TampilLangkah("");
                StartCoroutine(TampilkanSetelahGameLanjut(teksPakaiPerisai));
                break;

            case Langkah.LatihanMusuh:
                if (prefabMusuh == null)
                {
                    Debug.LogWarning("TutorialManager: Prefab Musuh kosong, latihan Tiny dilewati.");
                    MasukLangkah(Langkah.Selesai);
                    return;
                }
                musuhAktif = null;
                pemainKenaDamage = false;
                StartCoroutine(ProsesMunculkanMusuh(teksLatihanTiny, jedaMunculPertama));
                break;

            case Langkah.Selesai:
                if (portal != null) portal.terkunci = false;
                StartCoroutine(PopupSelesai());
                break;
        }
    }

    IEnumerator ProsesMunculkanMusuh(string teksSebelumMuncul, float jeda)
    {
        sedangMenungguMuncul = true;
        TampilLangkah(teksSebelumMuncul);

        yield return new WaitForSeconds(jeda);

        pemainKenaDamage = false;
        musuhAktif = Instantiate(prefabMusuh, HitungPosisiMunculMusuh(), Quaternion.identity);
        waktuMusuhMuncul = Time.time;
        sedangMenungguMuncul = false;

        TampilLangkah(teksLatihanTiny);
    }

    // Di luar tepi kanan layar, tapi tidak melewati batas tembok kanan
    Vector3 HitungPosisiMunculMusuh()
    {
        float x = karakter.transform.position.x + 10f;

        Camera kamera = Camera.main;
        if (kamera != null)
        {
            x = kamera.ViewportToWorldPoint(new Vector3(1f, 0.5f, 0f)).x + jarakMunculDiLuarLayar;
        }

        if (batasSpawnKanan != null)
        {
            x = Mathf.Min(x, batasSpawnKanan.position.x);
        }

        // Sedikit di atas Player, lalu jatuh ke lantai
        float y = karakter.transform.position.y + 1f;
        return new Vector3(x, y, 0f);
    }

    IEnumerator TampilkanSetelahGameLanjut(string teks)
    {
        yield return new WaitUntil(() => Time.timeScale > 0f);
        yield return null;
        if (langkah == Langkah.PakaiPerisai) TampilLangkah(teks);
    }

    IEnumerator PopupSelesai()
    {
        TampilLangkah(teksSelesai);
        yield return new WaitForSecondsRealtime(5f);
        if (langkah == Langkah.Selesai) TampilLangkah("");
    }

    void PortalDitolak()
    {
        if (pesanSementara != null) StopCoroutine(pesanSementara);
        pesanSementara = StartCoroutine(PesanSementara(teksPortalTerkunci));
    }

    IEnumerator PesanSementara(string pesan)
    {
        TampilkanPopup(pesan);
        yield return new WaitForSecondsRealtime(2.5f);
        TampilLangkah(teksLangkah); // kembali ke petunjuk langkah saat ini
        pesanSementara = null;
    }

    void TampilLangkah(string teks)
    {
        teksLangkah = teks;
        if (string.IsNullOrEmpty(teks)) popup.SetActive(false);
        else TampilkanPopup(teks);
    }

    void TampilkanPopup(string teks)
    {
        teksPopup.text = teks;
        popup.SetActive(true);
    }

    Canvas CariCanvasPetunjuk()
    {
        Canvas[] semua = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas c in semua)
        {
            if (c.transform.Find("PanelPetunjukPerisai") != null) return c;
        }
        return semua.Length > 0 ? semua[0] : null;
    }

    // Popup dibuat lewat kode: bingkai di bawah layar (menutupi tanah) + teks di tengahnya
    void BuatPopup()
    {
        int layerUI = canvasUI.gameObject.layer;

        popup = new GameObject("PopupTutorial", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        popup.layer = layerUI;
        popup.transform.SetParent(canvasUI.transform, false);

        RectTransform rt = popup.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = ukuranPopup;
        rt.anchoredPosition = new Vector2(0f, jarakDariBawah);

        Image gambar = popup.GetComponent<Image>();
        gambar.raycastTarget = false;
        if (spriteBingkai != null)
        {
            gambar.sprite = spriteBingkai;
            gambar.color = warnaBingkai;
        }
        else
        {
            gambar.color = new Color(0f, 0f, 0f, 0.75f);
        }

        GameObject objTeks = new GameObject("Teks", typeof(RectTransform));
        objTeks.layer = layerUI;
        objTeks.transform.SetParent(popup.transform, false);

        RectTransform trt = objTeks.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(40f, 20f);
        trt.offsetMax = new Vector2(-40f, -20f);

        teksPopup = objTeks.AddComponent<TextMeshProUGUI>();
        if (fontPopup != null) teksPopup.font = fontPopup;
        teksPopup.alignment = TextAlignmentOptions.Center;
        teksPopup.color = Color.white;
        teksPopup.fontSize = ukuranFont;
        teksPopup.enableAutoSizing = true;
        teksPopup.fontSizeMax = ukuranFont;
        teksPopup.fontSizeMin = 14f;
        teksPopup.raycastTarget = false;

        popup.SetActive(false);
    }
}