using UnityEngine;

public class Sword : MonoBehaviour
{
    public int damage = 10;
    public PlayerController player;
    public GameObject hitVFX;
    public AudioSource audioSource;
    public AudioClip hitSound;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Boss"))
        {
            collision.GetComponent<BossController>().Hurt(damage);
        }
        else if (collision.CompareTag("Minion"))
        {
            collision.GetComponent<MinionController>().Hurt(damage);
        }
        else
        {
            return;
        }

        Instantiate(hitVFX, collision.ClosestPoint(transform.position), Quaternion.identity);
        audioSource.PlayOneShot(hitSound, 0.8f);

        if (damage > 10)
        {
            player.gameManager.HitStop(0.1f);
            player.cameraFollow.Shake(0.28f, 0.22f);
        }
        else
        {
            player.gameManager.HitStop(0.05f);
            player.cameraFollow.Shake(0.14f, 0.12f);
        }
    }
}
