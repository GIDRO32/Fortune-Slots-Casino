using UnityEngine;
using UnityEngine.UI;

// Spaceship progress in the menu: the endless highscore and the locked levels.
public class Leaderboards : MonoBehaviour
{
    public Text fly_record;

    void Start()
    {
        Refresh();
    }

    public void ResetScores()
    {
        PlayerPrefs.SetFloat("Fly Record", 0f);
        GameEconomy.UnlockedFlyLevel = 0;
        Refresh();
    }

    void Refresh()
    {
        fly_record.text = "Highscore:\n" + PlayerPrefs.GetFloat("Fly Record", 0f).ToString("F0");

        // A level button is any button that calls PanelHandler.FlyLevel; their order is the level order.
        foreach (Button button in FindObjectsOfType<Button>(true))
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentMethodName(i) != "FlyLevel") continue;
                bool unlocked = button.transform.GetSiblingIndex() <= GameEconomy.UnlockedFlyLevel;
                button.interactable = unlocked;
                Text number = button.GetComponentInChildren<Text>(true);
                Color color = number.color;
                color.a = unlocked ? 1f : 0.35f;
                number.color = color;
            }
        }
    }
}
