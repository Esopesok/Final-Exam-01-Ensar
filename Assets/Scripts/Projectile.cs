using UnityEngine;

public class Projectile : MonoBehaviour
{
    public int damage = 10;
    public int reflectedDamage = 20;
    public float speed = 8f;
    public bool hitSomething = false;
    public bool isReflected = false;
    public BossController boss;

    public SpriteRenderer spriteRenderer;
    public ParticleSystem trail;
    public GameObject glow;
    public GameObject explosionVFX;
    public AudioSource audioSource;
    public AudioClip explosionSound;

    void Start()
    {
        Destroy(gameObject, 5f);
    }

    void Update()
    {
        if (hitSomething == false)
            transform.Translate(Vector3.right * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (hitSomething)
            return;

        if (collision.CompareTag("Player") && isReflected == false)
        {
            PlayerController player = collision.GetComponent<PlayerController>();

            if (player.isDashing || player.isInvincible)
                return;

            if (player.CanParry(transform.position.x))
            {
                player.Parry();
                isReflected = true;
                speed = 18f;
                gameObject.layer = LayerMask.NameToLayer("PlayerAttack");
                Vector3 target = boss.transform.position + new Vector3(0, 1.6f, 0);
                transform.right = target - transform.position;
            }
            else
            {
                player.Hurt(damage, transform.position.x);
                Explode();
            }
        }

        if (collision.CompareTag("Boss") && isReflected)
        {
            collision.GetComponent<BossController>().Hurt(reflectedDamage);
            Explode();
        }

        if (collision.CompareTag("Minion") && isReflected)
        {
            collision.GetComponent<MinionController>().Hurt(reflectedDamage);
            Explode();
        }

        if (collision.CompareTag("Ground"))
            Explode();
    }

    void Explode()
    {
        hitSomething = true;
        spriteRenderer.enabled = false;
        glow.SetActive(false);
        trail.Stop();
        audioSource.PlayOneShot(explosionSound, 0.3f);
        Instantiate(explosionVFX, transform.position, Quaternion.identity);
        Destroy(gameObject, 0.8f);
    }
}
