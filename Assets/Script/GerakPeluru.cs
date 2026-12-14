using UnityEngine;

public class GerakPeluru : MonoBehaviour
{
    public float kecepatanPeluru = 15f;
    public float waktuHancur = 2f;
    private float arahGerak = 0f;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        Destroy(gameObject, waktuHancur);
    }

    public void Luncurkan(float arahX)
    {
        arahGerak = arahX;
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        // Paksa meluncur lurus mendatar (Y = 0)
        rb.linearVelocity = new Vector2(arahGerak * kecepatanPeluru, 0f);

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = (arahGerak < 0);
        }
    }

    void FixedUpdate()
    {
        // Jaga agar kecepatan peluru selalu konstan mendatar selama terbang
        if (rb != null && arahGerak != 0f)
        {
            rb.linearVelocity = new Vector2(arahGerak * kecepatanPeluru, 0f);
        }
    }

    void OnTriggerEnter2D(Collider2D tabrakan)
    {
        if (tabrakan.CompareTag("Player") || tabrakan.isTrigger) return;
        Destroy(gameObject);
    }
}
