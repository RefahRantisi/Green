using UnityEngine;

// Gelombang api yang menjalar di tanah. Dimunculkan oleh MonsterApi.
// Animasi diputar lewat kode (tanpa Animator): muncul -> jalan (berulang) -> hilang.
// Player bisa melompatinya; kalau terkena, Player menerima damage (perisai ikut menahan lewat NyawaPlayer).
public class GelombangApi : MonoBehaviour
{
    [Header("Gerak & Damage")]
    public float kecepatan = 4f;
    public int damage = 10;
    [Tooltip("Total waktu hidup gelombang (detik), termasuk animasi hilang.")]
    public float umur = 6f;

    [Header("Tampilan")]
    [Tooltip("Order in Layer. Harus lebih besar dari background dan lantai agar terlihat.")]
    public int urutanLapisan = 3;

    [Header("Animasi (urutan sprite per fase)")]
    public float fps = 10f;
    [Tooltip("Api muncul. Contoh: sprite 01, 02")]
    public Sprite[] spriteMuncul;
    [Tooltip("Api berjalan, diputar berulang. Contoh: sprite 03, 04, 05")]
    public Sprite[] spriteJalan;
    [Tooltip("Api menghilang. Contoh: sprite 06, 07, 08")]
    public Sprite[] spriteHilang;

    private SpriteRenderer sr;
    private BoxCollider2D kolider;
    private int arah = -1;
    private float waktu;
    private bool sudahKena;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();

        sr.enabled = true;
        sr.color = Color.white;
        sr.sortingOrder = urutanLapisan;
        if (spriteMuncul != null && spriteMuncul.Length > 0 && spriteMuncul[0] != null) sr.sprite = spriteMuncul[0];

        kolider = GetComponent<BoxCollider2D>();
        if (kolider == null) kolider = gameObject.AddComponent<BoxCollider2D>();
        kolider.isTrigger = true;
        kolider.enabled = false; // aktif hanya saat fase jalan

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
    }

    // -1 = ke kiri, 1 = ke kanan (sprite digambar menggulung ke kiri)
    public void Atur(int arahGerak)
    {
        arah = arahGerak >= 0 ? 1 : -1;
        if (sr != null) sr.flipX = (arah > 0);
    }

    void Start()
    {
        Debug.Log("[GelombangApi] muncul di " + transform.position + ", sprite: " + (sr.sprite != null ? sr.sprite.name : "KOSONG"));
    }

    void Update()
    {
        waktu += Time.deltaTime;

        float durasiMuncul = DurasiFase(spriteMuncul);
        float durasiHilang = DurasiFase(spriteHilang);
        float mulaiHilang = Mathf.Max(durasiMuncul, umur - durasiHilang);

        if (waktu >= umur)
        {
            Destroy(gameObject);
            return;
        }

        if (waktu < durasiMuncul)
        {
            // Fase muncul: sudah bergerak, belum melukai
            Pindah();
            Tampilkan(spriteMuncul, waktu, false);
            kolider.enabled = false;
        }
        else if (waktu < mulaiHilang)
        {
            // Fase jalan: berulang dan melukai
            Pindah();
            Tampilkan(spriteJalan, waktu - durasiMuncul, true);
            kolider.enabled = true;
        }
        else
        {
            // Fase hilang: berhenti dan tidak melukai
            Tampilkan(spriteHilang, waktu - mulaiHilang, false);
            kolider.enabled = false;
        }
    }

    void Pindah()
    {
        transform.position += new Vector3(arah * kecepatan * Time.deltaTime, 0f, 0f);
    }

    float DurasiFase(Sprite[] daftar)
    {
        if (daftar == null || daftar.Length == 0 || fps <= 0f) return 0f;
        return daftar.Length / fps;
    }

    void Tampilkan(Sprite[] daftar, float t, bool berulang)
    {
        if (daftar == null || daftar.Length == 0) return;
        int indeks = Mathf.FloorToInt(t * fps);
        if (berulang) indeks = indeks % daftar.Length;
        else indeks = Mathf.Clamp(indeks, 0, daftar.Length - 1);
        if (daftar[indeks] != null) sr.sprite = daftar[indeks];
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (sudahKena) return;
        if (!other.CompareTag("Player")) return;

        NyawaPlayer nyawa = other.GetComponentInParent<NyawaPlayer>();
        if (nyawa == null) return;

        sudahKena = true; // satu gelombang hanya melukai sekali
        nyawa.TerimaDamage(damage);
    }
}