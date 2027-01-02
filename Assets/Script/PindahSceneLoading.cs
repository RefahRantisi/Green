using UnityEngine;
using UnityEngine.SceneManagement;

public class PindahSceneLoading : MonoBehaviour
{
    public string namaSceneTujuan = "Scene2"; // Harus sama persis dengan nama file Scene tujuan

    [Tooltip("Kalau dicentang, portal tidak bisa dipakai. TutorialManager membukanya setelah tutorial selesai.")]
    public bool terkunci = false;

    // Dipanggil sekali saat pemain menyentuh portal yang masih terkunci
    public System.Action saatDitolak;

    private bool sedangLoading = false;

    // Bisa dipanggil dari UnityEvent di Inspector (misalnya Saat Mati milik Monster Api)
    public void Buka() { terkunci = false; }
    public void Kunci() { terkunci = true; }

    void OnTriggerEnter2D(Collider2D tabrakan)
    {
        CobaPindah(tabrakan, true);
    }

    // Stay: kalau pemain berdiri di portal saat portal baru terbuka, tetap bisa pindah
    void OnTriggerStay2D(Collider2D tabrakan)
    {
        CobaPindah(tabrakan, false);
    }

    void CobaPindah(Collider2D tabrakan, bool baruMasuk)
    {
        // Hanya Player, dan belum dalam proses loading
        if (!tabrakan.CompareTag("Player") || sedangLoading) return;

        if (terkunci)
        {
            if (baruMasuk && saatDitolak != null) saatDitolak();
            return;
        }

        sedangLoading = true;

        if (PengaturLoading.Instance != null)
        {
            PengaturLoading.Instance.PindahScene(namaSceneTujuan);
        }
        else
        {
            SceneManager.LoadScene(namaSceneTujuan);
        }
    }
}