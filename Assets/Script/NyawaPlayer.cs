using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class NyawaPlayer : MonoBehaviour
{
    [Header("UI Bar Nyawa & Perisai")]
    public Image gambarHealthBar;
    public Sprite[] daftarSpriteNyawa;
    [Tooltip("Sprite bar saat nyawa 0 / game over (hati hitam). Kosongkan untuk memakai sprite terakhir di daftar dengan warna abu-abu.")]
    public Sprite spriteNyawaHabis;

    public Image gambarShieldBar;
    public Sprite[] daftarSpritePerisai;

    [Header("Statistik Nyawa Player")]
    public int nyawaMax = 100;
    public int nyawaSekarang;
    public int penguranganPerBar = 10;

    [Header("Ketahanan & Reload Perisai")]
    public int ketahananPerisaiMax = 5;
    public int sisaKetahananPerisai;
    public bool perisaiPecah = false;
    public float waktuReloadPerisai = 6f;
    public float durasiAnimasiPecah = 0.5f;
    [Tooltip("Jeda minimal antar serangan yang dihitung, supaya satu sentuhan monster tidak langsung menghabiskan 5 ketahanan.")]
    public float jedaAntarTangkis = 0.5f;

    [Header("Sprite Retak Perisai (firefighter_shield_01 sampai _10, urut!)")]
    [Tooltip("Isi 10 sprite: Element 0 = firefighter_shield_01 ... Element 9 = firefighter_shield_10")]
    public Sprite[] spriteShieldRetak;
    [Tooltip("Frame yang dipakai setelah 0,1,2,3,4 serangan ditangkis. Angka 0 = firefighter_shield_01.")]
    public int[] urutanFrameRetak = { 0, 2, 3, 5, 6 };
    [Tooltip("Frame animasi hancur saat serangan ke-5.")]
    public int[] urutanFramePecah = { 7, 8, 9 };

    [Header("Efek Suara (Opsional)")]
    public AudioClip suaraPerisaiPecah;
    public AudioClip suaraTangkis;
    public AudioClip suaraPerisaiSiap;

    [Header("Efek Kena Hit (Berkedip)")]
    public float durasiKebal = 1.2f;
    public float kecepatanKedip = 0.1f;
    private bool sedangKebal = false;

    [Header("Tes di Editor")]
    [Tooltip("Saat Play di Unity Editor, tekan H untuk pura-pura kena serangan 20 damage.")]
    public bool tesTombolH = true;

    // Dibaca oleh GerakKarakter: true selama animasi perisai hancur main
    public bool SedangAnimasiPecah { get; private set; }

    // Dipakai TutorialManager: dipanggil setiap kali nyawa Player benar-benar berkurang (bukan ditahan perisai)
    public event System.Action OnKenaDamage;

    // Dipanggil sekali saat nyawa Player habis (dipakai GameOverManager)
    public event System.Action OnMati;
    private bool sudahMati;

    private SpriteRenderer spriteRenderer;
    private AudioSource audioSource;
    private GerakKarakter gerak;
    private Color warnaAsli;
    private int frameTampilPecah = -1;
    private float tangkisBerikutnya = 0f;

    void Start()
    {
        nyawaSekarang = nyawaMax;
        sisaKetahananPerisai = ketahananPerisaiMax;

        spriteRenderer = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();
        gerak = GetComponent<GerakKarakter>();
        warnaAsli = spriteRenderer.color;

        PerbaruiUIHealthBar();
        PerbaruiUIShieldBar();
    }

    void Update()
    {
#if UNITY_EDITOR
        if (tesTombolH && Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
        {
            TerimaDamage(10);
        }
#endif
    }

    // LateUpdate jalan SETELAH Animator, jadi sprite retak menimpa animasi perisai
    void LateUpdate()
    {
        PerbaruiVisualRetakPerisai();
    }

    public void TerimaDamage(int damage)
    {
        if (sedangKebal || SedangAnimasiPecah) return;

        // Perisai menahan hanya kalau pemain sedang benar-benar mengangkat perisai
        bool menangkis = !perisaiPecah && gerak != null && gerak.SedangPerisai;

        if (menangkis)
        {
            if (Time.time < tangkisBerikutnya) return;
            tangkisBerikutnya = Time.time + jedaAntarTangkis;

            sisaKetahananPerisai--;
            PerbaruiUIShieldBar();

            if (sisaKetahananPerisai <= 0)
            {
                sisaKetahananPerisai = 0;
                perisaiPecah = true;
                StartCoroutine(ProsesPecahDanReloadPerisai());
            }
            else if (audioSource != null && suaraTangkis != null)
            {
                audioSource.PlayOneShot(suaraTangkis);
            }
            return;
        }

        nyawaSekarang -= damage;
        if (nyawaSekarang < 0) nyawaSekarang = 0;

        PerbaruiUIHealthBar();
        if (OnKenaDamage != null) OnKenaDamage();

        if (nyawaSekarang <= 0)
        {
            Debug.Log("Player Kalah (Game Over)!");
            if (!sudahMati)
            {
                sudahMati = true;
                if (OnMati != null) OnMati();
            }
        }
        else
        {
            StartCoroutine(EfekBerkedipPutih());
        }
    }

    // Menampilkan sprite retak sesuai jumlah serangan yang sudah ditangkis.
    // 0 serangan = biarkan animasi "shield" di Animator yang main.
    public void PerbaruiVisualRetakPerisai()
    {
        if (spriteRenderer == null || spriteShieldRetak == null || spriteShieldRetak.Length == 0) return;

        int frame = -1;

        if (SedangAnimasiPecah)
        {
            frame = frameTampilPecah;
        }
        else if (!perisaiPecah && gerak != null && gerak.SedangPerisai)
        {
            int jumlahDitangkis = ketahananPerisaiMax - sisaKetahananPerisai;
            if (jumlahDitangkis > 0 && urutanFrameRetak != null && urutanFrameRetak.Length > 0)
            {
                int tahap = Mathf.Clamp(jumlahDitangkis, 0, urutanFrameRetak.Length - 1);
                frame = urutanFrameRetak[tahap];
            }
        }

        if (frame >= 0 && frame < spriteShieldRetak.Length && spriteShieldRetak[frame] != null)
        {
            spriteRenderer.sprite = spriteShieldRetak[frame];
        }
    }

    void PerbaruiUIHealthBar()
    {
        if (gambarHealthBar == null || daftarSpriteNyawa == null || daftarSpriteNyawa.Length == 0) return;

        if (nyawaSekarang <= 0)
        {
            if (spriteNyawaHabis != null)
            {
                gambarHealthBar.sprite = spriteNyawaHabis;
                gambarHealthBar.color = Color.white;
            }
            else
            {
                gambarHealthBar.sprite = daftarSpriteNyawa[daftarSpriteNyawa.Length - 1];
                gambarHealthBar.color = new Color(0.35f, 0.35f, 0.35f, 0.6f);
            }
            return;
        }

        gambarHealthBar.color = Color.white;
        int jumlahTurun = (nyawaMax - nyawaSekarang) / penguranganPerBar;
        int indexGambar = Mathf.Clamp(jumlahTurun, 0, daftarSpriteNyawa.Length - 1);
        gambarHealthBar.sprite = daftarSpriteNyawa[indexGambar];
    }

    void PerbaruiUIShieldBar()
    {
        if (gambarShieldBar == null || daftarSpritePerisai == null || daftarSpritePerisai.Length == 0) return;

        if (sisaKetahananPerisai <= 0)
        {
            gambarShieldBar.sprite = daftarSpritePerisai[daftarSpritePerisai.Length - 1];
            gambarShieldBar.color = new Color(0.4f, 0.4f, 0.4f, 0.6f);
            return;
        }

        gambarShieldBar.color = Color.white;
        int indexGambar = ketahananPerisaiMax - sisaKetahananPerisai;
        indexGambar = Mathf.Clamp(indexGambar, 0, daftarSpritePerisai.Length - 1);
        gambarShieldBar.sprite = daftarSpritePerisai[indexGambar];
    }

    IEnumerator ProsesPecahDanReloadPerisai()
    {
        SedangAnimasiPecah = true;

        if (audioSource != null && suaraPerisaiPecah != null)
        {
            audioSource.PlayOneShot(suaraPerisaiPecah);
        }

        // Mainkan frame hancur satu per satu (sprite ditimpa di LateUpdate)
        int jumlahFrame = (urutanFramePecah != null) ? urutanFramePecah.Length : 0;
        if (jumlahFrame > 0)
        {
            float jedaFrame = durasiAnimasiPecah / jumlahFrame;
            for (int i = 0; i < jumlahFrame; i++)
            {
                frameTampilPecah = urutanFramePecah[i];
                yield return new WaitForSeconds(jedaFrame);
            }
        }
        else
        {
            yield return new WaitForSeconds(durasiAnimasiPecah);
        }

        SedangAnimasiPecah = false;
        frameTampilPecah = -1;

        float sisaWaktuReload = Mathf.Max(0f, waktuReloadPerisai - durasiAnimasiPecah);
        yield return new WaitForSeconds(sisaWaktuReload);

        // Perisai penuh kembali setelah reload
        sisaKetahananPerisai = ketahananPerisaiMax;
        perisaiPecah = false;
        PerbaruiUIShieldBar();

        if (audioSource != null && suaraPerisaiSiap != null)
        {
            audioSource.PlayOneShot(suaraPerisaiSiap);
        }
    }

    IEnumerator EfekBerkedipPutih()
    {
        sedangKebal = true;
        float waktuBerjalan = 0f;

        while (waktuBerjalan < durasiKebal)
        {
            spriteRenderer.color = new Color(1f, 1f, 1f, 0.25f);
            yield return new WaitForSeconds(kecepatanKedip);

            spriteRenderer.color = warnaAsli;
            yield return new WaitForSeconds(kecepatanKedip);

            waktuBerjalan += kecepatanKedip * 2f;
        }

        spriteRenderer.color = warnaAsli;
        sedangKebal = false;
    }
}