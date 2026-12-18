using UnityEngine;
using UnityEngine.UI;

public class AnimasiLoading : MonoBehaviour
{
    [Header("Urutan Gambar Loading")]
    public Sprite[] daftarGambarLoading; // Isi 4 gambar: 0 titik, 1 titik, 2 titik, 3 titik

    [Header("Kecepatan Perubahan (Detik)")]
    public float jedaPerubahan = 0.4f;

    private Image komponenImage;
    private int urutan = 0;
    private float waktu = 0f;

    // OnEnable dipakai agar animasi selalu mulai dari 0 titik setiap kali Canvas muncul
    void OnEnable()
    {
        komponenImage = GetComponent<Image>();
        urutan = 0;
        waktu = 0f;

        if (daftarGambarLoading != null && daftarGambarLoading.Length > 0 && komponenImage != null)
        {
            komponenImage.sprite = daftarGambarLoading[0];
        }
    }

    void Update()
    {
        if (daftarGambarLoading == null || daftarGambarLoading.Length == 0 || komponenImage == null) return;

        // Pakai unscaledDeltaTime agar tetap jalan meskipun game sedang di-pause
        waktu += Time.unscaledDeltaTime;

        if (waktu >= jedaPerubahan)
        {
            waktu = 0f;
            urutan = (urutan + 1) % daftarGambarLoading.Length;
            komponenImage.sprite = daftarGambarLoading[urutan];
        }
    }
}
