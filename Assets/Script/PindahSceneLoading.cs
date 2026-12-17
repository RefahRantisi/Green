using UnityEngine;
using UnityEngine.SceneManagement;

public class PindahSceneLoading : MonoBehaviour
{
    public string namaSceneTujuan = "Scene2"; // Harus sama persis dengan nama file Scene tujuan
    private bool sedangLoading = false;

    void OnTriggerEnter2D(Collider2D tabrakan)
    {
        // Jika yang menyentuh portal adalah Player dan belum dalam proses loading
        if (tabrakan.CompareTag("Player") && !sedangLoading)
        {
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
}
