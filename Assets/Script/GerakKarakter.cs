using UnityEngine;
using UnityEngine.InputSystem;

// Nilainya sama dengan modeSenjata di GerakKarakter: 1 = pedang, 2 = pistol
public enum JenisSenjata { Pedang = 1, Pistol = 2 }

public class GerakKarakter : MonoBehaviour
{
    [Header("Status Item & UI")]
    [Tooltip("Centang hanya untuk tes di scene biasa. MATIKAN di Sceneawal (scene tutorial).")]
    public bool bukaSemuaItemDariAwal = false;
    public bool punyaPerisai = false; // Terkunci sampai item perisai diambil
    public bool punyaPistol = false;  // Terkunci sampai item pistol diambil
    public bool punyaPedang = false;  // Terkunci sampai item pedang diambil
    private GameObject panelPetunjukPerisai;

    // Dipertahankan agar script lain yang membaca punyaSenjata tidak error
    public bool punyaSenjata { get { return punyaPistol || punyaPedang; } }

    [Header("Indeks Layer Animator (Base = 0, LayerPistol = 1, LayerPerisai = 2)")]
    public int layerPistol = 1;
    public int layerPerisai = 2;
    [Tooltip("Harus sama dengan nama state di LayerPerisai (huruf besar/kecil berpengaruh).")]
    public string namaStatePerisai = "shield";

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

    // Dipakai TutorialManager untuk tahu apa yang sudah dicoba pemain
    public event System.Action OnMaju;
    public event System.Action OnMundur;
    public event System.Action OnLompat;
    public event System.Action OnPistolKeluar;
    public event System.Action OnTembak;
    public event System.Action OnPerisaiAngkat;

    private Animator anim;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;
    private NyawaPlayer nyawa;
    private MagasinPistol magasin; // Opsional: kalau tidak dipasang, peluru tak terbatas

    private bool diTanah;
    private int modeSenjata = 0; // 0 = Tangan Kosong, 1 = Pedang, 2 = Pistol
    private bool sedangMerunduk = false;
    private bool sedangPerisai = false;
    private float posisiXTitikTembakAwal;

    // Dibaca oleh NyawaPlayer untuk tahu apakah serangan sedang ditahan perisai
    public bool SedangPerisai { get { return sedangPerisai; } }

    void Start()
    {
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        nyawa = GetComponent<NyawaPlayer>();
        magasin = GetComponent<MagasinPistol>();

        if (titikTembak != null)
        {
            posisiXTitikTembakAwal = Mathf.Abs(titikTembak.localPosition.x);
        }

        if (bukaSemuaItemDariAwal)
        {
            punyaPerisai = true;
            punyaPistol = true;
            punyaPedang = true;
        }
        else
        {
            // Muat status yang sudah disimpan (1 = Punya, 0 = Belum)
            punyaPerisai = PlayerPrefs.GetInt("StatusPunyaPerisai", 0) == 1;
            punyaPistol = PlayerPrefs.GetInt("StatusPunyaPistol", 0) == 1;
            punyaPedang = PlayerPrefs.GetInt("StatusPunyaPedang", 0) == 1;
        }

        modeSenjata = 0;
        AturLayerSenjata();
        anim.SetLayerWeight(layerPerisai, 0f);
    }

    void Update()
    {
        // Game sedang di-pause (panel petunjuk perisai): jangan baca input
        if (Time.timeScale == 0f) return;

        diTanah = Physics2D.OverlapCircle(cekTanah.position, radiusCek, layerTanah);
        Gamepad stik = Gamepad.current;

        // 0. Saat animasi perisai pecah sedang main: diam di tempat
        if (nyawa != null && nyawa.SedangAnimasiPecah)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            anim.SetBool("isWalking", false);
            return;
        }

        // 1. Cek Tombol Perisai (Keyboard F / Klik Kanan ATAU Stik L1 / L2)
        bool perisaiTersedia = punyaPerisai && (nyawa == null || !nyawa.perisaiPecah);
        bool tahanPerisai = false;
        if (perisaiTersedia && sisaWaktuSerang <= 0f && diTanah)
        {
            if (Mouse.current != null && Mouse.current.rightButton.isPressed) tahanPerisai = true;
            if (Keyboard.current != null && Keyboard.current.fKey.isPressed) tahanPerisai = true;
            if (stik != null && (stik.leftShoulder.isPressed || stik.leftTrigger.isPressed)) tahanPerisai = true;
        }

        if (tahanPerisai != sedangPerisai)
        {
            sedangPerisai = tahanPerisai;
            anim.SetLayerWeight(layerPerisai, sedangPerisai ? 1f : 0f);

            if (sedangPerisai)
            {
                MainkanAnimasiPerisai();
                if (OnPerisaiAngkat != null) OnPerisaiAngkat();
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

        // 2. Ganti Senjata (Keyboard Q; E = simpan senjata ATAU Stik Segitiga/R1; Stik Bulat = simpan senjata)
        if (punyaSenjata && sisaWaktuSerang <= 0f)
        {
            if (Keyboard.current != null)
            {
                if (Keyboard.current.qKey.wasPressedThisFrame)
                {
                    GantiSenjata();
                }

                if (Keyboard.current.eKey.wasPressedThisFrame)
                {
                    UbahSenjata(0);
                }
            }

            if (stik != null)
            {
                if (stik.buttonNorth.wasPressedThisFrame || stik.rightShoulder.wasPressedThisFrame)
                {
                    GantiSenjata();
                }

                if (stik.buttonEast.wasPressedThisFrame)
                {
                    UbahSenjata(0);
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
        // Pistol tidak bisa menembak saat peluru habis / sedang reload
        bool pistolSiap = modeSenjata != 2 || magasin == null || magasin.BisaTembak;
        if (tombolSerangDitekan && modeSenjata != 0 && pistolSiap)
        {
            anim.SetTrigger("attack");
            sisaWaktuSerang = (modeSenjata == 1) ? durasiSerangPedang : durasiTembakPistol;

            if (modeSenjata == 2)
            {
                if (magasin != null) magasin.PakaiPeluru();
                if (OnTembak != null) OnTembak();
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

        if (gerakX > 0f) { if (OnMaju != null) OnMaju(); }
        else if (gerakX < 0f) { if (OnMundur != null) OnMundur(); }

        // 7. Lompat
        if (tombolLompatDitekan && diTanah)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, kekuatanLompat);
            if (OnLompat != null) OnLompat();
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

    // Putar animasi perisai muncul di LayerPerisai.
    // Kalau nama state beda huruf besar/kecil, coba versi sebaliknya.
    void MainkanAnimasiPerisai()
    {
        int hash = Animator.StringToHash(namaStatePerisai);
        if (!anim.HasState(layerPerisai, hash))
        {
            string alternatif = (namaStatePerisai == "shield") ? "Shield" : "shield";
            hash = Animator.StringToHash(alternatif);
        }
        anim.Play(hash, layerPerisai, 0f);
    }

    // --- FUNGSI ITEM & UI ---
    public void BukaPerisai()
    {
        punyaPerisai = true;

        // Simpan status agar terbawa ke scene selanjutnya
        PlayerPrefs.SetInt("StatusPunyaPerisai", 1);
        PlayerPrefs.Save();

        panelPetunjukPerisai = CariPanelPetunjuk();
        if (panelPetunjukPerisai != null)
        {
            panelPetunjukPerisai.SetActive(true);
            Time.timeScale = 0f;
        }
        else
        {
            Debug.LogWarning("PanelPetunjukPerisai tidak ditemukan di Canvas mana pun.");
        }
    }

    // Panggil dari item pickup senjata (AmbilSenjata)
    public void BukaSenjata(JenisSenjata jenis)
    {
        if (jenis == JenisSenjata.Pistol)
        {
            punyaPistol = true;
            PlayerPrefs.SetInt("StatusPunyaPistol", 1);
        }
        else
        {
            punyaPedang = true;
            PlayerPrefs.SetInt("StatusPunyaPedang", 1);
        }
        PlayerPrefs.Save();
    }

    // Dipanggil TutorialManager supaya tutorial selalu mulai dari nol
    public void ResetStatusItem()
    {
        punyaPerisai = false;
        punyaPistol = false;
        punyaPedang = false;
        PlayerPrefs.DeleteKey("StatusPunyaPerisai");
        PlayerPrefs.DeleteKey("StatusPunyaPistol");
        PlayerPrefs.DeleteKey("StatusPunyaPedang");
        if (magasin == null) magasin = GetComponent<MagasinPistol>();
        if (magasin != null) magasin.ResetKapasitas();

        sedangPerisai = false;
        modeSenjata = 0;
        if (anim != null)
        {
            AturLayerSenjata();
            anim.SetLayerWeight(layerPerisai, 0f);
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

    // Cari panel di SEMUA Canvas (termasuk yang nonaktif), bukan hanya Canvas pertama
    GameObject CariPanelPetunjuk()
    {
        Canvas[] semuaCanvas = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas c in semuaCanvas)
        {
            Transform t = c.transform.Find("PanelPetunjukPerisai");
            if (t != null) return t.gameObject;
        }
        return null;
    }
    // --------------------------------------

    // Urutan: tangan kosong -> pedang -> pistol -> tangan kosong (hanya yang sudah dimiliki)
    void GantiSenjata()
    {
        for (int i = 1; i <= 3; i++)
        {
            int calon = (modeSenjata + i) % 3;
            if (calon == 0 || SenjataTersedia(calon))
            {
                UbahSenjata(calon);
                return;
            }
        }
    }

    bool SenjataTersedia(int mode)
    {
        return (mode == 1 && punyaPedang) || (mode == 2 && punyaPistol);
    }

    void UbahSenjata(int modeBaru)
    {
        if (modeBaru == modeSenjata) return;
        modeSenjata = modeBaru;
        AturLayerSenjata();
        if (modeSenjata == 2 && OnPistolKeluar != null) OnPistolKeluar();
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

    // Pedang memakai Base Layer (selalu aktif), pistol memakai LayerPistol
    void AturLayerSenjata()
    {
        anim.SetLayerWeight(layerPistol, modeSenjata == 2 ? 1f : 0f);
    }
}