using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class NyawaPlayer : MonoBehaviour
{
    [Header("Statistik Nyawa Player")]
    public int nyawaMax = 100;
    public int nyawaSekarang;

    [Header("Efek Kena Hit (Berkedip)")]
    public float durasiKebal = 1.2f;      // Lama Player berkedip & kebal sesaat setelah kena hit
    public float kecepatanKedip = 0.1f;  // Makin kecil, kedipannya makin cepat
    private bool sedangKebal = false;

    private SpriteRenderer spriteRenderer;
    private Color warnaAsli;

    void Start()
    {
        nyawaSekarang = nyawaMax;
        spriteRenderer = GetComponent<SpriteRenderer>();
        warnaAsli = spriteRenderer.color;
    }

    public void TerimaDamage(int damage)
    {
        // Abaikan jika Player masih dalam masa berkedip kebal
        if (sedangKebal) return;

        // Cek apakah Player sedang menahan Perisai (Klik Kanan Mouse atau tombol F)
        bool sedangPerisai = false;
        if (Mouse.current != null && Mouse.current.rightButton.isPressed) sedangPerisai = true;
        if (Keyboard.current != null && Keyboard.current.fKey.isPressed) sedangPerisai = true;

        if (sedangPerisai)
        {
            Debug.Log("Serangan ditangkis Perisai! Damage = 0");
            return;
        }

        // Kurangi nyawa Player
        nyawaSekarang -= damage;
        Debug.Log("Player terkena hit! Sisa HP: " + nyawaSekarang);

        if (nyawaSekarang <= 0)
        {
            nyawaSekarang = 0;
            Debug.Log("Player Kalah (Game Over)!");
            // Nanti di sini bisa ditambahkan animasi mati / layar Game Over
        }
        else
        {
            // Jalankan efek berkedip putih
            StartCoroutine(EfekBerkedipPutih());
        }
    }

    IEnumerator EfekBerkedipPutih()
    {
        sedangKebal = true;
        float waktuBerjalan = 0f;

        while (waktuBerjalan < durasiKebal)
        {
            // Ubah jadi putih terang / transparan berkedip
            spriteRenderer.color = new Color(1f, 1f, 1f, 0.25f);
            yield return new WaitForSeconds(kecepatanKedip);

            // Kembalikan ke warna normal
            spriteRenderer.color = warnaAsli;
            yield return new WaitForSeconds(kecepatanKedip);

            waktuBerjalan += kecepatanKedip * 2f;
        }

        spriteRenderer.color = warnaAsli;
        sedangKebal = false;
    }
}
