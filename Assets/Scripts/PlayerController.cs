using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
    public int health = 150;
    public int maxHealth = 150;
    public float speed = 7f;
    public float jumpForce = 14f;
    public float dashSpeed = 21f;
    public float arenaLimit = 14.5f;

    public bool isDead = false;
    public bool isHurt = false;
    public bool isAttacking = false;
    public bool isBlocking = false;
    public bool isParrying = false;
    public bool isDashing = false;
    public bool isInvincible = false;
    public bool onGround = false;

    public Animator anim;
    public Rigidbody2D rb;
    public SpriteRenderer spriteRenderer;
    public Sword sword;
    public AfterImage afterImage;

    public Image HPBar;
    public Image HPBarTrail;
    public TMP_Text HPText;

    public GameManager gameManager;
    public UIManager uiManager;
    public CameraFollow cameraFollow;

    public GameObject slashVFX;
    public GameObject blockVFX;
    public GameObject parryVFX;
    public GameObject dustVFX;

    public AudioSource audioSource;
    public AudioClip slashSound;
    public AudioClip heavySlashSound;
    public AudioClip jumpSound;
    public AudioClip dashSound;
    public AudioClip blockSound;
    public AudioClip parrySound;
    public AudioClip hurtSound;

    int combo = 0;
    float comboTimer = 0f;
    bool nextAttack = false;
    bool canDash = true;
    bool canParry = true;

    void Start()
    {
        health = maxHealth;
        sword.gameObject.SetActive(false);
        HPBar.fillAmount = 1;
        HPText.text = health + " / " + maxHealth;
    }

    void Update()
    {
        HPBarTrail.fillAmount = Mathf.MoveTowards(HPBarTrail.fillAmount, HPBar.fillAmount, 0.5f * Time.deltaTime);
        anim.SetBool("Grounded", onGround);
        anim.SetFloat("VelocityY", rb.linearVelocity.y);

        if (isDead || isHurt || gameManager.isGameOver || gameManager.isPaused)
        {
            isBlocking = false;
            anim.SetBool("Block", false);
            anim.SetFloat("Speed", 0);
            return;
        }

        if (isDashing)
        {
            Move(transform.localScale.x, dashSpeed);
            return;
        }

        if (Keyboard.current.leftShiftKey.wasPressedThisFrame && canDash)
        {
            StopAttack();
            isDashing = true;
            canDash = false;
            isBlocking = false;
            anim.SetBool("Block", false);
            anim.SetTrigger("Dash");
            rb.gravityScale = 0;
            rb.linearVelocity = Vector2.zero;
            afterImage.Play(0.17f);
            SpawnVFX(dustVFX, transform.position);
            audioSource.PlayOneShot(dashSound, 0.6f);
            Invoke("EndDash", 0.17f);
            Invoke("ResetDash", 0.55f);
            return;
        }

        bool blockPressed = Keyboard.current.kKey.isPressed || Mouse.current.rightButton.isPressed;
        bool wasBlocking = isBlocking;
        if (blockPressed && onGround && isAttacking)
            StopAttack();
        isBlocking = blockPressed && onGround;
        anim.SetBool("Block", isBlocking);

        if (isBlocking && wasBlocking == false && canParry)
        {
            isParrying = true;
            canParry = false;
            Invoke("EndParry", 0.18f);
            Invoke("ResetParry", 0.35f);
        }

        float direction = 0;
        if (Keyboard.current.aKey.isPressed)
            direction = -1;
        else if (Keyboard.current.dKey.isPressed)
            direction = 1;

        if (isBlocking)
            direction = 0;

        anim.SetFloat("Speed", Mathf.Abs(direction));

        if (direction != 0)
            transform.localScale = new Vector3(direction, 1, 1);

        if (isAttacking && onGround)
            Move(direction, speed * 0.35f);
        else
            Move(direction, speed);

        if (Keyboard.current.spaceKey.wasPressedThisFrame && onGround && isBlocking == false)
        {
            onGround = false;
            rb.linearVelocity = Vector2.zero;
            rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            SpawnVFX(dustVFX, transform.position);
            audioSource.PlayOneShot(jumpSound, 0.5f);
        }

        if (Keyboard.current.spaceKey.wasReleasedThisFrame && rb.linearVelocity.y > 0)
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y / 2);

        if (Keyboard.current.jKey.wasPressedThisFrame || Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (isAttacking)
                nextAttack = true;
            else if (isBlocking == false)
                StartCoroutine(Attack());
        }

        comboTimer -= Time.deltaTime;
        if (comboTimer <= 0 && isAttacking == false)
            combo = 0;
    }

    void Move(float direction, float moveSpeed)
    {
        transform.Translate(Vector3.right * direction * moveSpeed * Time.deltaTime);

        float x = Mathf.Clamp(transform.position.x, -arenaLimit, arenaLimit);
        transform.position = new Vector3(x, transform.position.y, 0);
    }

    void EndDash()
    {
        isDashing = false;
        rb.gravityScale = 3.8f;
    }

    void ResetDash()
    {
        canDash = true;
    }

    void EndParry()
    {
        isParrying = false;
    }

    void ResetParry()
    {
        canParry = true;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground") && rb.linearVelocity.y < 0.1f)
            onGround = true;
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
            onGround = false;
    }

    IEnumerator Attack()
    {
        isAttacking = true;
        nextAttack = false;
        anim.SetInteger("Combo", combo);
        anim.SetTrigger("Attack");

        if (combo == 2)
        {
            sword.damage = 18;
            audioSource.PlayOneShot(heavySlashSound, 0.7f);
            yield return new WaitForSeconds(0.18f);
        }
        else
        {
            sword.damage = 10;
            audioSource.PlayOneShot(slashSound, 0.7f);
            yield return new WaitForSeconds(0.1f);
        }

        SpawnVFX(slashVFX, sword.transform.position);
        sword.gameObject.SetActive(true);
        yield return new WaitForSeconds(0.08f);
        sword.gameObject.SetActive(false);
        yield return new WaitForSeconds(0.14f);

        isAttacking = false;
        comboTimer = 0.4f;
        combo++;
        if (combo > 2)
            combo = 0;

        if (nextAttack && isBlocking == false)
            StartCoroutine(Attack());
    }

    void StopAttack()
    {
        StopAllCoroutines();
        isAttacking = false;
        nextAttack = false;
        sword.gameObject.SetActive(false);
        anim.ResetTrigger("Attack");
    }

    public bool CanParry(float attackerX)
    {
        bool inFront = (attackerX - transform.position.x) * transform.localScale.x > -0.4f;
        return isBlocking && isParrying && isInvincible == false && inFront;
    }

    public void Parry()
    {
        isInvincible = true;
        Invoke("EndInvincible", 0.25f);
        gameManager.parryCount++;
        SpawnVFX(parryVFX, transform.position + new Vector3(transform.localScale.x * 0.7f, 1, 0));
        audioSource.PlayOneShot(parrySound, 0.9f);
        gameManager.HitStop(0.12f);
        cameraFollow.Shake(0.2f, 0.18f);
        uiManager.Flash(new Color(1f, 1f, 1f, 0.15f));
    }

    public void Hurt(int damage, float attackerX)
    {
        if (isDead || isDashing || isInvincible || gameManager.isGameOver)
            return;

        isInvincible = true;
        bool inFront = (attackerX - transform.position.x) * transform.localScale.x > -0.4f;

        if (isBlocking && inFront)
        {
            damage = damage / 6;
            SpawnVFX(blockVFX, transform.position + new Vector3(transform.localScale.x * 0.7f, 1, 0));
            audioSource.PlayOneShot(blockSound, 0.8f);
            gameManager.HitStop(0.05f);
            cameraFollow.Shake(0.12f, 0.12f);
            Invoke("EndInvincible", 0.3f);
        }
        else
        {
            StopAttack();
            combo = 0;
            isHurt = true;
            spriteRenderer.color = new Color(1f, 0.5f, 0.5f, 0.7f);
            anim.SetTrigger("Hurt");
            audioSource.PlayOneShot(hurtSound, 0.9f);
            gameManager.HitStop(0.1f);
            cameraFollow.Shake(0.3f, 0.25f);
            uiManager.Flash(new Color(1f, 0.1f, 0.2f, 0.15f));

            rb.linearVelocity = Vector2.zero;
            if (attackerX > transform.position.x)
                rb.AddForce(new Vector2(-5, 5), ForceMode2D.Impulse);
            else
                rb.AddForce(new Vector2(5, 5), ForceMode2D.Impulse);

            Invoke("EndHurt", 0.28f);
            Invoke("EndInvincible", 0.9f);
        }

        health -= damage;
        if (health < 0)
            health = 0;
        HPBar.fillAmount = (float)health / maxHealth;
        HPText.text = health + " / " + maxHealth;

        if (health <= 0)
        {
            isDead = true;
            anim.SetBool("Dead", true);
            gameManager.Lose();
        }
    }

    void EndHurt()
    {
        isHurt = false;
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
    }

    void EndInvincible()
    {
        isInvincible = false;
        spriteRenderer.color = Color.white;
    }

    public void Heal(int amount)
    {
        if (isDead)
            return;

        health += amount;
        if (health > maxHealth)
            health = maxHealth;
        HPBar.fillAmount = (float)health / maxHealth;
        HPText.text = health + " / " + maxHealth;
    }

    void SpawnVFX(GameObject VFX, Vector3 position)
    {
        GameObject effect = Instantiate(VFX, position, Quaternion.identity);
        effect.transform.localScale = transform.localScale;
    }
}
