using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PengaturLoading : MonoBehaviour
{
    public static PengaturLoading Instance;

    [Header("Masukkan Objek Panel/Isi Layar Loading")]
    public GameObject wadahLayarLoading; // Panel hitam + GambarLoading di dalam Canvas

    [Header("Durasi Minimal Layar Loading (Detik)")]
    public float durasiMinimal = 1.5f;

    void Awake()
    {
        // Jaga agar CanvasLoading ini tetap hidup di semua scene & tidak ganda
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        // Pastikan sembunyi saat pertama kali game dijalankan
        if (wadahLayarLoading != null)
        {
            wadahLayarLoading.SetActive(false);
        }
    }

    // Panggil fungsi ini dari mana saja untuk pindah scene dengan layar loading
    public void PindahScene(string namaSceneTujuan)
    {
        StartCoroutine(ProsesPindahScene(namaSceneTujuan));
    }

    IEnumerator ProsesPindahScene(string namaSceneTujuan)
    {
        // 1. Munculkan layar loading (animasi titik otomatis berjalan)
        if (wadahLayarLoading != null)
        {
            wadahLayarLoading.SetActive(true);
        }

        float waktuMulai = Time.unscaledTime;

        // 2. Muat scene baru di latar belakang secara halus
        AsyncOperation operasiMuat = SceneManager.LoadSceneAsync(namaSceneTujuan);
        operasiMuat.allowSceneActivation = false;

        // Tunggu sampai proses muat selesai (90%) DAN durasi minimal tercapai
        while (operasiMuat.progress < 0.9f || (Time.unscaledTime - waktuMulai) < durasiMinimal)
        {
            yield return null;
        }

        // 3. Aktifkan scene baru
        operasiMuat.allowSceneActivation = true;
        yield return null;

        // 4. Sembunyikan kembali layar loading setelah masuk ke scene baru
        if (wadahLayarLoading != null)
        {
            wadahLayarLoading.SetActive(false);
        }
    }
}
