using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

//test di calibrazione (scheda Calibration delle opzioni).
//
//TEST AUDIO (a pressioni): un metronomo suona dei click; il giocatore preme un tasto a ogni click che SENTE.
//per ogni pressione si misura la differenza dal click "vero" e il risultato è la mediana.
//usa AudioSettings.dspTime, lo stesso orologio con cui il gioco fa avanzare la timeline e giudica le note,
//quindi il valore misurato è direttamente l'offset audio da applicare.
//
//TEST VIDEO (a sincronizzazione): il metronomo suona i click e un quadrato attraversa una linea a ogni battito,
//disegnato con la STESSA formula usata per le note in partita (tempo - offset audio + offset video).
//il giocatore sposta il quadrato con le frecce finché lo vede attraversare la linea esattamente sul click che sente.
//non dipende dalla tendenza naturale ad anticipare quando si preme un tasto su qualcosa che si vede arrivare.
public class LatencyCalibrationTest : MonoBehaviour{

    public enum TestType{
        Audio,
        Video
    }

    [Header("Metronomo del test audio")]
    [Tooltip("A 60 BPM c'è un battito al secondo: abbastanza spazio per misurare anche i ritardi grandi del Bluetooth.")]
    [SerializeField] private float bpm = 60f;
    [Tooltip("Parte dell'intervallo tra due battiti in cui una pressione IN ANTICIPO viene ancora associata al battito successivo. " +
             "Il resto dell'intervallo è per le pressioni in ritardo: con 0.25 a 60 BPM si misura da -250 ms a +750 ms.")]
    [Range(0.05f, 0.5f)] [SerializeField] private float earlyWindowFraction = 0.25f;
    [Tooltip("Battiti iniziali che servono per entrare a tempo: le pressioni su questi battiti non vengono contate.")]
    [SerializeField] private int warmupBeats = 4;
    [Tooltip("Pressioni valide da raccogliere: raggiunte queste, il test finisce.")]
    [SerializeField] private int tapsToCollect = 12;
    [Tooltip("Battiti in più oltre a riscaldamento + pressioni, per lasciare margine a qualche pressione mancata.")]
    [SerializeField] private int extraBeats = 4;
    [Tooltip("Secondi di attesa prima del primo battito.")]
    [SerializeField] private float leadInSeconds = 1f;

    [Header("Validità del risultato del test audio")]
    [SerializeField] private int minValidTaps = 8;
    [Tooltip("Se le pressioni sono più irregolari di così (deviazione mediana in ms), il risultato viene scartato.")]
    [SerializeField] private float maxDeviationMs = 35f;

    [Header("Audio")]
    [Tooltip("Gruppo del mixer per i click (se vuoto viene usato il gruppo SFX del Main Mixer, se presente).")]
    [SerializeField] private AudioMixerGroup outputGroup;
    [Range(0f, 1f)] [SerializeField] private float clickVolume = 0.8f;

    [Header("Test video (sincronizzazione)")]
    [Tooltip("Velocità del metronomo durante la sincronizzazione video.")]
    [SerializeField] private float syncBpm = 80f;
    [Tooltip("Millisecondi di spostamento con le frecce sinistra/destra.")]
    [SerializeField] private float coarseStepMs = 5f;
    [Tooltip("Millisecondi di spostamento con le frecce giù/su.")]
    [SerializeField] private float fineStepMs = 1f;
    [SerializeField] private CanvasGroup videoTestArea;
    [SerializeField] private RectTransform videoMarker;
    [SerializeField] private RectTransform videoTargetLine;
    [Tooltip("Distanza (in px) che l'indicatore percorre in un battito. Arriva sulla linea dopo 3/4 di battito e la oltrepassa per l'ultimo quarto.")]
    [SerializeField] private float markerTravelDistance = 800f;
    [Tooltip("Durata (in secondi) del lampeggio della linea quando l'indicatore la attraversa.")]
    [SerializeField] private float lineFlashDuration = 0.08f;
    [SerializeField] private Color lineFlashColor = new Color(1f, 0.55f, 0.15f, 1f);

    public bool IsRunning { get; private set; }
    public TestType CurrentType => currentType;

    private TestType currentType;
    private double startDsp; //dspTime del battito 0
    private double beatInterval;
    private int totalBeats;
    private int nextBeatToSchedule;

    //test audio
    private readonly List<double> tapDifferences = new List<double>(); //differenze pressione - battito, in secondi
    private readonly HashSet<int> beatsAlreadyTapped = new HashSet<int>();

    //test video
    private float syncVideoOffsetMs; //valore che il giocatore sta regolando
    private double syncAudioOffsetSeconds; //offset audio attuale, applicato al disegno come in partita
    private double smoothDsp; //dspTime "ammorbidito" per muovere il quadrato in modo fluido
    private bool smoothDspReady;

    private AudioSource[] clickSources;
    private AudioClip clickClip;
    private UnityEngine.UI.Image lineImage;
    private Color lineBaseColor = Color.white;

    private Action<string> onStatus;
    private Action<float> onCompleted;
    private Action<string> onFailed;

    private void Awake(){
        if(videoTestArea != null) videoTestArea.Hide();

        if(videoTargetLine != null){
            lineImage = videoTargetLine.GetComponent<UnityEngine.UI.Image>();
            if(lineImage != null) lineBaseColor = lineImage.color;
        }
    }

    public void StartTest(TestType type, Action<string> status, Action<float> completed, Action<string> failed){
        if(IsRunning) Cancel();

        currentType = type;
        onStatus = status;
        onCompleted = completed;
        onFailed = failed;

        nextBeatToSchedule = 0;
        startDsp = AudioSettings.dspTime + leadInSeconds;

        //la musica del menù coprirebbe i click
        if(AudioManager.Instance != null) AudioManager.Instance.SetMenuMusicPaused(true);
        PrepareAudio();

        if(type == TestType.Audio){
            beatInterval = 60.0 / bpm;
            totalBeats = warmupBeats + tapsToCollect + extraBeats;
            tapDifferences.Clear();
            beatsAlreadyTapped.Clear();
            IsRunning = true;
            onStatus?.Invoke("Press any key on every click you HEAR");
        }else{
            beatInterval = 60.0 / syncBpm;
            totalBeats = int.MaxValue; //la sincronizzazione dura finché il giocatore non conferma
            syncVideoOffsetMs = LatencySettings.VideoOffsetMs;
            syncAudioOffsetSeconds = LatencySettings.AudioOffsetMs / 1000.0;
            smoothDspReady = false;

            if(videoTestArea != null){
                videoTestArea.Show();
                videoTestArea.interactable = false;
                videoTestArea.blocksRaycasts = false;
            }

            IsRunning = true;
            ShowSyncStatus();
        }
    }

    //test video: conferma il valore regolato dal giocatore
    public void ConfirmSync(){
        if(!IsRunning || currentType != TestType.Video) return;
        float value = syncVideoOffsetMs;
        StopTest();
        onCompleted?.Invoke(value);
    }

    public void Cancel(){
        if(!IsRunning) return;
        StopTest();
        onStatus?.Invoke("Test stopped");
    }

    private void StopTest(){
        IsRunning = false;

        if(clickSources != null){
            foreach(var source in clickSources) source.Stop();
        }
        if(videoTestArea != null) videoTestArea.Hide();
        if(lineImage != null) lineImage.color = lineBaseColor;
        if(AudioManager.Instance != null) AudioManager.Instance.SetMenuMusicPaused(false);
    }

    private void Update(){
        if(!IsRunning) return;

        double now = AudioSettings.dspTime;
        ScheduleClicks(now);

        if(currentType == TestType.Audio){
            UpdateAudioTest(now);
        }else{
            UpdateVideoSync(now);
        }
    }

    private double BeatTime(int beat){
        return startDsp + beat * beatInterval;
    }

    // ---------- CLICK DEL METRONOMO ----------

    private void PrepareAudio(){
        if(clickClip == null) clickClip = CreateClickClip();

        if(outputGroup == null){
            var mixer = FindMainMixer();
            if(mixer != null){
                var groups = mixer.FindMatchingGroups("SFX");
                if(groups.Length > 0) outputGroup = groups[0];
            }
        }

        //più sorgenti a rotazione: ognuna può avere un solo click programmato alla volta
        if(clickSources == null){
            clickSources = new AudioSource[3];
            for(int i = 0; i < clickSources.Length; i++){
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                clickSources[i] = source;
            }
        }
        foreach(var source in clickSources){
            source.clip = clickClip;
            source.volume = clickVolume;
            source.outputAudioMixerGroup = outputGroup;
        }
    }

    //programma i click con un po' di anticipo: PlayScheduled li fa partire esattamente al dspTime indicato
    private void ScheduleClicks(double now){
        const double scheduleAhead = 0.4;
        while(nextBeatToSchedule < totalBeats && BeatTime(nextBeatToSchedule) < now + scheduleAhead){
            var source = clickSources[nextBeatToSchedule % clickSources.Length];
            source.PlayScheduled(BeatTime(nextBeatToSchedule));
            nextBeatToSchedule++;
        }
    }

    //click generato via codice (non serve nessun file audio): breve tono che parte subito al massimo e si spegne in 40 ms,
    //così l'istante del click coincide con l'inizio del suono
    private static AudioClip CreateClickClip(){
        int sampleRate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
        int length = Mathf.CeilToInt(sampleRate * 0.04f);
        var data = new float[length];
        for(int i = 0; i < length; i++){
            float t = (float)i / sampleRate;
            data[i] = Mathf.Sin(2f * Mathf.PI * 1500f * t) * Mathf.Exp(-t * 110f);
        }
        var clip = AudioClip.Create("CalibrationClick", length, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioMixer FindMainMixer(){
        var source = AudioManager.Instance != null ? AudioManager.Instance.GetComponent<AudioSource>() : null;
        return source != null && source.outputAudioMixerGroup != null ? source.outputAudioMixerGroup.audioMixer : null;
    }

    // ---------- TEST AUDIO (pressioni) ----------

    private void UpdateAudioTest(double now){
        //qualsiasi tasto della tastiera tranne Esc
        var keyboard = Keyboard.current;
        if(keyboard != null && keyboard.anyKey.wasPressedThisFrame && !keyboard.escapeKey.wasPressedThisFrame){
            RegisterTap(now);
        }

        //aspetto tutta la finestra "in ritardo" dell'ultimo battito prima di chiudere il test
        bool allBeatsDone = now > BeatTime(totalBeats - 1) + beatInterval * (1.0 - earlyWindowFraction);
        if(tapDifferences.Count >= tapsToCollect || allBeatsDone){
            FinishAudioTest();
        }
    }

    private void RegisterTap(double now){
        //finestra asimmetrica: ogni battito "raccoglie" le pressioni da un po' prima (earlyWindowFraction) fino a quasi il battito dopo.
        //associare la pressione al battito più vicino sbaglierebbe con ritardi oltre metà intervallo (es. Bluetooth),
        //agganciandola al battito successivo e dando un risultato negativo
        int beat = (int)Math.Floor((now - startDsp) / beatInterval + earlyWindowFraction);
        if(beat < warmupBeats || beat >= totalBeats) return; //riscaldamento o fuori dal test
        if(!beatsAlreadyTapped.Add(beat)) return; //una sola pressione per battito

        tapDifferences.Add(now - BeatTime(beat));
        onStatus?.Invoke("Taps: " + tapDifferences.Count + " / " + tapsToCollect);
    }

    private void FinishAudioTest(){
        StopTest();

        if(tapDifferences.Count < minValidTaps){
            onFailed?.Invoke("Not enough taps (" + tapDifferences.Count + "). Try again.");
            return;
        }

        double median = Median(tapDifferences);

        //deviazione mediana: quanto sono irregolari le pressioni rispetto alla loro mediana
        var deviations = new List<double>(tapDifferences.Count);
        foreach(var d in tapDifferences) deviations.Add(Math.Abs(d - median));
        double deviationMs = Median(deviations) * 1000.0;

        if(deviationMs > maxDeviationMs){
            onFailed?.Invoke("Taps too irregular (±" + Mathf.RoundToInt((float)deviationMs) + " ms). Try again.");
            return;
        }

        onCompleted?.Invoke((float)(median * 1000.0));
    }

    private static double Median(List<double> values){
        var sorted = new List<double>(values);
        sorted.Sort();
        int middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2.0;
    }

    // ---------- TEST VIDEO (sincronizzazione) ----------

    private void UpdateVideoSync(double now){
        var keyboard = Keyboard.current;
        if(keyboard != null){
            if(keyboard.escapeKey.wasPressedThisFrame){
                Cancel();
                return;
            }

            float step = 0f;
            if(keyboard.rightArrowKey.wasPressedThisFrame) step += coarseStepMs;
            if(keyboard.leftArrowKey.wasPressedThisFrame) step -= coarseStepMs;
            if(keyboard.upArrowKey.wasPressedThisFrame) step += fineStepMs;
            if(keyboard.downArrowKey.wasPressedThisFrame) step -= fineStepMs;

            if(step != 0f){
                syncVideoOffsetMs = Mathf.Clamp(Mathf.Round(syncVideoOffsetMs + step), LatencySettings.MinOffsetMs, LatencySettings.MaxOffsetMs);
                ShowSyncStatus();
            }
        }

        UpdateSmoothClock(now);
        UpdateVideoMarker();
    }

    private void ShowSyncStatus(){
        int ms = Mathf.RoundToInt(syncVideoOffsetMs);
        onStatus?.Invoke("Video Offset: " + (ms > 0 ? "+" : "") + ms + " ms   |   Left/Right: 5 ms   Down/Up: 1 ms   |   Esc: cancel");
    }

    //dspTime avanza a blocchi (circa 20 ms): per muovere il quadrato in modo fluido lo faccio avanzare con il tempo dei frame
    //e lo riallineo dolcemente a dspTime, così resta sullo stesso orologio dei click senza scatti
    private void UpdateSmoothClock(double dsp){
        if(!smoothDspReady){
            smoothDsp = dsp;
            smoothDspReady = true;
            return;
        }

        smoothDsp += Time.unscaledDeltaTime;
        double error = dsp - smoothDsp;
        if(Math.Abs(error) > 0.1){
            smoothDsp = dsp; //salto troppo grande (es. finestra trascinata): riallineo subito
        }else{
            smoothDsp += error * 0.05;
        }
    }

    //stessa formula delle note in partita: tempo - offset audio + offset video.
    //il quadrato arriva sulla linea a ogni battito e la OLTREPASSA per un quarto di battito, poi riparte da sinistra
    private void UpdateVideoMarker(){
        if(videoMarker == null || videoTargetLine == null) return;

        double drawTime = smoothDsp - syncAudioOffsetSeconds + syncVideoOffsetMs / 1000.0;
        double beatsElapsed = (drawTime - startDsp) / beatInterval;

        //battito di riferimento: quello che il quadrato sta per raggiungere o ha appena superato (fase da -0.75 a +0.25)
        double phase;
        if(beatsElapsed < -0.75){
            phase = -0.75; //attesa iniziale: fermo a sinistra
        }else{
            phase = beatsElapsed - Math.Floor(beatsElapsed + 0.75);
        }

        float targetX = videoTargetLine.anchoredPosition.x;
        videoMarker.anchoredPosition = new Vector2(targetX + (float)(phase * markerTravelDistance), videoMarker.anchoredPosition.y);

        //lampeggio della linea subito dopo l'attraversamento
        if(lineImage != null){
            bool flashing = beatsElapsed >= 0 && phase >= 0 && phase * beatInterval < lineFlashDuration;
            lineImage.color = flashing ? lineFlashColor : lineBaseColor;
        }
    }

    private void OnDisable(){
        if(IsRunning) StopTest();
    }
}
