using TMPro;
using UnityEngine;
using UnityEngine.UI;

//scheda "General" del pannello delle opzioni: cursori del volume (Master, Music, SFX).
//100% = livello impostato nel Main Mixer; la logica e il salvataggio stanno in AudioManager
public class AudioSettingsUI : MonoBehaviour{

    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;

    [Tooltip("Testi opzionali che mostrano la percentuale accanto ai cursori (possono restare vuoti).")]
    [SerializeField] private TextMeshProUGUI masterVolumeText;
    [SerializeField] private TextMeshProUGUI musicVolumeText;
    [SerializeField] private TextMeshProUGUI sfxVolumeText;

    private void Start(){
        //Start: AudioManager ha già letto i volumi salvati nel suo Awake
        SetupSlider(masterVolumeSlider, masterVolumeText, VolumeChannel.Master);
        SetupSlider(musicVolumeSlider, musicVolumeText, VolumeChannel.Music);
        SetupSlider(sfxVolumeSlider, sfxVolumeText, VolumeChannel.Sfx);
    }

    private void SetupSlider(Slider slider, TextMeshProUGUI percentageText, VolumeChannel channel){
        if(slider == null) return;

        slider.minValue = 0f;
        slider.maxValue = 1f;

        float savedVolume = AudioManager.Instance != null ? AudioManager.Instance.GetVolume(channel) : 1f;
        slider.SetValueWithoutNotify(savedVolume); //posizione iniziale, senza contarla come una modifica
        UpdatePercentageText(percentageText, savedVolume);

        slider.onValueChanged.AddListener(value => {
            if(AudioManager.Instance != null){
                AudioManager.Instance.SetVolume(channel, value);
            }
            UpdatePercentageText(percentageText, value);
        });
    }

    private void UpdatePercentageText(TextMeshProUGUI percentageText, float value){
        if(percentageText == null) return;
        percentageText.text = Mathf.RoundToInt(value * 100f) + "%";
    }
}
