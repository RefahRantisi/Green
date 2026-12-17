using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class NyawaPlayer : MonoBehaviour
{
    [Header("UI Bar Nyawa & Perisai")]
    public Image gambarHealthBar;
    public Sprite[] daftarSpriteNyawa;

    public Image gambarShieldBar;
    public Sprite[] daftarSpritePerisai;

    [Header("Statistik Nyawa Player")]
    public int nyawaMax = 100;
    public int nyawaSekarang;
    public int penguranganPerBar = 20;

    [Header("Ketahanan & Reload Perisai")]
    public int ketahananPerisaiMax = 5;
    public int sisaKetahananPerisai;
    public bool perisaiPecah = false;
    public float waktuReloadPerisai = 6f;
    public float durasiAnimasiPecah = 0.5f;

    [Header("Nama State di LayerPerisai")]
    public string namaAnimasiPerisai = "Shield";
    public string namaAnimasiPecah = "shield_break";

    [Header("Efek Suara (Opsional)")]
    public AudioClip suaraPerisaiPecah;
    public AudioClip suaraTangkis;
    public AudioClip suaraPerisaiSiap;

    [Header("Efek Kena Hit (Berkedip)")]
    public float durasiKebal = 1.2f;
    public float kecepatanKedip = 0.1f;
    private bool sedangKebal = false;

    private SpriteRenderer spriteRenderer;
    private Animator anim;
    private AudioSource audioSource;
    private Color warnaAsli;

    void Start()
    {
        nyawaSekarang = nyawaMax;
        sisaKetahananPerisai = ketahananPerisaiMax;

        spriteRenderer = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();
        warnaAsli = spriteRenderer.color;

        PerbaruiUIHealthBar();
        PerbaruiUIShieldBar();
    }

    public void TerimaDamage(int damage)
    {
        if (sedangKebal) return;

        bool sedangPerisai = false;
        if (!perisaiPecah)
        {
            if (Mouse.current != null && Mouse.current.rightButton.isPressed) sedangPerisai = true;
            if (Keyboard.current != null && Keyboard.current.fKey.isPressed) sedangPerisai = true;
        }

        if (sedangPerisai)
        {
            sisaKetahananPerisai--;
            PerbaruiUIShieldBar();

            if (sisaKetahananPerisai <= 0)
            {
                perisaiPecah = true;
                StartCoroutine(ProsesPecahDanReloadPerisai());
            }
            else
            {
                // Pindahkan frame animasi Shield di karakter sesuai tingkat keretakan!
                PerbaruiVisualRetakPerisai();

                if (audioSource != null && suaraTangkis != null)
                {
                    audioSource.PlayOneShot(suaraTangkis);
                }
            }
            return;
        }

        nyawaSekarang -= damage;
        if (nyawaSekarang < 0) nyawaSekarang = 0;

        PerbaruiUIHealthBar();

        if (nyawaSekarang <= 0)
        {
            Debug.Log("Player Kalah (Game Over)!");
        }
        else
        {
            StartCoroutine(EfekBerkedipPutih());
        }
    }

    // Mengunci frame klip "Shield" sesuai sisa ketahanan (0.0 = utuh, 0.8 = hampir pecah)
    public void PerbaruiVisualRetakPerisai()
    {
        if (anim == null || perisaiPecah) return;

        float progresRetak = (float)(ketahananPerisaiMax - sisaKetahananPerisai) / ketahananPerisaiMax;
        anim.Play(namaAnimasiPerisai, 2, progresRetak);
        anim.speed = 1f;
    }

    void PerbaruiUIHealthBar()
    {
        if (gambarHealthBar == null || daftarSpriteNyawa == null || daftarSpriteNyawa.Length == 0) return;

        if (nyawaSekarang <= 0)
        {
            gambarHealthBar.sprite = daftarSpriteNyawa[daftarSpriteNyawa.Length - 1];
            gambarHealthBar.color = new Color(0.35f, 0.35f, 0.35f, 0.6f);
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
        if (audioSource != null && suaraPerisaiPecah != null)
        {
            audioSource.PlayOneShot(suaraPerisaiPecah);
        }

        // Langsung paksa putar klip shield_break dari awal (0f)
        if (anim != null)
        {
            anim.SetLayerWeight(2, 1f);
            anim.Play(namaAnimasiPecah, 2, 0f);
        }

        yield return new WaitForSeconds(durasiAnimasiPecah);

        // Matikan LayerPerisai dan kembalikan posisinya ke Shield utuh (0f) untuk nanti setelah reload
        if (anim != null)
        {
            anim.Play(namaAnimasiPerisai, 2, 0f);
            anim.SetLayerWeight(2, 0f);
        }

        float sisaWaktuReload = Mathf.Max(0f, waktuReloadPerisai - durasiAnimasiPecah);
        yield return new WaitForSeconds(sisaWaktuReload);

        // Perisai penuh kembali setelah 6 detik!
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
