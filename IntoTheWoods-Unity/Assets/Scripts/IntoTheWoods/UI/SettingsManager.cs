using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class SettingsManager : MonoBehaviour {

    public Slider masterVolume;
    public Slider bgVolume;
    public Slider characterVolume;
    public AudioMixer mixer;
    public TextMeshProUGUI hintText;

    public void ChangeMasterVolume() {
        mixer.SetFloat("MasterVolume", masterVolume.value);
    }
    
    public void ChangeBackgroundVolume() {
        mixer.SetFloat("EnvironmentVolume", bgVolume.value);
    }
    
    public void ChangeCharacterVolume() {
        mixer.SetFloat("CharacterSFXVolume", characterVolume.value);
    }

    public void ToggleHints() {
        hintText.gameObject.SetActive(!hintText.IsActive());
    }
}
