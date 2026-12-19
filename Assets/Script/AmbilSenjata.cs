using UnityEngine;

// Pickup senjata. Satu item = satu senjata (pilih Jenis di Inspector).
public class AmbilSenjata : MonoBehaviour
{
    public JenisSenjata jenis = JenisSenjata.Pistol;

    [Header("Efek Melayang (naik turun pelan)")]
    public bool melayang = true;
    public float tinggiMelayang = 0.15f;
    public float kecepatanMelayang = 2f;

    [Header("Suara (Opsional)")]
    public AudioClip suaraAmbil;

    private Vector3 posisiAwal;

    void Start()
    {
        posisiAwal = transform.position;
    }

    void Update()
    {
        if (!melayang) return;
        float naikTurun = Mathf.Sin(Time.time * kecepatanMelayang) * tinggiMelayang;
        transform.position = posisiAwal + Vector3.up * naikTurun;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;

        GerakKarakter karakter = collision.GetComponent<GerakKarakter>();
        if (karakter == null) karakter = collision.GetComponentInParent<GerakKarakter>();

        if (karakter != null)
        {
            karakter.BukaSenjata(jenis);
        }

        if (suaraAmbil != null)
        {
            AudioSource.PlayClipAtPoint(suaraAmbil, transform.position);
        }

        Destroy(gameObject); // Hapus item dari map
    }
}