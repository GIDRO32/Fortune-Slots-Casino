using UnityEngine;
using UnityEngine.UI;

// Endless mode: it keeps getting faster, and hearts repair the ship.
public class FlyGameEndless : FlyGameBase
{
    const int HeartChance = 5; // percent

    public GameObject heartPrefab;
    public float maxHealth = 100f; // Maximum health of the spaceship
    public float healthRestoreAmount = 5f; // Health restored by heart
    public Text GameOverMessage;

    private float time_passed = 0f;
    private float speedTimer = 60f;
    private float frequencyTimer = 30f;

    protected override AudioClip CrashSound { get { return clips[1]; } }
    protected override AudioClip LoseSound { get { return clips[0]; } }

    protected override void Start()
    {
        base.Start();
        scrollSpeed = 2.5f;
        meteorSpawnFrequency = 1f;
        meteorSpeed = 5f;
    }

    protected override void Update()
    {
        base.Update();
        timer.text = time_passed.ToString("F0");
    }

    protected override void Tick(float deltaTime)
    {
        time_passed += deltaTime;

        speedTimer -= deltaTime;
        if (speedTimer <= 0f)
        {
            speedTimer += 60f;
            scrollSpeed += 0.5f;
            meteorSpeed += 1f;
        }

        frequencyTimer -= deltaTime;
        if (frequencyTimer <= 0f)
        {
            frequencyTimer += 30f;
            meteorSpawnFrequency = Mathf.Max(0.15f, meteorSpawnFrequency - 0.05f);
        }
    }

    protected override GameObject PickPrefab()
    {
        return Random.Range(0, 100) < HeartChance ? heartPrefab : meteoritePrefab;
    }

    protected override void OnPickup(GameObject pickup)
    {
        if (!pickup.CompareTag("Heart") || health >= maxHealth) return;
        health = Mathf.Min(maxHealth, health + healthRestoreAmount);
        SFX.PlayOneShot(clips[2]);
        GameFX.Heal(pickup.transform.position, 3, new Color(1f, 0.45f, 0.55f));
        Destroy(pickup);
    }

    protected override GameObject OnShipDestroyed()
    {
        string message = "Game Over";
        if (time_passed > PlayerPrefs.GetFloat("Fly Record", 0f))
        {
            message = "NEW RECORD!";
            PlayerPrefs.SetFloat("Fly Record", time_passed);
        }
        int prize = GameEconomy.AwardCoins(Mathf.FloorToInt(time_passed * GameEconomy.CoinsPerEndlessSecond));
        ShowPrize(GameOverMessage, message, prize);
        return Panels[1];
    }
}
