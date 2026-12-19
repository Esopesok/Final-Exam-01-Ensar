using UnityEngine;

public class ParallaxController : MonoBehaviour
{
    public Transform cam;
    public float parallaxEffect = 0.5f;

    float startX;

    void Start()
    {
        startX = transform.position.x;
    }

    void LateUpdate()
    {
        float distance = cam.position.x * parallaxEffect;
        transform.position = new Vector3(startX + distance, transform.position.y, transform.position.z);
    }
}
