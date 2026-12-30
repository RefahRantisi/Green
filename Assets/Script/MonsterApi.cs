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

    [Header("Serangan 1 - Asap")]
    [Tooltip("Waktu persiapan sebelum asap keluar.")]
    public float waktuPersiapanAsap = 1f;
    public int jumlahTickAsap = 3;
    public float jedaTickAsap = 1f;
    [Tooltip("Damage tiap tick. Kalau Player menahan dengan perisai (F), tiap tick mengurangi 1 bar perisai.")]
    public int damagePerTickAsap = 10;
    [Tooltip("Asap mengenai Player yang ada di depan monster dalam jarak ini.")]
    public float jangkauanAsap = 9f;
    public float waktuPemulihanAsap = 0.8f;
    [Tooltip("OPSIONAL tapi disarankan: supaya asap terlihat selama semua tick, isi tiga daftar sprite di bawah. Kalau kosong, dipakai klip animasi asap biasa.")]
    public float fpsAsap = 10f;
    [Tooltip("Frame bersiap. Contoh: sprite serangan asap 01, 02")]
    public Sprite[] spriteAsapPersiapan;
    [Tooltip("Frame sembur, diputar berulang selama asap. Contoh: sprite serangan asap 04, 05")]
    public Sprite[] spriteAsapSembur;
    [Tooltip("Frame akhir. Contoh: sprite serangan asap 06, 07, 08")]
    public Sprite[] spriteAsapAkhir;

    [Header("Serangan 1 - Efek Semburan Panjang (objek terpisah, bukan badan monster)")]
    [Tooltip("Objek kosong di mulut monster (anak dari Monster Api). Semburan keluar dari sini ke arah kiri.")]
    public Transform titikMulut;
    [Tooltip("Centang supaya panjang semburan & area damage otomatis sampai tepi kiri arena.")]
    public bool jangkauanSampaiTepiArena = true;
    [Tooltip("Tebal semburan di layar (satuan Unity). Isi 0 supaya ketebalan mengikuti perbandingan gambar.")]
    public float tinggiSemburan = 2.5f;
    public float fpsSemburan = 10f;
    [Tooltip("Semburan memanjang. Contoh: frame semburan 01, 02")]
    public Sprite[] spriteSemburanMuncul;
    [Tooltip("Semburan penuh, diputar berulang. Contoh: frame semburan 03, 04")]
    public Sprite[] spriteSemburanLoop;
    [Tooltip("Semburan memudar. Contoh: frame semburan 05, 06")]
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

    void Start()
    {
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

    // ---------- Serangan 1: Asap ----------
    IEnumerator SeranganAsap()
    {
        Log("Serangan: ASAP");
        bool animasiKode = (spriteAsapPersiapan != null && spriteAsapPersiapan.Length > 0) ||
                           (spriteAsapSembur != null && spriteAsapSembur.Length > 0);

        if (animasiKode)
        {
            if (anim != null) anim.enabled = false;
            yield return StartCoroutine(MainkanSprite(spriteAsapPersiapan, waktuPersiapanAsap, false));
            StartCoroutine(MainkanSprite(spriteAsapSembur, jumlahTickAsap * jedaTickAsap, true));
        }
        else
        {
            MainkanState(namaStateAsap);
            yield return new WaitForSeconds(waktuPersiapanAsap);
        }

        StartCoroutine(MainkanSemburan(jumlahTickAsap * jedaTickAsap));

        for (int i = 0; i < jumlahTickAsap; i++)
        {
            if (sudahMati || PlayerMati()) yield break;

            if (PlayerDalamJangkauanAsap() && nyawaPlayer != null)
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

    bool PlayerDalamJangkauanAsap()
    {
        if (player == null) return false;
        float selisih = transform.position.x - player.position.x; // positif = Player di sebelah kiri monster
        return selisih >= 0f && selisih <= JangkauanEfektif();
    }

    float JangkauanEfektif()
    {
        if (jangkauanSampaiTepiArena && kamera != null)
            return Mathf.Max(1f, transform.position.x - BatasKiriArena());
        return jangkauanAsap;
    }

    // ---------- Efek semburan panjang ----------
    private GameObject efekSemburan;
    private SpriteRenderer efekSemburanSR;

    void SiapkanEfekSemburan()
    {
        if (efekSemburan != null) return;

        efekSemburan = new GameObject("EfekSemburanAsap");
        efekSemburan.transform.SetParent(titikMulut != null ? titikMulut : transform, false);
        efekSemburanSR = efekSemburan.AddComponent<SpriteRenderer>();
        efekSemburanSR.sortingOrder = urutanLapisanSemburan;
        efekSemburan.SetActive(false);
    }

    Sprite SpritePertamaSemburan()
    {
        Sprite[][] semua = { spriteSemburanMuncul, spriteSemburanLoop, spriteSemburanHilang };
        foreach (Sprite[] daftar in semua)
        {
            if (daftar == null) continue;
            foreach (Sprite s in daftar) if (s != null) return s;
        }
        return null;
    }

    float DurasiSemburan(Sprite[] daftar)
    {
        if (daftar == null || daftar.Length == 0 || fpsSemburan <= 0f) return 0f;
        return daftar.Length / fpsSemburan;
    }

    void TampilkanSemburan(Sprite[] daftar, float t, bool ulang)
    {
        if (daftar == null || daftar.Length == 0) return;
        int indeks = Mathf.FloorToInt(t * fpsSemburan);
        indeks = ulang ? indeks % daftar.Length : Mathf.Clamp(indeks, 0, daftar.Length - 1);
        if (daftar[indeks] != null) efekSemburanSR.sprite = daftar[indeks];
    }

    // Semburan dipasang di mulut, ujung kanan gambar tepat di mulut, dan ditarik memanjang sampai jangkauan
    IEnumerator MainkanSemburan(float total)
    {
        Sprite pertama = SpritePertamaSemburan();
        if (pertama == null) yield break;

        SiapkanEfekSemburan();

        float lebar = pertama.bounds.size.x;
        float skala = lebar > 0.0001f ? JangkauanEfektif() / lebar : 1f;
        Transform t = efekSemburan.transform;
        float skalaInduk = t.parent != null ? Mathf.Abs(t.parent.lossyScale.x) : 1f;
        if (skalaInduk > 0.0001f) skala /= skalaInduk;

        float skalaY = skala;
        float tinggiGambar = pertama.bounds.size.y;
        if (tinggiSemburan > 0f && tinggiGambar > 0.0001f)
        {
            skalaY = tinggiSemburan / tinggiGambar;
            if (skalaInduk > 0.0001f) skalaY /= skalaInduk;
        }

        t.localScale = new Vector3(skala, skalaY, 1f);
        t.localPosition = new Vector3(-pertama.bounds.max.x * skala, -pertama.bounds.center.y * skalaY, 0f);
        efekSemburanSR.sortingOrder = urutanLapisanSemburan;
        efekSemburan.SetActive(true);
        Log("Semburan dipasang, panjang " + JangkauanEfektif().ToString("0.0") + " satuan.");

        float dMuncul = DurasiSemburan(spriteSemburanMuncul);
        float dHilang = DurasiSemburan(spriteSemburanHilang);
        float mulaiHilang = Mathf.Max(dMuncul, total - dHilang);

        float w = 0f;
        while (w < total)
        {
            if (w < dMuncul) TampilkanSemburan(spriteSemburanMuncul, w, false);
            else if (w < mulaiHilang) TampilkanSemburan(spriteSemburanLoop, w - dMuncul, true);
            else TampilkanSemburan(spriteSemburanHilang, w - mulaiHilang, false);

            w += Time.deltaTime;
            yield return null;
        }

        efekSemburan.SetActive(false);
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
        if (efekSemburan != null) efekSemburan.SetActive(false);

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
        // Garis merah = jangkauan asap ke arah kiri
        Gizmos.color = Color.red;
        Gizmos.DrawLine(transform.position, transform.position + Vector3.left * (Application.isPlaying ? JangkauanEfektif() : jangkauanAsap));
    }
}