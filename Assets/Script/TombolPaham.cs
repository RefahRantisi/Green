using UnityEngine;
using UnityEngine.UI;

public class TombolPaham : MonoBehaviour
{
    void Start()
    {
        // Otomatis hubungkan klik tombol ini ke fungsi TutupPetunjuk
        GetComponent<Button>().onClick.AddListener(KlikPaham);
    }

    void KlikPaham()
    {
        // Cari Player yang sedang aktif di scene
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            GerakKarakter scriptKarakter = player.GetComponent<GerakKarakter>();
            if (scriptKarakter != null)
            {
                scriptKarakter.TutupPetunjuk();
            }
        }
    }
}
