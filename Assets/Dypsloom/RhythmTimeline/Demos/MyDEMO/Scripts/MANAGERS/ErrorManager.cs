using System;
using Dypsloom.RhythmTimeline.Core.Notes;
using Dypsloom.RhythmTimeline.Scoring;
using UnityEngine;

//downgrade legati agli errori (chain rotta con bad o miss):
//- Double Error: la penalità della nota viene applicata una seconda volta
//- Max Error Limit: gli errori vengono contati e, raggiunto il limite della difficoltà, la partita finisce
//per chiudere la partita lancia OnErrorLimitReached, che ascolta GameloopManager (prima di C7 era tutto dentro GameloopManager)
public class ErrorManager : MonoBehaviour{

    public event EventHandler OnMaxErrorLimitAcquired; //il giocatore ha preso il downgrade Max Error Limit (UIManager: mostra il contatore)
    public event Action<int, float> OnErrorCountChanged; //errori contati e limite massimo, anche quando il contatore viene azzerato (UIManager, AudioManager)
    public event EventHandler OnErrorRegistered; //una chain rotta è stata contata per Max Error Limit, una volta per errore (AudioManager: suono)
    public event EventHandler OnErrorLimitReached; //raggiunto il limite di errori (GameloopManager: game over)

    [SerializeField] private ScoreManager scoreManager;

    private float maxErrorLimit = 20f; //errori massimi concessi, letto dalla difficoltà a ogni inizio livello
    private int errorCounter = 0; //errori contati nella canzone attuale

    private bool hasMaxErrorLimit; //carte del giocatore, aggiornate a ogni inizio livello
    private bool hasDoubleError;
    private bool acquiredNotified; //OnMaxErrorLimitAcquired viene lanciato una volta sola, al primo livello con la carta

    public static ErrorManager Instance {get; private set;}

    private void Awake(){
        if(Instance != null && Instance != this){
            Debug.LogError("C'è più di un ErrorManager nella scena: questo viene disattivato.", gameObject);
            enabled = false;
            return;
        }
        Instance = this;
    }

    private void Start(){
        scoreManager.OnNoteScore += HandleNoteScore;
        GameloopManager.Instance.OnLevelStarted += HandleLevelStarted;
    }

    private void OnDestroy(){
        if(Instance == this) Instance = null;

        if(scoreManager != null) scoreManager.OnNoteScore -= HandleNoteScore;

        if(GameloopManager.Instance != null){
            GameloopManager.Instance.OnLevelStarted -= HandleLevelStarted;
        }
    }

    //a ogni livello: rileggo carte e limite della difficoltà, e il contatore riparte da 0
    private void HandleLevelStarted(object sender, EventArgs e){
        Player player = Player.Instance;
        hasMaxErrorLimit = player.HasEffect(DowngradeEffect.MaxErrorLimit);
        hasDoubleError = player.HasEffect(DowngradeEffect.DoubleError);
        maxErrorLimit = GameloopManager.Instance.CurrentDifficulty.maxErrorLimit;

        if(errorCounter != 0){
            errorCounter = 0;
            OnErrorCountChanged?.Invoke(errorCounter, maxErrorLimit); //azzero la UI del contatore
        }

        if(hasMaxErrorLimit && !acquiredNotified){
            acquiredNotified = true;
            OnMaxErrorLimitAcquired?.Invoke(this, EventArgs.Empty);
        }
    }

    //una nota è stata giudicata: interessa solo se ha rotto la chain
    private void HandleNoteScore(Note note, NoteAccuracy accuracy){
        if(!accuracy.breakChain) return;

        //1) Double Error: funziona da solo. La penalità normale della nota la applica già Dypsloom (ScoreManager.AddNoteAccuracyScore),
        //qui la applico una seconda volta (AddScore non moltiplica i valori negativi)
        if(hasDoubleError && accuracy.score < 0){
            scoreManager.AddScore(accuracy.score);
        }

        if(!hasMaxErrorLimit) return; //senza il downgrade Max Error Limit gli errori non si contano

        //2) Max Error Limit: conto l'errore (due volte con Double Error)
        errorCounter++;
        OnErrorCountChanged?.Invoke(errorCounter, maxErrorLimit);
        OnErrorRegistered?.Invoke(this, EventArgs.Empty);
        Debug.Log("Numero di errori: " + errorCounter);

        if(hasDoubleError){
            errorCounter++;
            OnErrorCountChanged?.Invoke(errorCounter, maxErrorLimit);
            Debug.Log("Errore doppio, numero di errori: " + errorCounter);
        }

        if(errorCounter >= maxErrorLimit){
            Debug.Log("Hai raggiunto il limite massimo di errori! Riprova il livello.");

            errorCounter = 0;
            hasMaxErrorLimit = false; //niente altri conteggi finché la partita non riparte
            OnErrorLimitReached?.Invoke(this, EventArgs.Empty);
        }
    }
}
