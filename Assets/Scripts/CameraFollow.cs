using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform player;
    public Transform boss;
    public float followSpeed = 6f;
    public float minX = -6.4f;
    public float maxX = 6.4f;

    float shakeStrength;
    float shakeTime;

    void Update()
    {
        float x = player.position.x + (boss.position.x - player.position.x) * 0.35f;
        if (x > maxX)
            x = maxX;
        if (x < minX)
            x = minX;

        Vector3 target = new Vector3(x, 3.6f, -10);
        transform.position = Vector3.Lerp(transform.position, target, followSpeed * Time.deltaTime);

        if (shakeTime > 0)
        {
            shakeTime -= Time.deltaTime;
            transform.position += new Vector3(Random.Range(-shakeStrength, shakeStrength), Random.Range(-shakeStrength, shakeStrength), 0);
        }
    }

    public void Shake(float strength, float time)
    {
        shakeStrength = strength;
        shakeTime = time;
    }
}
