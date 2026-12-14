using UnityEngine;

public class KameraIkut : MonoBehaviour
{
    public Transform target; // Karakter yang diikuti
    public float kehalusan = 5f;
    public float jarakOffsetX = 0f; // Geser posisi kamera agak ke kiri/kanan dari karakter jika perlu

    [Header("Batas Gambar Background")]
    public bool pakaiBatas = true;
    public float batasKiri = -10f;
    public float batasKanan = 10f;

    void LateUpdate()
    {
        if (target == null) return;

        // Ambil posisi X dari target, sedangkan Y dan Z tetap pakai posisi kamera sekarang (tidak ikut naik-turun saat lompat)
        float tujuanX = target.position.x + jarakOffsetX;

        if (pakaiBatas)
        {
            tujuanX = Mathf.Clamp(tujuanX, batasKiri, batasKanan);
        }

        Vector3 posisiTujuan = new Vector3(tujuanX, transform.position.y, transform.position.z);

        // Gerakkan kamera secara halus hanya ke kiri dan kanan
        transform.position = Vector3.Lerp(transform.position, posisiTujuan, kehalusan * Time.deltaTime);
    }
}
