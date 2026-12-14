using UnityEngine;

public class ParallaxBackground : MonoBehaviour
{
    private float posisiAwalX;
    public GameObject kamera;
    
    [Range(0f, 1f)]
    public float efekParallax = 0.5f; // 0 = ikut kamera penuh (diam di layar), 1 = diam di tempat seperti tanah

    void Start()
    {
        posisiAwalX = transform.position.x;
        
        // Otomatis mencari Main Camera jika lupa dimasukkan manual
        if (kamera == null)
        {
            kamera = Camera.main.gameObject;
        }
    }

    void LateUpdate()
    {
        // Hitung seberapa jauh kamera sudah bergeser dari posisi awal
        float jarakGeserKamera = kamera.transform.position.x * (1 - efekParallax);

        // Geser background mengikuti sebagian pergerakan kamera
        transform.position = new Vector3(posisiAwalX + jarakGeserKamera, transform.position.y, transform.position.z);
    }
}
