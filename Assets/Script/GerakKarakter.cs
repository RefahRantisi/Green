using UnityEngine;
using UnityEngine.InputSystem;

public class GerakKarakter : MonoBehaviour
{
    [Header("Pengaturan Gerak & Lompat")]
    public float kecepatan = 5f;
    public float kekuatanLompat = 14f;

    [Header("Pengaturan Pistol & Tembak")]
    public float durasiTembakPistol = 0.25f;
    public GameObject prefabPeluru;
    public Transform titikTembak;
    public float tinggiTembakJongkok = -0.35f;
    private float sisaWaktuSerang = 0f;

    [Header("Deteksi Tanah")]
    public Transform cekTanah;
    public float radiusCek = 0.25f;
    public LayerMask layerTanah;

    private Animator anim;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;

    private bool diTanah;
    private bool pakaiPistol = false;
    private bool sedangMerunduk = false;
    private bool sedangPerisai = false;

    private float posisiXTitikTembakAwal;
    private float posisiYTitikTembakAwal;

    void Start()
    {
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();

        if (titikTembak != null)
        {
            posisiXTitikTembakAwal = Mathf.Abs(titikTembak.localPosition.x);
            posisiYTitikTembakAwal = titikTembak.localPosition.y;
        }

        AturLayerSenjata();
    }

    void Update()
    {
        diTanah = Physics2D.OverlapCircle(cekTanah.position, radiusCek, layerTanah);

        // 1. Cek Tombol Perisai
        bool tahanPerisai = false;
        if (sisaWaktuSerang <= 0f && diTanah)
        {
            if (Mouse.current != null && Mouse.current.rightButton.isPressed) tahanPerisai = true;
            if (Keyboard.current != null && Keyboard.current.fKey.isPressed) tahanPerisai = true;
        }

        if (tahanPerisai != sedangPerisai)
        {
            sedangPerisai = tahanPerisai;
            anim.SetLayerWeight(2, sedangPerisai ? 1f : 0f);
            if (sedangPerisai) anim.Play("shield", 2, 0f);
        }

        if (sedangPerisai)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            anim.SetBool("isWalking", false);
            anim.SetBool("isJumping", false);
            anim.SetBool("isCrouching", false);

            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) BalikArah(-1f);
                else if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) BalikArah(1f);
            }
            return;
        }

        // 2. SELALU baca status jongkok (S) terlebih dahulu agar tidak ter-reset saat menembak!
        bool tahanMerunduk = false;
        if (Keyboard.current != null && (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) && diTanah)
        {
            tahanMerunduk = true;
        }
        sedangMerunduk = tahanMerunduk;
        anim.SetBool("isCrouching", sedangMerunduk);

        if (titikTembak != null)
        {
            float targetY = sedangMerunduk ? (posisiYTitikTembakAwal + tinggiTembakJongkok) : posisiYTitikTembakAwal;
            titikTembak.localPosition = new Vector3(titikTembak.localPosition.x, targetY, 0f);
        }

        // 3. Tombol Ganti Mode (Q)
        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame && sisaWaktuSerang <= 0f)
        {
            pakaiPistol = !pakaiPistol;
            AturLayerSenjata();
        }

        // 4. Kunci gerakan horizontal saat sedang menembak (tapi status jongkok di atas tetap terjaga)
        if (sisaWaktuSerang > 0f)
        {
            sisaWaktuSerang -= Time.deltaTime;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            anim.SetBool("isWalking", false);
            return;
        }

        float gerakX = 0f;
        bool tombolLompatDitekan = false;
        bool tombolTembakDitekan = false;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) gerakX = -1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) gerakX = 1f;

            if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame)
            {
                tombolLompatDitekan = true;
            }

            if (Keyboard.current.jKey.wasPressedThisFrame || Keyboard.current.kKey.wasPressedThisFrame)
            {
                tombolTembakDitekan = true;
            }
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            tombolTembakDitekan = true;
        }

        // 5. Jalankan Tembakan Pistol
        if (tombolTembakDitekan && pakaiPistol)
        {
            anim.SetTrigger("attack");
            sisaWaktuSerang = durasiTembakPistol;
            TembakPeluru();

            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            anim.SetBool("isWalking", false);
            return;
        }

        // 6. Jika sedang merunduk (dan tidak menembak), diam di tempat
        if (sedangMerunduk)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            anim.SetBool("isWalking", false);
            anim.SetBool("isJumping", false);
            BalikArah(gerakX);
            return;
        }

        // 7. Gerak Horizontal Normal
        rb.linearVelocity = new Vector2(gerakX * kecepatan, rb.linearVelocity.y);

        // 8. Lompat
        if (tombolLompatDitekan && diTanah)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, kekuatanLompat);
        }

        // 9. Update animasi jalan, lompat, dan arah hadap
        anim.SetBool("isJumping", !diTanah);

        if (gerakX != 0)
        {
            anim.SetBool("isWalking", true);
            BalikArah(gerakX);
        }
        else
        {
            anim.SetBool("isWalking", false);
        }
    }

    void BalikArah(float gerakX)
    {
        if (gerakX < 0)
        {
            spriteRenderer.flipX = true;
            if (titikTembak != null)
                titikTembak.localPosition = new Vector3(-posisiXTitikTembakAwal, titikTembak.localPosition.y, 0f);
        }
        else if (gerakX > 0)
        {
            spriteRenderer.flipX = false;
            if (titikTembak != null)
                titikTembak.localPosition = new Vector3(posisiXTitikTembakAwal, titikTembak.localPosition.y, 0f);
        }
    }

    void TembakPeluru()
    {
        if (prefabPeluru == null || titikTembak == null) return;

        GameObject peluruBaru = Instantiate(prefabPeluru, titikTembak.position, Quaternion.identity);
        float arahHadap = spriteRenderer.flipX ? -1f : 1f;

        GerakPeluru scriptPeluru = peluruBaru.GetComponent<GerakPeluru>();
        if (scriptPeluru != null)
        {
            scriptPeluru.Luncurkan(arahHadap);
        }
    }

    void AturLayerSenjata()
    {
        anim.SetLayerWeight(1, pakaiPistol ? 1f : 0f);
    }
}
