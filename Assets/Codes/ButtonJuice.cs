using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Makes a button sink while it is pressed and spring back when released.
// SceneJuice adds it to every button, so there is nothing to set up in the scenes.
public class ButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    Button button;
    Vector3 normalScale;
    float scale = 1f;
    float velocity;
    bool pressed;

    void Awake()
    {
        button = GetComponent<Button>();
        normalScale = transform.localScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pressed = button == null || button.interactable;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pressed = false;
    }

    void Update()
    {
        float target = pressed ? 0.88f : 1f;
        if (scale == target && velocity == 0f) return;

        // A damped spring; the time step is capped so that a slow frame cannot make it explode.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.02f);
        velocity += ((target - scale) * 700f - velocity * 26f) * dt;
        scale += velocity * dt;
        if (Mathf.Abs(target - scale) < 0.001f && Mathf.Abs(velocity) < 0.01f)
        {
            scale = target;
            velocity = 0f;
        }
        transform.localScale = normalScale * scale;
    }

    void OnDisable()
    {
        pressed = false;
        scale = 1f;
        velocity = 0f;
        transform.localScale = normalScale;
    }
}
