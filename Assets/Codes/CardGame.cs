using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class CardGame : MonoBehaviour
{
    const int FxOrder = 3; // above the poker table canvas

    public GameObject[] cardPrefabs; // Assign your card prefabs here in the inspector
    public Sprite unrevealedCardImage; // Assign the sprite for an unrevealed card in the inspector
    [SerializeField] private List<CardTypeSprites> cardTypeSprites = new List<CardTypeSprites>(); // This will be visible and editable in the Unity Editor

    private readonly Dictionary<string, Sprite> cardSprites = new Dictionary<string, Sprite>();
    private readonly List<int> drawnRanks = new List<int>();
    private readonly List<string> drawnTypes = new List<string>();
    [SerializeField] private GameObject highCardResult;
    public GameObject pairResult; // Assign in the inspector
    public GameObject doublePairResult; // Assign in the inspector
    public GameObject trioResult;
    public GameObject fullHouseResult;
    public GameObject fourOfAKindResult;
    public GameObject flushResult;
    public GameObject straightResult;
    public GameObject[] typeResult;
    public GameObject straightFlushResult;
    public GameObject royalFlushResult;
    public Slider energy_bar;
    public Text gems_counter;
    public AudioSource Sounds;
    public AudioClip[] sound_array; // not enough, deal, jackpot
    public GameObject NotEnough_MSG;

    private int energy;
    private int gems;
    private bool dealing;
    private RollingNumber shownGems;
    private Coroutine messageRoutine;

    void Start()
    {
        HideResults();
        NotEnough_MSG.SetActive(false);
        gems = PlayerPrefs.GetInt("Gems", 0);
        energy = PlayerPrefs.GetInt("energy", 0);
        shownGems = new RollingNumber(gems);
        energy_bar.value = energy;

        foreach (var cardTypeSprite in cardTypeSprites)
            foreach (var rankSprite in cardTypeSprite.rankSprites)
                cardSprites[CardKey(cardTypeSprite.typeName, rankSprite.rank)] = rankSprite.sprite;

        foreach (var card in cardPrefabs)
            card.GetComponent<Image>().sprite = unrevealedCardImage;
    }

    static string CardKey(string type, int rank)
    {
        return type + "_" + rank;
    }

    // This method can be linked to a button to reveal random cards
    public void RevealRandomCards()
    {
        if (dealing) return;
        if (energy <= 0)
        {
            Sounds.PlayOneShot(sound_array[0]);
            if (messageRoutine != null) StopCoroutine(messageRoutine);
            messageRoutine = StartCoroutine(MessageHang());
            return;
        }

        DrawHand();

        // The result is saved before the animation, so leaving the table early never loses gems.
        PokerHand hand = PokerHand.Evaluate(drawnRanks, drawnTypes);
        energy--;
        int before = gems;
        gems += hand.gems;
        PlayerPrefs.SetInt("energy", energy);
        PlayerPrefs.SetInt("Gems", gems);
        StartCoroutine(Deal(hand, before));
    }

    void DrawHand()
    {
        drawnRanks.Clear();
        drawnTypes.Clear();
        var used = new HashSet<string>();
        while (drawnRanks.Count < cardPrefabs.Length)
        {
            string type = cardTypeSprites[Random.Range(0, cardTypeSprites.Count)].typeName;
            int rank = Random.Range(0, 13); // 13 ranks from Ace to King
            if (!used.Add(CardKey(type, rank))) continue;
            drawnTypes.Add(type);
            drawnRanks.Add(rank);
        }
    }

    IEnumerator Deal(PokerHand hand, int gemsBefore)
    {
        const float flipTime = 0.24f, stagger = 0.07f;
        dealing = true;
        int gemsAfter = gems;
        gems = gemsBefore; // the counter goes up when the hand is shown
        HideResults();
        Sounds.PlayOneShot(sound_array[1]);

        for (int i = 0; i < cardPrefabs.Length; i++)
        {
            Image image = cardPrefabs[i].GetComponent<Image>();
            Sprite face;
            if (!cardSprites.TryGetValue(CardKey(drawnTypes[i], drawnRanks[i]), out face))
                Debug.LogError("Card sprite not found for key: " + CardKey(drawnTypes[i], drawnRanks[i]));
            Juice.Tint(image, Color.white, 0.1f);
            Juice.Flip(image.transform, flipTime, i * stagger, () => image.sprite = face);
        }
        yield return new WaitForSeconds(flipTime + stagger * (cardPrefabs.Length - 1) + 0.05f);

        gems = gemsAfter;
        ShowResult(hand);
        dealing = false;
    }

    void ShowResult(PokerHand hand)
    {
        Juice.Punch(gems_counter.transform, 0.1f);
        if (hand.hasHighCard) Show(highCardResult);

        GameObject label = LabelFor(hand.rank);
        if (label == null) return;
        Show(label);
        if (hand.isFlush)
        {
            int typeIndex = cardTypeSprites.FindIndex(type => type.typeName == drawnTypes[0]);
            if (typeIndex >= 0 && typeIndex < typeResult.Length) Show(typeResult[typeIndex]);
        }

        // Highlight the cards that made the hand.
        Color glow = GlowFor(hand.rank);
        for (int i = 0; i < cardPrefabs.Length; i++)
        {
            if (hand.scoringCards.Contains(i))
            {
                Juice.Pulse(cardPrefabs[i].transform, 0.07f, 3, 0.35f);
                GameFX.Sparkles(cardPrefabs[i].transform.position, 4 + 2 * (int)hand.rank, glow, FxOrder, 0.7f);
            }
            else
            {
                Juice.Tint(cardPrefabs[i].GetComponent<Image>(), new Color(0.55f, 0.55f, 0.6f), 0.2f);
            }
        }
        Juice.FloatText(gems_counter, "+" + hand.gems, glow, gems_counter.transform.position + new Vector3(1.3f, -0.1f, 0f), 50f, 1f);

        if (hand.rank >= PokerRank.Straight)
        {
            GameFX.Ring(label.transform.position, glow, FxOrder, 4f);
            GameFX.Confetti(new Vector3(0f, -1f, 0f), 20 * (int)hand.rank, FxOrder);
        }
        if (hand.rank >= PokerRank.FullHouse)
        {
            Sounds.PlayOneShot(sound_array[2]);
            Juice.Shake(cardPrefabs[0].transform.parent, 14f, 0.4f);
        }
    }

    GameObject LabelFor(PokerRank rank)
    {
        switch (rank)
        {
            case PokerRank.Pair: return pairResult;
            case PokerRank.DoublePair: return doublePairResult;
            case PokerRank.Trio: return trioResult;
            case PokerRank.Straight: return straightResult;
            case PokerRank.Flush: return flushResult;
            case PokerRank.FullHouse: return fullHouseResult;
            case PokerRank.Four: return fourOfAKindResult;
            case PokerRank.StraightFlush: return straightFlushResult;
            case PokerRank.RoyalFlush: return royalFlushResult;
            default: return null;
        }
    }

    // Colours match the hand labels.
    static Color GlowFor(PokerRank rank)
    {
        if (rank >= PokerRank.FullHouse) return new Color(1f, 0.85f, 0.35f);
        if (rank >= PokerRank.Straight) return new Color(0.45f, 0.95f, 1f);
        if (rank == PokerRank.Trio) return new Color(0.85f, 0.5f, 1f);
        return new Color(1f, 0.6f, 0.6f);
    }

    static void Show(GameObject label)
    {
        label.SetActive(true);
        Juice.PopIn(label.transform);
    }

    void HideResults()
    {
        GameObject[] labels =
        {
            highCardResult, pairResult, doublePairResult, trioResult, fullHouseResult, fourOfAKindResult,
            flushResult, straightResult, straightFlushResult, royalFlushResult
        };
        foreach (GameObject label in labels.Concat(typeResult)) label.SetActive(false);
    }

    IEnumerator MessageHang()
    {
        NotEnough_MSG.SetActive(true);
        Juice.PopIn(NotEnough_MSG.transform, 0.25f);
        yield return new WaitForSeconds(2f);
        NotEnough_MSG.SetActive(false);
    }

    void Update()
    {
        gems_counter.text = shownGems.Update(gems, Time.deltaTime).ToString();
        energy_bar.value = Mathf.MoveTowards(energy_bar.value, energy, 30f * Time.deltaTime);
    }

    [System.Serializable]
    public class CardTypeSprites
    {
        public string typeName;
        public List<RankSprite> rankSprites;
    }

    [System.Serializable]
    public class RankSprite
    {
        public int rank; // From 0 (Ace) to 12 (King)
        public Sprite sprite;
    }
}
