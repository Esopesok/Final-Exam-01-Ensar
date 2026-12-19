using UnityEngine;

public class AfterImage : MonoBehaviour
{
    public SpriteRenderer spriteRenderer;
    public GameObject ghostPrefab;
    public Color color = Color.white;

    float timeLeft = 0f;
    float ghostTimer = 0f;

    public void Play(float seconds)
    {
        timeLeft = seconds;
    }

    void Update()
    {
        if (timeLeft > 0)
        {
            timeLeft -= Time.deltaTime;
            ghostTimer -= Time.deltaTime;

            if (ghostTimer <= 0)
            {
                ghostTimer = 0.03f;
                GameObject ghost = Instantiate(ghostPrefab, transform.position, Quaternion.identity);
                ghost.transform.localScale = transform.localScale;
                ghost.GetComponent<SpriteRenderer>().sprite = spriteRenderer.sprite;
                ghost.GetComponent<SpriteRenderer>().color = color;
                Destroy(ghost, 0.2f);
            }
        }
    }
}
