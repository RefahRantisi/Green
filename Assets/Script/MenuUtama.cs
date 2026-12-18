using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class MenuUtama : MonoBehaviour
{
    [Header("Pengaturan Scene")]
    public string namaSceneGame = "Sceneawal";

    [Header("Referensi Tombol")]
    public GameObject tombolPlay;
    public GameObject tombolQuit;

    void Update()
    {
        if (EventSystem.current == null) return;

        bool tekanAtas = false;
        bool tekanBawah = false;
        GameObject terpilihSaatIni = EventSystem.current.currentSelectedGameObject;

        // 1. Cek Input dari Keyboard
        if (Keyboard.current != null)
        {
            if (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame)
                tekanAtas = true;
            if (Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame)
                tekanBawah = true;

            if (Keyboard.current.spaceKey.wasPressedThisFrame && terpilihSaatIni != null)
            {
                terpilihSaatIni.GetComponent<Button>()?.onClick.Invoke();
            }
        }

        // 2. Cek Input dari Stik PS (Tombol X / buttonWest)
        if (Gamepad.current != null)
        {
            if (Gamepad.current.dpad.up.wasPressedThisFrame || Gamepad.current.leftStick.up.wasPressedThisFrame)
                tekanAtas = true;
            if (Gamepad.current.dpad.down.wasPressedThisFrame || Gamepad.current.leftStick.down.wasPressedThisFrame)
                tekanBawah = true;

            if (Gamepad.current.buttonWest.wasPressedThisFrame && terpilihSaatIni != null)
            {
                terpilihSaatIni.GetComponent<Button>()?.onClick.Invoke();
            }
        }

        // 3. Jalankan perpindahan sorotan tombol (Play <-> Quit)
        if (tekanAtas || tekanBawah)
        {
            if (terpilihSaatIni == null)
            {
                EventSystem.current.SetSelectedGameObject(tekanBawah ? tombolPlay : tombolQuit);
            }
            else if (terpilihSaatIni == tombolPlay)
            {
                EventSystem.current.SetSelectedGameObject(tombolQuit);
            }
            else if (terpilihSaatIni == tombolQuit)
            {
                EventSystem.current.SetSelectedGameObject(tombolPlay);
            }
        }
    }

    public void MulaiGame()
    {
        PlayerPrefs.SetInt("StatusPunyaPerisai", 0);
        PlayerPrefs.Save();

        Time.timeScale = 1f;

        // Panggil layar loading saat pindah ke Sceneawal
        if (PengaturLoading.Instance != null)
        {
            PengaturLoading.Instance.PindahScene(namaSceneGame);
        }
        else
        {
            SceneManager.LoadScene(namaSceneGame);
        }
    }

    public void KeluarGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
