using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    public int damage = 6;
    public BossController boss;

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") == false)
            return;

        PlayerController player = collision.GetComponent<PlayerController>();

        if (player.CanParry(transform.position.x))
        {
            player.Parry();
            if (boss != null)
                boss.GetParried();
        }
        else
        {
            player.Hurt(damage, transform.position.x);
        }
    }
}
