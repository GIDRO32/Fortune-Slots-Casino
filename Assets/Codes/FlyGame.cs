using UnityEngine;
using UnityEngine.UI;

// Timed level: survive until the timer runs out.
public class FlyGame : FlyGameBase
{
    public Slider timer_bar;
    private float time_left;

    protected override AudioClip CrashSound { get { return clips[2]; } }
    protected override AudioClip LoseSound { get { return clips[1]; } }

    protected override void Start()
    {
        base.Start();
        // Set by PanelHandler.FlyLevel in the menu; the defaults are those of the first level.
        time_left = PlayerPrefs.GetFloat("Target score", 30f);
        scrollSpeed = PlayerPrefs.GetFloat("Target scroll", 2f);
        meteorSpawnFrequency = PlayerPrefs.GetFloat("Target frequency", 2f);
        meteorSpeed = PlayerPrefs.GetInt("Target speed", 4);
        timer_bar.maxValue = time_left;
    }

    protected override void Update()
    {
        base.Update();
        timer.text = time_left.ToString("F1");
        timer_bar.value = time_left;
    }

    protected override void Tick(float deltaTime)
    {
        time_left = Mathf.Max(0f, time_left - deltaTime);
        if (time_left > 0f) return;

        int level = GameEconomy.CurrentFlyLevel;
        if (level >= GameEconomy.UnlockedFlyLevel) GameEconomy.UnlockedFlyLevel = level + 1;
        int prize = GameEconomy.AwardCoins(GameEconomy.CoinsPerFlyLevel * (level + 1));

        SFX.PlayOneShot(clips[0]);
        ShowPrize(Panels[2].GetComponentInChildren<Text>(true), "Well Done!", prize);
        Win(Panels[2]);
    }

    protected override GameObject OnShipDestroyed()
    {
        return Panels[1];
    }
}
