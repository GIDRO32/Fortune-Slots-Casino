using UnityEngine;

// Gentle idle movement: up and down with a slight sway.
public class Floating : MonoBehaviour
{
    public float height = 10f;
    public float sway = 1.5f;
    public float speed = 1.6f;
    private Vector3 start;

    void Start()
    {
        start = transform.localPosition;
    }

    void Update()
    {
        transform.localPosition = start + Vector3.up * Mathf.Sin(Time.time * speed) * height;
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * speed * 0.7f) * sway);
    }
}
