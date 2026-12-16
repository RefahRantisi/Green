using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class TombolPaham : MonoBehaviour
{
    public GameObject panelPetunjuk; // Tarik PanelPetunjukPerisai ke sini di Inspector

    void Start()
    {
        GetComponent<Button>().onClick.AddListener(KlikPaham);
    }

    void Update()
    {
        // Cek input Keyboard (Spasi atau Enter)
        bool tekanKeyboard = Keyboard.current != null &&
                            (Keyboard.current.spaceKey.wasPressedThisFrame ||
                             Keyboard.current.enterKey.wasPressedThisFrame ||
                             Keyboard.current.numpadEnterKey.wasPressedThisFrame);

        // Cek input Stik PS (Tombol Silang / X)
        bool tekanStik = Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;

        if (tekanKeyboard || tekanStik)
        {
            KlikPaham();
        }
    }

    public void KlikPaham()
    {
        if (panelPetunjuk != null)
        {
            panelPetunjuk.SetActive(false);
        }
        else if (transform.parent != null)
        {
            transform.parent.gameObject.SetActive(false);
        }

        Time.timeScale = 1f;
    }
}
