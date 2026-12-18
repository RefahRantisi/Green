using UnityEngine;

public class AmbilPerisai : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            GerakKarakter karakter = collision.GetComponent<GerakKarakter>();
            if (karakter != null)
            {
                karakter.BukaPerisai();
            }

            Destroy(gameObject); // Hapus item perisai dari map
        }
    }
}
