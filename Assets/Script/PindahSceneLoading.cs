using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PindahSceneLoading : MonoBehaviour
{
    public string namaSceneTujuan = "Scene2"; // Harus sama persis dengan nama file Scene 2
    public GameObject layarLoading;         // Masukkan objek LayarLoading dari Hierarchy
    public float lamaLoading = 2f;          // Waktu tampil layar loading (dalam detik)

    private bool sedangLoading = false;

    void OnTriggerEnter2D(Collider2D tabrakan)
    {
        // Jika yang menyentuh portal adalah Player dan belum dalam proses loading
        if (tabrakan.CompareTag("Player") && !sedangLoading)
        {
            sedangLoading = true;
            StartCoroutine(ProsesLoadingScene());
        }
    }

    IEnumerator ProsesLoadingScene()
    {
        // Munculkan layar hitam & tulisan LOADING...
        if (layarLoading != null)
        {
            layarLoading.SetActive(true);
        }

        // Tunggu beberapa detik agar efek loading terlihat
        yield return new WaitForSeconds(lamaLoading);

        // Pindah ke Scene 2 secara asynchronous (mulus tanpa macet)
        AsyncOperation operasiMuat = SceneManager.LoadSceneAsync(namaSceneTujuan);
        while (!operasiMuat.isDone)
        {
            yield return null;
        }
    }
}
