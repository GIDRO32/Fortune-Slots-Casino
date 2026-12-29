using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum AttackKind { Normal, Shield, Double }

public class UnitBattle : MonoBehaviour
{
    const int FxOrder = 3; // above the arena canvas

    static readonly Color HitColor = new Color(1f, 0.85f, 0.45f);
    static readonly Color ShieldColor = new Color(0.4f, 0.8f, 1f);
    static readonly Color DoubleColor = new Color(1f, 0.5f, 0.2f);
    static readonly Color DamageColor = new Color(1f, 0.35f, 0.3f);
    static readonly Color PlayerHealColor = new Color(0.45f, 1f, 0.5f);
    static readonly Color EnemyHealColor = new Color(0.95f, 0.45f, 0.75f);
    static readonly Color DefeatedColor = new Color(0.4f, 0.4f, 0.45f, 0.45f);

    public int health = 1; // Health variable
    public Text healthText; // For displaying the unit's level
    public Text enemyHealthText;
    public Image unitImage; // For displaying the unit's sprite
    public float speed = 5f; // Speed at which the unit moves
    public GameObject enemyUnit; // The enemy unit this unit will attack, assign in Inspector
    [SerializeField]
    private List<UnitTypeSprites> unitTypeSprites = new List<UnitTypeSprites>();
    public Image blank;

    public bool IsAlive { get { return health > 0; } }

    void Start()
    {
        SetRandomAppearance(); // Set random appearance at start
        UpdateHealthText();
    }

    [System.Serializable]
    public class UnitTypeSprites
    {
        public string typeName; // Name of the unit type (suit)
        public List<Sprite> rankSprites; // Sprites for each rank within this type, used as decoration
    }

    // Strikes the opposite card, or the enemy health bar when that card is already defeated.
    // Normal: both cards lose the health of the other one.
    // Shield: the same blow, but the attacker loses nothing.
    // Double: the blow does twice the damage.
    public IEnumerator Attack(AttackKind kind)
    {
        if (!IsAlive) yield break;

        UnitBattle enemy = enemyUnit.GetComponent<UnitBattle>();
        bool hitsHealthBar = !enemy.IsAlive;
        Vector3 home = transform.position;
        Vector3 target = hitsHealthBar ? BattleMode.Instance.HealthBarPosition : enemy.transform.position;
        target.z = home.z;
        Vector3 direction = (target - home).normalized;

        transform.SetAsLastSibling(); // fly over the other cards
        if (kind == AttackKind.Shield) GameFX.Ring(home, ShieldColor, FxOrder, 2.4f);
        if (kind == AttackKind.Double) GameFX.Sparkles(home, 14, DoubleColor, FxOrder, 0.8f);

        // Pull back, rush, hit, return.
        yield return Move(home, home - direction * 0.35f, 0.14f, t => Juice.OutCubic(t));
        yield return Move(home - direction * 0.35f, target - direction * 0.6f, 0.75f / Mathf.Max(speed, 1f), t => t * t);
        Impact(kind, hitsHealthBar ? null : enemy, target);
        yield return Move(transform.position, home, 0.28f, t => Juice.OutCubic(t));
        transform.position = home;
    }

    IEnumerator Move(Vector3 from, Vector3 to, float duration, System.Func<float, float> ease)
    {
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            transform.position = Vector3.LerpUnclamped(from, to, ease(time / duration));
            yield return null;
        }
        transform.position = to;
    }

    void Impact(AttackKind kind, UnitBattle enemy, Vector3 position)
    {
        int damage = kind == AttackKind.Double ? health * 2 : health;
        Color color = kind == AttackKind.Shield ? ShieldColor : kind == AttackKind.Double ? DoubleColor : HitColor;
        GameFX.Hit(position, kind == AttackKind.Double ? 34 : 20, color, FxOrder);
        GameFX.Ring(position, color, FxOrder, 1.8f);

        if (enemy == null)
        {
            BattleMode.Instance.AttackHealthBar(damage);
            if (kind != AttackKind.Shield) SetHealth(0); // the card spends itself on the health bar
            return;
        }

        int enemyHealth = enemy.health;
        enemy.TakeDamage(damage);
        if (kind != AttackKind.Shield) TakeDamage(enemyHealth);
    }

    void TakeDamage(int damage)
    {
        damage = Mathf.Min(damage, health);
        Juice.FloatText(healthText, "-" + damage, DamageColor, transform.position + Vector3.up * 0.05f, 70f);
        SetHealth(health - damage);
        Juice.Punch(transform, 0.15f, 0.35f);
    }

    public void AddHealth(int value, bool isEnemy = false)
    {
        if (!IsAlive) RestoreUnitVisuals(); // the card comes back to life
        health += value;
        UpdateHealthText();
        Color color = isEnemy ? EnemyHealColor : PlayerHealColor;
        Juice.Punch(transform, 0.12f, 0.35f);
        Juice.FloatText(healthText, "+" + value, color, transform.position + Vector3.up * 0.05f, 70f);
        GameFX.Heal(transform.position, FxOrder, color);
    }

    void SetHealth(int value)
    {
        bool wasAlive = IsAlive;
        health = Mathf.Max(0, value);
        UpdateHealthText();
        if (wasAlive && !IsAlive)
        {
            Juice.Tint(unitImage, DefeatedColor, 0.35f);
            GameFX.Smoke(transform.position, 10, FxOrder);
        }
    }

    void RestoreUnitVisuals()
    {
        SetRandomAppearance();
        Juice.Tint(unitImage, Color.white, 0.2f);
    }

    private void SetRandomAppearance()
    {
        // Randomly select a suit and rank for decoration purposes
        List<Sprite> ranks = unitTypeSprites[Random.Range(0, unitTypeSprites.Count)].rankSprites;
        unitImage.sprite = ranks[Random.Range(0, ranks.Count)];
    }

    private void UpdateHealthText()
    {
        healthText.text = health.ToString(); // Display current health
    }
}
