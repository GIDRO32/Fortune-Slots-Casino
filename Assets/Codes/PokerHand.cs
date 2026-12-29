using System.Collections.Generic;
using System.Linq;

public enum PokerRank { Nothing, Pair, DoublePair, Trio, Straight, Flush, FullHouse, Four, StraightFlush, RoyalFlush }

// Scores a 5-card hand. Card ranks go from 0 (Ace) to 12 (King).
public class PokerHand
{
    public PokerRank rank;
    public bool hasHighCard;
    public bool isFlush;
    public int gems;
    public List<int> scoringCards = new List<int>(); // positions of the cards that made the hand

    public static PokerHand Evaluate(IList<int> ranks, IList<string> suits)
    {
        var hand = new PokerHand();
        hand.hasHighCard = ranks.Any(r => r == 0 || r >= 10);
        hand.isFlush = suits.Distinct().Count() == 1;
        bool straight = IsStraight(ranks);
        bool royal = hand.isFlush && straight && ranks.Contains(0) && ranks.Contains(12);

        var groups = ranks.GroupBy(r => r).Where(g => g.Count() > 1).OrderByDescending(g => g.Count()).ToList();
        int biggest = groups.Count > 0 ? groups[0].Count() : 1;

        // Every hand gives 1 gem, and a straight flush also collects the straight and flush prizes.
        hand.gems = 1;
        if (hand.isFlush) hand.gems += 30;
        if (straight) hand.gems += 20;

        if (royal) { hand.rank = PokerRank.RoyalFlush; hand.gems += 100; }
        else if (hand.isFlush && straight) { hand.rank = PokerRank.StraightFlush; hand.gems += 75; }
        else if (biggest == 4) { hand.rank = PokerRank.Four; hand.gems += 50; }
        else if (biggest == 3 && groups.Count == 2) { hand.rank = PokerRank.FullHouse; hand.gems += 40; }
        else if (hand.isFlush) hand.rank = PokerRank.Flush;
        else if (straight) hand.rank = PokerRank.Straight;
        else if (biggest == 3) { hand.rank = PokerRank.Trio; hand.gems += 10; }
        else if (groups.Count == 2) { hand.rank = PokerRank.DoublePair; hand.gems += 6; }
        else if (groups.Count == 1) { hand.rank = PokerRank.Pair; hand.gems += 3; }

        for (int i = 0; i < ranks.Count; i++)
        {
            int rank = ranks[i];
            if (hand.isFlush || straight || groups.Any(g => g.Key == rank)) hand.scoringCards.Add(i);
        }
        return hand;
    }

    static bool IsStraight(IList<int> ranks)
    {
        var sorted = ranks.OrderBy(r => r).ToList();
        if (sorted.Distinct().Count() != sorted.Count) return false;
        if (sorted[sorted.Count - 1] - sorted[0] == sorted.Count - 1) return true; // includes A-2-3-4-5
        return sorted.SequenceEqual(new[] { 0, 9, 10, 11, 12 }); // 10-J-Q-K-A
    }
}
