using UnityEngine;

public class MonsterSpawner : MonoBehaviour
{
    [Header("Pengaturan Spawn")]
    public GameObject prefabMonster; // Masukkan Prefab 'tiny' ke sini
    public float jedaSpawn = 3f;     // Muncul setiap 3 detik
    public float jarakDariKananLayar = 2f; // Seberapa jauh di luar tepi kanan kamera
    public float tinggiY = -2.5f;    // Sesuaikan dengan tinggi permukaan tanah (Lantai)

    private Camera cam;
    private float timer;

    void Start()
    {
        cam = Camera.main;
        timer = jedaSpawn; // Langsung spawn di awal game (ubah ke 0f jika ingin menunggu dulu)
    }

    void Update()
    {
        if (prefabMonster == null || cam == null) return;

        timer += Time.deltaTime;

        if (timer >= jedaSpawn)
        {
            MunculkanMonster();
            timer = 0f;
        }
    }

    void MunculkanMonster()
    {
        // Menghitung batas tepi kanan layar kamera secara dinamis
        float tepiKananKamera = cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, 0f)).x;

        // Tentukan posisi spawn di luar layar sebelah kanan
        Vector3 posisiSpawn = new Vector3(tepiKananKamera + jarakDariKananLayar, tinggiY, 0f);

        Instantiate(prefabMonster, posisiSpawn, Quaternion.identity);
    }
}
