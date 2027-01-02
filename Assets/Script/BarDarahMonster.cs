using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Bar darah Monster Api: bar besar di tengah atas layar.
// Muncul saat pertarungan dimulai, hilang sebentar setelah monster mati.
// Dibuat lewat kode di Canvas yang sudah ada, jadi tidak perlu membuat objek UI manual.
//
// Tampilan polos (default): latar gelap + isi oranye + garis tepi.
// Tampilan sprite (opsional): isi Sprite Bingkai dan/atau Sprite Isi, lalu tampilan polos otomatis diganti.
public class BarDarahMonster : MonoBehaviour
{
    [Tooltip("Kosongkan agar dicari otomatis.")]
    public MonsterApi monster;
    [Tooltip("Kosongkan agar dicari otomatis (Canvas HUD yang sudah ada).")]
    public Canvas canvas;

    [Header("Tampilan Polos")]
    public string namaBos = "GOLEM GAMBUT";
    public bool tampilkanNama = true;
    public Vector2 ukuran = new Vector2(700f, 34f);
    [Tooltip("Jarak bar dari tepi atas layar (piksel canvas).")]
    public float jarakDariAtas = 36f;
    public Color warnaLatar = new Color(0.10f, 0.05f, 0.05f, 0.9f);
    public Color warnaTepi = new Color(0.95f, 0.85f, 0.7f, 1f);
    public Color warnaIsi = new Color(0.95f, 0.35f, 0.10f, 1f);
    [Tooltip("Warna bayangan saat darah baru saja berkurang.")]
    public Color warnaBayangan = new Color(1f, 0.85f, 0.4f, 1f);
    public float kecepatanBayangan = 0.6f;

    [Header("Sprite (Opsional)")]
    [Tooltip("Gambar bingkai, digambar di atas isi. Kosongkan kalau pakai tampilan polos.")]
    public Sprite spriteBingkai;
    [Tooltip("Gambar isi bar (akan terpotong dari kanan saat darah berkurang). Kosongkan kalau pakai warna polos.")]
    public Sprite spriteIsi;

    [Header("Setelah Monster Mati")]
    public float waktuHilangSetelahMati = 1.2f;

    private GameObject akar;
    private RectTransform rectIsi;
    private RectTransform rectBayangan;
    private Image gambarIsi;
    private Image gambarBayangan;
    private float rasioBayangan = 1f;
    private float waktuMati = -1f;

    void Start()
    {
        if (monster == null) monster = FindFirstObjectByType<MonsterApi>();
        if (monster == null)
        {
            Debug.LogWarning("BarDarahMonster: MonsterApi tidak ditemukan di scene.");
            enabled = false;
            return;
        }

        if (canvas == null) canvas = CariCanvas();
        if (canvas == null)
        {
            Debug.LogWarning("BarDarahMonster: tidak ada Canvas di scene.");
            enabled = false;
            return;
        }

        Bangun();
        akar.SetActive(false);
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

    void Bangun()
    {
        akar = new GameObject("BarDarahMonster", typeof(RectTransform));
        akar.transform.SetParent(canvas.transform, false);
        RectTransform rAkar = akar.GetComponent<RectTransform>();
        rAkar.anchorMin = new Vector2(0.5f, 1f);
        rAkar.anchorMax = new Vector2(0.5f, 1f);
        rAkar.pivot = new Vector2(0.5f, 1f);
        rAkar.sizeDelta = ukuran;
        rAkar.anchoredPosition = new Vector2(0f, -jarakDariAtas);

        bool pakaiSprite = spriteIsi != null || spriteBingkai != null;

        if (!pakaiSprite)
        {
            // Garis tepi = gambar sedikit lebih besar di belakang latar
            Image tepi = BuatGambar("Tepi", rAkar, warnaTepi);
            tepi.rectTransform.offsetMin = new Vector2(-3f, -3f);
            tepi.rectTransform.offsetMax = new Vector2(3f, 3f);

            BuatGambar("Latar", rAkar, warnaLatar);
        }

        // Bayangan (mengikuti isi dengan lambat) di belakang isi
        gambarBayangan = BuatGambar("Bayangan", rAkar, warnaBayangan);
        rectBayangan = gambarBayangan.rectTransform;

        gambarIsi = BuatGambar("Isi", rAkar, spriteIsi != null ? Color.white : warnaIsi);
        rectIsi = gambarIsi.rectTransform;
        if (spriteIsi != null)
        {
            gambarIsi.sprite = spriteIsi;
            gambarIsi.type = Image.Type.Filled;
            gambarIsi.fillMethod = Image.FillMethod.Horizontal;
            gambarIsi.fillOrigin = (int)Image.OriginHorizontal.Left;
            // Tanpa sprite isi, bayangan tetap polos
        }

        if (spriteBingkai != null)
        {
            Image bingkai = BuatGambar("Bingkai", rAkar, Color.white);
            bingkai.sprite = spriteBingkai;
            bingkai.type = Image.Type.Simple;
        }

        if (tampilkanNama)
        {
            GameObject obj = new GameObject("Nama", typeof(RectTransform));
            obj.transform.SetParent(rAkar, false);
            TextMeshProUGUI teks = obj.AddComponent<TextMeshProUGUI>();
            teks.text = namaBos;
            teks.fontSize = 26f;
            teks.alignment = TextAlignmentOptions.Center;
            teks.color = Color.white;
            teks.raycastTarget = false;
            RectTransform r = teks.rectTransform;
            r.anchorMin = new Vector2(0f, 0f);
            r.anchorMax = new Vector2(1f, 0f);
            r.pivot = new Vector2(0.5f, 1f);
            r.sizeDelta = new Vector2(0f, 36f);
            r.anchoredPosition = new Vector2(0f, -6f);
        }
    }

    Image BuatGambar(string nama, RectTransform induk, Color warna)
    {
        GameObject obj = new GameObject(nama, typeof(RectTransform));
        obj.transform.SetParent(induk, false);
        Image img = obj.AddComponent<Image>();
        img.color = warna;
        img.raycastTarget = false;
        RectTransform r = img.rectTransform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
        return img;
    }

    // Lebar isi = rasio (0..1) dari kiri
    void AturLebar(Image img, RectTransform rect, float rasio)
    {
        rasio = Mathf.Clamp01(rasio);
        if (img.type == Image.Type.Filled) img.fillAmount = rasio;
        else rect.anchorMax = new Vector2(rasio, 1f);
    }

    void Update()
    {
        if (akar == null) return;

        if (monster == null)
        {
            akar.SetActive(false);
            return;
        }

        bool tampil = monster.SudahMulai;

        if (monster.SudahMati)
        {
            if (waktuMati < 0f) waktuMati = Time.time;
            if (Time.time - waktuMati > waktuHilangSetelahMati) tampil = false;
        }

        if (akar.activeSelf != tampil) akar.SetActive(tampil);
        if (!tampil) return;

        float rasio = monster.nyawaMax > 0 ? (float)monster.nyawaSekarang / monster.nyawaMax : 0f;

        if (rasioBayangan > rasio) rasioBayangan = Mathf.MoveTowards(rasioBayangan, rasio, kecepatanBayangan * Time.deltaTime);
        else rasioBayangan = rasio;

        AturLebar(gambarIsi, rectIsi, rasio);
        // Bayangan polos selalu memakai anchor, sprite isi tidak dipakai untuknya
        rectBayangan.anchorMax = new Vector2(Mathf.Clamp01(rasioBayangan), 1f);
    }
}