using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DifficultySettingsPanelUI : MonoBehaviour{

    [SerializeField] private DifficultyAmountSO difficultyAmountSO; //ScriptableObject che sarà modificato al click dei singoli bottoni

    //evento che sarà intercettato dall'audio manager per riprodurre un SFX quando si cambia difficoltà
    public event EventHandler OnDifficultySelectedAudio;

    private CanvasGroup difficulyPanelCanvasGroup;

    [SerializeField] private List<DifficultySettingsButtonUI> difficultyButtons; // in ordine: difficoltà 0, 1, 2, 3

    //spunta "VFX enabled": compare solo su Normal e Hard, gli unici chart con gli effetti collegati (vedi VfxSettings)
    [SerializeField] private Toggle vfxToggle;
    private const int MinDifficultyWithVfx = 2;
    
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
        int index = Mathf.Clamp(difficultyAmountSO.difficultyAmount, 0, difficultyButtons.Count - 1);
        difficultyButtons[index].selectedDifficultyVisual(); // solo la modifica visiva, senza invocare l'evento audio

        vfxToggle.SetIsOnWithoutNotify(VfxSettings.Enabled); //senza notifica: è solo la lettura del valore salvato
        vfxToggle.onValueChanged.AddListener(OnVfxToggleChanged);
        UpdateVfxToggleVisibility(difficultyAmountSO.difficultyAmount);
    }

    public void SetGameDifficulty(int difficultyAmount){
        difficultyAmountSO.difficultyAmount = difficultyAmount;
        UpdateVfxToggleVisibility(difficultyAmount);
        OnDifficultySelectedAudio?.Invoke(this,EventArgs.Empty);
    }

    private void OnVfxToggleChanged(bool isOn){
        VfxSettings.Enabled = isOn;
    }

    private void UpdateVfxToggleVisibility(int difficultyAmount){
        vfxToggle.gameObject.SetActive(difficultyAmount >= MinDifficultyWithVfx);
    }

    public void HideDifficultyPanel(){
        difficulyPanelCanvasGroup.Hide();
    }

}
