using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class SlotMachine : MonoBehaviour
{
    enum State { Ready, Spinning, Finishing }

    const int FxOrder = 2; // just above the machine canvas

    [SerializeField] private List<SlotRow> rows = new List<SlotRow>();
    public Sprite[] icons; // Assign in Inspector
    public Button launchButton;
    public Text gems_counter;
    public Text coins_counter;
    public Text level_counter;
    public AudioSource spinning;
    public AudioSource sounds;
    public AudioClip[] sound_array; // jackpot, prize, reel stop, not enough, nothing, click
    public GameObject NotEnoughPopup;

    private readonly int[] levels = {1, 5, 10, 25, 50, 100, 250, 500, 1000, 2500, 5000, 10000};
    private int level_chosen = 0;
    private int bet; // the bet of the current spin
    private int gems;
    private int coins;
    private int stopCount = 0;
    private State state = State.Ready;
    private readonly List<SlotReel> reels = new List<SlotReel>();
    private RollingNumber shownGems;
    private RollingNumber shownCoins;
    private Coroutine popupRoutine;
    private Transform machine;

    void Start()
    {
        NotEnoughPopup.SetActive(false);
        launchButton.onClick.AddListener(ToggleSpinning);
        gems = PlayerPrefs.GetInt("Gems", 0);
        coins = PlayerPrefs.GetInt("Total", 0);
        shownGems = new RollingNumber(gems);
        shownCoins = new RollingNumber(coins);
        machine = rows[0].slots[0].transform.parent;
        foreach (var row in rows)
        {
            SlotReel reel = gameObject.AddComponent<SlotReel>();
            reel.Setup(row.slots, icons);
            reel.Landed = OnReelLanded;
            reels.Add(reel);
        }
    }

    public void Increaselevel()
    {
        ChangeLevel(1);
    }

    public void Decreaselevel()
    {
        ChangeLevel(-1);
    }

    void ChangeLevel(int step)
    {
        level_chosen = (level_chosen + step + levels.Length) % levels.Length;
        sounds.PlayOneShot(sound_array[5]);
        Juice.Punch(level_counter.transform, 0.12f);
    }

    void ToggleSpinning()
    {
        if (state == State.Ready)
        {
            if (gems >= levels[level_chosen]) StartSpin();
            else ShowNotEnough();
        }
        else if (state == State.Spinning)
        {
            reels[stopCount].Stop();
            stopCount++;
            if (stopCount >= reels.Count)
            {
                state = State.Finishing;
                StartCoroutine(FinishSpin());
            }
        }
    }

    void StartSpin()
    {
        bet = levels[level_chosen];
        gems -= bet;
        PlayerPrefs.SetInt("Gems", gems);
        Juice.Punch(gems_counter.transform, 0.12f);
        stopCount = 0;
        state = State.Spinning;
        foreach (SlotReel reel in reels) reel.Spin();
        spinning.Play();
    }

    void OnReelLanded(SlotReel reel)
    {
        sounds.PlayOneShot(sound_array[2]);
        int bottom = reel.CellCount - 1;
        GameFX.Hit(reel.CellTransform(bottom).position + Vector3.down * 0.25f, 8, new Color(1f, 0.85f, 0.45f), FxOrder);
    }

    IEnumerator FinishSpin()
    {
        yield return new WaitUntil(() => reels.All(reel => reel.IsIdle));
        spinning.Pause();

        var grid = new int[reels.Count, SlotPatterns.Cells];
        for (int reel = 0; reel < reels.Count; reel++)
            for (int cell = 0; cell < SlotPatterns.Cells; cell++)
                grid[reel, cell] = reels[reel].IconAt(cell);

        List<SlotWin> wins = SlotPatterns.Evaluate(grid);
        if (wins.Count > 0) Celebrate(wins);
        else sounds.PlayOneShot(sound_array[4]);
        state = State.Ready;
    }

    void Celebrate(List<SlotWin> wins)
    {
        int prize = GameEconomy.AwardCoins(wins.Sum(win => win.Payout(bet)));
        coins = PlayerPrefs.GetInt("Total", 0);

        // Winning icons pulse and sparkle, the rest go dark.
        var winning = new HashSet<int>(wins.SelectMany(win => win.cells));
        Vector3 center = Vector3.zero;
        for (int reel = 0; reel < reels.Count; reel++)
        {
            for (int cell = 0; cell < SlotPatterns.Cells; cell++)
            {
                if (!winning.Contains(reel * SlotPatterns.Cells + cell))
                {
                    reels[reel].SetTint(cell, new Color(0.45f, 0.45f, 0.5f, 0.55f));
                    continue;
                }
                Transform icon = reels[reel].CellTransform(cell);
                center += icon.position / winning.Count;
                Juice.Pulse(icon);
                GameFX.Sparkles(icon.position, 5, new Color(1f, 0.9f, 0.5f), FxOrder, 0.35f);
            }
        }

        string title = wins.Count == 1 ? wins[0].name : wins.Count + " combos!";
        // Start low enough that the text does not float over the coin counter.
        float topRow = reels[0].CellTransform(0).position.y;
        Vector3 labelPosition = new Vector3(center.x, Mathf.Min(center.y + 0.6f, topRow - 0.1f), center.z);
        Juice.FloatText(level_counter, title + "\n+" + prize, new Color(1f, 0.9f, 0.35f), labelPosition, 160f, 1.8f);
        Juice.Punch(coins_counter.transform, 0.2f, 0.5f);

        // The better the win compared to the bet, the bigger the show.
        int value = wins.Sum(win => win.multiplier * win.iconValue);
        GameFX.Coins(center, Mathf.Clamp(6 + value, 8, 60), FxOrder);
        bool jackpot = value >= 25;
        if (jackpot)
        {
            GameFX.Confetti(new Vector3(-1.6f, -2f, 0f), 60, FxOrder);
            GameFX.Confetti(new Vector3(1.6f, -2f, 0f), 60, FxOrder);
        }
        if (value >= 12) Juice.Shake(machine, jackpot ? 22f : 10f, jackpot ? 0.6f : 0.35f);
        sounds.PlayOneShot(sound_array[jackpot ? 0 : 1]);
    }

    void ShowNotEnough()
    {
        sounds.PlayOneShot(sound_array[3]);
        if (popupRoutine != null) StopCoroutine(popupRoutine);
        popupRoutine = StartCoroutine(MessageHang());
    }

    IEnumerator MessageHang()
    {
        NotEnoughPopup.SetActive(true);
        Juice.PopIn(NotEnoughPopup.transform, 0.25f);
        yield return new WaitForSeconds(0.9f);
        NotEnoughPopup.SetActive(false);
    }

    void Update()
    {
        gems_counter.text = shownGems.Update(gems, Time.deltaTime).ToString();
        coins_counter.text = shownCoins.Update(coins, Time.deltaTime).ToString();
        level_counter.text = "Bet: " + levels[level_chosen];
    }
}

[System.Serializable] // This makes it visible in the Unity Inspector
public class SlotRow
{
    public List<GameObject> slots = new List<GameObject>(); // Each row is a list of slots
}
