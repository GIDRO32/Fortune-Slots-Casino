using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Everything the timed levels and the endless mode have in common:
// the ship, the falling objects, the scrolling sky, damage and pausing.
public abstract class FlyGameBase : MonoBehaviour
{
    enum State { Waiting, Playing, Paused, Over }

    class Faller
    {
        public GameObject body;
        public float spin;
        public float dustTimer;
        public bool isMeteor;
    }

    const float BackgroundHeight = 14.5f;
    const float SpawnHeight = 7f;
    const int LastLane = 2; // lanes go from -2 to 2
    const int FxOrder = 3; // above the ship and the meteors
    const int UnderShipOrder = 1; // between the sky and the ship

    public GameObject picture1;
    public GameObject picture2;
    public GameObject spaceship;
    public GameObject meteoritePrefab;
    public Collider2D destroyZone;
    public int[] meteorSpawnCounts; // How many meteors can appear at the same time
    public float health = 100f; // Initial health of the spaceship
    public float healthDecreaseRate = 10f; // Health lost with every hit
    public Text health_counter;
    public Text timer;
    public GameObject[] Panels;
    public Slider health_bar;
    public AudioSource SFX;
    public AudioClip[] clips;
    public SpriteRenderer bang;

    protected float scrollSpeed;
    protected float meteorSpawnFrequency; // seconds between two waves
    protected float meteorSpeed;

    private readonly List<Faller> fallers = new List<Faller>();
    private State state = State.Waiting;
    private float spawnTimer;
    private float scrolled;
    private float lane;
    private float steering;
    private float shipHeight;
    private float smokeTimer;
    private SpriteRenderer shipSprite;
    private ParticleSystem thruster;
    private ParticleSystem speedLines;
    private Coroutine bangRoutine;
    private Coroutine blinkRoutine;

    protected abstract AudioClip CrashSound { get; }
    protected abstract AudioClip LoseSound { get; }

    // Called every frame while the game is running.
    protected abstract void Tick(float deltaTime);

    // Called once when the ship is destroyed; returns the panel to open.
    protected abstract GameObject OnShipDestroyed();

    protected virtual GameObject PickPrefab()
    {
        return meteoritePrefab;
    }

    protected virtual void OnPickup(GameObject pickup) { }

    protected virtual void Start()
    {
        for (int i = 0; i < Panels.Length; i++) Panels[i].SetActive(i == 0);
        shipSprite = spaceship.GetComponent<SpriteRenderer>();
        shipHeight = spaceship.transform.position.y;
        lane = spaceship.transform.position.x;
        SetAlpha(bang, 0f);
        thruster = GameFX.Thruster(spaceship.transform, new Vector3(0f, -shipSprite.bounds.extents.y * 0.75f, 0f), UnderShipOrder);
        speedLines = GameFX.SpeedLines(UnderShipOrder);
    }

    // ---- Buttons ----

    public void StartLaunching()
    {
        if (state != State.Waiting) return;
        state = State.Playing;
        spawnTimer = 0f;
    }

    // Everything freezes where it is, so a pause cannot be used to clear the screen.
    public void Pause()
    {
        if (state != State.Playing) return;
        state = State.Paused;
        thruster.Pause();
        speedLines.Pause();
    }

    public void UnPause()
    {
        if (state == State.Waiting) StartLaunching();
        if (state != State.Paused) return;
        state = State.Playing;
        thruster.Play();
        speedLines.Play();
    }

    public void MoveLeft()
    {
        Steer(-1);
    }

    public void MoveRight()
    {
        Steer(1);
    }

    void Steer(int step)
    {
        if (state == State.Over) return;
        lane = Mathf.Clamp(Mathf.Round(lane) + step, -LastLane, LastLane);
    }

    // ---- Game loop ----

    protected virtual void Update()
    {
        health_counter.text = Mathf.Max(0f, health).ToString("F0");
        health_bar.value = Mathf.MoveTowards(health_bar.value, health, 60f * Time.deltaTime);
        if (state == State.Paused) return;

        ScrollBackground();
        MoveFallers();
        if (state == State.Over) return;

        MoveShip();
        if (state != State.Playing) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            spawnTimer += meteorSpawnFrequency;
            SpawnWave();
        }
        Tick(Time.deltaTime);
    }

    void ScrollBackground()
    {
        scrolled = Mathf.Repeat(scrolled + scrollSpeed * Time.deltaTime, BackgroundHeight);
        SetHeight(picture1.transform, -scrolled);
        SetHeight(picture2.transform, BackgroundHeight - scrolled);
    }

    static void SetHeight(Transform target, float y)
    {
        target.position = new Vector3(target.position.x, y, target.position.z);
    }

    // The ship slides between the lanes, banks into the turn and hovers a little.
    void MoveShip()
    {
        Transform ship = spaceship.transform;
        float x = Mathf.SmoothDamp(ship.position.x, lane, ref steering, 0.055f);
        float hover = Mathf.Sin(Time.time * 2.5f) * 0.06f;
        ship.position = new Vector3(x, shipHeight + hover, ship.position.z);
        ship.rotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(-steering * 2.2f, -22f, 22f));

        if (health > 30f) return;
        smokeTimer -= Time.deltaTime; // a damaged ship leaves smoke
        if (smokeTimer > 0f) return;
        smokeTimer = 0.18f;
        GameFX.Smoke(ship.position, 1, UnderShipOrder);
    }

    void SpawnWave()
    {
        int count = meteorSpawnCounts[Random.Range(0, meteorSpawnCounts.Length)];
        var lanes = new List<int>();
        for (int i = -LastLane; i <= LastLane; i++) lanes.Add(i);
        count = Mathf.Min(count, lanes.Count - 1); // always leave a way through

        for (int i = 0; i < count; i++)
        {
            int pick = Random.Range(0, lanes.Count);
            var position = new Vector3(lanes[pick], SpawnHeight, 0f);
            lanes.RemoveAt(pick);
            GameObject prefab = PickPrefab();
            var faller = new Faller
            {
                body = Instantiate(prefab, position, Quaternion.identity),
                isMeteor = prefab == meteoritePrefab
            };
            if (faller.isMeteor)
            {
                faller.spin = Random.Range(60f, 200f) * (Random.value < 0.5f ? -1f : 1f);
                faller.body.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            }
            fallers.Add(faller);
        }
    }

    void MoveFallers()
    {
        for (int i = fallers.Count - 1; i >= 0; i--)
        {
            Faller faller = fallers[i];
            if (faller.body == null)
            {
                fallers.RemoveAt(i);
                continue;
            }

            Transform body = faller.body.transform;
            body.position += Vector3.down * meteorSpeed * Time.deltaTime;
            if (faller.isMeteor)
            {
                body.Rotate(0f, 0f, faller.spin * Time.deltaTime);
                faller.dustTimer -= Time.deltaTime;
                if (faller.dustTimer <= 0f)
                {
                    faller.dustTimer = 0.07f;
                    GameFX.MeteorDust(body.position + Vector3.up * 0.25f, UnderShipOrder);
                }
            }
            else
            {
                body.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 6f) * 12f); // hearts swing
            }

            if (destroyZone.OverlapPoint(body.position) || body.position.y < -12f)
            {
                Destroy(faller.body);
                fallers.RemoveAt(i);
            }
        }
    }

    // ---- Collisions ----

    protected void OnTriggerEnter2D(Collider2D other)
    {
        if (state != State.Playing) return;
        if (other.CompareTag("Meteorite"))
        {
            GameFX.Explosion(other.transform.position, 1f, FxOrder);
            Destroy(other.gameObject);
            health -= healthDecreaseRate;
            SFX.PlayOneShot(CrashSound);
            Juice.Shake(Camera.main.transform, 0.18f, 0.3f);
            if (health <= 0f)
            {
                StartCoroutine(DestroyShip());
                return;
            }
            Restart(ref bangRoutine, ShowBang());
            Restart(ref blinkRoutine, BlinkShip());
        }
        else
        {
            OnPickup(other.gameObject);
        }
    }

    IEnumerator DestroyShip()
    {
        state = State.Over;
        Juice.LockButtons(Panels[0]);
        GameObject panel = OnShipDestroyed();
        SFX.PlayOneShot(LoseSound);
        GameFX.Explosion(spaceship.transform.position, 2f, FxOrder);
        Juice.Shake(Camera.main.transform, 0.35f, 0.6f);
        thruster.Stop();
        if (blinkRoutine != null) StopCoroutine(blinkRoutine);
        if (bangRoutine != null) StopCoroutine(bangRoutine);
        SetAlpha(bang, 0f);
        shipSprite.enabled = false;
        yield return new WaitForSeconds(0.9f);
        OpenResult(panel);
    }

    // Ends the game with the ship intact: the remaining meteors blow up and the ship flies away.
    protected void Win(GameObject panel)
    {
        if (state != State.Playing) return;
        state = State.Over;
        Juice.LockButtons(Panels[0]);
        StartCoroutine(FlyAway(panel));
    }

    IEnumerator FlyAway(GameObject panel)
    {
        foreach (Faller faller in fallers)
        {
            if (faller.body == null) continue;
            if (faller.body.transform.position.y < 5.5f) GameFX.Explosion(faller.body.transform.position, 1f, FxOrder);
            Destroy(faller.body);
        }
        fallers.Clear();

        Transform ship = spaceship.transform;
        ship.rotation = Quaternion.identity;
        Vector3 start = ship.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
        {
            ship.position = start + Vector3.up * 9f * t * t * t;
            yield return null;
        }
        thruster.Stop();
        shipSprite.enabled = false;
        OpenResult(panel);
        GameFX.Confetti(new Vector3(-1.8f, -3f, 0f), 70, FxOrder + 1);
        GameFX.Confetti(new Vector3(1.8f, -3f, 0f), 70, FxOrder + 1);
    }

    void OpenResult(GameObject panel)
    {
        Panels[0].SetActive(false);
        CanvasGroup group = panel.GetComponent<CanvasGroup>();
        if (group != null) group.alpha = 1f;
        panel.SetActive(true);
        Juice.PopChildren(panel.transform);
    }

    // Adds the prize under the title of a result panel.
    protected static void ShowPrize(Text title, string message, int coins)
    {
        title.resizeTextForBestFit = true;
        title.resizeTextMaxSize = title.fontSize;
        title.text = message + "\n+" + coins + " coins";
    }

    IEnumerator ShowBang()
    {
        if (bang == null) yield break;
        for (float t = 0f; t < 1f; t += Time.deltaTime * 2.5f)
        {
            SetAlpha(bang, 1f - t);
            yield return null;
        }
        SetAlpha(bang, 0f);
    }

    IEnumerator BlinkShip()
    {
        for (int i = 0; i < 3; i++)
        {
            shipSprite.color = new Color(1f, 0.35f, 0.35f);
            yield return new WaitForSeconds(0.07f);
            shipSprite.color = Color.white;
            yield return new WaitForSeconds(0.07f);
        }
    }

    void Restart(ref Coroutine routine, IEnumerator next)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(next);
    }

    static void SetAlpha(SpriteRenderer sprite, float alpha)
    {
        if (sprite == null) return;
        Color color = sprite.color;
        color.a = alpha;
        sprite.color = color;
    }
}
