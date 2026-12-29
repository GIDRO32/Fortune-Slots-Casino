using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class SetSound : MonoBehaviour
{
    public AudioMixer SFX_Mixer;
    public Slider SFX_Slider;

    void Start()
    {
        float volume = PlayerPrefs.GetFloat("SFX", 1f); // full volume until the player changes it
        SFX_Slider.value = volume;
        setSFXVol(volume); // the slider reports only changes, so apply the value directly too
    }

    public void setSFXVol(float sfx_value)
    {
        SFX_Mixer.SetFloat("SFX Vol", Mathf.Log10(Mathf.Max(sfx_value, 0.0001f)) * 20);
        PlayerPrefs.SetFloat("SFX", sfx_value);
    }
}
