using System;
using System.Collections.Generic;
using System.Linq;
using Dypsloom.RhythmTimeline.Core;
using Dypsloom.RhythmTimeline.Core.Input;
using Dypsloom.RhythmTimeline.Core.Managers;
using Dypsloom.RhythmTimeline.Core.Notes;
using Dypsloom.RhythmTimeline.Scoring;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public class GameloopManager : MonoBehaviour{

    public class ScoreToPass : EventArgs{
        public uint requiredScore;
    }
    //CONVENZIONE: ogni evento ha il nome di CIÒ CHE È SUCCESSO (On + soggetto + fatto), non di ciò che deve fare chi ascolta.
    //è chi si iscrive a decidere la reazione (mostrare un pannello, suonare un effetto...), e più ascoltatori possono usare lo stesso evento

    //partita e livelli
    public event EventHandler<ScoreToPass> OnScoreGoalSet; //inizio di ogni livello, con l'obiettivo da raggiungere (UIManager)
    public event EventHandler OnBossLevelStarting; //sta per partire il livello del boss (UIManager: pannello di warning; AudioManager: suono)
    public event EventHandler OnLevelCompleted; //livello superato, si passa alla scelta delle carte (UIManager: pannello delle carte; AudioManager: suono)
    public event EventHandler OnBossDefeated; //boss battuto, partita vinta (UIManager: pannello di congratulazioni; AudioManager: suono)
    public event EventHandler OnRunEnded; //partita persa (UIManager: game over; Player: svuota le carte)
    public event EventHandler OnGamePaused; //il gioco è stato messo in pausa (UIManager: pannello di pausa)

    //carte ottenute che hanno una UI dedicata
    public event EventHandler OnEuphoriaAcquired; //il giocatore ha preso l'upgrade Euphoria (UIManager: mostra la barra)
    public event EventHandler OnMaxErrorLimitAcquired; //il giocatore ha preso il downgrade Max Error Limit (UIManager: mostra il contatore)

    //valori che cambiano durante la canzone
    public event EventHandler OnMultiplierChanged; //il moltiplicatore è cambiato (MultiplierBarUI)
    public event Action<float> OnEuphoriaMeterChanged; //riempimento della barra di Euphoria, da 0 a 1 (UIManager)
    public event Action<int, float> OnErrorCountChanged; //errori contati e limite massimo, anche quando il contatore viene azzerato (UIManager, AudioManager)
    public event EventHandler OnErrorRegistered; //una chain rotta è stata contata per Max Error Limit, una volta per errore (AudioManager: suono)
    public event EventHandler OnEuphoriaActivated; //il giocatore ha attivato Euphoria (AudioManager: suono)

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

    [SerializeField] private List<RhythmTimelineAsset> currentSongChartsList; //lista del chart di tutte le canzoni presenti in game

    [SerializeField] private List<RhythmTimelineAsset> currentBossChartsList; //lista dei chart delle canzoni boss, presenti ogni 5 canzoni 'normali' (anche se è una lista, per adesso il boss è 1)
    
    [SerializeField] private List<CardUpgradeSO> allUpgradesList; //lista di partenza di tutti gli upgrades del gioco (non viene modificata durante la partita)
    [SerializeField] private List<CardDowngradeSO> allDowngradesList; //lista di partenza di tutti i downgrades del gioco (non viene modificata durante la partita)

    //copie delle liste di partenza, modificate durante la partita in base alle carte scelte dal giocatore
    private List<CardUpgradeSO> upgradesPool;
    private List<CardDowngradeSO> downgradesPool;

    private const int CardsToChoose = 3; //numero di carte proposte a fine canzone
    [SerializeField] private RhythmDirector rhythmDirector; //il rhythm director che gestisce la timeline del livello attuale

    [SerializeField] private PlayableDirector playableDirector;

    [SerializeField] private RhythmInputManager rhythmInputManager; //per bloccare l'input delle note durante pausa e countdown



    private List<CardSO> cardToChooseList; //lista che conterrà le carte che il giocatore potrà scegliere al termine della canzone, inizialmente vuota
    [SerializeField] private int currentLevelIndex; //l'indice che aumenterà a fine canzone e regola il livello corrente dalla lista
    
    /* [SerializeField] */ private bool hasPlayerX2Base = false; //Variabile che monitora se il giocatore ha l'upgrade x2 base, aggiornando il punteggio di conseguenza
    /* [SerializeField] */ private bool hasPlayerX6 = false; //Variabile che monitora se il giocatore ha l'upgrade x6, aggiornando il punteggio di conseguenza
    /* [SerializeField] */ private bool hasHarderMultiplier = false; //Variabile che monitora se il giocatore ha il downgrade che rende più difficile raggiungere il moltiplicatore successivo
    [SerializeField] private bool hasMaxErrorLimit = false; //Variabile che monitora se il giocatore ha il downgrade "Max Error Limit", che limita il numero di errori massimi per canzone tramite un contatore dedicato
    
    [SerializeField] private bool hasDoubleError = false; //Variabile che monitora se il giocatore ha il downgrade "Double Error", che raddoppia la perdita di punti in caso di bad o miss (e anche il contatore in caso abbia anche il downgrade "Max Error Limit")
    [SerializeField] private ScoreSettings scoreSettingsSO; //file scriptableObject che contiene i punteggi delle varie accuracy, utile per raddoppiare i punti da sottrare in caso di bad o miss col downgrade "Double Error"
    
    [SerializeField] private bool hasEuphoria = false; //Variabile che monitora se il giocatore ha l'upgrade "Euphoria", che raddoppia temporaneamente il moltiplicatore
    [SerializeField] private float euphoriaDuration = 7f; //contatore della durata dell'effetto di euphoria, che scende da 7 secondi a 0 quando è attiva
    private const float euphoriaDurationMax = 7f; //durata dell'effetto di euphoria attiva
    [SerializeField] private float euphoriaCooldown = 20f; //contatore corrente che scenderà a partire dal valore cooldownMax
    private const float euphoriaCooldownMax = 20f; //Il giocatore potrà attivarlo dopo almeno 20 secondi
    private bool euphoriaActive = false;
    
    /* [SerializeField] private int harderMultiplierCounter = 5; */ //quando il player ha il downgrade "HarderMultiplier", questo valore sarà sommato a quello base per settare il moltiplicatore

    //la List<Monobehaviour> serve come ponte per aggiungere gli elemetni dall'inspector, poi la lista di interfaccia è quella che viene utilizzata effettivamente nel metodo CheckProgressiveUpgradeOrDowngrade
    [SerializeField] private int chainBuffIndex = 0;
    [SerializeField] private List<ScriptableObject> chainBuffListSOPonte;
    private List<IEquipable> chainBuffListSO => chainBuffListSOPonte.OfType<IEquipable>().ToList();

    //[SerializeField] private List<CardUpgradeSO> chainBuffListSO; //lista con gli upgrade successivi di chain buff I


    [SerializeField] private int scrollSpeedIncreaseIndex = 0;
    [SerializeField] private List<ScriptableObject> scrollSpeedIncreaseListSOPonte;
    private List<IEquipable> scrollSpeedIncreaseListSO => scrollSpeedIncreaseListSOPonte.OfType<IEquipable>().ToList();
    //[SerializeField] private List<CardDowngradeSO> scrollSpeedIncreaseListSO; //lista con i downgrade successivi di scrollspeed+ I


    [SerializeField] private int[] defaultMultiplierChanges = new int[] {10, 20, 30, 40, 50}; //soglie di chain (in ordine crescente) a cui il moltiplicatore sale di 1. Non vengono mai modificate durante la partita
    [SerializeField] private int harderMultiplierStep = 5; //con il downgrade Harder Multiplier, la soglia i-esima aumenta di step*(i+1): 10,20,30,40,50 => 15,30,45,60,75
    private const int MaxMultiplierBase = 4; //moltiplicatore massimo senza l'upgrade X6 (Euphoria esclusa)
    private const int MaxMultiplierWithX6 = 6; //moltiplicatore massimo con l'upgrade X6 (Euphoria esclusa)
    
    private float maxErrorLimit = 20f; //errori massimi concessi con il downgrade "Max Error Limit", letto dalla difficoltà in ApplyDifficulty
    private int maxErrorLimitCounter = 0; //contatore che conterà il numero di volte in cui il giocatore romperà la combo con un bad o miss, arrivato a 20 sarà gameover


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
        cardToChooseList = new List<CardSO>();

        //lavoro su copie: le liste dell'Inspector restano intatte e una nuova partita può ripartire da quelle
        upgradesPool = new List<CardUpgradeSO>(allUpgradesList);
        downgradesPool = new List<CardDowngradeSO>(allDowngradesList);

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

        scoreManager.OnNoteScore += HandleBreakChain;
        scoreManager.OnNoteScore += HandleMultiplierOnNoteScore; //sostituisce i collegamenti di HandleMultiplier fatti nell'Inspector

        PausePanelUI.Instance.OnResumeCountdownFinished += ResumeGame;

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

        maxErrorLimit = currentDifficulty.maxErrorLimit;
    }

    private void ResumeGame(object sender, EventArgs e){
        state = State.Playing;
        Time.timeScale = 1;
        AudioListener.pause = false;
        rhythmDirector.UnPause();

        //riattivo l'input solo a fine countdown: i tasti lasciati durante la pausa vengono rilasciati ora
        rhythmInputManager.SetInputBlocked(false);
    }

    private void HandleBreakChain(Note note, NoteAccuracy e){

        if(!e.breakChain) return;

        // 1) Double Error: funziona da solo
        if(hasDoubleError && e.score < 0){
            scoreManager.AddScore(e.score); // penalità applicata una seconda volta
        }

        if(!hasMaxErrorLimit) return; //se non ha il downgrade max error limit, non serve fare controlli aggiuntivi

        maxErrorLimitCounter++;
        OnErrorCountChanged?.Invoke(maxErrorLimitCounter, maxErrorLimit); //aggiorno la UI del counter degli errori massimi
        OnErrorRegistered?.Invoke(this, EventArgs.Empty);
        Debug.Log("Numero di errori: " + maxErrorLimitCounter);

        if(hasDoubleError){
            maxErrorLimitCounter++; //se il giocatore ha anche il downgrade double error, allora incremento una volta in più il contatore degli errori
            OnErrorCountChanged?.Invoke(maxErrorLimitCounter, maxErrorLimit);
            Debug.Log("Errore doppio, numero di errori: " + maxErrorLimitCounter);


            //La sottrazione normale del punteggio della singola nota è gestita da dypsloom (in ScoreManager->AddNoteAccuracyScore)
        }
        

        if(maxErrorLimitCounter >= maxErrorLimit){
            Debug.Log("Hai raggiunto il limite massimo di errori! Riprova il livello.");

            //reimposto i valori iniziali
            currentLevelIndex = 0;
            state = State.Menu;
            maxErrorLimitCounter = 0;
            hasMaxErrorLimit = false;

            //ERRORE SU RhythmMixerBehaviour AL RIGO 18, MA NON SEMBRA ESSERE BLOCCANTE
            rhythmDirector.EndSong();
            playableDirector.Pause(); //fermo la canzone in corso

            //questo evento serve sia alla UI per mostrare il pannello di gameover, sia al player per svuotare le card in suo possesso
            OnRunEnded?.Invoke(this, EventArgs.Empty);
        }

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

            cardToChooseList = CreateRandomCards();

            OnLevelCompleted?.Invoke(this, EventArgs.Empty); //UI: pannello di scelta delle carte; audio: suono delle carte
            /* currentLevelIndex++;
            if(currentLevelIndex < LevelsCount){
                StartGame(this, EventArgs.Empty);
            } else {
                Debug.Log("Hai vinto il gioco!");
            } */
        } else {
            Debug.Log("Hai perso! Riprova il livello.");

            //reimposto i valori iniziali
            currentLevelIndex = 0;
            state = State.Menu;
            
            //questo evento serve sia alla UI per mostrare il pannello di gameover, sia al player per svuotare le card in suo possesso
            OnRunEnded?.Invoke(this, EventArgs.Empty);
        }
    }


    //crea le carte da scegliere evitando i doppioni finché le liste lo permettono:
    //1) prima cerca carte con upgrade E downgrade non ancora usati nelle altre carte
    //2) poi carte con almeno uno dei due nuovo
    //3) poi qualsiasi combinazione non ancora proposta
    //4) solo se le combinazioni possibili sono meno delle carte da mostrare, accetta carte uguali
    private List<CardSO> CreateRandomCards(){
        List<CardSO> cardsList = new List<CardSO>();

        if(upgradesPool.Count == 0 || downgradesPool.Count == 0){
            Debug.LogError("Impossibile creare le carte: upgrade disponibili " + upgradesPool.Count + ", downgrade disponibili " + downgradesPool.Count + ". Aggiungi carte alle liste del GameloopManager.");
            return cardsList;
        }

        //tutte le combinazioni possibili upgrade + downgrade, in ordine casuale
        List<(CardUpgradeSO up, CardDowngradeSO down)> combinations = new List<(CardUpgradeSO up, CardDowngradeSO down)>();
        foreach(CardUpgradeSO upgrade in upgradesPool){
            foreach(CardDowngradeSO downgrade in downgradesPool){
                combinations.Add((upgrade, downgrade));
            }
        }
        Shuffle(combinations);

        List<(CardUpgradeSO up, CardDowngradeSO down)> chosen = new List<(CardUpgradeSO up, CardDowngradeSO down)>();

        for(int pass = 0; pass < 3 && chosen.Count < CardsToChoose; pass++){
            foreach(var combination in combinations){
                if(chosen.Count >= CardsToChoose) break;
                if(chosen.Contains(combination)) continue;

                bool newUpgrade = !chosen.Exists(c => c.up == combination.up);
                bool newDowngrade = !chosen.Exists(c => c.down == combination.down);

                if(pass == 0 && !(newUpgrade && newDowngrade)) continue;
                if(pass == 1 && !(newUpgrade || newDowngrade)) continue;

                chosen.Add(combination);
            }
        }

        //caso limite: meno combinazioni possibili che carte da mostrare
        while(chosen.Count < CardsToChoose){
            chosen.Add(combinations[UnityEngine.Random.Range(0, combinations.Count)]);
        }

        foreach(var combination in chosen){
            CardSO card = ScriptableObject.CreateInstance<CardSO>();
            card.upgrade = combination.up;
            card.downgrade = combination.down;
            cardsList.Add(card);
        }

        return cardsList;
    }

    //mescola una lista sul posto (algoritmo di Fisher-Yates)
    private void Shuffle<T>(List<T> list){
        for(int i = list.Count - 1; i > 0; i--){
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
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

        List<IEquipable> playerUpgradesList = Player.Instance.GetAllUpgradesList();
        List<IEquipable> playerDowngradesList = Player.Instance.GetAllDowngradesList();

        //questo metodo gestisce gli upgrade/downgrade che usano variabili booleane (il giocatore ce l'ha o non ce l'ha)
        CheckUpgradeOrDownGrade("X2 Base", ref hasPlayerX2Base, playerUpgradesList);
        CheckUpgradeOrDownGrade("X6", ref hasPlayerX6, playerUpgradesList);
        CheckUpgradeOrDownGrade("Euphoria", ref hasEuphoria, playerUpgradesList);

        CheckUpgradeOrDownGrade("Harder Multiplier", ref hasHarderMultiplier, playerDowngradesList);
        CheckUpgradeOrDownGrade("Max Error Limit", ref hasMaxErrorLimit, playerDowngradesList);
        CheckUpgradeOrDownGrade("Double Error", ref hasDoubleError, playerDowngradesList);

        //Reimposto il contatore dell'harder multiplier al suo valore iniziale, in caso sia stato aumentato nel corso della canzone precedente
        /* ResetHarderMultiplierCounter(); */

        //Triggero l'evento per permettere alla UI di mostrare il punteggio da raggiungere
        OnScoreGoalSet?.Invoke(this, new ScoreToPass{
                requiredScore = CurrentRequiredScore
            }
        );

        //SetSong ha riportato il moltiplicatore a x1: lo ricalcolo subito (es. con X2 Base la prima nota della canzone deve già valere x2)
        //HandleMultiplier aggiorna anche la UI della barra del moltiplicatore
        HandleMultiplier();
    }


    //questa funzione, oltre che allo startGame, viene inserita anche nell'inspector all'evento di BreakChain
    /* public void ResetHarderMultiplierCounter(){
        harderMultiplierCounter = 5;
    } */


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

    //funzione che viene chiamata a inizio canzone, vede se è presente un determinato upgrade e in caso, modifica la sua variabile booleana dedicata
    private void CheckUpgradeOrDownGrade(string name, ref bool toggle, List<IEquipable> playerUpgradeOrDowngradeList){
        if(toggle) return; //se il giocatore ha già l'upgrade/downgrade in questione, non serve controllare di nuovo

        //se tra gli upgrade del giocatore c'è quello passato come parametro, allora cambio il valore della variabile booleana dedicata
        if(playerUpgradeOrDowngradeList.Find(x => x.Name == name) != null){
            toggle = true;
            //il moltiplicatore (es. X2 Base) viene ricalcolato alla fine di StartGame, dopo tutti questi controlli
        }
    }

    //funzione che controlla se la carta che il giocatore ha appena scelto appartiene a un upgrade progressivo
    //(es. chain buff, scroll speed ecc.) e aggiornano la lista globale, aggiungendo il livello successivo dell'upgrade in questione da poter trovare
    private void CheckProgressiveUpgradeOrDowngrade(CardSO chosedCard, string name, List<IEquipable> progressionList, ref int index){        

        if(index > progressionList.Count) return; //se l'indice è già al massimo, non serve controllare di nuovo

        //controllo se la lista passata come parametro progressionList è una lista ponte di upgrade o di downgrade, per fare ciò mi basta controllare solo un elemento
        //stessa logica se la funzione sta controllando un downgrade
        if(progressionList[0].isUpgrade){
        
            if(chosedCard.upgrade.Name == name + " I"){
                index++;
                upgradesPool.Add((CardUpgradeSO)progressionList[0]);
            }else if (chosedCard.upgrade.Name == name + " II"){
                index++;
                upgradesPool.Add((CardUpgradeSO)progressionList[1]);
            }else if(chosedCard.upgrade.Name == name + " III"){
                index++;
            }

        }else if (progressionList[0].isDowngrade){

            if(chosedCard.downgrade.Name == name + " I"){
                index++;
                downgradesPool.Add((CardDowngradeSO)progressionList[0]);
            }else if (chosedCard.downgrade.Name == name + " II"){
                index++;
                downgradesPool.Add((CardDowngradeSO)progressionList[1]);
            }else if(chosedCard.downgrade.Name == name + " III"){
                index++;
            }

        }


    }

    public void NextLevel(CardSO chosenCard){

        //Rimuovere l'upgrade della carta dalla lista globale degli upgrade, in modo che non esca più come upgrade possibile per le carte future
        upgradesPool.Remove(chosenCard.upgrade);
        
        
        //passo la card appena scelta, il nome dell'upgrade/downgrade da controllare, la lista di upgrade/downgrade in progressione di riferimento e l'indice relativo, utile a livello di gameplay
        //questo metodo gestisce gli upgrade/downgrade in progressione, usando un'indice da 1 a 3
        CheckProgressiveUpgradeOrDowngrade(chosenCard, "Chain Buff", chainBuffListSO, ref chainBuffIndex);
        CheckProgressiveUpgradeOrDowngrade(chosenCard, "Scrollspeed+", scrollSpeedIncreaseListSO, ref scrollSpeedIncreaseIndex);

        


        //Rimuovere il downgrade dalla lista globale degli downgrade, in modo che non esca più come upgrade possibile per le carte future
        downgradesPool.Remove(chosenCard.downgrade);

        //rimuovere anche la canzone appena fatta dalla lista globale dei charts
        currentSongChartsList.Remove(playableDirector.playableAsset as RhythmTimelineAsset);

        //aggiornare i vari valori, come l'indice, lo scoregoal da raggiungere, il counter di errori massimi ecc.
        currentLevelIndex++;

        if(maxErrorLimitCounter != 0){ //resetto il counter di errori in caso sia stato modificato durante la canzone precedente
            maxErrorLimitCounter = 0;
            OnErrorCountChanged?.Invoke(maxErrorLimitCounter, maxErrorLimit); //resetto la UI del counter degli errori massimi
        }

        if(euphoriaCooldown != euphoriaCooldownMax){ //resetto il contatore di euphoria al suo valore massimo, così che parta vuoto alla prossima canzone
            euphoriaCooldown = euphoriaCooldownMax;
            euphoriaDuration = euphoriaDurationMax;
            euphoriaActive = false;
        }

        //in caso il giocatore abbia scelto un'upgrade che aggiorni la UI di gioco, chiamo il suo evento dedicato
        if(chosenCard.upgrade.Name == "Euphoria"){
            OnEuphoriaAcquired?.Invoke(this, EventArgs.Empty);
        }

        if(chosenCard.downgrade.Name == "Max Error Limit"){
            OnMaxErrorLimitAcquired?.Invoke(this, EventArgs.Empty);
        }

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

                if(hasEuphoria && euphoriaCooldown > 0){
                    euphoriaCooldown -= Time.deltaTime;

                    //passo come parametro alla UI il valore normalizzato da inserire come fillamount della barra (sale pian piano)
                    OnEuphoriaMeterChanged?.Invoke(1 - (euphoriaCooldown / euphoriaCooldownMax));
                }

                if(euphoriaActive){
                    euphoriaDuration -= Time.deltaTime;

                    //qui il parametro passato alla UI è il valore normalizzato che corrisponde al fillamount che scende da 1 a 0 
                    OnEuphoriaMeterChanged?.Invoke(euphoriaDuration / euphoriaDurationMax);
                
                    //riporta il moltiplicatore al valore precedente e resetto i contatori di euphoria
                    if(euphoriaDuration <= 0){
                        scoreManager.SetMultiplier(scoreManager.GetMultiplier() / 2);
                        euphoriaActive = false;
                        OnMultiplierChanged?.Invoke(this, EventArgs.Empty); 
                        euphoriaDuration = euphoriaDurationMax; //resetto la durata per la prossima volta
                        euphoriaCooldown = euphoriaCooldownMax; //resetto il cooldown per la prossima volta
                        Debug.Log("Euphoria finita, moltiplicatore reimpostato!");
                    }
                }

                if(Keyboard.current.spaceKey.wasPressedThisFrame){
                    if(hasEuphoria && euphoriaCooldown <= 0 && !euphoriaActive){
                        euphoriaActive = true; //segno l'euphoria come attiva
                        scoreManager.SetMultiplier(scoreManager.GetMultiplier() * 2); //raddoppia il moltiplicatore attuale
                        
                        Debug.Log("molt: " + scoreManager.GetMultiplier());
                        Debug.Log("active: " + euphoriaActive);
                        OnMultiplierChanged?.Invoke(this, EventArgs.Empty); //aggiorno la UI della barra del moltiplicatore
                        OnEuphoriaActivated?.Invoke(this, EventArgs.Empty);
                        Debug.Log("Euphoria attivata, moltiplicatore raddoppiato!");
                    }
                }

                //DEBUG RAPIDO PER TERMINARE LA CANZONE NON APPENA SI RAGGIUNGE L'OBIETTIVO IN PUNTI
                //DA RIMUOVERE
                if(Keyboard.current.pKey.wasPressedThisFrame && currentDifficulty.canSkipSongs){
                    scoreManager.AddScore(CurrentRequiredScore * 2);
                    rhythmDirector.EndSong();
                    playableDirector.Stop();
                    /* VictoryCheck(playableDirector); */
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

    //chiamata una volta per ogni nota giudicata (evento OnNoteScore, dopo che il punteggio della nota è stato aggiunto)
    private void HandleMultiplierOnNoteScore(Note note, NoteAccuracy accuracy){
        HandleMultiplier();
    }

    //calcola il moltiplicatore a partire dalla chain attuale e dagli upgrade/downgrade del giocatore
    public void HandleMultiplier(){

        int currentChain = scoreManager.GetChain();

        //1) quante soglie di chain sono state raggiunte (da 0 a 5): ognuna vale +1 al moltiplicatore
        int thresholdsReached = 0;
        for(int i = 0; i < defaultMultiplierChanges.Length; i++){
            if(currentChain >= GetMultiplierThreshold(i)){
                thresholdsReached++;
            }
        }

        //2) si parte da x1, +1 per ogni soglia raggiunta, +1 se il giocatore ha l'upgrade X2 Base
        int multiplier = 1 + thresholdsReached + (hasPlayerX2Base ? 1 : 0);

        //3) tetto massimo: x4 normalmente, x6 solo con l'upgrade X6
        int maxMultiplier = hasPlayerX6 ? MaxMultiplierWithX6 : MaxMultiplierBase;
        multiplier = Mathf.Min(multiplier, maxMultiplier);

        //4) Euphoria attiva raddoppia il risultato (anche oltre il tetto: x8, x10, x12)
        if(euphoriaActive){
            multiplier *= 2;
        }

        scoreManager.SetMultiplier(multiplier);
        OnMultiplierChanged?.Invoke(this, EventArgs.Empty);
    }

    //soglia di chain per il livello i del moltiplicatore, alzata dal downgrade Harder Multiplier (l'array di base non viene mai modificato)
    private int GetMultiplierThreshold(int i){
        int threshold = defaultMultiplierChanges[i];

        if(hasHarderMultiplier){
            threshold += harderMultiplierStep * (i + 1);
        }

        return threshold;
    }

    public List<CardSO> GetCardToChooseList(){
        return cardToChooseList;
    }

    public int GetChainBuffIndex(){
        return chainBuffIndex;
    }

    public int GetScrollSpeedIndex(){
        return scrollSpeedIncreaseIndex;
    }

    //servirà a multiplierBarUI per cambiare colore alla barra se l'euphoria è attiva
    public bool GetEuphoriaActive(){
        return euphoriaActive;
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

        if(playableDirector != null) playableDirector.stopped -= VictoryCheck;
        if(scoreManager != null){
            scoreManager.OnNoteScore -= HandleBreakChain;
            scoreManager.OnNoteScore -= HandleMultiplierOnNoteScore;
        }
    }
}
