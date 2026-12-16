using UnityEngine;
using UnityEngine.InputSystem;

public class GerakKarakter : MonoBehaviour
{
    [Header("Status Item & UI")]
    public bool punyaPerisai = false; // Awalnya terkunci
    public bool punyaSenjata = false; // Awalnya terkunci (agar belum bisa keluarkan pedang/pistol)
    private GameObject panelPetunjukPerisai;

    [Header("Pengaturan Gerak & Lompat")]
    public float kecepatan = 5f;
    public float kekuatanLompat = 14f;

    [Header("Pengaturan Serang")]
    public float durasiSerangPedang = 0.4f;
    public float durasiTembakPistol = 0.25f;
    public GameObject prefabPeluru;
    public Transform titikTembak;
    private float sisaWaktuSerang = 0f;

    [Header("Deteksi Tanah")]
    public Transform cekTanah;
    public float radiusCek = 0.25f;
    public LayerMask layerTanah;

    private Animator anim;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;

    private bool diTanah;
    private int modeSenjata = 0; // 0 = Tangan Kosong, 1 = Pedang, 2 = Pistol
    private bool sedangMerunduk = false;
    private bool sedangPerisai = false;
    private float posisiXTitikTembakAwal;

    void Start()
    {
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();

        if (titikTembak != null)
        {
            posisiXTitikTembakAwal = Mathf.Abs(titikTembak.localPosition.x);
        }

        // MUAT STATUS PERISAI YANG SUDAH DISIMPAN (1 = Punya, 0 = Belum)
        punyaPerisai = PlayerPrefs.GetInt("StatusPunyaPerisai", 0) == 1;

        modeSenjata = 0;
        AturLayerSenjata();
        anim.SetLayerWeight(3, 0f);
    }

    void Update()
    {
        diTanah = Physics2D.OverlapCircle(cekTanah.position, radiusCek, layerTanah);
        Gamepad stik = Gamepad.current;

        // 1. Cek Tombol Perisai (Keyboard F / Klik Kanan ATAU Stik L1 / L2)
        bool tahanPerisai = false;
        if (punyaPerisai && sisaWaktuSerang <= 0f && diTanah)
        {
            if (Mouse.current != null && Mouse.current.rightButton.isPressed) tahanPerisai = true;
            if (Keyboard.current != null && Keyboard.current.fKey.isPressed) tahanPerisai = true;
            if (stik != null && (stik.leftShoulder.isPressed || stik.leftTrigger.isPressed)) tahanPerisai = true;
        }

        if (tahanPerisai != sedangPerisai)
        {
            sedangPerisai = tahanPerisai;
            anim.SetLayerWeight(3, sedangPerisai ? 1f : 0f);

            if (sedangPerisai)
            {
                anim.Play("shield", 3, 0f);
            }
        }

        // Jika sedang menahan perisai, kunci jalan & lompat tapi tetap boleh menoleh kiri/kanan
        if (sedangPerisai)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            anim.SetBool("isWalking", false);
            anim.SetBool("isJumping", false);

            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) BalikArah(-1f);
                else if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) BalikArah(1f);
            }
            if (stik != null)
            {
                float stikX = stik.leftStick.x.ReadValue();
                if (stikX < -0.2f || stik.dpad.left.isPressed) BalikArah(-1f);
                else if (stikX > 0.2f || stik.dpad.right.isPressed) BalikArah(1f);
            }
            return;
        }

        // 2. Ganti Senjata (Keyboard Q/E ATAU Stik Segitiga/R1 & Bulat)
        if (punyaSenjata && sisaWaktuSerang <= 0f)
        {
            if (Keyboard.current != null)
            {
                if (Keyboard.current.qKey.wasPressedThisFrame)
                {
                    modeSenjata = (modeSenjata == 1) ? 2 : 1;
                    AturLayerSenjata();
                }

                if (Keyboard.current.eKey.wasPressedThisFrame)
                {
                    modeSenjata = 0;
                    AturLayerSenjata();
                }
            }

            if (stik != null)
            {
                if (stik.buttonNorth.wasPressedThisFrame || stik.rightShoulder.wasPressedThisFrame)
                {
                    modeSenjata = (modeSenjata == 1) ? 2 : 1;
                    AturLayerSenjata();
                }

                if (stik.buttonEast.wasPressedThisFrame)
                {
                    modeSenjata = 0;
                    AturLayerSenjata();
                }
            }
        }

        // 3. Kunci gerakan jika sedang mengayunkan pedang atau menembak
        if (sisaWaktuSerang > 0f)
        {
            sisaWaktuSerang -= Time.deltaTime;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            anim.SetBool("isWalking", false);
            return;
        }

        float gerakX = 0f;
        bool tombolLompatDitekan = false;
        bool tombolSerangDitekan = false;
        bool tahanMerunduk = false;

        // Baca Input Keyboard
        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) gerakX = -1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) gerakX = 1f;

            if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame)
            {
                tombolLompatDitekan = true;
            }

            if ((Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) && modeSenjata == 0 && diTanah)
            {
                tahanMerunduk = true;
            }

            if (Keyboard.current.jKey.wasPressedThisFrame || Keyboard.current.kKey.wasPressedThisFrame)
            {
                tombolSerangDitekan = true;
            }
        }

        // Baca Input Mouse
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            tombolSerangDitekan = true;
        }

        // Baca Input Stik PS (Gamepad)
        if (stik != null)
        {
            float stikX = stik.leftStick.x.ReadValue();
            if (stikX < -0.2f || stik.dpad.left.isPressed) gerakX = -1f;
            else if (stikX > 0.2f || stik.dpad.right.isPressed) gerakX = 1f;

            if (stik.buttonSouth.wasPressedThisFrame) // Tombol Silang (X)
            {
                tombolLompatDitekan = true;
            }

            if ((stik.leftStick.y.ReadValue() < -0.5f || stik.dpad.down.isPressed) && modeSenjata == 0 && diTanah)
            {
                tahanMerunduk = true;
            }

            if (stik.buttonWest.wasPressedThisFrame || stik.rightTrigger.wasPressedThisFrame) // Tombol Kotak / R2
            {
                tombolSerangDitekan = true;
            }
        }

        // 4. Jalankan Serangan
        if (tombolSerangDitekan && modeSenjata != 0)
        {
            anim.SetTrigger("attack");
            sisaWaktuSerang = (modeSenjata == 1) ? durasiSerangPedang : durasiTembakPistol;

            if (modeSenjata == 2)
            {
                TembakPeluru();
            }

            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            anim.SetBool("isWalking", false);
            return;
        }

        // 5. Atur Merunduk
        sedangMerunduk = tahanMerunduk;
        anim.SetBool("isCrouching", sedangMerunduk);

        if (sedangMerunduk)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            anim.SetBool("isWalking", false);
            anim.SetBool("isJumping", false);
            BalikArah(gerakX);
            return;
        }

        // 6. Gerak Horizontal Normal
        rb.linearVelocity = new Vector2(gerakX * kecepatan, rb.linearVelocity.y);

        // 7. Lompat
        if (tombolLompatDitekan && diTanah)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, kekuatanLompat);
        }

        // 8. Update animasi jalan, lompat, dan arah hadap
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

    // --- FUNGSI BARU UNTUK PERISAI & UI ---
    public void BukaPerisai()
    {
        punyaPerisai = true;

        // SIMPAN STATUS PERISAI AGAR TERBAWA KE SCENE SELANJUTNYA
        PlayerPrefs.SetInt("StatusPunyaPerisai", 1);
        PlayerPrefs.Save();

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas != null)
        {
            Transform panelTransform = canvas.transform.Find("PanelPetunjukPerisai");
            if (panelTransform != null)
            {
                panelPetunjukPerisai = panelTransform.gameObject;
                panelPetunjukPerisai.SetActive(true);
                Time.timeScale = 0f;
            }
        }
    }

    public void TutupPetunjuk()
    {
        if (panelPetunjukPerisai != null)
        {
            panelPetunjukPerisai.SetActive(false);
            Time.timeScale = 1f; // Lanjutkan game
        }
    }
    // --------------------------------------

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
        anim.SetLayerWeight(1, modeSenjata == 1 ? 1f : 0f);
        anim.SetLayerWeight(2, modeSenjata == 2 ? 1f : 0f);
    }
}
