using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class SetVolume : MonoBehaviour
{
    public AudioMixer Music_Mixer;
    public Slider Music_Slider;

    void Start()
    {
        float volume = PlayerPrefs.GetFloat("Music", 1f); // full volume until the player changes it
        Music_Slider.value = volume;
        setMusicVol(volume); // the slider reports only changes, so apply the value directly too
    }

    public void setMusicVol(float sliderValue)
    {
        Music_Mixer.SetFloat("MusicVol", Mathf.Log10(Mathf.Max(sliderValue, 0.0001f)) * 20);
        PlayerPrefs.SetFloat("Music", sliderValue);
    }
}
