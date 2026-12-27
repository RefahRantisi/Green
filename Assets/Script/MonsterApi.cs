using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Monster Api (mini boss). Tiga serangan berurutan tetap:
//   1. Asap       : menyembur beberapa detik, dihitung sebagai beberapa "tick" damage
//   2. Pukul tanah: memukul 3 kali, tiap pukulan memunculkan 1 gelombang api (GelombangApi)
//   3. Panggil Tiny: memunculkan beberapa Tiny berjarak beberapa detik
// lalu mengulang dari awal. Bertarung dimulai saat monster masuk layar, dan Player tidak bisa mundur
// (dinding tak terlihat di tepi kiri layar yang ikut maju bersama kamera).
//
// Parameter Animator (semua bertipe Trigger): asap, pukul, panggil, mati
public class MonsterApi : MonoBehaviour
{
    [Header("Statistik")]
    public int nyawaMax = 300;
    public int nyawaSekarang;
    [Tooltip("Damage dari 1 peluru Player (sama dengan damage peluru ke Tiny).")]
    public int damagePeluru = 35;

    [Header("Mulai Bertarung (Teritori)")]
    public bool mulaiOtomatisSaatMasukLayar = true;
    [Tooltip("Posisi monster di layar (0 = kiri, 1 = kanan). Pertarungan mulai saat monster sudah sekiri ini.")]
    [Range(0.3f, 1f)] public float batasMasukLayar = 0.9f;
    [Tooltip("Seberapa jauh dinding tak terlihat masuk ke dalam layar dari tepi kiri.")]
    public float marginDindingKiri = 0.3f;
    public float jedaSebelumSerangan = 1.5f;
    public float jedaAntarSerangan = 6f;

    [Header("Serangan 1 - Asap")]
    [Tooltip("Waktu persiapan sebelum asap keluar (frame bersiap pada animasi).")]
    public float waktuPersiapanAsap = 1f;
    public int jumlahTickAsap = 3;
    public float jedaTickAsap = 1f;
    [Tooltip("Damage tiap tick. Kalau Player menahan dengan perisai (F), tiap tick mengurangi 1 bar perisai.")]
    public int damagePerTickAsap = 10;
    [Tooltip("Asap mengenai Player yang ada di depan monster dalam jarak ini.")]
    public float jangkauanAsap = 9f;
    public float waktuPemulihanAsap = 0.8f;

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
    [Tooltip("Detik dari awal animasi panggil sampai Tiny pertama muncul (frame ke-4 pada 10 fps = 0.3).")]
    public float waktuSebelumTinyPertama = 0.5f;
    public float waktuPemulihanPanggil = 1f;

    [Header("Setelah Mati")]
    [Tooltip("Lama animasi mati (10 frame pada 10 fps = 1). Setelah itu monster tetap terlihat sebagai abu.")]
    public float durasiMati = 1f;
    [Tooltip("Isi lebih dari 0 kalau mayat monster mau hilang setelah sekian detik. Biarkan 0 supaya tetap ada.")]
    public float hilangSetelahMati = 0f;

    [Header("Kejadian (Inspector)")]
    public UnityEvent saatMulai;
    public UnityEvent saatMati;

    private Animator anim;
    private SpriteRenderer spriteRenderer;
    private Collider2D kolider;
    private Camera kamera;
    private Transform player;
    private NyawaPlayer nyawaPlayer;
    private HashSet<string> parameterAnimator;
    private GameObject dinding;
    private bool sudahMulai;
    private bool sudahMati;

    void Start()
    {
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        kolider = GetComponent<Collider2D>();
        kamera = Camera.main;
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
    }

    void Update()
    {
        if (sudahMulai || sudahMati || !mulaiOtomatisSaatMasukLayar || kamera == null) return;

        float x = kamera.WorldToViewportPoint(transform.position).x;
        if (x >= 0f && x <= batasMasukLayar) Mulai();
    }

    void LateUpdate()
    {
        // Dinding kiri hanya boleh maju bersama kamera, tidak pernah mundur
        if (dinding == null || kamera == null) return;
        float xBaru = BatasKiriKamera() + marginDindingKiri - 0.5f;
        if (xBaru > dinding.transform.position.x)
        {
            dinding.transform.position = new Vector3(xBaru, kamera.transform.position.y, 0f);
        }
    }

    // Bisa dipanggil dari script lain (misalnya setelah dialog selesai)
    public void Mulai()
    {
        if (sudahMulai || sudahMati) return;
        sudahMulai = true;

        BuatDinding();
        saatMulai.Invoke();
        StartCoroutine(LoopSerangan());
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
        AturTrigger("asap");
        yield return new WaitForSeconds(waktuPersiapanAsap);

        for (int i = 0; i < jumlahTickAsap; i++)
        {
            if (sudahMati || PlayerMati()) yield break;

            if (PlayerDalamJangkauanAsap() && nyawaPlayer != null)
            {
                nyawaPlayer.TerimaDamage(damagePerTickAsap);
            }
            yield return new WaitForSeconds(jedaTickAsap);
        }

        yield return new WaitForSeconds(waktuPemulihanAsap);
    }

    bool PlayerDalamJangkauanAsap()
    {
        if (player == null) return false;
        float selisih = transform.position.x - player.position.x; // positif = Player di sebelah kiri monster
        return selisih >= 0f && selisih <= jangkauanAsap;
    }

    // ---------- Serangan 2: Pukul tanah ----------
    IEnumerator SeranganPukulTanah()
    {
        AturTrigger("pukul");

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

        GelombangApi gelombang = baru.GetComponent<GelombangApi>();
        if (gelombang != null)
        {
            int arah = (player != null && player.position.x > transform.position.x) ? 1 : -1;
            gelombang.Atur(arah);
        }
    }

    // ---------- Serangan 3: Panggil Tiny ----------
    IEnumerator SeranganPanggilTiny()
    {
        AturTrigger("panggil");
        yield return new WaitForSeconds(waktuSebelumTinyPertama);

        for (int i = 0; i < jumlahTiny; i++)
        {
            if (sudahMati || PlayerMati()) yield break;

            MunculkanTiny();
            if (i < jumlahTiny - 1) yield return new WaitForSeconds(jedaMunculTiny);
        }

        yield return new WaitForSeconds(waktuPemulihanPanggil);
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

        if (spriteRenderer != null) spriteRenderer.color = Color.white;
        if (kolider != null) kolider.enabled = false;

        AturTrigger("mati");
        HapusDinding();
        saatMati.Invoke();

        if (hilangSetelahMati > 0f) Destroy(gameObject, durasiMati + hilangSetelahMati);
    }

    // ---------- Dinding kiri ----------
    float BatasKiriKamera()
    {
        return kamera.transform.position.x - kamera.orthographicSize * kamera.aspect;
    }

    void BuatDinding()
    {
        if (dinding != null || kamera == null) return;

        dinding = new GameObject("DindingKiriPertarungan");
        BoxCollider2D kotak = dinding.AddComponent<BoxCollider2D>();
        kotak.size = new Vector2(1f, 60f);
        dinding.transform.position = new Vector3(BatasKiriKamera() + marginDindingKiri - 0.5f, kamera.transform.position.y, 0f);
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

    // Aman dipakai walau parameter belum dibuat di Animator (hanya memberi peringatan)
    void AturTrigger(string nama)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return;

        if (parameterAnimator == null)
        {
            parameterAnimator = new HashSet<string>();
            foreach (AnimatorControllerParameter p in anim.parameters) parameterAnimator.Add(p.name);
        }

        if (parameterAnimator.Contains(nama)) anim.SetTrigger(nama);
        else Debug.LogWarning("MonsterApi: parameter Trigger '" + nama + "' belum ada di Animator.");
    }

    void OnDrawGizmosSelected()
    {
        // Garis merah = jangkauan asap ke arah kiri
        Gizmos.color = Color.red;
        Gizmos.DrawLine(transform.position, transform.position + Vector3.left * jangkauanAsap);
    }
}