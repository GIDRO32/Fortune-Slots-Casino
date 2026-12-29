using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class BattleMode : MonoBehaviour
{
    enum State { Ready, Spinning, Resolving, Finished }

    const int FxOrder = 3; // above the arena canvas
    const int MaxEnergy = 50;
    const int EnemyMaxHealth = 50;

    // Order of the pictures in "icons"
    const int IconShield = 0, IconDouble = 1, IconEnemy3 = 2, IconPlayer5 = 3, IconEnemy7 = 4,
              IconPlayer7 = 5, IconPlayer10 = 6, IconLifeToken = 7, IconAttack = 8;

    public GameObject UnitTemplate; // The Unit prefab
    [SerializeField]
    private List<UnitTypeSprites> suitsRanks = new List<UnitTypeSprites>(); // Suits<Ranks>
    public UnitBattle[] PlayerUnits; // Array for player's Units
    public UnitBattle[] EnemyUnits; // Array for enemy's Units
    public GameObject[] targets; // targets[i] stands opposite to PlayerUnits[i]
    [SerializeField] private List<SlotRow> rows = new List<SlotRow>();
    public Sprite[] icons; // Assign in Inspector
    public Button launchButton;
    public int initialHealth = 5;
    public Vector2[] PlayerUnitPositions;
    public Vector2[] EnemyUnitPositions;
    public Text[] counters; // life tokens, enemy health
    public static BattleMode Instance;
    public GameObject[] panels; // arena, game over, win
    public int energy = 0; // Energy gained from playing BattleMode
    public Text energy_counter;
    public AudioSource sounds;
    public AudioSource rolling;
    public AudioClip[] clips; // lose, prize, nothing, card, jackpot

    private readonly List<SlotReel> reels = new List<SlotReel>();
    private State state = State.Ready;
    private int stopCount = 0;
    private int life_tokens = 10;
    private int enemy_healthbar = EnemyMaxHealth;
    private RollingNumber shownEnemyHealth;

    public Vector3 HealthBarPosition { get { return counters[1].transform.position; } }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        energy = Mathf.Min(PlayerPrefs.GetInt("energy", 0), MaxEnergy);
        shownEnemyHealth = new RollingNumber(enemy_healthbar);
        panels[0].SetActive(true);
        panels[1].SetActive(false);
        panels[2].SetActive(false);
        launchButton.onClick.AddListener(ToggleSpinning);
        for (int i = 0; i < PlayerUnits.Length; i++) PlayerUnits[i].enemyUnit = targets[i];
        foreach (var row in rows)
        {
            SlotReel reel = gameObject.AddComponent<SlotReel>();
            reel.Setup(row.slots, icons);
            reel.Landed = OnReelLanded;
            reels.Add(reel);
        }
    }

    void ToggleSpinning()
    {
        if (state == State.Ready)
        {
            if (AllPlayersDefeated() && life_tokens > 0) ChangeTokens(-1);
            stopCount = 0;
            state = State.Spinning;
            rolling.Play();
            foreach (SlotReel reel in reels) reel.Spin();
        }
        else if (state == State.Spinning)
        {
            reels[stopCount].Stop();
            stopCount++;
            if (stopCount >= reels.Count)
            {
                state = State.Resolving;
                StartCoroutine(Resolve());
            }
        }
    }

    void OnReelLanded(SlotReel reel)
    {
        GameFX.Hit(reel.CellTransform(0).position + Vector3.down * 0.35f, 8, new Color(1f, 0.85f, 0.45f), FxOrder);
    }

    IEnumerator Resolve()
    {
        yield return new WaitUntil(() => reels.All(reel => reel.IsIdle));
        rolling.Pause();

        int icon, matches;
        FindMatch(out icon, out matches);
        if (matches >= 2)
        {
            foreach (SlotReel reel in reels)
            {
                if (reel.IconAt(0) != icon) continue;
                Juice.Pulse(reel.CellTransform(0), 0.2f, 2, 0.3f);
                GameFX.Sparkles(reel.CellTransform(0).position, 6, new Color(1f, 0.9f, 0.5f), FxOrder);
            }
            yield return new WaitForSeconds(0.25f);
            yield return ApplyIcon(icon, matches == 3);
        }
        else
        {
            sounds.PlayOneShot(clips[2]);
        }

        if (enemy_healthbar <= 0) StartCoroutine(FinishBattle(true));
        else if (life_tokens <= 0) StartCoroutine(FinishBattle(false));
        else state = State.Ready;
    }

    // With three reels there can only be one icon that appears twice or more.
    void FindMatch(out int icon, out int matches)
    {
        var best = reels.GroupBy(reel => reel.IconAt(0)).OrderByDescending(group => group.Count()).First();
        icon = best.Key;
        matches = best.Count();
    }

    // Two equal icons affect one random card, three equal icons affect all of them.
    IEnumerator ApplyIcon(int icon, bool everyone)
    {
        switch (icon)
        {
            case IconShield: yield return AttackWith(AttackKind.Shield, everyone); break;
            case IconDouble: yield return AttackWith(AttackKind.Double, everyone); break;
            case IconAttack: yield return AttackWith(AttackKind.Normal, everyone); break;
            case IconEnemy3: Heal(EnemyUnits, 3, everyone); break;
            case IconEnemy7: Heal(EnemyUnits, 7, everyone); break;
            case IconPlayer5: Heal(PlayerUnits, 5, everyone); break;
            case IconPlayer7: Heal(PlayerUnits, 7, everyone); break;
            case IconPlayer10: Heal(PlayerUnits, 10, everyone); break;
            case IconLifeToken:
                sounds.PlayOneShot(clips[1]);
                ChangeTokens(everyone ? 5 : 1);
                break;
        }
    }

    IEnumerator AttackWith(AttackKind kind, bool everyone)
    {
        List<UnitBattle> attackers = PlayerUnits.Where(unit => unit.IsAlive).ToList();
        if (attackers.Count == 0)
        {
            sounds.PlayOneShot(clips[2]);
            yield break;
        }
        if (!everyone) attackers = new List<UnitBattle> { attackers[Random.Range(0, attackers.Count)] };

        var moves = new List<Coroutine>();
        foreach (UnitBattle unit in attackers)
        {
            sounds.PlayOneShot(clips[3]);
            moves.Add(StartCoroutine(unit.Attack(kind)));
            yield return new WaitForSeconds(0.15f);
        }
        foreach (Coroutine move in moves) yield return move;
    }

    void Heal(UnitBattle[] units, int amount, bool everyone)
    {
        bool isEnemy = units == EnemyUnits;
        sounds.PlayOneShot(clips[isEnemy ? 3 : 1]);
        if (everyone)
            foreach (UnitBattle unit in units) unit.AddHealth(amount, isEnemy);
        else
            units[Random.Range(0, units.Length)].AddHealth(amount, isEnemy);
    }

    void ChangeTokens(int amount)
    {
        life_tokens += amount;
        Juice.Punch(counters[0].transform.parent, 0.25f);
        if (amount > 0) GameFX.Sparkles(counters[0].transform.position, 10, new Color(1f, 0.5f, 0.6f), FxOrder);
    }

    public void AttackHealthBar(int damage)
    {
        damage = Mathf.Min(damage, enemy_healthbar); // Prevent health bar from going below 0
        if (damage <= 0) return;
        enemy_healthbar -= damage;
        Juice.FloatText(counters[1], "-" + damage, new Color(1f, 0.35f, 0.3f), HealthBarPosition + Vector3.down * 0.4f, -60f);
        Juice.Punch(counters[1].transform, 0.2f, 0.4f);
        Juice.Shake(panels[0].transform.GetChild(0), 6f + damage * 0.5f, 0.35f);
    }

    IEnumerator FinishBattle(bool won)
    {
        state = State.Finished;
        yield return new WaitUntil(() => panels[0].activeSelf); // the settings or the guide may be open
        Juice.LockButtons(panels[0]);

        // Every point of damage dealt to the health bar is worth one point of energy, even after a defeat.
        int earned = EnemyMaxHealth - enemy_healthbar;
        energy = Mathf.Min(energy + earned, MaxEnergy);
        PlayerPrefs.SetInt("energy", energy);
        PlayerPrefs.Save();
        energy_counter.text = "+" + earned + " energy";

        sounds.PlayOneShot(clips[won ? 4 : 0]);
        if (won)
        {
            GameFX.Explosion(HealthBarPosition, 1.5f, FxOrder);
            yield return new WaitForSeconds(0.6f);
        }

        CanvasGroup arena = panels[0].GetComponent<CanvasGroup>();
        for (float t = 0f; t < 1f; t += Time.deltaTime * 4f)
        {
            arena.alpha = 1f - t;
            yield return null;
        }
        panels[0].SetActive(false);

        GameObject panel = panels[won ? 2 : 1];
        panel.GetComponent<CanvasGroup>().alpha = 1f;
        panel.SetActive(true);
        Juice.PopChildren(panel.transform);
        if (won)
        {
            GameFX.Confetti(new Vector3(-1.8f, -3f, 0f), 70, FxOrder + 1);
            GameFX.Confetti(new Vector3(1.8f, -3f, 0f), 70, FxOrder + 1);
        }
    }

    void Update()
    {
        counters[0].text = life_tokens.ToString();
        counters[1].text = "Enemy HP: " + shownEnemyHealth.Update(enemy_healthbar, Time.deltaTime);
    }

    bool AllPlayersDefeated()
    {
        return PlayerUnits.All(unit => !unit.IsAlive);
    }

    [System.Serializable]
    public class UnitTypeSprites
    {
        public string typeName; // Name of the Unit type (suit)
        public List<Sprite> rankSprites; // Sprites for each rank within this type
    }

    [System.Serializable] // This makes it visible in the Unity Inspector
    public class SlotRow
    {
        public List<GameObject> slots = new List<GameObject>(); // Each row is a list of slots
    }
}
