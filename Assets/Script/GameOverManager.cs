using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Layar Game Over saat nyawa Player habis.
// R = coba lagi (muat ulang scene ini), Esc = ke menu.
// Semua UI dibuat lewat kode di Canvas yang sudah ada.
public class GameOverManager : MonoBehaviour
{
    [Tooltip("Kosongkan agar dicari otomatis (objek ber-tag Player).")]
    public NyawaPlayer player;
    [Tooltip("Kosongkan agar dicari otomatis.")]
    public Canvas canvas;

    [Header("Teks")]
    public string teksJudul = "GAME OVER";
    public string teksPetunjuk = "Tekan R untuk coba lagi\nTekan Esc untuk ke menu";
    public Color warnaJudul = new Color(0.9f, 0.15f, 0.1f, 1f);

    [Header("Waktu")]
    [Tooltip("Jeda setelah nyawa habis sampai layar Game Over muncul.")]
    public float jedaSebelumTampil = 1.2f;
    public float durasiMuncul = 0.6f;
    [Range(0f, 1f)] public float gelapLatar = 0.75f;

    [Header("Menu")]
    [Tooltip("Nama scene menu utama (harus ada di Build Settings).")]
    public string namaSceneMenu = "Homescene";

    private bool sudahMati;
    private bool siapInput;
    private GameObject panel;

    void Start()
    {
        if (player == null)
        {
            GameObject obj = GameObject.FindGameObjectWithTag("Player");
            if (obj != null) player = obj.GetComponent<NyawaPlayer>();
        }
        if (player == null)
        {
            Debug.LogWarning("GameOverManager: Player (NyawaPlayer) tidak ditemukan.");
            enabled = false;
            return;
        }

        if (canvas == null) canvas = CariCanvas();
        player.OnMati += SaatPlayerMati;
    }

    void OnDestroy()
    {
        if (player != null) player.OnMati -= SaatPlayerMati;
        Time.timeScale = 1f;
    }

    Canvas CariCanvas()
    {
        Canvas[] semua = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (Canvas c in semua)
        {
            if (c.isRootCanvas && c.renderMode != RenderMode.WorldSpace) return c;
        }
        return null;
    }

    void SaatPlayerMati()
    {
        if (sudahMati) return;
        sudahMati = true;

        // Player tidak bisa digerakkan lagi
        GerakKarakter gerak = player.GetComponent<GerakKarakter>();
        if (gerak != null) gerak.enabled = false;
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        StartCoroutine(TampilkanLayar());
    }

    IEnumerator TampilkanLayar()
    {
        yield return new WaitForSecondsRealtime(jedaSebelumTampil);

        if (canvas == null)
        {
            Debug.LogWarning("GameOverManager: tidak ada Canvas, layar Game Over tidak bisa tampil.");
            yield break;
        }

        panel = new GameObject("PanelGameOver", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform r = panel.GetComponent<RectTransform>();
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
        Image latar = panel.GetComponent<Image>();
        latar.color = new Color(0f, 0f, 0f, 0f);
        latar.raycastTarget = true;

        TextMeshProUGUI judul = BuatTeks("Judul", panel.transform, teksJudul, 110f, warnaJudul, new Vector2(0f, 60f));
        TextMeshProUGUI petunjuk = BuatTeks("Petunjuk", panel.transform, teksPetunjuk, 36f, Color.white, new Vector2(0f, -80f));
        judul.alpha = 0f;
        petunjuk.alpha = 0f;

        float t = 0f;
        while (t < durasiMuncul)
        {
            t += Time.unscaledDeltaTime;
            float f = Mathf.Clamp01(t / Mathf.Max(0.01f, durasiMuncul));
            latar.color = new Color(0f, 0f, 0f, gelapLatar * f);
            judul.alpha = f;
            petunjuk.alpha = f;
            yield return null;
        }

        siapInput = true;
        Time.timeScale = 0f;
    }

    TextMeshProUGUI BuatTeks(string nama, Transform induk, string isi, float ukuran, Color warna, Vector2 posisi)
    {
        GameObject obj = new GameObject(nama, typeof(RectTransform));
        obj.transform.SetParent(induk, false);
        TextMeshProUGUI teks = obj.AddComponent<TextMeshProUGUI>();
        teks.text = isi;
        teks.fontSize = ukuran;
        teks.alignment = TextAlignmentOptions.Center;
        teks.color = warna;
        teks.raycastTarget = false;
        RectTransform r = teks.rectTransform;
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(1400f, 300f);
        r.anchoredPosition = posisi;
        return teks;
    }

    void Update()
    {
        if (!siapInput || Keyboard.current == null) return;

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        else if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(namaSceneMenu)) SceneManager.LoadScene(namaSceneMenu);
            else Debug.LogWarning("GameOverManager: scene '" + namaSceneMenu + "' tidak ada di Build Settings.");
        }
    }
}