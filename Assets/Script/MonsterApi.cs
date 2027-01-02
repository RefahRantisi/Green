using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// Monster Api (mini boss). Tiga serangan berurutan tetap:
//   1. Asap        : menyembur beberapa detik, dihitung sebagai beberapa "tick" damage
//   2. Pukul tanah : memukul 3 kali, tiap pukulan memunculkan 1 gelombang api (GelombangApi)
//   3. Panggil Tiny: memunculkan beberapa Tiny berjarak beberapa detik
// lalu mengulang dari awal.
//
// Pertarungan dimulai saat Player masuk arena. Kamera dikunci di arena, Tiny dari MonsterSpawner dimatikan,
// dan dinding tak terlihat menahan Player di tepi kiri arena.
//
// Animasi memakai NAMA STATE di Animator (nama klip), bukan Trigger, jadi tidak perlu panah transisi.
public class MonsterApi : MonoBehaviour
{
    [Header("Statistik")]
    public int nyawaMax = 300;
    public int nyawaSekarang;
    [Tooltip("Damage dari 1 peluru Player (sama dengan damage peluru ke Tiny).")]
    public int damagePeluru = 35;

    [Header("Nama State Animator (sama persis dengan nama klip)")]
    public string namaStateIdle = "idle_monster";
    public string namaStateAsap = "asap_monster";
    public string namaStatePukul = "pukul_monster";
    public string namaStatePanggil = "panggil_monster";
    public string namaStateMati = "mati_monster";

    [Header("Arena & Mulai Bertarung")]
    [Tooltip("Pertarungan mulai saat Player melewati tepi kiri arena + jarak di bawah ini.")]
    public bool mulaiSaatPlayerMasukArena = true;
    [Tooltip("Seberapa jauh Player harus masuk dari tepi kiri arena sebelum pertarungan mulai.")]
    public float jarakMasukArena = 1.5f;
    [Tooltip("Centang supaya posisi kamera di arena = Batas Kanan di script KameraIkut.")]
    public bool pakaiBatasKananKameraIkut = true;
    [Tooltip("Dipakai kalau opsi di atas tidak dicentang.")]
    public float kameraArenaX = 92.94f;
    public float durasiGeserKamera = 1f;
    [Tooltip("Seberapa jauh dinding tak terlihat masuk ke dalam layar dari tepi kiri arena.")]
    public float marginDindingKiri = 0.3f;
    public float jedaSebelumSerangan = 1.5f;
    public float jedaAntarSerangan = 6f;
    [Tooltip("Matikan MonsterSpawner (Tiny yang terus muncul) dan hapus Tiny yang ada saat pertarungan mulai.")]
    public bool matikanSpawnerTiny = true;

    [Header("Serangan 1 - Asap (disembur sekali, diarahkan ke Player)")]
    [Tooltip("Waktu persiapan sebelum semburan keluar.")]
    public float waktuPersiapanAsap = 1f;
    [Tooltip("Objek kosong di mulut monster (anak dari Monster Api). Semburan keluar dari titik ini.")]
    public Transform titikMulut;
    [Tooltip("Jeda dari semburan muncul sampai damage pertama.")]
    public float tundaTickPertama = 0.5f;
    [Tooltip("Banyak tick damage selama semburan. Tiap tick yang kena Player = 1 bar perisai (tahan F) atau damage di bawah.")]
    public int jumlahTickAsap = 3;
    public float jedaTickAsap = 1f;
    public int damagePerTickAsap = 10;
    [Tooltip("Setengah lebar area kena di sekitar ujung semburan di tanah.")]
    public float radiusAreaKena = 2f;
    [Tooltip("Tinggi area kena dari tanah. Player yang melompat lebih tinggi dari ini tidak kena.")]
    public float tinggiAreaKena = 3f;
    public float waktuPemulihanAsap = 0.8f;

    [Header("Serangan 1 - Sprite Badan Monster saat Menyembur")]
    public float fpsAsap = 10f;
    [Tooltip("Frame bersiap. Contoh: sprite serangan asap 01, 02")]
    public Sprite[] spriteAsapPersiapan;
    [Tooltip("Frame badan saat menyembur, diputar berulang. Contoh: frame 02")]
    public Sprite[] spriteAsapSembur;
    [Tooltip("Frame akhir. Contoh: sprite serangan asap 08")]
    public Sprite[] spriteAsapAkhir;

    [Header("Serangan 1 - Gambar Semburan (pangkal di kanan = mulut, kepala di kiri)")]
    [Tooltip("Tebal semburan di layar (satuan Unity). 0 = ikut perbandingan gambar.")]
    public float tebalSemburan = 1.6f;
    [Tooltip("Lama semburan memanjang dari mulut.")]
    public float durasiMasukSemburan = 0.25f;
    [Tooltip("Lama semburan memudar di akhir.")]
    public float durasiKeluarSemburan = 0.35f;
    public float fpsSemburan = 10f;
    [Tooltip("Boleh dikosongkan kalau hanya punya 1 gambar. Gambar 1 frame cukup diisi di Loop saja.")]
    public Sprite[] spriteSemburanMuncul;
    [Tooltip("Isi gambar semburan (1 atau lebih frame).")]
    public Sprite[] spriteSemburanLoop;
    public Sprite[] spriteSemburanHilang;
    [Tooltip("Harus lebih besar dari lapisan background dan monster.")]
    public int urutanLapisanSemburan = 7;


    [Header("Serangan 2 - Pukul Tanah (Api Menjalar)")]
    public GameObject prefabGelombangApi;
    [Tooltip("Objek kosong di tanah, di depan monster (kiri), tempat gelombang muncul.")]
    public Transform titikGelombang;
    [Tooltip("Detik sejak animasi pukul mulai, saat tiap gelombang muncul (frame 03, 08, 13 pada 10 fps = 0.2, 0.7, 1.2).")]
    public float[] waktuGelombang = new float[] { 0.2f, 0.7f, 1.2f };
    [Tooltip("Total lama animasi pukul (15 frame pada 10 fps = 1.5).")]
    public float durasiPukulTotal = 1.5f;
    public float waktuPemulihanPukul = 0.8f;

    [Header("Serangan 3 - Panggil Tiny")]
    public GameObject prefabTiny;
    [Tooltip("Objek kosong di tanah, di depan monster (kiri), tempat Tiny muncul.")]
    public Transform titikMunculTiny;
    public int jumlahTiny = 3;
    public float jedaMunculTiny = 1.5f;
    [Tooltip("Detik dari awal animasi panggil sampai Tiny pertama muncul.")]
    public float waktuSebelumTinyPertama = 0.5f;
    public float waktuPemulihanPanggil = 1f;

    [Header("Setelah Mati")]
    [Tooltip("Isi lebih dari 0 kalau mayat monster mau hilang setelah sekian detik. Biarkan 0 supaya tetap ada.")]
    public float hilangSetelahMati = 0f;

    [Header("Kunci Posisi")]
    [Tooltip("Monster tidak boleh berjalan. Kalau dicentang, posisi monster dikembalikan ke tempat awalnya setiap frame, walaupun animasi atau script lain mencoba menggesernya.")]
    public bool kunciPosisi = true;

    [Header("Bantuan Cek Masalah")]
    [Tooltip("Tulis langkah serangan ke Console. Matikan kalau sudah beres.")]
    public bool tampilkanLog = true;

    [Header("Kejadian (Inspector)")]
    public UnityEvent saatMulai;
    public UnityEvent saatMati;

    private Animator anim;
    private SpriteRenderer spriteRenderer;
    private Collider2D kolider;
    private Camera kamera;
    private KameraIkut kameraIkut;
    private Transform player;
    private NyawaPlayer nyawaPlayer;
    private GameObject dinding;
    private bool sudahMulai;
    private bool sudahMati;
    private Vector3 posisiAwal;

    // Dibaca BarDarahMonster
    public bool SudahMulai { get { return sudahMulai; } }
    public bool SudahMati { get { return sudahMati; } }

    void Start()
    {
        posisiAwal = transform.position;

        // Penjaga kesalahan setup: komponen ini membuat monster berjalan / hilang sendiri
        if (GetComponent<GelombangApi>() != null)
            Debug.LogError("MonsterApi: objek Monster Api TIDAK boleh punya komponen 'Gelombang Api'. Komponen itu membuat monster berjalan dan hilang setelah 6 detik. Hapus komponennya dari objek ini (prefab GelombangApi jangan disentuh).");
        if (GetComponent<TinyAI>() != null)
            Debug.LogError("MonsterApi: objek Monster Api TIDAK boleh punya komponen 'Tiny AI'. Komponen itu membuat monster mengejar Player dan terhapus saat pertarungan mulai. Hapus komponennya.");
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        kolider = GetComponent<Collider2D>();
        kamera = Camera.main;
        if (kamera != null) kameraIkut = kamera.GetComponent<KameraIkut>();
        nyawaSekarang = nyawaMax;

        GameObject obyekPlayer = GameObject.FindGameObjectWithTag("Player");
        if (obyekPlayer != null)
        {
            player = obyekPlayer.transform;
            nyawaPlayer = obyekPlayer.GetComponent<NyawaPlayer>();
        }
        else
        {
            Debug.LogError("MonsterApi: objek ber-tag 'Player' tidak ditemukan.");
        }

        MainkanState(namaStateIdle);
    }

    void LateUpdate()
    {
        // LateUpdate jalan setelah Animator, jadi posisi dari animasi ikut dikembalikan
        if (kunciPosisi) transform.position = posisiAwal;
    }

    void Update()
    {
        if (sudahMulai || sudahMati || kamera == null || player == null) return;

        if (mulaiSaatPlayerMasukArena)
        {
            if (player.position.x >= BatasKiriArena() + jarakMasukArena) Mulai();
        }
    }

    // Bisa dipanggil dari script lain (misalnya setelah dialog selesai)
    public void Mulai()
    {
        if (sudahMulai || sudahMati) return;
        sudahMulai = true;
        Log("Pertarungan dimulai.");

        if (matikanSpawnerTiny) MatikanSpawnerTiny();

        BuatDinding();
        StartCoroutine(KunciKamera());
        saatMulai.Invoke();
        StartCoroutine(LoopSerangan());
    }

    void MatikanSpawnerTiny()
    {
        MonsterSpawner[] spawner = FindObjectsByType<MonsterSpawner>(FindObjectsSortMode.None);
        foreach (MonsterSpawner s in spawner) s.enabled = false;

        TinyAI[] tiny = FindObjectsByType<TinyAI>(FindObjectsSortMode.None);
        foreach (TinyAI t in tiny) Destroy(t.gameObject);

        Log("Spawner Tiny dimatikan (" + spawner.Length + "), Tiny lama dihapus (" + tiny.Length + ").");
    }

    IEnumerator LoopSerangan()
    {
        yield return new WaitForSeconds(jedaSebelumSerangan);

        while (!sudahMati)
        {
            if (PlayerMati()) yield break;

            yield return StartCoroutine(SeranganAsap());
            yield return new WaitForSeconds(jedaAntarSerangan);
            if (sudahMati || PlayerMati()) yield break;

            yield return StartCoroutine(SeranganPukulTanah());
            yield return new WaitForSeconds(jedaAntarSerangan);
            if (sudahMati || PlayerMati()) yield break;

            yield return StartCoroutine(SeranganPanggilTiny());
            yield return new WaitForSeconds(jedaAntarSerangan);
        }
    }

    // ---------- Serangan 1: Asap (disembur sekali ke posisi Player) ----------
    private GameObject semburanAktif;
    private Vector3 sasaranTerakhir;

    IEnumerator SeranganAsap()
    {
        Log("Serangan: ASAP");
        float durasiTotal = tundaTickPertama + jumlahTickAsap * jedaTickAsap;

        bool animasiKode = (spriteAsapPersiapan != null && spriteAsapPersiapan.Length > 0) ||
                           (spriteAsapSembur != null && spriteAsapSembur.Length > 0);

        if (animasiKode)
        {
            if (anim != null) anim.enabled = false;
            yield return StartCoroutine(MainkanSprite(spriteAsapPersiapan, waktuPersiapanAsap, false));
            StartCoroutine(MainkanSprite(spriteAsapSembur, durasiTotal, true));
        }
        else
        {
            MainkanState(namaStateAsap);
            yield return new WaitForSeconds(waktuPersiapanAsap);
        }

        // Arah semburan dikunci ke posisi Player saat serangan mulai
        Vector3 mulut = titikMulut != null ? titikMulut.position : transform.position + new Vector3(-1.5f, 1.5f, 0f);
        Vector3 sasaran = HitungSasaranSemburan(mulut);
        sasaranTerakhir = sasaran;
        Log("Semburan dari " + mulut + " ke " + sasaran);
        StartCoroutine(MainkanSemburan(mulut, sasaran, durasiTotal));

        yield return new WaitForSeconds(tundaTickPertama);

        for (int i = 0; i < jumlahTickAsap; i++)
        {
            if (sudahMati || PlayerMati()) yield break;

            if (PlayerDiAreaSemburan(sasaran) && nyawaPlayer != null)
            {
                Log("Tick asap " + (i + 1) + " mengenai Player.");
                nyawaPlayer.TerimaDamage(damagePerTickAsap);
            }
            yield return new WaitForSeconds(jedaTickAsap);
        }

        if (animasiKode)
        {
            yield return StartCoroutine(MainkanSprite(spriteAsapAkhir, waktuPemulihanAsap, false));
        }
        else
        {
            yield return new WaitForSeconds(waktuPemulihanAsap);
        }

        KembaliIdle();
    }

    // Titik di tanah tempat Player berdiri (tidak boleh lebih kanan dari monster atau lebih kiri dari arena)
    Vector3 HitungSasaranSemburan(Vector3 mulut)
    {
        float x = player != null ? player.position.x : mulut.x - 5f;
        float batasKiri = kamera != null ? BatasKiriArena() : x - 100f;
        x = Mathf.Clamp(x, batasKiri, mulut.x - 1f);

        float y = mulut.y - 2f;
        if (player != null)
        {
            Collider2D kp = player.GetComponent<Collider2D>();
            y = kp != null ? kp.bounds.min.y : player.position.y - 0.8f;
        }
        return new Vector3(x, y, 0f);
    }

    bool PlayerDiAreaSemburan(Vector3 sasaran)
    {
        if (player == null) return false;
        bool dalamLebar = Mathf.Abs(player.position.x - sasaran.x) <= radiusAreaKena;
        bool dalamTinggi = player.position.y <= sasaran.y + tinggiAreaKena;
        return dalamLebar && dalamTinggi;
    }

    Sprite SpritePertamaSemburan()
    {
        Sprite[][] semua = { spriteSemburanLoop, spriteSemburanMuncul, spriteSemburanHilang };
        foreach (Sprite[] daftar in semua)
        {
            if (daftar == null) continue;
            foreach (Sprite sp in daftar) if (sp != null) return sp;
        }
        return null;
    }

    float DurasiSemburan(Sprite[] daftar)
    {
        if (daftar == null || daftar.Length == 0 || fpsSemburan <= 0f) return 0f;
        return daftar.Length / fpsSemburan;
    }

    void TampilkanSemburan(SpriteRenderer sr, Sprite[] daftar, float t, bool ulang)
    {
        if (daftar == null || daftar.Length == 0) return;
        int indeks = Mathf.FloorToInt(t * fpsSemburan);
        indeks = ulang ? indeks % daftar.Length : Mathf.Clamp(indeks, 0, daftar.Length - 1);
        if (daftar[indeks] != null) sr.sprite = daftar[indeks];
    }

    // Gambar semburan: pangkal (kanan gambar) tepat di mulut, diputar dan ditarik sampai titik sasaran di tanah
    IEnumerator MainkanSemburan(Vector3 mulut, Vector3 sasaran, float total)
    {
        Sprite pertama = SpritePertamaSemburan();
        if (pertama == null) yield break;

        Vector3 arahVec = sasaran - mulut;
        float panjang = arahVec.magnitude;
        if (panjang < 0.1f) yield break;

        // Gambar menghadap kiri: sumbu -X lokal harus menunjuk ke sasaran
        float sudut = Mathf.Atan2(-arahVec.y, -arahVec.x) * Mathf.Rad2Deg;

        GameObject induk = new GameObject("SemburanAsap");
        induk.transform.position = mulut;
        induk.transform.rotation = Quaternion.Euler(0f, 0f, sudut);
        semburanAktif = induk;

        GameObject anak = new GameObject("Gambar");
        anak.transform.SetParent(induk.transform, false);
        SpriteRenderer sr = anak.AddComponent<SpriteRenderer>();
        sr.sortingOrder = urutanLapisanSemburan;
        sr.sprite = pertama;

        float lebar = pertama.bounds.size.x;
        float tinggiGambar = pertama.bounds.size.y;
        float skalaXPenuh = lebar > 0.0001f ? panjang / lebar : 1f;
        float skalaYDasar = (tebalSemburan > 0f && tinggiGambar > 0.0001f) ? tebalSemburan / tinggiGambar : skalaXPenuh;

        float dMuncul = DurasiSemburan(spriteSemburanMuncul);
        float dHilang = DurasiSemburan(spriteSemburanHilang);
        float mulaiHilang = Mathf.Max(dMuncul, total - dHilang);

        float w = 0f;
        while (w < total)
        {
            float masuk = durasiMasukSemburan > 0.01f ? Mathf.Clamp01(w / durasiMasukSemburan) : 1f;
            float keluar = durasiKeluarSemburan > 0.01f ? Mathf.Clamp01((total - w) / durasiKeluarSemburan) : 1f;

            // Memanjang dari mulut, sedikit berdenyut, lalu memudar
            float sx = skalaXPenuh * Mathf.SmoothStep(0f, 1f, masuk);
            float sy = skalaYDasar * (1f + 0.06f * Mathf.Sin(w * 25f));
            anak.transform.localScale = new Vector3(sx, sy, 1f);
            anak.transform.localPosition = new Vector3(-pertama.bounds.max.x * sx, -pertama.bounds.center.y * sy, 0f);
            sr.color = new Color(1f, 1f, 1f, Mathf.Min(keluar, Mathf.Max(0.2f, masuk)));

            if (w < dMuncul) TampilkanSemburan(sr, spriteSemburanMuncul, w, false);
            else if (w < mulaiHilang) TampilkanSemburan(sr, spriteSemburanLoop, w - dMuncul, true);
            else TampilkanSemburan(sr, spriteSemburanHilang, w - mulaiHilang, false);

            w += Time.deltaTime;
            yield return null;
        }

        Destroy(induk);
        if (semburanAktif == induk) semburanAktif = null;
    }

    // Memutar daftar sprite langsung di SpriteRenderer (Animator harus dimatikan dulu)
    IEnumerator MainkanSprite(Sprite[] daftar, float durasi, bool ulang)
    {
        if (daftar == null || daftar.Length == 0 || spriteRenderer == null)
        {
            if (durasi > 0f) yield return new WaitForSeconds(durasi);
            yield break;
        }

        float t = 0f;
        while (t < durasi)
        {
            int indeks = Mathf.FloorToInt(t * fpsAsap);
            indeks = ulang ? indeks % daftar.Length : Mathf.Min(indeks, daftar.Length - 1);
            if (daftar[indeks] != null) spriteRenderer.sprite = daftar[indeks];
            t += Time.deltaTime;
            yield return null;
        }
    }

    // ---------- Serangan 2: Pukul tanah ----------
    IEnumerator SeranganPukulTanah()
    {
        Log("Serangan: PUKUL TANAH");
        MainkanState(namaStatePukul);

        float sudahBerjalan = 0f;
        for (int i = 0; i < waktuGelombang.Length; i++)
        {
            float tunggu = waktuGelombang[i] - sudahBerjalan;
            if (tunggu > 0f)
            {
                yield return new WaitForSeconds(tunggu);
                sudahBerjalan += tunggu;
            }
            if (sudahMati) yield break;
            MunculkanGelombang();
        }

        float sisa = durasiPukulTotal - sudahBerjalan;
        if (sisa > 0f) yield return new WaitForSeconds(sisa);
        yield return new WaitForSeconds(waktuPemulihanPukul);

        KembaliIdle();
    }

    void MunculkanGelombang()
    {
        if (prefabGelombangApi == null)
        {
            Debug.LogWarning("MonsterApi: Prefab Gelombang Api belum diisi.");
            return;
        }

        Vector3 posisi = titikGelombang != null ? titikGelombang.position : transform.position;
        GameObject baru = Instantiate(prefabGelombangApi, posisi, Quaternion.identity);
        Log("Gelombang api dimunculkan di " + posisi);

        GelombangApi gelombang = baru.GetComponent<GelombangApi>();
        if (gelombang != null)
        {
            int arah = (player != null && player.position.x > transform.position.x) ? 1 : -1;
            gelombang.Atur(arah);
        }
        else
        {
            Debug.LogWarning("MonsterApi: prefab gelombang tidak punya komponen GelombangApi.");
        }
    }

    // ---------- Serangan 3: Panggil Tiny ----------
    IEnumerator SeranganPanggilTiny()
    {
        Log("Serangan: PANGGIL TINY");
        MainkanState(namaStatePanggil);
        yield return new WaitForSeconds(waktuSebelumTinyPertama);

        for (int i = 0; i < jumlahTiny; i++)
        {
            if (sudahMati || PlayerMati()) yield break;

            MunculkanTiny();
            if (i < jumlahTiny - 1) yield return new WaitForSeconds(jedaMunculTiny);
        }

        yield return new WaitForSeconds(waktuPemulihanPanggil);
        KembaliIdle();
    }

    void MunculkanTiny()
    {
        if (prefabTiny == null)
        {
            Debug.LogWarning("MonsterApi: Prefab Tiny belum diisi.");
            return;
        }

        Vector3 posisi = titikMunculTiny != null ? titikMunculTiny.position : transform.position + new Vector3(-2f, 0f, 0f);
        Instantiate(prefabTiny, posisi, Quaternion.identity);
        Log("Tiny dimunculkan di " + posisi);
    }

    // ---------- Terkena peluru ----------
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!sudahMulai || sudahMati) return;
        if (other.GetComponent<GerakPeluru>() == null) return;

        TerimaDamage(damagePeluru);
    }

    public void TerimaDamage(int damage)
    {
        if (sudahMati) return;

        nyawaSekarang -= damage;
        if (nyawaSekarang <= 0)
        {
            nyawaSekarang = 0;
            Mati();
        }
        else
        {
            StartCoroutine(Kedip());
        }
    }

    IEnumerator Kedip()
    {
        if (spriteRenderer == null) yield break;
        spriteRenderer.color = new Color(1f, 0.55f, 0.55f, 1f);
        yield return new WaitForSeconds(0.08f);
        if (!sudahMati) spriteRenderer.color = Color.white;
    }

    // ---------- Mati ----------
    void Mati()
    {
        sudahMati = true;
        StopAllCoroutines();
        Log("Monster mati.");

        if (spriteRenderer != null) spriteRenderer.color = Color.white;
        if (kolider != null) kolider.enabled = false;
        if (semburanAktif != null) Destroy(semburanAktif);

        MainkanState(namaStateMati);
        HapusDinding();
        if (kameraIkut != null) kameraIkut.enabled = true; // kamera kembali mengikuti Player
        saatMati.Invoke();

        if (hilangSetelahMati > 0f) Destroy(gameObject, 2f + hilangSetelahMati);
    }

    // ---------- Arena: kamera & dinding ----------
    float PosisiKameraArena()
    {
        if (pakaiBatasKananKameraIkut && kameraIkut != null) return kameraIkut.batasKanan;
        return kameraArenaX;
    }

    float BatasKiriArena()
    {
        return PosisiKameraArena() - kamera.orthographicSize * kamera.aspect;
    }

    IEnumerator KunciKamera()
    {
        if (kamera == null) yield break;
        if (kameraIkut != null) kameraIkut.enabled = false;

        float awal = kamera.transform.position.x;
        float tujuan = PosisiKameraArena();
        float t = 0f;
        float lama = Mathf.Max(0.01f, durasiGeserKamera);

        while (t < lama)
        {
            t += Time.deltaTime;
            float f = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / lama));
            Vector3 p = kamera.transform.position;
            kamera.transform.position = new Vector3(Mathf.Lerp(awal, tujuan, f), p.y, p.z);
            yield return null;
        }

        Vector3 akhir = kamera.transform.position;
        kamera.transform.position = new Vector3(tujuan, akhir.y, akhir.z);
        Log("Kamera dikunci di x = " + tujuan);
    }

    void BuatDinding()
    {
        if (dinding != null || kamera == null) return;

        dinding = new GameObject("DindingKiriPertarungan");
        BoxCollider2D kotak = dinding.AddComponent<BoxCollider2D>();
        kotak.size = new Vector2(1f, 60f);
        float x = BatasKiriArena() + marginDindingKiri - 0.5f;
        dinding.transform.position = new Vector3(x, kamera.transform.position.y, 0f);
        Log("Dinding kiri arena di x = " + x);
    }

    void HapusDinding()
    {
        if (dinding != null) Destroy(dinding);
        dinding = null;
    }

    void OnDestroy()
    {
        HapusDinding();
        if (semburanAktif != null) Destroy(semburanAktif);
    }

    // ---------- Pembantu ----------
    bool PlayerMati()
    {
        return nyawaPlayer != null && nyawaPlayer.nyawaSekarang <= 0;
    }

    void KembaliIdle()
    {
        if (sudahMati) return;
        MainkanState(namaStateIdle);
    }

    // Memutar state Animator berdasarkan nama (tanpa Trigger / panah transisi)
    void MainkanState(string nama)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return;

        anim.enabled = true;
        int hash = Animator.StringToHash(nama);
        if (anim.HasState(0, hash)) anim.Play(hash, 0, 0f);
        else Debug.LogWarning("MonsterApi: state Animator '" + nama + "' tidak ditemukan. Cek ejaan nama klip.");
    }

    void Log(string pesan)
    {
        if (tampilkanLog) Debug.Log("[MonsterApi] " + pesan);
    }

    void OnDrawGizmosSelected()
    {
        // Kotak merah = area kena semburan asap terakhir (saat Play)
        if (!Application.isPlaying) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(sasaranTerakhir + new Vector3(0f, tinggiAreaKena * 0.5f, 0f), new Vector3(radiusAreaKena * 2f, tinggiAreaKena, 0.1f));
    }
}