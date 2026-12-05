using System;
using System.Collections.Generic;
using Dypsloom.RhythmTimeline.Core;
using Dypsloom.RhythmTimeline.Core.Input;
using Dypsloom.RhythmTimeline.Core.Managers;
using Dypsloom.RhythmTimeline.Scoring;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public class GameloopManager : MonoBehaviour{

    //dati di OnScoreGoalSet
    public class ScoreGoalSetEventArgs : EventArgs{
        public uint requiredScore;
    }
    //CONVENZIONE: ogni evento ha il nome di CIÒ CHE È SUCCESSO (On + soggetto + fatto), non di ciò che deve fare chi ascolta.
    //è chi si iscrive a decidere la reazione (mostrare un pannello, suonare un effetto...), e più ascoltatori possono usare lo stesso evento

    //partita e livelli
    public event EventHandler<ScoreGoalSetEventArgs> OnScoreGoalSet; //inizio di ogni livello, con l'obiettivo da raggiungere (UIManager)
    public event EventHandler OnBossLevelStarting; //sta per partire il livello del boss (UIManager: pannello di warning; AudioManager: suono)
    public event EventHandler OnLevelCompleted; //livello superato, si passa alla scelta delle carte (UIManager: pannello delle carte; AudioManager: suono)
    public event EventHandler OnBossDefeated; //boss battuto, partita vinta (UIManager: pannello di congratulazioni; AudioManager: suono)
    public event EventHandler OnRunEnded; //partita persa (UIManager: game over; Player: svuota le carte)
    public event EventHandler OnGamePaused; //il gioco è stato messo in pausa (UIManager: pannello di pausa)
    public event EventHandler OnLevelStarted; //canzone assegnata e punteggio azzerato (MultiplierManager, EuphoriaManager, ErrorManager: rileggono le carte e si azzerano)

    //gli eventi di moltiplicatore, Euphoria ed errori sono nei rispettivi manager (MultiplierManager, EuphoriaManager, ErrorManager)

    public enum State{
        Menu,
        Playing,
        Pause,
        ChoosingCard
    }

    private State state;


    [SerializeField] private ScoreManager scoreManager;

    [SerializeField] private List<DifficultyConfigSO> difficultyConfigs; //in ordine: 0 Chill, 1 Easy, 2 Normal, 3 Hard (l'indice è quello di DifficultySettings)
    private DifficultyConfigSO currentDifficulty; //configurazione della partita in corso: viene solo letta, mai modificata

    private uint CurrentRequiredScore => currentDifficulty.levelScoreGoals[currentLevelIndex]; //obiettivo del livello attuale
    private int LevelsCount => currentDifficulty.levelScoreGoals.Length; //numero di livelli della partita (l'ultimo è il boss)
    public DifficultyConfigSO CurrentDifficulty => currentDifficulty; //letta da ErrorManager per il limite di errori

    [SerializeField] private List<RhythmTimelineAsset> currentSongChartsList; //lista del chart di tutte le canzoni presenti in game

    [SerializeField] private List<RhythmTimelineAsset> currentBossChartsList; //lista dei chart delle canzoni boss, presenti ogni 5 canzoni 'normali' (anche se è una lista, per adesso il boss è 1)
    
    [SerializeField] private RhythmDirector rhythmDirector; //il rhythm director che gestisce la timeline del livello attuale

    [SerializeField] private PlayableDirector playableDirector;

    [SerializeField] private RhythmInputManager rhythmInputManager; //per bloccare l'input delle note durante pausa e countdown



    [SerializeField] private int currentLevelIndex; //l'indice che aumenterà a fine canzone e regola il livello corrente dalla lista

    public static GameloopManager Instance {get; private set;}

    


    void Awake(){
        if(Instance != null && Instance != this){
            Debug.LogError("C'è più di un GameloopManager nella scena: questo viene disattivato.", gameObject);
            enabled = false;
            return;
        }
        Instance = this;

        currentLevelIndex = 0;
        //valore di partenza valido anche prima che il giocatore scelga la difficoltà (viene riletto in ApplyDifficulty)
        currentDifficulty = GetDifficultyConfig(DifficultySettings.SelectedDifficulty);

        state = State.Menu;
        Time.timeScale = 1;

        //se il riferimento non è assegnato nell'Inspector, lo cerco nella scena
        if(rhythmInputManager == null){
            rhythmInputManager = FindFirstObjectByType<RhythmInputManager>();
        }
    }

    void Start(){

        UIManager.Instance.OnRunStarted += StartRun;

        UIManager.Instance.OnBossWarningFinished += ChangeGameStateAfterBossWarningPanel;

        playableDirector.stopped += VictoryCheck;

        ErrorManager.Instance.OnErrorLimitReached += EndRunByErrors;

        PausePanelUI.Instance.OnResumeCountdownFinished += ResumeGame;

        CardManagerUI.Instance.OnCardChosen += HandleCardChosen;
    }


    private void ChangeGameStateAfterBossWarningPanel(object sender, EventArgs e){
        state = State.Playing; //cambio lo stato del gioco solo a fine animazione del warningPanel
    }

    //restituisce la configurazione della difficoltà, con un indice fuori intervallo riportato dentro la lista
    public DifficultyConfigSO GetDifficultyConfig(int difficultyIndex){
        return difficultyConfigs[Mathf.Clamp(difficultyIndex, 0, difficultyConfigs.Count - 1)];
    }

    //inizio di una nuova partita (pulsante Start): prima applico la difficoltà scelta, poi parte il primo livello.
    //l'ordine conta, perché StartGame usa le canzoni e gli obiettivi della difficoltà
    private void StartRun(object sender, EventArgs e){
        ApplyDifficulty();
        StartGame(sender, e);
    }

    private void ApplyDifficulty(){
        currentDifficulty = GetDifficultyConfig(DifficultySettings.SelectedDifficulty);

        //copio le liste: rimuovendo le canzoni già giocate non devo modificare quelle dell'asset
        currentSongChartsList = new List<RhythmTimelineAsset>(currentDifficulty.songCharts);
        currentBossChartsList = new List<RhythmTimelineAsset>(currentDifficulty.bossCharts);
    }

    private void ResumeGame(object sender, EventArgs e){
        state = State.Playing;
        Time.timeScale = 1;
        AudioListener.pause = false;
        rhythmDirector.UnPause();

        //riattivo l'input solo a fine countdown: i tasti lasciati durante la pausa vengono rilasciati ora
        rhythmInputManager.SetInputBlocked(false);
    }

    //Max Error Limit: ErrorManager ha contato troppi errori, la partita finisce
    private void EndRunByErrors(object sender, EventArgs e){
        //reimposto i valori iniziali
        currentLevelIndex = 0;
        state = State.Menu;

        //ERRORE SU RhythmMixerBehaviour AL RIGO 18, MA NON SEMBRA ESSERE BLOCCANTE
        rhythmDirector.EndSong();
        playableDirector.Pause(); //fermo la canzone in corso

        //questo evento serve sia alla UI per mostrare il pannello di gameover, sia al player per svuotare le card in suo possesso
        OnRunEnded?.Invoke(this, EventArgs.Empty);
    }

    private void VictoryCheck(PlayableDirector director){

        Debug.Log("VictoryCheck");

        if(state != State.Playing) return; // evita esecuzioni durante game over, menu, ecc.

        if(scoreManager.GetScore() >= CurrentRequiredScore){
            Debug.Log("Hai vinto il livello!");

            if(currentLevelIndex == LevelsCount - 1){
                OnBossDefeated?.Invoke(this, EventArgs.Empty);
                state = State.Menu; //cambio lo stato nella schermata di vittoria per non rimanere in playing
                return;
            }

            state = State.ChoosingCard;

            CardPoolManager.Instance.CreateCards(); //le 3 carte da proporre, lette poi da CardManagerUI

            OnLevelCompleted?.Invoke(this, EventArgs.Empty); //UI: pannello di scelta delle carte; audio: suono delle carte
        } else {
            Debug.Log("Hai perso! Riprova il livello.");

            //reimposto i valori iniziali
            currentLevelIndex = 0;
            state = State.Menu;
            
            //questo evento serve sia alla UI per mostrare il pannello di gameover, sia al player per svuotare le card in suo possesso
            OnRunEnded?.Invoke(this, EventArgs.Empty);
        }
    }


    private void StartGame(object sender, EventArgs e){

        //mi assicuro che a inizio brano, il timescale sia a 1 per mostrare correttamente le accuracy delle note
        Time.timeScale = 1;

        //applico la calibrazione del giocatore (scheda Calibration delle opzioni) prima che parta la canzone
        rhythmDirector.SetLatencyOffsets(LatencySettings.AudioOffsetMs, LatencySettings.VideoOffsetMs);

        //PROBABILMENTE QUANDO IN FUTURO CI SARANNO PIU' CANZONI BOSS, QUESTA CONDIZIONE SARA' CAMBIATO IN CurrentLevelIndex %5 == 0 per indicare di scegliere una canzone random tra quelle boss
        if(currentLevelIndex == LevelsCount - 1){
            if(currentBossChartsList.Count == 0){
                Debug.LogError("Nessuna canzone boss nella difficoltà " + currentDifficulty.name + ": aggiungila in Boss Charts dell'asset.", currentDifficulty);
                return;
            }
            playableDirector.playableAsset = currentBossChartsList[UnityEngine.Random.Range(0, currentBossChartsList.Count)];
            ApplyVfxSetting(); //prima del Play, che qui parte dopo il pannello di warning (UIManager)
            OnBossLevelStarting?.Invoke(this, EventArgs.Empty); //chiamo l'evento per mostrare il pannello di warning dell'arrivo del boss
        }else{
            //se le canzoni sono finite (più livelli che canzoni), ricarico la lista della difficoltà invece di bloccare il gioco
            if(currentSongChartsList.Count == 0){
                Debug.LogWarning("Canzoni esaurite al livello " + (currentLevelIndex + 1) + ": ricarico la lista della difficoltà. Aggiungi canzoni in Song Charts di " + currentDifficulty.name + " per evitare ripetizioni.", currentDifficulty);
                currentSongChartsList = new List<RhythmTimelineAsset>(currentDifficulty.songCharts);

                if(currentSongChartsList.Count == 0){
                    Debug.LogError("Nessuna canzone nella difficoltà " + currentDifficulty.name + ": aggiungila in Song Charts dell'asset.", currentDifficulty);
                    return;
                }
            }

            //seleziona un chart iniziale random
            playableDirector.playableAsset = currentSongChartsList[UnityEngine.Random.Range(0, currentSongChartsList.Count)];
            ApplyVfxSetting();
            playableDirector.Play();
            state = State.Playing;
        }

	    scoreManager.SetSong(playableDirector.playableAsset as RhythmTimelineAsset);

        //Triggero l'evento per permettere alla UI di mostrare il punteggio da raggiungere
        OnScoreGoalSet?.Invoke(this, new ScoreGoalSetEventArgs{
                requiredScore = CurrentRequiredScore
            }
        );

        //i manager delle carte rileggono gli effetti del giocatore e si azzerano per la nuova canzone:
        //MultiplierManager ricalcola il moltiplicatore (SetSong l'ha riportato a x1), EuphoriaManager ed ErrorManager azzerano timer e contatore
        OnLevelStarted?.Invoke(this, EventArgs.Empty);
    }


    //con VFX off (spunta nel pannello della difficoltà) scollego le Signal Track del chart appena assegnato: senza un destinatario
    //i segnali (animazioni dei tasti e cambi di velocità) vengono ignorati. Va chiamata dopo aver assegnato playableAsset e PRIMA del Play,
    //perché i binding vengono letti quando il grafo si costruisce. Modifica solo il director nella scena, non l'asset della timeline.
    //con VFX on non tocco nulla: restano i binding dell'Inspector (la scelta si fa una volta per partita e ogni partita ricarica la scena)
    private void ApplyVfxSetting(){
        //le difficoltà senza la spunta (Chill, Easy) tengono i binding dell'Inspector, qualunque sia la scelta salvata
        if(VfxSettings.Enabled || !currentDifficulty.hasVfxOption) return;

        if(playableDirector.playableAsset is not TimelineAsset timeline) return;

        foreach(TrackAsset track in timeline.GetOutputTracks()){
            if(track is SignalTrack){
                playableDirector.SetGenericBinding(track, null);
            }
        }
    }

    //il giocatore ha scelto una carta: la carta va al Player e poi parte il livello successivo.
    //l'ordine conta: StartGame lancia OnLevelStarted, e i manager rileggono le carte del Player in quel momento
    private void HandleCardChosen(object sender, CardManagerUI.CardChosenEventArgs e){
        Player.Instance.AddCard(e.chosenCard);
        NextLevel(e.chosenCard);
    }

    private void NextLevel(Card chosenCard){

        //la carta scelta esce dal pool (al suo posto entra l'eventuale livello successivo)
        CardPoolManager.Instance.ApplyChosenCard(chosenCard);

        //rimuovere anche la canzone appena fatta dalla lista globale dei charts
        currentSongChartsList.Remove(playableDirector.playableAsset as RhythmTimelineAsset);

        currentLevelIndex++;

        //contatore degli errori e barra di Euphoria si azzerano da soli all'inizio del livello (OnLevelStarted)
        if(currentLevelIndex < LevelsCount){
            StartGame(this, EventArgs.Empty); //chiamo la funzione startGame per la prossima canzone
        } else {
            Debug.Log("Hai vinto il gioco!");
        }

    }


    private void Update(){

        /* Debug.Log("State attuale: " + state); */

        switch(state){
            case State.Menu:
                //logica del menu
                break;
            case State.Playing:

                //Euphoria (tasto Spazio) è gestita da EuphoriaManager

                //funzione della difficoltà 100% Chill (canSkipSongs nel DifficultyConfigSO): con P il giocatore completa subito la canzone.
                //il punteggio aggiunto supera l'obiettivo, poi fermare il director fa scattare VictoryCheck come a fine canzone.
                //(nata come scorciatoia di debug, ora è descritta al giocatore nel pannello della difficoltà)
                if(Keyboard.current.pKey.wasPressedThisFrame && currentDifficulty.canSkipSongs){
                    scoreManager.AddScore(CurrentRequiredScore * 2);
                    rhythmDirector.EndSong();
                    playableDirector.Stop();
                }

                //gestione di cambio stato in pausa
                if(Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame){
                    PauseGame();
                }

                break;
            case State.Pause:
                Time.timeScale = 0;
                AudioListener.pause = true;
                rhythmDirector.Pause();
                break;
            case State.ChoosingCard:
                //logica di scelta carta
                break;
        }
    }


    //funzione pubblica inserita nel bottone di pausa
    //(Volevo usare UIManager, ma GameloopManager è l'unico che può cambiare effettivamente lo stato e mettere in pausa)
    public void PauseGame(){

        //mi assicuro che il tasto funzioni solo quando il giocatore sta in play (e non ad esempio mentre sceglie la carta)
        if(state == State.Playing){
            state = State.Pause;
            rhythmInputManager.SetInputBlocked(true); //durante pausa e countdown i tasti non arrivano alle note
            OnGamePaused?.Invoke(this, EventArgs.Empty);
        }
    }

    public State GetState(){
        return state;
    }

    public ScoreManager GetScoreManager(){
        return scoreManager;
    }

    //questo metodo viene richiamato dall'UIManager quando deve partire il pannello di warning, e far partire la canzone poco dopo
    public PlayableDirector GetPlayableDirector(){
        return playableDirector;
    }

    private void OnDestroy(){
        if(Instance == this) Instance = null;

        //durante il cambio scena gli altri manager possono essere già stati distrutti (e la loro Instance azzerata)
        if(UIManager.Instance != null){
            UIManager.Instance.OnRunStarted -= StartRun;
            UIManager.Instance.OnBossWarningFinished -= ChangeGameStateAfterBossWarningPanel;
        }

        if(PausePanelUI.Instance != null){
            PausePanelUI.Instance.OnResumeCountdownFinished -= ResumeGame;
        }

        if(ErrorManager.Instance != null){
            ErrorManager.Instance.OnErrorLimitReached -= EndRunByErrors;
        }

        if(CardManagerUI.Instance != null){
            CardManagerUI.Instance.OnCardChosen -= HandleCardChosen;
        }

        if(playableDirector != null) playableDirector.stopped -= VictoryCheck;
    }
}
