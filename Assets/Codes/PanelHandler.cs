using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PanelHandler : MonoBehaviour
{
    public GameObject Interface;
    public Canvas[] panels;
    public GameObject transition;
    public AudioSource sounds;
    public AudioClip click;
    private readonly Dictionary<Canvas, Coroutine> animations = new Dictionary<Canvas, Coroutine>();
    private bool leaving;

void Start()
{
    transition.SetActive(true); // Set transition active at start
    CanvasGroup transitionCanvasGroup = transition.GetComponent<CanvasGroup>();
    transitionCanvasGroup.alpha = 1f; // Set alpha to 1 at start

    for (int i = 0; i < panels.Length; i++)
    {
        panels[i].gameObject.SetActive(false);
    }

    StartCoroutine(FadeOutTransition()); // Start coroutine to fade out the transition
}

IEnumerator FadeOutTransition()
{
    yield return new WaitForSeconds(0.2f); // Wait for 1 second (adjust as needed)

    CanvasGroup transitionCanvasGroup = transition.GetComponent<CanvasGroup>();
    float timer = 0f;
    while (timer < 1f)
    {
        timer += Time.deltaTime * 5f; // Adjust the speed of the fade here
        transitionCanvasGroup.alpha = Mathf.Lerp(1f, 0f, timer);
        yield return null;
    }

    transition.SetActive(false); // Set transition inactive after fading out
}

    public void OpenPanel(Canvas panel)
    {
        panel.gameObject.SetActive(true);
        sounds.PlayOneShot(click);
        Animate(panel, true);
    }

    public void ClosePanel(Canvas panel)
    {
        sounds.PlayOneShot(click);
        Animate(panel, false);
    }

    void Animate(Canvas panel, bool open)
    {
        // Opening and closing the same panel quickly must not run both animations at once.
        Coroutine current;
        if (animations.TryGetValue(panel, out current) && current != null) StopCoroutine(current);
        if (panel.transform.childCount == 0) return;
        animations[panel] = StartCoroutine(AnimatePanel(panel, panel.transform.GetChild(0), open));
    }

    IEnumerator AnimatePanel(Canvas panel, Transform content, bool open)
    {
        Vector3 scale = content.localScale;
        float from = open ? 0f : scale.y;
        for (float timer = 0f; timer < 1f; timer += Time.deltaTime * (open ? 3.5f : 6f))
        {
            scale.y = open ? Juice.OutBack(timer) : Mathf.Lerp(from, 0f, timer * timer);
            content.localScale = scale;
            yield return null;
        }
        scale.y = open ? 1f : 0f;
        content.localScale = scale;
        if (!open) panel.gameObject.SetActive(false);
    }

    public void OpenScene(string scene)
    {
        if (leaving) return; // ignore double taps
        leaving = true;
        transition.SetActive(true);
        StartCoroutine(TransitionToScene(scene));
    }

    IEnumerator TransitionToScene(string scene)
    {
        // Fade in transition
        CanvasGroup transitionCanvasGroup = transition.GetComponent<CanvasGroup>();
        float timer = 0f;
        while (timer < 1f)
        {
            timer += Time.deltaTime * 2f; // Adjust the speed of the fade here
            transitionCanvasGroup.alpha = Mathf.Lerp(0f, 1f, timer);
            yield return null;
        }

        // Load scene
        SceneManager.LoadScene(scene);
    }

    public void FlyLevel(int level)
    {
        GameEconomy.CurrentFlyLevel = level;
        float[] points_needed = { 30f, 40f, 50f, 60f, 70f, 80f, 90f, 100f, 110f, 120f };
        int[] meteor_speed = { 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 };
        float[] meteor_frequency = { 2f, 1.75f, 1.5f, 1.25f, 1f, 0.75f, 0.6f, 0.5f, 0.4f, 0.3f };
        float[] bg_speed = { 2f, 2.5f, 3f, 3.5f, 4f, 4.5f, 5f, 5.5f, 6f, 6.5f };
        PlayerPrefs.SetFloat("Target score", points_needed[level]);
        PlayerPrefs.SetInt("Target speed", meteor_speed[level]);
        PlayerPrefs.SetFloat("Target frequency", meteor_frequency[level]);
        PlayerPrefs.SetFloat("Target scroll", bg_speed[level]);
    }
}
