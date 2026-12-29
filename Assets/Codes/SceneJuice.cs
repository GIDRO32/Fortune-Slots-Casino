using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runs by itself whenever a scene loads: animates the buttons and adds the background particles.
public static class SceneJuice
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (Button button in Object.FindObjectsOfType<Button>(true))
            if (button.GetComponent<ButtonJuice>() == null) button.gameObject.AddComponent<ButtonJuice>();

        var gold = new Color(1f, 0.82f, 0.35f, 0.9f);
        switch (scene.name)
        {
            case "Menu":
                GameFX.Ambience(gold, 9f, 0);
                GameObject logo = GameObject.Find("Logo");
                if (logo != null) logo.AddComponent<Floating>();
                break;
            case "Loading Screen": GameFX.Ambience(gold, 9f, 1); break;
            case "BigMachine": GameFX.Ambience(gold, 9f, 0); break;
            case "LilMachine": GameFX.Ambience(new Color(0.95f, 0.6f, 1f, 0.9f), 7f, 1); break;
            case "MarkGame": GameFX.Ambience(new Color(0.5f, 0.95f, 1f, 0.8f), 7f, 1); break;
        }
    }
}
