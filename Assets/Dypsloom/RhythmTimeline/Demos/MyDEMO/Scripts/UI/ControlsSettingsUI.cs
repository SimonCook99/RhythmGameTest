using Dypsloom.RhythmTimeline.Core.Input;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

//scheda "Controls" del pannello delle opzioni: remapping dei tasti delle 4 corsie (spostato qui da OptionsPanelUI)
public class ControlsSettingsUI : MonoBehaviour{

    private const string PLAYER_BINDINGS = "InputBinding";
    private const string AnyKeyPath = "<Keyboard>/anyKey";

    //tasti che non possono essere assegnati alle corsie:
    //- usati dal gioco: Esc/Invio (pausa), Spazio (Euphoria), P (salta canzone in difficoltà Chill)
    //- tasti speciali di sistema e modificatori, che causerebbero comportamenti strani o scomodi
    private static readonly string[] ReservedKeys = {
        "<Keyboard>/escape", "<Keyboard>/enter", "<Keyboard>/numpadEnter", "<Keyboard>/space", "<Keyboard>/p",
        "<Keyboard>/tab", "<Keyboard>/backspace", "<Keyboard>/capsLock",
        "<Keyboard>/leftShift", "<Keyboard>/rightShift", "<Keyboard>/leftCtrl", "<Keyboard>/rightCtrl",
        "<Keyboard>/leftAlt", "<Keyboard>/rightAlt", "<Keyboard>/leftMeta", "<Keyboard>/rightMeta",
        "<Keyboard>/contextMenu", "<Keyboard>/printScreen", "<Keyboard>/scrollLock", "<Keyboard>/pause", "<Keyboard>/numLock"
    };

    //BOTTONI
    [SerializeField] private Button leftInputButton;
    [SerializeField] private Button leftInputButton2;
    [SerializeField] private Button downInputButton;
    [SerializeField] private Button downInputButton2;
    [SerializeField] private Button upInputButton;
    [SerializeField] private Button upInputButton2;
    [SerializeField] private Button rightInputButton;
    [SerializeField] private Button rightInputButton2;

    //TESTI
    [SerializeField] private TextMeshProUGUI leftInputText;
    [SerializeField] private TextMeshProUGUI leftInputText2;
    [SerializeField] private TextMeshProUGUI downInputText;
    [SerializeField] private TextMeshProUGUI downInputText2;
    [SerializeField] private TextMeshProUGUI upInputText;
    [SerializeField] private TextMeshProUGUI upInputText2;
    [SerializeField] private TextMeshProUGUI rightInputText;
    [SerializeField] private TextMeshProUGUI rightInputText2;

    [SerializeField] private GameObject pressToRebindPanel;


    [SerializeField] private RhythmInputManager rhythmInputManager;

    private SimpleInputActionKey[] inputs;

    private void Awake(){

        inputs = rhythmInputManager.GetInputs();

        ShowOrHidePressToRebindPanel(false);


        //bottoni della prima riga di input (WASD, binding con indice 0)
        leftInputButton.onClick.AddListener(() => {
            ShowOrHidePressToRebindPanel(true);
            RebindInput(inputs[0].GetInputAction(), 0, 0);
        });
        downInputButton.onClick.AddListener(() => {
            ShowOrHidePressToRebindPanel(true);
            RebindInput(inputs[1].GetInputAction(), 0, 1);
        });
        upInputButton.onClick.AddListener(() => {
            ShowOrHidePressToRebindPanel(true);
            RebindInput(inputs[2].GetInputAction(), 0, 2);
        });
        rightInputButton.onClick.AddListener(() => {
            ShowOrHidePressToRebindPanel(true);
            RebindInput(inputs[3].GetInputAction(), 0, 3);
        });

        //bottoni della seconda riga di input (frecce direzionali, binding con indice 1)
        leftInputButton2.onClick.AddListener(() => {
            ShowOrHidePressToRebindPanel(true);
            RebindInput(inputs[0].GetInputAction(), 1, 0);
        });
        downInputButton2.onClick.AddListener(() => {
            ShowOrHidePressToRebindPanel(true);
            RebindInput(inputs[1].GetInputAction(), 1, 1);
        });
        upInputButton2.onClick.AddListener(() => {
            ShowOrHidePressToRebindPanel(true);
            RebindInput(inputs[2].GetInputAction(), 1, 2);
        });
        rightInputButton2.onClick.AddListener(() => {
            ShowOrHidePressToRebindPanel(true);
            RebindInput(inputs[3].GetInputAction(), 1, 3);
        });

        //Se ci sono già dei comandi salvati, impostarli in anticipo in modo da non perderli al ricaricamento del gioco
        for(int i = 0; i< inputs.Length; i++){
            string inputKey = PLAYER_BINDINGS + i;

            if(PlayerPrefs.HasKey(inputKey)){
                inputs[i].GetInputAction().LoadBindingOverridesFromJson(PlayerPrefs.GetString(inputKey));
                RemoveInvalidOverrides(inputs[i].GetInputAction(), i);
            }
        }

        UpdateButtonVisuals(); //aggiorno i testi dei bottoni

    }

    //se tra i tasti salvati c'è un tasto riservato o "Any Key" (salvati prima che venissero esclusi),
    //lo riporto al tasto predefinito della corsia: "Any Key" farebbe scattare la corsia con qualsiasi tasto
    private void RemoveInvalidOverrides(InputAction inputAction, int inputIndex){
        bool changed = false;

        for(int b = 0; b < inputAction.bindings.Count; b++){
            string overridePath = inputAction.bindings[b].overridePath;
            if(string.IsNullOrEmpty(overridePath)) continue;

            if(IsReservedPath(overridePath)){
                inputAction.RemoveBindingOverride(b);
                changed = true;
            }
        }

        if(changed){
            PlayerPrefs.SetString(PLAYER_BINDINGS + inputIndex, inputAction.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }
    }

    private static bool IsReservedPath(string path){
        if(string.Equals(path, AnyKeyPath, System.StringComparison.OrdinalIgnoreCase)) return true;

        foreach(string reservedKey in ReservedKeys){
            if(string.Equals(path, reservedKey, System.StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    public void ShowOrHidePressToRebindPanel(bool toggle){
        pressToRebindPanel.SetActive(toggle);
    }

    //il primo paramentro è l'inputAction su cui viene fatto il rebinding,
    // il secondo è l'intero che indica l'indice dell'array di bindings
    //il terzo è l'indice per identificare il tipo di input, in modo tale che vengano salvati 4 chiavi diverse in base all'input
    private void RebindInput(InputAction inputAction, int rebindingIndex, int inputIndex){
        //tasto attuale della casella: serve per lo scambio se il nuovo tasto è già usato altrove
        string previousPath = inputAction.bindings[rebindingIndex].effectivePath;

        inputAction.Disable();

        var rebinding = inputAction.PerformInteractiveRebinding(rebindingIndex)
            .WithControlsHavingToMatchPath("<Keyboard>")
            .WithCancelingThrough("<Keyboard>/escape"); //Esc annulla il remapping invece di essere assegnato

        //i tasti riservati vengono ignorati: premendoli il gioco continua ad aspettare un tasto valido.
        //va escluso anche "Any Key": è un controllo della tastiera che si attiva con QUALSIASI tasto,
        //quindi senza escluderlo un tasto riservato veniva scartato ma "Any Key" veniva assegnato al suo posto
        rebinding.WithControlsExcluding(AnyKeyPath);
        foreach(string reservedKey in ReservedKeys){
            rebinding.WithControlsExcluding(reservedKey);
        }

        rebinding
            .OnCancel(callback => {
                callback.Dispose();
                inputAction.Enable();
                ShowOrHidePressToRebindPanel(false);
            })
            .OnComplete(callback => {
                callback.Dispose(); //non dovrebbe essere necessario ma per essere sicuri lo metto
                inputAction.Enable();

                //se il tasto era già usato da un'altra casella, quella prende il tasto che aveva prima questa
                string newPath = inputAction.bindings[rebindingIndex].effectivePath;
                SwapDuplicateBinding(inputIndex, rebindingIndex, newPath, previousPath);

                //Salvo i comandi come JSON nella variabile PLAYER_BINDINGS
                SaveBindings(inputIndex);

                //aggiorno i testi del bottone col nuovo valore
                ShowOrHidePressToRebindPanel(false);
                UpdateButtonVisuals();
        }).Start();
    }

    //cerca un'altra casella (anche l'altra riga della stessa corsia) che usa già il tasto appena assegnato
    //e le dà il tasto che aveva prima la casella modificata: i due tasti si scambiano e nessuna corsia resta senza tasto.
    //es. corsia 2 = F, corsia 4 = K: assegnando K alla corsia 2 si ottiene corsia 2 = K e corsia 4 = F
    private void SwapDuplicateBinding(int changedInput, int changedBinding, string newPath, string previousPath){
        if(SamePath(newPath, previousPath)) return; //riassegnato lo stesso tasto: niente da scambiare

        for(int i = 0; i < inputs.Length; i++){
            InputAction action = inputs[i].GetInputAction();

            for(int b = 0; b < action.bindings.Count; b++){
                if(i == changedInput && b == changedBinding) continue; //è la casella appena modificata
                if(!SamePath(action.bindings[b].effectivePath, newPath)) continue;

                action.ApplyBindingOverride(b, previousPath);
                if(i != changedInput) SaveBindings(i); //la corsia modificata viene salvata dal chiamante
                return; //con lo scambio non possono esistere altri doppioni
            }
        }
    }

    private static bool SamePath(string a, string b){
        return string.Equals(a, b, System.StringComparison.OrdinalIgnoreCase);
    }

    private void SaveBindings(int inputIndex){
        PlayerPrefs.SetString(PLAYER_BINDINGS + inputIndex, inputs[inputIndex].GetInputAction().SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
    }

    private void UpdateButtonVisuals(){
        leftInputText.text = inputs[0].GetInputAction().bindings[0].ToDisplayString();
        downInputText.text = inputs[1].GetInputAction().bindings[0].ToDisplayString();
        upInputText.text = inputs[2].GetInputAction().bindings[0].ToDisplayString();
        rightInputText.text = inputs[3].GetInputAction().bindings[0].ToDisplayString();

        leftInputText2.text = inputs[0].GetInputAction().bindings[1].ToDisplayString();
        downInputText2.text = inputs[1].GetInputAction().bindings[1].ToDisplayString();
        upInputText2.text = inputs[2].GetInputAction().bindings[1].ToDisplayString();
        rightInputText2.text = inputs[3].GetInputAction().bindings[1].ToDisplayString();
    }
}
