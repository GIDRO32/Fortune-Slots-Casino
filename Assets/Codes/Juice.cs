using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Small animation helpers shared by all the scenes.
// Each target runs one animation per channel; starting a new one puts the target back first,
// so quick taps never leave anything stretched or out of place.
public class Juice : MonoBehaviour
{
    class Tween
    {
        public Coroutine coroutine;
        public Action restore;
    }

    static Juice instance;
    readonly Dictionary<(int, string), Tween> running = new Dictionary<(int, string), Tween>();

    static Juice Instance
    {
        get
        {
            if (instance == null) instance = new GameObject("Juice").AddComponent<Juice>();
            return instance;
        }
    }

    // ---- Easing ----

    public static float OutBack(float t)
    {
        t = Mathf.Clamp01(t) - 1f;
        return 1f + 2.70158f * t * t * t + 1.70158f * t * t;
    }

    public static float OutCubic(float t)
    {
        t = 1f - Mathf.Clamp01(t);
        return 1f - t * t * t;
    }

    // ---- Animations ----

    // Quick swell that settles back to the normal size.
    public static void Punch(Transform target, float amount = 0.2f, float duration = 0.3f)
    {
        if (target == null) return;
        Finish(target, "scale");
        Vector3 scale = target.localScale;
        Play(target, "scale", duration,
            t => target.localScale = scale * (1f + amount * Mathf.Sin(t * Mathf.PI * 3f) * (1f - t)),
            () => target.localScale = scale);
    }

    // Grows from nothing with a small overshoot.
    public static void PopIn(Transform target, float duration = 0.35f, float delay = 0f)
    {
        if (target == null) return;
        Finish(target, "scale");
        Vector3 scale = target.localScale;
        target.localScale = Vector3.zero;
        float total = duration + delay;
        Play(target, "scale", total,
            t => target.localScale = scale * OutBack((t * total - delay) / duration),
            () => target.localScale = scale);
    }

    public static void PopChildren(Transform parent, float stagger = 0.08f)
    {
        for (int i = 0; i < parent.childCount; i++)
            PopIn(parent.GetChild(i), 0.35f, i * stagger);
    }

    // Repeating swell, used for winning icons and cards. Ends after the given number of beats.
    public static void Pulse(Transform target, float amount = 0.18f, int beats = 4, float beat = 0.4f)
    {
        if (target == null) return;
        Finish(target, "scale");
        Vector3 scale = target.localScale;
        Play(target, "scale", beats * beat,
            t => target.localScale = scale * (1f + amount * Mathf.Abs(Mathf.Sin(t * beats * Mathf.PI))),
            () => target.localScale = scale);
    }

    public static void Shake(Transform target, float strength, float duration = 0.3f)
    {
        if (target == null) return;
        Finish(target, "position");
        Vector3 position = target.localPosition;
        Play(target, "position", duration,
            t =>
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * strength * (1f - t);
                target.localPosition = position + new Vector3(offset.x, offset.y, 0f);
            },
            () => target.localPosition = position);
    }

    // Turns a card over; "onHalf" runs when the card is edge-on, which is the moment to swap its picture.
    public static void Flip(Transform target, float duration, float delay, Action onHalf)
    {
        if (target == null) return;
        Finish(target, "scale");
        Vector3 scale = target.localScale;
        bool swapped = false;
        float total = duration + delay;
        Action swap = () =>
        {
            if (swapped) return;
            swapped = true;
            onHalf();
        };
        Play(target, "scale", total,
            t =>
            {
                float p = Mathf.Clamp01((t * total - delay) / duration);
                if (p >= 0.5f) swap();
                float lift = 1f + 0.12f * Mathf.Sin(p * Mathf.PI);
                target.localScale = new Vector3(scale.x * Mathf.Abs(1f - 2f * p) * lift, scale.y * lift, scale.z);
            },
            () =>
            {
                swap();
                target.localScale = scale;
            });
    }

    public static void Tint(Graphic target, Color to, float duration = 0.25f)
    {
        if (target == null) return;
        Cancel(target, "color");
        Color from = target.color;
        Play(target, "color", duration, t => target.color = Color.Lerp(from, to, t), () => target.color = to);
    }

    // Copies a label, floats the copy upwards and fades it out.
    public static void FloatText(Text template, string message, Color color, Vector3 worldPosition, float rise = 90f, float duration = 1f)
    {
        if (template == null || !template.gameObject.activeInHierarchy) return;
        Text label = Instantiate(template, template.transform.parent);
        label.name = "FloatText";
        label.text = message;
        label.raycastTarget = false;
        if (!label.resizeTextForBestFit) label.verticalOverflow = VerticalWrapMode.Overflow;
        label.transform.SetAsLastSibling();
        label.transform.position = new Vector3(worldPosition.x, worldPosition.y, template.transform.position.z);
        Vector3 start = label.transform.localPosition;
        Vector3 scale = template.transform.localScale;
        Play(label, "float", duration,
            t =>
            {
                label.transform.localPosition = start + Vector3.up * rise * OutCubic(t);
                label.transform.localScale = scale * OutBack(t * 4f);
                color.a = Mathf.Clamp01((1f - t) * 3f);
                label.color = color;
            },
            () => Destroy(label.gameObject));
    }

    // Stops the buttons of a panel from reacting while it is on its way out.
    public static void LockButtons(GameObject panel)
    {
        foreach (Button button in panel.GetComponentsInChildren<Button>(true)) button.enabled = false;
    }

    // ---- Runner ----

    // Ends an animation at once and puts the target in its final state.
    public static void Finish(UnityEngine.Object target, string channel)
    {
        Stop(target, channel, true);
    }

    static void Cancel(UnityEngine.Object target, string channel)
    {
        Stop(target, channel, false);
    }

    static void Stop(UnityEngine.Object target, string channel, bool restore)
    {
        if (instance == null || target == null) return;
        var key = (target.GetInstanceID(), channel);
        Tween tween;
        if (!instance.running.TryGetValue(key, out tween)) return;
        instance.running.Remove(key);
        if (tween.coroutine != null) instance.StopCoroutine(tween.coroutine);
        if (restore) tween.restore();
    }

    static void Play(UnityEngine.Object target, string channel, float duration, Action<float> step, Action restore)
    {
        var key = (target.GetInstanceID(), channel);
        var tween = new Tween { restore = restore };
        Instance.running[key] = tween;
        tween.coroutine = Instance.StartCoroutine(Instance.Run(key, tween, target, duration, step));
    }

    IEnumerator Run((int, string) key, Tween tween, UnityEngine.Object target, float duration, Action<float> step)
    {
        float time = 0f;
        while (time < duration && target != null)
        {
            step(time / duration);
            yield return null;
            time += Time.deltaTime;
        }
        Tween current;
        if (running.TryGetValue(key, out current) && current == tween) running.Remove(key);
        if (target != null) tween.restore();
    }
}

// Counts a displayed number towards its real value instead of jumping to it.
public class RollingNumber
{
    float shown;
    int from;
    int target;
    float time = 1f;

    public RollingNumber(int start)
    {
        shown = from = target = start;
    }

    public int Update(int value, float deltaTime)
    {
        if (value != target)
        {
            from = Mathf.RoundToInt(shown);
            target = value;
            time = 0f;
        }
        time = Mathf.Min(1f, time + deltaTime / 0.6f);
        shown = Mathf.Lerp(from, target, Juice.OutCubic(time));
        return time >= 1f ? target : Mathf.RoundToInt(shown);
    }
}
