using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

//scheda "Calibration" del pannello delle opzioni: offset audio e video del giocatore (salvati in LatencySettings).
//- regolazione manuale con i cursori
//- test automatici (LatencyCalibrationTest): il risultato misurato viene applicato al cursore corrispondente
public class CalibrationSettingsUI : MonoBehaviour{

    [Header("Regolazione manuale")]
    [SerializeField] private Slider audioOffsetSlider;
    [SerializeField] private TextMeshProUGUI audioOffsetText;
    [SerializeField] private Slider videoOffsetSlider;
    [SerializeField] private TextMeshProUGUI videoOffsetText;
    [Tooltip("Tacca verticale che segna lo 0 sul cursore audio (figlia di Handle Slide Area, sotto la maniglia).")]
    [SerializeField] private RectTransform audioZeroTick;
    [Tooltip("Tacca verticale che segna lo 0 sul cursore video (figlia di Handle Slide Area, sotto la maniglia).")]
    [SerializeField] private RectTransform videoZeroTick;
    [SerializeField] private Button resetButton;
    [Tooltip("Contenitore di descrizione e cursori, nascosto durante il test video per fare spazio all'indicatore.")]
    [SerializeField] private CanvasGroup manualSettingsGroup;

    [Header("Test automatici")]
    [SerializeField] private LatencyCalibrationTest calibrationTest;
    [SerializeField] private Button audioTestButton;
    [SerializeField] private Button videoTestButton;
    [SerializeField] private TextMeshProUGUI testStatusText;

    private CanvasGroup tabCanvasGroup; //CanvasGroup della scheda: se la scheda viene nascosta, il test si interrompe
    private TextMeshProUGUI audioTestButtonText;
    private TextMeshProUGUI videoTestButtonText;
    private LatencyCalibrationTest.TestType runningTest;

    private const string AudioTestLabel = "Audio Test";
    private const string VideoTestLabel = "Video Test";
    private const string StopLabel = "Stop";
    private const string DoneLabel = "Done";

    private bool wasTestRunning; //per accorgermi quando il test si chiude da solo (es. Esc durante la sincronizzazione video)

    private void Awake(){
        tabCanvasGroup = GetComponent<CanvasGroup>();
        if(audioTestButton != null) audioTestButtonText = audioTestButton.GetComponentInChildren<TextMeshProUGUI>(true);
        if(videoTestButton != null) videoTestButtonText = videoTestButton.GetComponentInChildren<TextMeshProUGUI>(true);
    }

    private void Start(){
        SetupSlider(audioOffsetSlider, audioOffsetText, audioZeroTick, LatencySettings.AudioOffsetMs, value => LatencySettings.AudioOffsetMs = value);
        SetupSlider(videoOffsetSlider, videoOffsetText, videoZeroTick, LatencySettings.VideoOffsetMs, value => LatencySettings.VideoOffsetMs = value);

        if(resetButton != null){
            resetButton.onClick.AddListener(() => {
                SetAudioOffset(0f);
                SetVideoOffset(0f);
                SetStatus("Offsets reset to 0 ms");
            });
        }

        if(audioTestButton != null) audioTestButton.onClick.AddListener(() => OnTestButton(LatencyCalibrationTest.TestType.Audio));
        if(videoTestButton != null) videoTestButton.onClick.AddListener(() => OnTestButton(LatencyCalibrationTest.TestType.Video));

        SetStatus("Run the Audio Test first, then the Video Test.\nRepeat them whenever you change headphones or speakers.");
        RefreshTestUI();
    }

    private void Update(){
        if(calibrationTest == null) return;

        //se il giocatore chiude il pannello o cambia scheda durante un test, il test si ferma
        if(calibrationTest.IsRunning && tabCanvasGroup != null && !tabCanvasGroup.interactable){
            calibrationTest.Cancel();
        }

        //il test si è chiuso (annullato, finito o chiuso con Esc): riporto i pulsanti allo stato normale
        if(wasTestRunning && !calibrationTest.IsRunning){
            RefreshTestUI();
        }
        wasTestRunning = calibrationTest.IsRunning;
    }

    // ---------- TEST AUTOMATICI ----------

    private void OnTestButton(LatencyCalibrationTest.TestType type){
        if(calibrationTest == null) return;

        //premuto di nuovo mentre il test è in corso:
        //- sincronizzazione video → "Done": conferma il valore regolato
        //- test audio → "Stop": lo interrompe
        if(calibrationTest.IsRunning){
            if(calibrationTest.CurrentType == LatencyCalibrationTest.TestType.Video){
                calibrationTest.ConfirmSync();
            }else{
                calibrationTest.Cancel();
            }
            RefreshTestUI();
            return;
        }

        //entrambi i test usano i click, che passano dal canale SFX (sotto il Master): con uno dei due a 0 non si sentirebbero
        if(AudioManager.Instance != null &&
           (AudioManager.Instance.GetVolume(VolumeChannel.Master) <= 0f || AudioManager.Instance.GetVolume(VolumeChannel.Sfx) <= 0f)){
            SetStatus("The clicks can't be heard: raise the Master and SFX volume in the General tab.");
            return;
        }

        runningTest = type;

        //tolgo la selezione al pulsante: altrimenti Spazio/Invio (usati per il test) lo ripremerebbero
        if(EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

        calibrationTest.StartTest(type, SetStatus, OnTestCompleted, OnTestFailed);
        wasTestRunning = true;
        RefreshTestUI();
    }

    private void OnTestCompleted(float measuredMs){
        float applied = Mathf.Clamp(Mathf.Round(measuredMs), LatencySettings.MinOffsetMs, LatencySettings.MaxOffsetMs);

        if(runningTest == LatencyCalibrationTest.TestType.Audio){
            SetAudioOffset(applied);
            SetStatus("Audio Offset set to " + FormatMs(applied));
        }else{
            SetVideoOffset(applied);
            SetStatus("Video Offset set to " + FormatMs(applied));
        }

        RefreshTestUI();
    }

    private void OnTestFailed(string reason){
        SetStatus(reason);
        RefreshTestUI();
    }

    //durante un test: il pulsante del test diventa "Stop", gli altri controlli sono disattivati
    private void RefreshTestUI(){
        bool running = calibrationTest != null && calibrationTest.IsRunning;
        bool audioRunning = running && runningTest == LatencyCalibrationTest.TestType.Audio;
        bool videoRunning = running && runningTest == LatencyCalibrationTest.TestType.Video;

        if(audioTestButtonText != null) audioTestButtonText.text = audioRunning ? StopLabel : AudioTestLabel;
        if(videoTestButtonText != null) videoTestButtonText.text = videoRunning ? DoneLabel : VideoTestLabel;

        if(audioTestButton != null) audioTestButton.interactable = !running || audioRunning;
        if(videoTestButton != null) videoTestButton.interactable = !running || videoRunning;
        if(resetButton != null) resetButton.interactable = !running;
        if(audioOffsetSlider != null) audioOffsetSlider.interactable = !running;
        if(videoOffsetSlider != null) videoOffsetSlider.interactable = !running;

        //il test video usa lo spazio dei cursori
        if(manualSettingsGroup != null) manualSettingsGroup.SetVisible(!videoRunning);
    }

    private void SetStatus(string message){
        if(testStatusText != null) testStatusText.text = message;
    }

    // ---------- REGOLAZIONE MANUALE ----------

    private void SetupSlider(Slider slider, TextMeshProUGUI valueText, RectTransform zeroTick, float savedValue, System.Action<float> save){
        if(slider == null) return;

        slider.minValue = LatencySettings.MinOffsetMs;
        slider.maxValue = LatencySettings.MaxOffsetMs;
        PlaceZeroTick(zeroTick);
        slider.wholeNumbers = true; //valori al millisecondo
        slider.SetValueWithoutNotify(savedValue);
        UpdateValueText(valueText, savedValue);

        slider.onValueChanged.AddListener(value => {
            save(value);
            UpdateValueText(valueText, value);
        });
    }

    //l'intervallo è asimmetrico (-300 / +750 ms), quindi lo 0 non sta al centro: sposto la tacca nel punto in cui
    //si trova la maniglia quando il valore è 0. La tacca è figlia di Handle Slide Area, che ha la stessa corsa della maniglia
    private void PlaceZeroTick(RectTransform zeroTick){
        if(zeroTick == null) return;

        float zeroPosition = Mathf.InverseLerp(LatencySettings.MinOffsetMs, LatencySettings.MaxOffsetMs, 0f);
        zeroTick.anchorMin = new Vector2(zeroPosition, zeroTick.anchorMin.y);
        zeroTick.anchorMax = new Vector2(zeroPosition, zeroTick.anchorMax.y);
        zeroTick.anchoredPosition = new Vector2(0f, zeroTick.anchoredPosition.y);
    }

    //usati anche dai test automatici per applicare il risultato misurato
    public void SetAudioOffset(float milliseconds){
        if(audioOffsetSlider != null) audioOffsetSlider.value = Mathf.Round(milliseconds); //il listener del cursore salva e aggiorna il testo
        else LatencySettings.AudioOffsetMs = milliseconds;
    }

    public void SetVideoOffset(float milliseconds){
        if(videoOffsetSlider != null) videoOffsetSlider.value = Mathf.Round(milliseconds);
        else LatencySettings.VideoOffsetMs = milliseconds;
    }

    private void UpdateValueText(TextMeshProUGUI valueText, float milliseconds){
        if(valueText == null) return;
        valueText.text = FormatMs(milliseconds);
    }

    private static string FormatMs(float milliseconds){
        int ms = Mathf.RoundToInt(milliseconds);
        return (ms > 0 ? "+" : "") + ms + " ms";
    }
}
