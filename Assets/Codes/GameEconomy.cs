using UnityEngine;

// Rewards and progress shared by all the modes. Tweak the numbers here to rebalance the game.
public static class GameEconomy
{
    public const float BonusPerCard = 0.05f;  // each collected card adds +5% to every coin prize
    public const int CoinsPerFlyLevel = 25;   // level 1 pays 25, level 2 pays 50...
    public const float CoinsPerEndlessSecond = 1f;
    public const int FlyLevelCount = 10;
    public const int CardCount = 53;          // cards sold in the shop

    public static bool IsCardOwned(int index)
    {
        return PlayerPrefs.GetInt("ItemAvailable_" + index, 0) == 1;
    }

    public static int CardsOwned
    {
        get
        {
            int owned = 0;
            for (int i = 0; i < CardCount; i++)
                if (IsCardOwned(i)) owned++;
            return owned;
        }
    }

    public static float CoinMultiplier
    {
        get { return 1f + CardsOwned * BonusPerCard; }
    }

    public static int WithBonus(int coins)
    {
        return Mathf.RoundToInt(coins * CoinMultiplier);
    }

    // Adds coins to the balance (with the collection bonus) and returns how many were added.
    public static int AwardCoins(int baseCoins)
    {
        int amount = WithBonus(baseCoins);
        PlayerPrefs.SetInt("Total", PlayerPrefs.GetInt("Total", 0) + amount);
        PlayerPrefs.Save();
        return amount;
    }

    // The last spaceship level that can be played, counting from 0.
    public static int UnlockedFlyLevel
    {
        get { return PlayerPrefs.GetInt("Fly Unlocked", 0); }
        set { PlayerPrefs.SetInt("Fly Unlocked", Mathf.Clamp(value, 0, FlyLevelCount - 1)); }
    }

    public static int CurrentFlyLevel
    {
        get { return PlayerPrefs.GetInt("Fly Level", 0); }
        set { PlayerPrefs.SetInt("Fly Level", value); }
    }
}
