using System.Collections;
using UnityEngine;

public class MinionController : MonoBehaviour
{
    public int health = 20;
    public float speed = 4.2f;
    public float arenaLimit = 14.5f;
    public PlayerController player;

    public bool isDead = false;
    public bool isHurt = false;
    public bool isLeaping = false;
    public bool isInGround = true;
    public bool canLeap = false;

    public Animator anim;
    public Rigidbody2D rb;
    public SpriteRenderer spriteRenderer;
    public Material flashMaterial;
    public Collider2D bodyCollider;
    public GameObject contactZone;

    public GameObject dirtVFX;
    public GameObject attackVFX;
    public GameObject deathVFX;
    public AudioSource audioSource;
    public AudioClip deathSound;

    Material normalMaterial;

    void Start()
    {
        normalMaterial = spriteRenderer.sharedMaterial;
        bodyCollider.enabled = false;
        contactZone.SetActive(false);
        spriteRenderer.sortingOrder = -7;
        rb.AddForce(Vector2.up * 14.5f, ForceMode2D.Impulse);
        Instantiate(dirtVFX, new Vector3(transform.position.x, 0, 0), Quaternion.identity);
        Invoke("ResetLeap", Random.Range(1f, 2f));
    }

    void Update()
    {
        if (isInGround)
        {
            if (rb.linearVelocity.y < 0)
            {
                isInGround = false;
                bodyCollider.enabled = true;
                contactZone.SetActive(true);
                spriteRenderer.sortingOrder = 4;
            }
            return;
        }

        if (isDead || isHurt || isLeaping || player.isDead)
            return;

        float distance = player.transform.position.x - transform.position.x;

        if (distance > 0)
            transform.localScale = new Vector3(1, 1, 1);
        else
            transform.localScale = new Vector3(-1, 1, 1);

        if (canLeap && Mathf.Abs(distance) < 3.2f)
        {
            StartCoroutine(Leap());
        }
        else if (Mathf.Abs(distance) > 1f)
        {
            transform.Translate(Vector3.right * transform.localScale.x * speed * Time.deltaTime);
        }
    }

    void ResetLeap()
    {
        canLeap = true;
    }

    IEnumerator Leap()
    {
        isLeaping = true;
        canLeap = false;
        anim.SetTrigger("Attack");
        yield return new WaitForSeconds(0.38f);

        Instantiate(attackVFX, transform.position, Quaternion.identity);
        float targetX = Mathf.Clamp(player.transform.position.x, -arenaLimit, arenaLimit);
        rb.AddForce(new Vector2((targetX - transform.position.x) * 2, 8), ForceMode2D.Impulse);
        yield return new WaitForSeconds(0.55f);

        rb.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(0.25f);
        isLeaping = false;
        Invoke("ResetLeap", 1.5f);
    }

    public void Hurt(int damage)
    {
        if (isDead)
            return;

        health -= damage;
        if (health <= 0)
        {
            player.Heal(6);
            Death();
            return;
        }

        StopAllCoroutines();
        CancelInvoke();
        isLeaping = false;
        isHurt = true;
        anim.SetTrigger("Hurt");

        spriteRenderer.sharedMaterial = flashMaterial;
        Invoke("ResetColor", 0.08f);

        rb.linearVelocity = Vector2.zero;
        if (player.transform.position.x < transform.position.x)
            rb.AddForce(new Vector2(4, 5), ForceMode2D.Impulse);
        else
            rb.AddForce(new Vector2(-4, 5), ForceMode2D.Impulse);

        Invoke("EndHurt", 0.35f);
        Invoke("ResetLeap", 1f);
    }

    void EndHurt()
    {
        isHurt = false;
        rb.linearVelocity = Vector2.zero;
    }

    void ResetColor()
    {
        spriteRenderer.sharedMaterial = normalMaterial;
    }

    public void Death()
    {
        if (isDead)
            return;

        isDead = true;
        StopAllCoroutines();
        CancelInvoke();
        spriteRenderer.sharedMaterial = normalMaterial;
        contactZone.SetActive(false);
        anim.SetBool("Dead", true);
        audioSource.PlayOneShot(deathSound, 0.7f);
        Instantiate(deathVFX, transform.position + new Vector3(0, 0.8f, 0), Quaternion.identity);
        Destroy(gameObject, 0.6f);
    }
}
