using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BossController : MonoBehaviour
{
    public int health = 450;
    public int maxHealth = 450;
    public float arenaLimit = 13f;

    public float attackDelay = 1.5f;
    public float moveSpeed = 2.2f;
    public float lungeSpeed = 30f;
    public float seedSpeed = 8f;
    public int seedShots = 1;
    public int thornCount = 7;
    public int lungeCount = 1;
    public int minionCount = 2;

    public bool isDead = false;
    public bool isPhase2 = false;
    public bool isStunned = false;
    public bool isWalking = false;
    public bool isAttacking = false;
    public bool isLunging = false;
    public bool isInvincible = false;

    public PlayerController player;
    public GameManager gameManager;
    public UIManager uiManager;
    public CameraFollow cameraFollow;

    public Animator anim;
    public RuntimeAnimatorController phase2Animator;
    public SpriteRenderer spriteRenderer;
    public Material flashMaterial;
    public AfterImage afterImage;
    public Transform castPoint;

    public GameObject contactZone;
    public GameObject clawZone;
    public GameObject lungeZone;

    public Image HPBar;
    public Image HPBarTrail;
    public TMP_Text HPText;

    public GameObject seedPrefab;
    public GameObject seedPrefabPhase2;
    public GameObject thornPrefab;
    public GameObject thornPrefabPhase2;
    public GameObject minionPrefab;

    public GameObject castVFX;
    public GameObject castVFXPhase2;
    public GameObject slashVFX;
    public GameObject glintVFX;
    public GameObject vanishVFX;
    public GameObject enrageVFX;
    public GameObject deathVFX;
    public GameObject phase2Aura;

    public AudioSource audioSource;
    public AudioClip castSound;
    public AudioClip clawSound;
    public AudioClip glintSound;
    public AudioClip lungeSound;
    public AudioClip vanishSound;
    public AudioClip summonSound;
    public AudioClip roarSound;
    public AudioClip deathSound;

    int lastAttack = -1;
    float minionTimer = 9f;
    bool canFlinch = true;
    Material normalMaterial;

    void Start()
    {
        normalMaterial = spriteRenderer.sharedMaterial;
        health = maxHealth;
        clawZone.SetActive(false);
        lungeZone.SetActive(false);
        phase2Aura.SetActive(false);
        HPBar.fillAmount = 1;
        HPText.text = health + " / " + maxHealth;
        LookAtPlayer();
        StartCoroutine(FightLoop(1.8f));
    }

    void Update()
    {
        HPBarTrail.fillAmount = Mathf.MoveTowards(HPBarTrail.fillAmount, HPBar.fillAmount, 0.5f * Time.deltaTime);
        minionTimer -= Time.deltaTime;

        if (isWalking)
        {
            LookAtPlayer();
            float distance = Mathf.Abs(player.transform.position.x - transform.position.x);
            float direction = 0;
            if (distance > 5)
                direction = transform.localScale.x;
            else if (distance < 4)
                direction = -transform.localScale.x;

            if (Mathf.Abs(transform.position.x + direction * 0.5f) > arenaLimit)
                direction = 0;

            anim.SetBool("Moving", direction != 0);
            Move(direction, moveSpeed);
        }
        else
        {
            anim.SetBool("Moving", false);
        }

        if (isLunging)
            Move(transform.localScale.x, lungeSpeed);
    }

    IEnumerator FightLoop(float startDelay)
    {
        yield return new WaitForSeconds(startDelay);

        while (isDead == false && player.isDead == false)
        {
            isWalking = true;
            yield return new WaitForSeconds(attackDelay / 2);
            if (Mathf.Abs(player.transform.position.x - transform.position.x) > 3.4f)
                yield return new WaitForSeconds(attackDelay / 2);
            isWalking = false;

            isAttacking = true;
            LookAtPlayer();

            if (minionTimer <= 0 && GameObject.FindGameObjectsWithTag("Minion").Length == 0)
            {
                yield return StartCoroutine(SummonMinions());
            }
            else
            {
                int attack = Random.Range(0, 4);
                while (attack == lastAttack)
                    attack = Random.Range(0, 4);

                if (attack == 0 && Mathf.Abs(player.transform.position.x - transform.position.x) > 3.4f && isPhase2 == false)
                    attack = 2;
                lastAttack = attack;

                if (attack == 0)
                    yield return StartCoroutine(ClawSweep());
                if (attack == 1)
                    yield return StartCoroutine(Lunge());
                if (attack == 2)
                    yield return StartCoroutine(ShootSeeds());
                if (attack == 3)
                    yield return StartCoroutine(ThornRain());
            }
            isAttacking = false;
        }
    }

    IEnumerator ShootSeeds()
    {
        for (int i = 0; i < seedShots; i++)
        {
            LookAtPlayer();
            anim.SetTrigger("Attack");
            yield return new WaitForSeconds(0.42f);

            ShootSeed(-14);
            ShootSeed(0);
            ShootSeed(14);
            Instantiate(castVFX, castPoint.position, Quaternion.identity);
            audioSource.PlayOneShot(castSound, 0.8f);
            cameraFollow.Shake(0.1f, 0.15f);
            yield return new WaitForSeconds(0.4f);
        }
    }

    void ShootSeed(float angle)
    {
        GameObject seed = Instantiate(seedPrefab, castPoint.position, Quaternion.identity);
        Vector3 target = player.transform.position + new Vector3(0, 0.8f, 0);
        seed.transform.right = target - castPoint.position;
        seed.transform.Rotate(0, 0, angle);
        seed.GetComponent<Projectile>().speed = seedSpeed;
        seed.GetComponent<Projectile>().boss = this;
    }

    IEnumerator ThornRain()
    {
        anim.SetTrigger("Summon");
        yield return new WaitForSeconds(0.42f);
        Instantiate(castVFX, castPoint.position, Quaternion.identity);
        audioSource.PlayOneShot(summonSound, 0.8f);

        for (int i = 0; i < thornCount; i++)
        {
            float x = player.transform.position.x;
            if (i % 3 != 0)
                x += Random.Range(-5f, 5f);
            x = Mathf.Clamp(x, -arenaLimit, arenaLimit);

            GameObject thorn = Instantiate(thornPrefab, new Vector3(x, 9, 0), Quaternion.Euler(0, 0, -90));
            thorn.GetComponent<Projectile>().speed = seedSpeed;
            thorn.GetComponent<Projectile>().boss = this;
            yield return new WaitForSeconds(0.17f);
        }
        yield return new WaitForSeconds(0.4f);
    }

    IEnumerator ClawSweep()
    {
        if (isPhase2)
        {
            isInvincible = true;
            contactZone.SetActive(false);
            spriteRenderer.enabled = false;
            Instantiate(vanishVFX, transform.position + new Vector3(0, 1.6f, 0), Quaternion.identity);
            audioSource.PlayOneShot(vanishSound, 0.8f);
            yield return new WaitForSeconds(0.4f);

            float x = player.transform.position.x - player.transform.localScale.x * 2;
            x = Mathf.Clamp(x, -arenaLimit, arenaLimit);
            transform.position = new Vector3(x, transform.position.y, 0);
            LookAtPlayer();

            Instantiate(vanishVFX, transform.position + new Vector3(0, 1.6f, 0), Quaternion.identity);
            spriteRenderer.enabled = true;
            contactZone.SetActive(true);
            isInvincible = false;
        }

        anim.SetTrigger("Slash");
        yield return new WaitForSeconds(0.42f);

        audioSource.PlayOneShot(clawSound, 0.9f);
        SpawnSlash();
        clawZone.SetActive(true);
        yield return new WaitForSeconds(0.1f);
        clawZone.SetActive(false);
        yield return new WaitForSeconds(0.3f);
    }

    IEnumerator Lunge()
    {
        for (int i = 0; i < lungeCount; i++)
        {
            LookAtPlayer();
            anim.SetTrigger("Lunge");
            yield return new WaitForSeconds(0.28f);

            Instantiate(glintVFX, transform.position + new Vector3(transform.localScale.x * 0.5f, 2.2f, 0), Quaternion.identity);
            audioSource.PlayOneShot(glintSound, 0.8f);
            yield return new WaitForSeconds(0.24f);

            audioSource.PlayOneShot(lungeSound, 0.9f);
            afterImage.Play(0.27f);
            SpawnSlash();
            contactZone.SetActive(false);
            lungeZone.SetActive(true);
            isLunging = true;
            yield return new WaitForSeconds(0.27f);
            isLunging = false;
            lungeZone.SetActive(false);
            contactZone.SetActive(true);
            yield return new WaitForSeconds(0.4f);
        }
    }

    IEnumerator SummonMinions()
    {
        anim.SetTrigger("Summon");
        yield return new WaitForSeconds(0.42f);
        Instantiate(castVFX, castPoint.position, Quaternion.identity);
        audioSource.PlayOneShot(summonSound, 0.8f);

        for (int i = 0; i < minionCount; i++)
        {
            float x = transform.position.x + Random.Range(-3.5f, 3.5f);
            x = Mathf.Clamp(x, -arenaLimit, arenaLimit);
            GameObject minion = Instantiate(minionPrefab, new Vector3(x, -1.6f, 0), Quaternion.identity);
            minion.GetComponent<MinionController>().player = player;
        }
        minionTimer = 16f;
        yield return new WaitForSeconds(0.4f);
    }

    void SpawnSlash()
    {
        cameraFollow.Shake(0.15f, 0.2f);
        Vector3 position = transform.position + new Vector3(transform.localScale.x * 1.8f, 1.5f, 0);
        GameObject slash = Instantiate(slashVFX, position, Quaternion.identity);
        slash.transform.localScale = transform.localScale;
    }

    void Move(float direction, float speed)
    {
        transform.Translate(Vector3.right * direction * speed * Time.deltaTime);
        float x = Mathf.Clamp(transform.position.x, -arenaLimit, arenaLimit);
        transform.position = new Vector3(x, transform.position.y, 0);
    }

    void LookAtPlayer()
    {
        if (player.transform.position.x > transform.position.x)
            transform.localScale = new Vector3(1, 1, 1);
        else
            transform.localScale = new Vector3(-1, 1, 1);
    }

    public void GetParried()
    {
        if (isDead || isInvincible)
            return;
        StopAttack();
        StartCoroutine(Stun());
    }

    IEnumerator Stun()
    {
        isStunned = true;
        isAttacking = true;
        contactZone.SetActive(false);
        anim.SetBool("Stunned", true);
        uiManager.ShowBanner("PARRY");
        yield return new WaitForSeconds(1.6f);

        anim.SetBool("Stunned", false);
        contactZone.SetActive(true);
        isStunned = false;
        isAttacking = false;
        StartCoroutine(FightLoop(0f));
    }

    void StopAttack()
    {
        StopAllCoroutines();
        isWalking = false;
        isAttacking = false;
        isLunging = false;
        isStunned = false;
        clawZone.SetActive(false);
        lungeZone.SetActive(false);
        anim.SetBool("Stunned", false);
    }

    public void Hurt(int damage)
    {
        if (isDead || isInvincible)
            return;

        if (isStunned)
            damage = damage * 3 / 2;

        health -= damage;
        if (health < 0)
            health = 0;
        HPBar.fillAmount = (float)health / maxHealth;
        HPText.text = health + " / " + maxHealth;

        spriteRenderer.sharedMaterial = flashMaterial;
        Invoke("ResetColor", 0.08f);

        if (health <= 0)
        {
            StopAttack();
            if (isPhase2)
                Death();
            else
                StartCoroutine(EnterPhase2());
        }
        else if (isAttacking == false && canFlinch)
        {
            canFlinch = false;
            anim.SetTrigger("Hurt");
            Invoke("ResetFlinch", 1.2f);
        }
    }

    void ResetColor()
    {
        spriteRenderer.sharedMaterial = normalMaterial;
    }

    void ResetFlinch()
    {
        canFlinch = true;
    }

    IEnumerator EnterPhase2()
    {
        isPhase2 = true;
        isAttacking = true;
        isInvincible = true;
        contactZone.SetActive(false);
        anim.SetTrigger("Enrage");
        gameManager.music.Stop();
        gameManager.HitStop(0.4f);
        yield return new WaitForSeconds(0.85f);

        maxHealth = 550;
        health = maxHealth;
        HPBar.fillAmount = 1;
        HPBarTrail.fillAmount = 1;
        HPText.text = health + " / " + maxHealth;
        phase2Aura.SetActive(true);
        Instantiate(enrageVFX, transform.position + new Vector3(0, 2.4f, 0), Quaternion.identity);
        audioSource.PlayOneShot(roarSound, 1f);
        gameManager.PlayPhase2Music();
        cameraFollow.Shake(0.4f, 0.8f);
        uiManager.Flash(new Color(1f, 0.1f, 0.15f, 0.35f));
        uiManager.ShowBanner("PHASE II");
        yield return new WaitForSeconds(1.15f);

        attackDelay = 0.95f;
        moveSpeed = 3.6f;
        seedSpeed = 10f;
        seedShots = 2;
        thornCount = 13;
        lungeCount = 2;
        minionCount = 3;
        minionTimer = 6f;
        seedPrefab = seedPrefabPhase2;
        thornPrefab = thornPrefabPhase2;
        castVFX = castVFXPhase2;
        anim.runtimeAnimatorController = phase2Animator;

        contactZone.SetActive(true);
        isInvincible = false;
        isAttacking = false;
        StartCoroutine(FightLoop(0.2f));
    }

    void Death()
    {
        isDead = true;
        contactZone.SetActive(false);
        phase2Aura.SetActive(false);
        anim.SetBool("Dead", true);
        Instantiate(deathVFX, transform.position + new Vector3(0, 1.6f, 0), Quaternion.identity);
        audioSource.PlayOneShot(deathSound, 1f);
        cameraFollow.Shake(0.35f, 1f);

        GameObject[] minions = GameObject.FindGameObjectsWithTag("Minion");
        foreach (GameObject minion in minions)
            minion.GetComponent<MinionController>().Death();

        gameManager.Win();
    }
}
