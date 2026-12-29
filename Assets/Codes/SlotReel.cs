using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

// One reel of a slot machine. The icons scroll down smoothly, fade at the edges of the window
// and land with a bounce. Works with any number of visible cells.
public class SlotReel : MonoBehaviour
{
    enum State { Idle, Spinning, Landing }

    const float IconsPerSecond = 10f;
    const float LandingTime = 0.28f;

    Sprite[] sprites;
    Image[] cells;
    Image incoming; // extra icon that slides in from the top
    Vector2[] stops; // positions from "above the window" to "below the window"
    Vector3 cellScale;
    Color[] tints;
    int[] icons;
    int nextIcon;
    float scroll; // 0..1, progress towards the next cell
    float speed;
    float landing;
    bool stopRequested;
    State state = State.Idle;

    public Action<SlotReel> Landed; // called when the reel hits its final position

    public bool IsIdle { get { return state == State.Idle; } }
    public int CellCount { get { return cells.Length; } }

    public void Setup(List<GameObject> slots, Sprite[] iconSprites)
    {
        sprites = iconSprites;
        int count = slots.Count;
        cells = new Image[count];
        icons = new int[count];
        tints = new Color[count];
        stops = new Vector2[count + 2];
        for (int i = 0; i < count; i++)
        {
            cells[i] = slots[i].GetComponent<Image>();
            icons[i] = Random.Range(0, sprites.Length);
            tints[i] = Color.white;
            stops[i + 1] = cells[i].rectTransform.anchoredPosition;
        }
        cellScale = cells[0].rectTransform.localScale;

        Vector2 above = count > 1 ? stops[1] - stops[2] : new Vector2(0f, cells[0].rectTransform.sizeDelta.y * cellScale.y);
        Vector2 below = count > 1 ? stops[count] - stops[count - 1] : -above;
        stops[0] = stops[1] + above;
        stops[count + 1] = stops[count] + below;

        incoming = Instantiate(cells[0], cells[0].transform.parent);
        incoming.name = "IncomingIcon";
        incoming.transform.SetSiblingIndex(cells[0].transform.GetSiblingIndex());
        PickNextIcon();
        ShowIcons();
        Place();
    }

    public int IconAt(int cell)
    {
        return icons[cell];
    }

    public Transform CellTransform(int cell)
    {
        return cells[cell].transform;
    }

    public void SetTint(int cell, Color tint)
    {
        tints[cell] = tint;
        Place();
    }

    public void Spin()
    {
        for (int i = 0; i < cells.Length; i++)
        {
            Juice.Finish(cells[i].transform, "scale");
            tints[i] = Color.white;
        }
        stopRequested = false;
        scroll = 0f;
        speed = 0f;
        state = State.Spinning;
    }

    // The reel stops as soon as the icons line up with the window.
    public void Stop()
    {
        stopRequested = true;
    }

    void Update()
    {
        if (state == State.Spinning)
        {
            speed = Mathf.MoveTowards(speed, IconsPerSecond, IconsPerSecond * 6f * Time.deltaTime);
            scroll += speed * Time.deltaTime;
            while (scroll >= 1f && state == State.Spinning)
            {
                scroll -= 1f;
                Advance();
                if (stopRequested) Land();
            }
            Place();
        }
        else if (state == State.Landing)
        {
            landing = Mathf.Min(1f, landing + Time.deltaTime / LandingTime);
            scroll = 0.22f * Mathf.Sin(landing * Mathf.PI) * (1f - landing);
            Place();
            if (landing >= 1f) state = State.Idle;
        }
    }

    void Land()
    {
        scroll = 0f;
        speed = 0f;
        landing = 0f;
        state = State.Landing;
        if (Landed != null) Landed(this);
    }

    void Advance()
    {
        for (int i = icons.Length - 1; i > 0; i--) icons[i] = icons[i - 1];
        icons[0] = nextIcon;
        PickNextIcon();
        ShowIcons();
    }

    void PickNextIcon()
    {
        do nextIcon = Random.Range(0, sprites.Length);
        while (nextIcon == icons[0]);
    }

    void ShowIcons()
    {
        for (int i = 0; i < cells.Length; i++) cells[i].sprite = sprites[icons[i]];
        incoming.sprite = sprites[nextIcon];
    }

    void Place()
    {
        float stretch = 1f + 0.18f * speed / IconsPerSecond;
        PlaceIcon(incoming, 0, Color.white, scroll, stretch);
        for (int i = 0; i < cells.Length; i++)
            PlaceIcon(cells[i], i + 1, tints[i], i == cells.Length - 1 ? 1f - scroll : 1f, stretch);
    }

    // "visible" goes to 0 as the icon rolls out of the window: it fades and flattens like on a real drum.
    void PlaceIcon(Image image, int stop, Color tint, float visible, float stretch)
    {
        image.rectTransform.anchoredPosition = Vector2.Lerp(stops[stop], stops[stop + 1], scroll);
        if (state != State.Idle || image == incoming)
            image.rectTransform.localScale = new Vector3(cellScale.x, cellScale.y * stretch * Mathf.Lerp(0.5f, 1f, visible), cellScale.z);
        tint.a *= visible;
        image.color = tint;
    }
}
