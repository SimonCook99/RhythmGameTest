using System;
using Dypsloom.RhythmTimeline.Core.Notes;
using Dypsloom.RhythmTimeline.Scoring;
using UnityEngine;

//calcola il moltiplicatore del punteggio a partire dalla chain, dalle carte del giocatore (X2 Base, X6, Harder Multiplier) e da Euphoria.
//è l'UNICO punto in cui il moltiplicatore viene impostato: viene ricalcolato a ogni nota giudicata, a inizio livello
//e quando Euphoria si attiva o finisce (prima di C7 era dentro GameloopManager)
public class MultiplierManager : MonoBehaviour{

    public event EventHandler OnMultiplierChanged; //il moltiplicatore è cambiato (MultiplierBarUI)

    [SerializeField] private ScoreManager scoreManager;

    [SerializeField] private int[] defaultMultiplierChanges = new int[] {10, 20, 30, 40, 50}; //soglie di chain (in ordine crescente) a cui il moltiplicatore sale di 1. Non vengono mai modificate durante la partita
    [SerializeField] private int harderMultiplierStep = 5; //con il downgrade Harder Multiplier, la soglia i-esima aumenta di step*(i+1): 10,20,30,40,50 => 15,30,45,60,75
    private const int MaxMultiplierBase = 4; //moltiplicatore massimo senza l'upgrade X6 (Euphoria esclusa)
    private const int MaxMultiplierWithX6 = 6; //moltiplicatore massimo con l'upgrade X6 (Euphoria esclusa)

    public static MultiplierManager Instance {get; private set;}

    private void Awake(){
        if(Instance != null && Instance != this){
            Debug.LogError("C'è più di un MultiplierManager nella scena: questo viene disattivato.", gameObject);
            enabled = false;
            return;
        }
        Instance = this;
    }

    private void Start(){
        //tutti gli Awake sono già stati eseguiti, quindi le Instance degli altri manager sono impostate
        scoreManager.OnNoteScore += HandleNoteScore;
        GameloopManager.Instance.OnLevelStarted += HandleLevelStarted;
        EuphoriaManager.Instance.OnEuphoriaActivated += HandleEuphoriaChanged;
        EuphoriaManager.Instance.OnEuphoriaEnded += HandleEuphoriaChanged;
    }

    private void OnDestroy(){
        if(Instance == this) Instance = null;

        //durante il cambio scena gli altri manager possono essere già stati distrutti (e la loro Instance azzerata)
        if(scoreManager != null) scoreManager.OnNoteScore -= HandleNoteScore;

        if(GameloopManager.Instance != null){
            GameloopManager.Instance.OnLevelStarted -= HandleLevelStarted;
        }

        if(EuphoriaManager.Instance != null){
            EuphoriaManager.Instance.OnEuphoriaActivated -= HandleEuphoriaChanged;
            EuphoriaManager.Instance.OnEuphoriaEnded -= HandleEuphoriaChanged;
        }
    }

    //una nota è stata giudicata (evento OnNoteScore, dopo che il punteggio della nota è stato aggiunto): la chain può essere cambiata
    private void HandleNoteScore(Note note, NoteAccuracy accuracy){
        UpdateMultiplier();
    }

    //SetSong (in GameloopManager.StartGame) ha riportato il moltiplicatore a x1: lo ricalcolo subito
    //(es. con X2 Base la prima nota della canzone deve già valere x2)
    private void HandleLevelStarted(object sender, EventArgs e){
        UpdateMultiplier();
    }

    private void HandleEuphoriaChanged(object sender, EventArgs e){
        UpdateMultiplier();
    }

    //calcola il moltiplicatore a partire dalla chain attuale e dagli upgrade/downgrade del giocatore
    public void UpdateMultiplier(){
        Player player = Player.Instance;
        int currentChain = scoreManager.GetChain();
        bool hasHarderMultiplier = player.HasEffect(DowngradeEffect.HarderMultiplier);

        //1) quante soglie di chain sono state raggiunte (da 0 a 5): ognuna vale +1 al moltiplicatore
        int thresholdsReached = 0;
        for(int i = 0; i < defaultMultiplierChanges.Length; i++){
            if(currentChain >= GetMultiplierThreshold(i, hasHarderMultiplier)){
                thresholdsReached++;
            }
        }

        //2) si parte da x1, +1 per ogni soglia raggiunta, +1 se il giocatore ha l'upgrade X2 Base
        int multiplier = 1 + thresholdsReached + (player.HasEffect(UpgradeEffect.X2Base) ? 1 : 0);

        //3) tetto massimo: x4 normalmente, x6 solo con l'upgrade X6
        int maxMultiplier = player.HasEffect(UpgradeEffect.X6) ? MaxMultiplierWithX6 : MaxMultiplierBase;
        multiplier = Mathf.Min(multiplier, maxMultiplier);

        //4) Euphoria attiva raddoppia il risultato (anche oltre il tetto: x8, x10, x12)
        if(EuphoriaManager.Instance != null && EuphoriaManager.Instance.IsActive){
            multiplier *= 2;
        }

        scoreManager.SetMultiplier(multiplier);
        OnMultiplierChanged?.Invoke(this, EventArgs.Empty);
    }

    //soglia di chain per il livello i del moltiplicatore, alzata dal downgrade Harder Multiplier (l'array di base non viene mai modificato)
    private int GetMultiplierThreshold(int i, bool hasHarderMultiplier){
        int threshold = defaultMultiplierChanges[i];

        if(hasHarderMultiplier){
            threshold += harderMultiplierStep * (i + 1);
        }

        return threshold;
    }
}
