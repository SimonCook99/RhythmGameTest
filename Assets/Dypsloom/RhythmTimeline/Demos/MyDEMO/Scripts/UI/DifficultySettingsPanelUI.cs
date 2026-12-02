using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DifficultySettingsPanelUI : MonoBehaviour{

    //evento che sarà intercettato dall'audio manager per riprodurre un SFX quando si cambia difficoltà
    public event EventHandler OnDifficultySelected;

    private CanvasGroup difficulyPanelCanvasGroup;

    [SerializeField] private List<DifficultySettingsButtonUI> difficultyButtons; // in ordine: difficoltà 0, 1, 2, 3

    //spunta "VFX enabled": compare solo sulle difficoltà con hasVfxOption (Normal e Hard), gli unici chart con gli effetti collegati (vedi VfxSettings)
    [SerializeField] private Toggle vfxToggle;
    
    public static DifficultySettingsPanelUI Instance {get; private set;}

    private void Awake(){
        if(Instance != null && Instance != this){
            Debug.LogError("C'è più di un DifficultySettingsPanelUI nella scena: questo viene disattivato.", gameObject);
            enabled = false;
            return;
        }
        Instance = this;

        difficulyPanelCanvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnDestroy(){
        if(Instance == this) Instance = null;

        if(vfxToggle != null){
            vfxToggle.onValueChanged.RemoveListener(OnVfxToggleChanged);
        }
    }

    private void Start(){
        //riparto dall'ultima difficoltà scelta dal giocatore (salvata nei PlayerPrefs)
        int index = Mathf.Clamp(DifficultySettings.SelectedDifficulty, 0, difficultyButtons.Count - 1);
        difficultyButtons[index].selectedDifficultyVisual(); // solo la modifica visiva, senza invocare l'evento audio

        vfxToggle.SetIsOnWithoutNotify(VfxSettings.Enabled); //senza notifica: è solo la lettura del valore salvato
        vfxToggle.onValueChanged.AddListener(OnVfxToggleChanged);
        UpdateVfxToggleVisibility(index);
    }

    //chiamata dall'OnClick dei pulsanti della difficoltà, con l'indice 0 Chill, 1 Easy, 2 Normal, 3 Hard
    public void SetGameDifficulty(int difficultyAmount){
        DifficultySettings.SelectedDifficulty = difficultyAmount;
        UpdateVfxToggleVisibility(difficultyAmount);
        OnDifficultySelected?.Invoke(this,EventArgs.Empty);
    }

    private void OnVfxToggleChanged(bool isOn){
        VfxSettings.Enabled = isOn;
    }

    private void UpdateVfxToggleVisibility(int difficultyAmount){
        vfxToggle.gameObject.SetActive(GameloopManager.Instance.GetDifficultyConfig(difficultyAmount).hasVfxOption);
    }

    public void HideDifficultyPanel(){
        difficulyPanelCanvasGroup.Hide();
    }

}
