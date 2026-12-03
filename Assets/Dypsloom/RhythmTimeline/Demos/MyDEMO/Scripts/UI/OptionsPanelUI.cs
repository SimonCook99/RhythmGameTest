using UnityEngine;
using UnityEngine.UI;

//pannello delle opzioni: gestisce la chiusura e il cambio tra le schede.
//ogni scheda ha il suo script: General → AudioSettingsUI, Controls → ControlsSettingsUI, Calibration → CalibrationSettingsUI
public class OptionsPanelUI : MonoBehaviour{

    private enum OptionsTab{
        General,
        Controls,
        Calibration
    }

    [Header("Pulsanti delle schede")]
    [SerializeField] private Button generalTabButton;
    [SerializeField] private Button controlsTabButton;
    [SerializeField] private Button calibrationTabButton;

    [Header("Contenuto delle schede")]
    [SerializeField] private CanvasGroup generalTab;
    [SerializeField] private CanvasGroup controlsTab;
    [SerializeField] private CanvasGroup calibrationTab;

    [Header("Colori dei pulsanti delle schede")]
    [SerializeField] private Color selectedTabColor = Color.white;
    [SerializeField] private Color unselectedTabColor = new Color(0.55f, 0.55f, 0.55f, 1f);

    private CanvasGroup optionsPanelCanvasGroup;

    private void Awake(){
        optionsPanelCanvasGroup = GetComponent<CanvasGroup>();

        generalTabButton.onClick.AddListener(() => ShowTab(OptionsTab.General));
        controlsTabButton.onClick.AddListener(() => ShowTab(OptionsTab.Controls));
        calibrationTabButton.onClick.AddListener(() => ShowTab(OptionsTab.Calibration));

        ShowTab(OptionsTab.General); //il pannello si apre sempre sulla scheda General
    }

    //collegata al pulsante Back nell'Inspector
    public void HideOptionsPanel(){
        //salvo su disco le impostazioni modificate (es. volumi) una volta sola, alla chiusura
        PlayerPrefs.Save();

        optionsPanelCanvasGroup.Hide();
        ShowTab(OptionsTab.General); //alla prossima apertura si riparte dalla scheda General
    }

    private void ShowTab(OptionsTab tab){
        generalTab.SetVisible(tab == OptionsTab.General);
        controlsTab.SetVisible(tab == OptionsTab.Controls);
        calibrationTab.SetVisible(tab == OptionsTab.Calibration);

        SetTabButtonColor(generalTabButton, tab == OptionsTab.General);
        SetTabButtonColor(controlsTabButton, tab == OptionsTab.Controls);
        SetTabButtonColor(calibrationTabButton, tab == OptionsTab.Calibration);
    }

    private void SetTabButtonColor(Button button, bool selected){
        if(button.targetGraphic != null){
            button.targetGraphic.color = selected ? selectedTabColor : unselectedTabColor;
        }
    }
}
