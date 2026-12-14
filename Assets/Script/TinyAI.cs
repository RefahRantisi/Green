using UnityEngine;

public class TinyAI : MonoBehaviour
{
    [Header("Statistik Tiny")]
    public int nyawa = 30;
    public int damageKePlayer = 20;
    public float kecepatanJalan = 3f;
    public float jarakDeteksi = 7f;
    public float jarakLompat = 2.5f;
    public float kekuatanLompatX = 5f;
    public float kekuatanLompatY = 8f;

    private Animator anim;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Transform posisiPlayer;
    private bool sudahMelompat = false;

    void Start()
    {
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        GameObject objPlayer = GameObject.FindGameObjectWithTag("Player");
        if (objPlayer != null) posisiPlayer = objPlayer.transform;
    }

    void Update()
    {
        if (posisiPlayer == null || sudahMelompat) return;

        float jarakKePlayer = Vector2.Distance(transform.position, posisiPlayer.position);
        float arahKePlayer = (posisiPlayer.position.x > transform.position.x) ? 1f : -1f;

        // 1. Jika sudah dekat: Lompat menerjang Player
        if (jarakKePlayer <= jarakLompat)
        {
            sudahMelompat = true;
            BalikArah(arahKePlayer);
            anim.SetTrigger("lompat");
            rb.linearVelocity = new Vector2(arahKePlayer * kekuatanLompatX, kekuatanLompatY);
        }
        // 2. Jika masuk jarak deteksi: Jalan mengejar Player
        else if (jarakKePlayer <= jarakDeteksi)
        {
            BalikArah(arahKePlayer);
            rb.linearVelocity = new Vector2(arahKePlayer * kecepatanJalan, rb.linearVelocity.y);
        }
        // 3. Jika Player masih jauh: Jalan pelan ke arah kiri
        else
        {
            BalikArah(-1f);
            rb.linearVelocity = new Vector2(-kecepatanJalan * 0.5f, rb.linearVelocity.y);
        }
    }

    void BalikArah(float arahX)
    {
        spriteRenderer.flipX = (arahX < 0);
    }

    // Saat tubuh Tiny menabrak Player
    void OnCollisionEnter2D(Collision2D tabrakan)
    {
        if (tabrakan.gameObject.CompareTag("Player"))
        {
            // Berikan damage & picu efek berkedip pada Player
            NyawaPlayer nyawaPlayer = tabrakan.gameObject.GetComponent<NyawaPlayer>();
            if (nyawaPlayer != null)
            {
                nyawaPlayer.TerimaDamage(damageKePlayer);
            }

            // Tiny langsung menghilang tanpa animasi
            Destroy(gameObject);
        }
        // Jika lompatan meleset menyentuh tanah, izinkan jalan/lompat lagi
        else if (sudahMelompat && tabrakan.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            sudahMelompat = false;
        }
    }

    // Saat Tiny tertembak peluru Player
    void OnTriggerEnter2D(Collider2D sensor)
    {
        if (sensor.GetComponent<GerakPeluru>() != null)
        {
            nyawa -= 35;
            if (nyawa <= 0)
            {
                // Tiny langsung menghilang saat kena hit peluru
                Destroy(gameObject);
            }
        }
    }
}
