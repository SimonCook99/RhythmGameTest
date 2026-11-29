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

public class GameloopManager : MonoBehaviour{

    public class ScoreToPass : EventArgs{
        public LevelScoreSO levelScore;
    }
    public event EventHandler<ScoreToPass> OnScoreGoalSet;

    //eventi per mostrare e aggiornare la UI dei metri di euphoria e counter di errori massimi
    public event EventHandler OnShowEuphoriaUI;
    public event EventHandler OnShowErrorLimitUI;
    public event EventHandler OnShowBossWarningUI;
    public event EventHandler OnShowPausePanelUI;

    public event EventHandler OnMultiplierChangedUI; //evento UI della barra del moltiplicatore
    public event Action<float> OnUpdateEuphoriaUI; //evento UI della barra di euphoria
    public event Action<int, float> OnUpdateErrorLimitUI;

    public event EventHandler OnSongEndedUI;
    public event EventHandler OnBossDefeatedUI;

    public event EventHandler OnRunEnded;

    public event EventHandler OnCardsAppearSound;
    public event EventHandler OnEuphoriaActivatedSound;
    public event EventHandler OnIncreasedMaxErrorLimitSound;

    public enum State{
        Menu,
        Playing,
        Pause,
        ChoosingCard
    }

    private State state;


    [SerializeField] private ScoreManager scoreManager;

    [SerializeField] private LevelScoreSO currentLevelScore; //livello attuale

    [SerializeField] private List<LevelScoreSO> levelScoresList; //lista dei punteggi richiesti nei vari livelli

    [SerializeField] private List<RhythmTimelineAsset> currentSongChartsList; //lista del chart di tutte le canzoni presenti in game

    [SerializeField] private List<RhythmTimelineAsset> currentBossChartsList; //lista dei chart delle canzoni boss, presenti ogni 5 canzoni 'normali' (anche se è una lista, per adesso il boss è 1)
    
    [SerializeField] private List<CardUpgradeSO> allUpgradesList; //lista che contiene tutti gli upgrades del gioco, che sarà poi modificata in base alle carte in possesso del giocatore
    [SerializeField] private List<CardDowngradeSO> allDowngradesList; //lista che contiene tutti gli downgrades del gioco, che sarà poi modificata in base alle carte in possesso del giocatore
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
    [SerializeField] private const float euphoriaDurationMax = 7f; //durata dell'effetto di euphoria attiva
    [SerializeField] private float euphoriaCooldown = 20f; //contatore corrente che scenderà a partire dal valore cooldownMax
    [SerializeField] private const float euphoriaCooldownMax = 20f; //Il giocatore potrà attivarlo dopo almeno 20 secondi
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


    [SerializeField] private int[] defaultMultiplierChanges = new int[] {10, 20, 30, 40, 50}; //array che contiene i valori base a cui cambiare moltiplicatore, usato per resettare il contatore dell'harder multiplier a ogni inizio canzone
    private bool hasChangedMultiplier = false; //variabile che monitora se è stato già modificato l'array di moltiplicatore (in caso il gicoatore abbia harder multiplier), in modo da non incrementare i valori a ripetizione
    
    private float maxErrorLimit = 20f; //il numero iniziale di errori massimi concessi al giocatore quando raccoglie il downgrade "Max Error Limit"
    private int maxErrorLimitCounter = 0; //contatore che conterà il numero di volte in cui il giocatore romperà la combo con un bad o miss, arrivato a 20 sarà gameover


    [SerializeField] private DifficultyAmountSO difficultyAmountSO;

    public static GameloopManager Instance {get; private set;}

    


    void Awake(){
        currentLevelIndex = 0;
        currentLevelScore = levelScoresList[currentLevelIndex];
        cardToChooseList = new List<CardSO>();
        state = State.Menu;
        Time.timeScale = 1;

        //se il riferimento non è assegnato nell'Inspector, lo cerco nella scena
        if(rhythmInputManager == null){
            rhythmInputManager = FindFirstObjectByType<RhythmInputManager>();
        }

        Instance = this;
    }

    void Start(){

        UIManager.Instance.OnDifficultyChanged += ChangeDifficulty;

        UIManager.Instance.OnGameStart += StartGame;

        UIManager.Instance.OnGameStartAfterBossWarning += ChangeGameStateAfterBossWarningPanel;

        playableDirector.stopped += VictoryCheck;

        scoreManager.OnNoteScore += HandleBreakChain;

        PausePanelUI.instance.OnResumeGame += ResumeGame;

    }


    private void ChangeGameStateAfterBossWarningPanel(object sender, EventArgs e){
        state = State.Playing; //cambio lo stato del gioco solo a fine animazione del warningPanel
    }

    private void ChangeDifficulty(object sender, EventArgs e){

        //prima di tutto aggiorno la lista dei chart e boss in base alla difficoltà selezionata
        int difficultyAmount = difficultyAmountSO.difficultyAmount;
        currentSongChartsList = ChartsManager.Instance.GetChartsList(difficultyAmount).Item1;
        currentBossChartsList = ChartsManager.Instance.GetChartsList(difficultyAmount).Item2;

        switch(difficultyAmount){
            case 2:
                levelScoresList[0].requiredScore = 45000;
                levelScoresList[1].requiredScore = 60000;
                levelScoresList[2].requiredScore = 80000;
                levelScoresList[3].requiredScore = 100000;
                levelScoresList[4].requiredScore = 180000;
                maxErrorLimit = 30f;
            break;
            case 3:
                levelScoresList[0].requiredScore = 100000;
                levelScoresList[1].requiredScore = 150000;
                levelScoresList[2].requiredScore = 220000;
                levelScoresList[3].requiredScore = 300000;
                levelScoresList[4].requiredScore = 555555;
                maxErrorLimit = 20f;
            break;

            default: //difficoltà 0 e 1 sono uguali di punteggio. La differenza è che con 0, il giocatore può premere P per skippare la canzone
                levelScoresList[0].requiredScore = 15000;
                levelScoresList[1].requiredScore = 25000;
                levelScoresList[2].requiredScore = 40000;
                levelScoresList[3].requiredScore = 60000;
                levelScoresList[4].requiredScore = 80000;
                maxErrorLimit = 50f; //aumento il numero massimo di errori concessi per le difficoltà più basse
            break;
        }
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
        OnUpdateErrorLimitUI?.Invoke(maxErrorLimitCounter, maxErrorLimit); //aggiorno la UI del counter degli errori massimi
        OnIncreasedMaxErrorLimitSound?.Invoke(this, EventArgs.Empty);
        Debug.Log("Numero di errori: " + maxErrorLimitCounter);

        if(hasDoubleError){
            maxErrorLimitCounter++; //se il giocatore ha anche il downgrade double error, allora incremento una volta in più il contatore degli errori
            OnUpdateErrorLimitUI?.Invoke(maxErrorLimitCounter, maxErrorLimit);
            Debug.Log("Errore doppio, numero di errori: " + maxErrorLimitCounter);


            //La sottrazione normale del punteggio della singola nota è gestita da dypsloom (in ScoreManager->AddNoteAccuracyScore)
        }
        

        if(maxErrorLimitCounter >= maxErrorLimit){
            Debug.Log("Hai raggiunto il limite massimo di errori! Riprova il livello.");

            //reimposto i valori iniziali
            currentLevelIndex = 0;
            currentLevelScore = levelScoresList[currentLevelIndex];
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

        if(scoreManager.GetScore() >= currentLevelScore.requiredScore){
            Debug.Log("Hai vinto il livello!");

            if(currentLevelIndex == levelScoresList.Count - 1){
                OnBossDefeatedUI?.Invoke(this, EventArgs.Empty);
                state = State.Menu; //cambio lo stato nella schermata di vittoria per non rimanere in playing
                return;
            }

            state = State.ChoosingCard;

            cardToChooseList = CreateRandomCards();

            OnCardsAppearSound?.Invoke(this, EventArgs.Empty);


            OnSongEndedUI?.Invoke(this, EventArgs.Empty);
            /* currentLevelIndex++;
            if(currentLevelIndex < levelScoresList.Count){
                currentLevelScore = levelScoresList[currentLevelIndex];
                StartGame(this, EventArgs.Empty);
            } else {
                Debug.Log("Hai vinto il gioco!");
            } */
        } else {
            Debug.Log("Hai perso! Riprova il livello.");

            //reimposto i valori iniziali
            currentLevelIndex = 0;
            currentLevelScore = levelScoresList[currentLevelIndex];
            state = State.Menu;
            
            //questo evento serve sia alla UI per mostrare il pannello di gameover, sia al player per svuotare le card in suo possesso
            OnRunEnded?.Invoke(this, EventArgs.Empty);
        }
    }


    private List<CardSO> CreateRandomCards(){
        List<CardSO> cardsList = new List<CardSO>();

        for(int i = 0; i < 3; i++){

            
            int randomUpgradeIndex = UnityEngine.Random.Range(0, allUpgradesList.Count);
            int randomDowngradeIndex = UnityEngine.Random.Range(0, allDowngradesList.Count);

            CardSO card = ScriptableObject.CreateInstance<CardSO>();

            card.upgrade = allUpgradesList[randomUpgradeIndex];
            card.downgrade = allDowngradesList[randomDowngradeIndex];

            cardsList.Add(card);
            
        }


        return cardsList;

    }

    private void StartGame(object sender, EventArgs e){

        //mi assicuro che a inizio brano, il timescale sia a 1 per mostrare correttamente le accuracy delle note
        Time.timeScale = 1;

        //PROBABILMENTE QUANDO IN FUTURO CI SARANNO PIU' CANZONI BOSS, QUESTA CONDIZIONE SARA' CAMBIATO IN CurrentLevelIndex %5 == 0 per indicare di scegliere una canzone random tra quelle boss
        if(currentLevelIndex == levelScoresList.Count - 1){
            playableDirector.playableAsset = currentBossChartsList[UnityEngine.Random.Range(0, currentBossChartsList.Count)];
            OnShowBossWarningUI?.Invoke(this, EventArgs.Empty); //chiamo l'evento per mostrare il pannello di warning dell'arrivo del boss
        }else{
            //seleziona un chart iniziale random
            playableDirector.playableAsset = currentSongChartsList[UnityEngine.Random.Range(0, currentSongChartsList.Count)];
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
                levelScore = currentLevelScore
            }
        );

        OnMultiplierChangedUI?.Invoke(this, EventArgs.Empty);
    }


    //questa funzione, oltre che allo startGame, viene inserita anche nell'inspector all'evento di BreakChain
    /* public void ResetHarderMultiplierCounter(){
        harderMultiplierCounter = 5;
    } */


    //funzione che viene chiamata a inizio canzone, vede se è presente un determinato upgrade e in caso, modifica la sua variabile booleana dedicata
    private void CheckUpgradeOrDownGrade(string name, ref bool toggle, List<IEquipable> playerUpgradeOrDowngradeList){
        if(toggle) return; //se il giocatore ha già l'upgrade/downgrade in questione, non serve controllare di nuovo

        //se tra gli upgrade del giocatore c'è quello passato come parametro, allora cambio il valore della variabile booleana dedicata
        if(playerUpgradeOrDowngradeList.Find(x => x.Name == name) != null){
            toggle = true;
            HandleMultiplier(); //(SPECIFICO PER X2 BASE) chiamo manualmente la funzione per aggiornare il moltiplicatore allo start, ancora prima di qualsiasi nota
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
                allUpgradesList.Add((CardUpgradeSO)progressionList[0]);
            }else if (chosedCard.upgrade.Name == name + " II"){
                index++;
                allUpgradesList.Add((CardUpgradeSO)progressionList[1]);
            }else if(chosedCard.upgrade.Name == name + " III"){
                index++;
            }

        }else if (progressionList[0].isDowngrade){

            if(chosedCard.downgrade.Name == name + " I"){
                index++;
                allDowngradesList.Add((CardDowngradeSO)progressionList[0]);
            }else if (chosedCard.downgrade.Name == name + " II"){
                index++;
                allDowngradesList.Add((CardDowngradeSO)progressionList[1]);
            }else if(chosedCard.downgrade.Name == name + " III"){
                index++;
            }

        }


    }

    public void NextLevel(CardSO chosenCard){

        //Rimuovere l'upgrade della carta dalla lista globale degli upgrade, in modo che non esca più come upgrade possibile per le carte future
        allUpgradesList.Remove(chosenCard.upgrade);
        
        
        //passo la card appena scelta, il nome dell'upgrade/downgrade da controllare, la lista di upgrade/downgrade in progressione di riferimento e l'indice relativo, utile a livello di gameplay
        //questo metodo gestisce gli upgrade/downgrade in progressione, usando un'indice da 1 a 3
        CheckProgressiveUpgradeOrDowngrade(chosenCard, "Chain Buff", chainBuffListSO, ref chainBuffIndex);
        CheckProgressiveUpgradeOrDowngrade(chosenCard, "Scrollspeed+", scrollSpeedIncreaseListSO, ref scrollSpeedIncreaseIndex);

        


        //Rimuovere il downgrade dalla lista globale degli downgrade, in modo che non esca più come upgrade possibile per le carte future
        allDowngradesList.Remove(chosenCard.downgrade);

        //rimuovere anche la canzone appena fatta dalla lista globale dei charts
        currentSongChartsList.Remove(playableDirector.playableAsset as RhythmTimelineAsset);

        //aggiornare i vari valori, come l'indice, lo scoregoal da raggiungere, il counter di errori massimi ecc.
        currentLevelIndex++;

        if(maxErrorLimitCounter != 0){ //resetto il counter di errori in caso sia stato modificato durante la canzone precedente
            maxErrorLimitCounter = 0;
            OnUpdateErrorLimitUI?.Invoke(maxErrorLimitCounter, maxErrorLimit); //resetto la UI del counter degli errori massimi
        }

        if(euphoriaCooldown != euphoriaCooldownMax){ //resetto il contatore di euphoria al suo valore massimo, così che parta vuoto alla prossima canzone
            euphoriaCooldown = euphoriaCooldownMax;
            euphoriaDuration = euphoriaDurationMax;
            euphoriaActive = false;
        }

        //in caso il giocatore abbia scelto un'upgrade che aggiorni la UI di gioco, chiamo il suo evento dedicato
        if(chosenCard.upgrade.Name == "Euphoria"){
            OnShowEuphoriaUI?.Invoke(this, EventArgs.Empty);
        }

        if(chosenCard.downgrade.Name == "Max Error Limit"){
            OnShowErrorLimitUI?.Invoke(this, EventArgs.Empty);
        }

        if(currentLevelIndex < levelScoresList.Count){
            currentLevelScore = levelScoresList[currentLevelIndex];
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
                    OnUpdateEuphoriaUI?.Invoke(1 - (euphoriaCooldown / euphoriaCooldownMax));
                }

                if(euphoriaActive){
                    euphoriaDuration -= Time.deltaTime;

                    //qui il parametro passato alla UI è il valore normalizzato che corrisponde al fillamount che scende da 1 a 0 
                    OnUpdateEuphoriaUI?.Invoke(euphoriaDuration / euphoriaDurationMax);
                
                    //riporta il moltiplicatore al valore precedente e resetto i contatori di euphoria
                    if(euphoriaDuration <= 0){
                        scoreManager.SetMultiplier(scoreManager.GetMultiplier() / 2);
                        euphoriaActive = false;
                        OnMultiplierChangedUI?.Invoke(this, EventArgs.Empty); 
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
                        OnMultiplierChangedUI?.Invoke(this, EventArgs.Empty); //aggiorno la UI della barra del moltiplicatore
                        OnEuphoriaActivatedSound?.Invoke(this, EventArgs.Empty);
                        Debug.Log("Euphoria attivata, moltiplicatore raddoppiato!");
                    }
                }

                //DEBUG RAPIDO PER TERMINARE LA CANZONE NON APPENA SI RAGGIUNGE L'OBIETTIVO IN PUNTI
                //DA RIMUOVERE
                if(Keyboard.current.pKey.wasPressedThisFrame && difficultyAmountSO.difficultyAmount == 0){
                    scoreManager.AddScore(currentLevelScore.requiredScore * 2);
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
            OnShowPausePanelUI?.Invoke(this, EventArgs.Empty);
        }
    }

    //funzione messa nell'inspector, nello score event receiver script
    public void HandleMultiplier(){

        int currentChain = scoreManager.GetChain();

        //moltiplicatore dell'euphoria, di default inattivo (x1) e che diventa x2 quando attivo
        int euphoriaMultiplier = 1;

        if(euphoriaActive){
            euphoriaMultiplier = 2;
        }

        if(hasHarderMultiplier && !hasChangedMultiplier){
            defaultMultiplierChanges[0] += 5; //valore minimo per il x2 (10 => 15)
            defaultMultiplierChanges[1] += 10; //valore minimo per il x3 (20 => 30)
            defaultMultiplierChanges[2] += 15; //valore minimo per il x4 (30 => 45)
            defaultMultiplierChanges[3] += 20; //valore minimo per il x5 (40 => 60)
            defaultMultiplierChanges[4] += 25; //valore minimo per il x6 (50 => 75)
            
            hasChangedMultiplier = true; //l'incremento viene fatto solo una volta
        }

        /* Debug.Log("HandlePointsAndMultiplier"); */

        //Se il player ha l'upgrade X2 Base, allora il moltiplicatore partirà da x2
        if(currentChain < defaultMultiplierChanges[0]){
            if(hasPlayerX2Base){
                scoreManager.SetMultiplier(2 * euphoriaMultiplier);
            } else {
                scoreManager.SetMultiplier(1 * euphoriaMultiplier);
            }
        }

        if(currentChain >= defaultMultiplierChanges[0] && currentChain < defaultMultiplierChanges[1]){
            
            if(hasPlayerX2Base){ //se il giocatore ha il x2 base, il moltiplicatore sarà x3
                scoreManager.SetMultiplier(3 * euphoriaMultiplier);
            } else {
                scoreManager.SetMultiplier(2 * euphoriaMultiplier);
            }
        }

        if(currentChain >= defaultMultiplierChanges[1] && currentChain < defaultMultiplierChanges[2]){

            if(hasPlayerX2Base){
                scoreManager.SetMultiplier(4 * euphoriaMultiplier);
            } else {
                scoreManager.SetMultiplier(3 * euphoriaMultiplier);
            }
            
        }

        if(currentChain >= defaultMultiplierChanges[2] && currentChain < defaultMultiplierChanges[3]){

            //il moltiplicatore può andare a x5 in anticipo solo se il giocatore ha sia il x2 base che il x6 raggiungibile
            if(hasPlayerX2Base && hasPlayerX6){
                scoreManager.SetMultiplier(5 * euphoriaMultiplier);
            }else{
                scoreManager.SetMultiplier(4 * euphoriaMultiplier);
            }

        }

        //il moltiplicatore può andare a x5 o x6 SOLO se ha l'upgrade x6 dedicato
        if(hasPlayerX6 && currentChain >= defaultMultiplierChanges[3] && currentChain < defaultMultiplierChanges[4]){

            //se ha anche il x2 base, allora il giocatore raggiungere il x6 in anticipo
            if(hasPlayerX2Base){
                scoreManager.SetMultiplier(6 * euphoriaMultiplier);
            } else {
                scoreManager.SetMultiplier(5 * euphoriaMultiplier);
            }
        }

        if(hasPlayerX6 && currentChain >= defaultMultiplierChanges[4]){
            scoreManager.SetMultiplier(6 * euphoriaMultiplier);
        }

        OnMultiplierChangedUI?.Invoke(this, EventArgs.Empty);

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
        UIManager.Instance.OnGameStart -= StartGame;
        playableDirector.stopped -= VictoryCheck;
        scoreManager.OnNoteScore -= HandleBreakChain;
    }
}
