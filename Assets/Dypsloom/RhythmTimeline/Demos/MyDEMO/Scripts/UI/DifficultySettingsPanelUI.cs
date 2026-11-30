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
    }

    private void Start(){
        int index = Mathf.Clamp(difficultyAmountSO.difficultyAmount, 0, difficultyButtons.Count - 1);
        difficultyButtons[index].selectedDifficultyVisual(); // solo la modifica visiva, senza invocare l'evento audio
    }

    public void SetGameDifficulty(int difficultyAmount){
        difficultyAmountSO.difficultyAmount = difficultyAmount;
        OnDifficultySelectedAudio?.Invoke(this,EventArgs.Empty);
    }

    public void HideDifficultyPanel(){
        difficulyPanelCanvasGroup.Hide();
    }

}
