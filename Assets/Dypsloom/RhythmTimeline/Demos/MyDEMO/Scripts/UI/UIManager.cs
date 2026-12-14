using System;
using System.Collections;
using DTT.UI.ProceduralUI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour{

    [SerializeField] private GameObject startPanel;
    [SerializeField] private GameObject cardChoosingPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject difficultySettingsPanel;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private GameObject exitButton; //pulsante Exit del menù principale, nascosto nella build web
    private CanvasGroup difficultySettingsCanvasGroup;

    private CanvasGroup optionsCanvasGroup;

    [SerializeField] private TextMeshProUGUI scoreToPassText;
    [SerializeField] private TextMeshProUGUI startCreditSongsText;

    [SerializeField] private TextMeshProUGUI scoreBuffText;
    [SerializeField] private GameObject euphoriaBar;
    [SerializeField] private GameObject euphoriaBarMeter;
    [SerializeField] private GameObject euphoriaButtonInput;


    [SerializeField] private GameObject errorLimitCounter; //oggetto contenitore principale
    [SerializeField] private GameObject errorLimitCounterMeter; //metro interno del counter, di cui viene modificato il fill amount
    [SerializeField] private TextMeshProUGUI errorLimitCounterText; //testo che mostra il numero di errori attuale

    [SerializeField] private GameObject bossWarningPanel;
    [SerializeField] private GameObject congratulationsPanel;

    public static UIManager Instance {get; private set;}

    public event EventHandler OnRunStarted; //pulsante Start: inizia una nuova partita (GameloopManager: difficoltà e primo livello; AudioManager: ferma la musica del menù)
    public event EventHandler OnBossWarningFinished; //finita l'animazione del pannello di warning (GameloopManager: stato Playing)
    public event EventHandler OnEuphoriaReady; //la barra di Euphoria è piena e si può attivare (AudioManager: suono)


    //il componente canvcasGroup permette tramite il parametro alpha, di nascondere e mostrare il pannello all'occorrenza senza disattivarlo dalla scena, evitando nullReference
    private CanvasGroup pausePanelCanvasGroup;

    void Awake(){
        if(Instance != null && Instance != this){
            Debug.LogError("C'è più di un UIManager nella scena: questo viene disattivato.", gameObject);
            enabled = false;
            return;
        }
        Instance = this;

        startPanel.SetActive(true);
        //cardChoosingPanel viene disattivato in Start: se lo disattivassi qui, l'Awake di CardManagerUI (che sta su quel pannello)
        //potrebbe non essere eseguito, lasciando CardManagerUI.Instance nullo o riferito alla scena precedente
        /* gameOverPanel.SetActive(false); */
        
        pausePanelCanvasGroup = pausePanel.GetComponent<CanvasGroup>();

        //rendo inattivo il pannello di pausa
        pausePanelCanvasGroup.Hide();

        /* difficultySettingsPanel.SetActive(false);
        optionsPanel.SetActive(false); */
        difficultySettingsCanvasGroup = difficultySettingsPanel.GetComponent<CanvasGroup>();
        optionsCanvasGroup = optionsPanel.GetComponent<CanvasGroup>();
        
        scoreBuffText.gameObject.SetActive(false);
        startCreditSongsText.gameObject.SetActive(false);

        euphoriaBar.SetActive(false);
        euphoriaButtonInput.SetActive(false);
        errorLimitCounter.SetActive(false);

        bossWarningPanel.SetActive(false);
        congratulationsPanel.SetActive(false);
    }

    void Start(){
        //tutti gli Awake sono già stati eseguiti, quindi CardManagerUI.Instance è stato impostato
        cardChoosingPanel.SetActive(false);

        //nel browser una pagina non può chiudere la scheda: Application.Quit non funzionerebbe, quindi il pulsante Exit non serve
        if(Application.platform == RuntimePlatform.WebGLPlayer && exitButton != null){
            exitButton.SetActive(false);
        }

        GameloopManager.Instance.OnScoreGoalSet += ShowScoreToPass;

        GameloopManager.Instance.OnLevelCompleted += ShowCardChoosingPanel;
        GameloopManager.Instance.OnRunEnded += ShowGameOverPanel;

        GameloopManager.Instance.OnGamePaused += ShowPausePanelUI;

        GameloopManager.Instance.OnBossLevelStarting += ShowBossWarningUI;
        GameloopManager.Instance.OnBossDefeated += ShowCongratulationsPanel;

        EuphoriaManager.Instance.OnEuphoriaAcquired += ShowEuphoriaUI;
        EuphoriaManager.Instance.OnEuphoriaMeterChanged += UpdateEuphoriaUI;

        ErrorManager.Instance.OnMaxErrorLimitAcquired += ShowErrorLimitUI;
        ErrorManager.Instance.OnErrorCountChanged += UpdateErrorLimitUI;

        ScoreChainbuffManager.Instance.OnChainBuffActivated += ShowPointsBoostText;

        CardManagerUI.Instance.OnCardChosen += HideCardChoosingPanel;
    }

    public void ShowDifficultySettingsPanelUI(){
        difficultySettingsCanvasGroup.Show();
        startCreditSongsText.gameObject.SetActive(false);
    }

    public void ShowOptionsPanelUI(){
        optionsCanvasGroup.Show();
        startCreditSongsText.gameObject.SetActive(false);
    }

    private void ShowPausePanelUI(object sender, EventArgs e){
        //rendo visibile il pannello di pausa tramite canvasGroup
        pausePanelCanvasGroup.Show();
    }
    private void ShowCongratulationsPanel(object sender, EventArgs e){
        congratulationsPanel.SetActive(true);
    }

    private void ShowBossWarningUI(object sender, EventArgs e){
        bossWarningPanel.SetActive(true);
    }

    
    public void HideBossWarningPanel(){
        bossWarningPanel.SetActive(false);

        OnBossWarningFinished?.Invoke(this, EventArgs.Empty);

        GameloopManager.Instance.GetPlayableDirector().Play(); //faccio partire la canzone una volta finita l'animazione del pannello
    }

    //il primo parametro è il countdown attuale, che scende dal timer massimo a 0, il secondo è il timer massimo
    private void UpdateEuphoriaUI(float fillAmount){
        euphoriaBarMeter.GetComponent<RoundedImage>().fillAmount = fillAmount;

        if(fillAmount >= 1f){
            euphoriaButtonInput.SetActive(true);
            OnEuphoriaReady?.Invoke(this, EventArgs.Empty);
        }else{
            euphoriaButtonInput.SetActive(false);
        }
    }


    //il primo parametro è il numero attuale di errori effettuati dal giocatore, il secondo è il limite massimo consentito
    private void UpdateErrorLimitUI(int errorCounter, float errorLimit){
        //aggiorno la UI del counter degli errori massimi, ad esempio cambiando il testo o attivando/disattivando dei simboli
        errorLimitCounterText.text = errorCounter.ToString();
        errorLimitCounterMeter.GetComponent<RoundedImage>().fillAmount = errorCounter / errorLimit;
    }

    private void ShowEuphoriaUI(object sender, EventArgs e){
        euphoriaBar.SetActive(true);
    }

    private void ShowErrorLimitUI(object sender, EventArgs e){
        errorLimitCounter.SetActive(true);
    }

    private void ShowPointsBoostText(object sender, float pointsBuff){
        scoreBuffText.text = "+" + pointsBuff.ToString();
        scoreBuffText.gameObject.SetActive(true);

        StartCoroutine(HideScoreBuffTextDelay(1.5f));
    }

    IEnumerator HideScoreBuffTextDelay(float delay){
        yield return new WaitForSeconds(delay);
        scoreBuffText.gameObject.SetActive(false);
    }

    private void ShowGameOverPanel(object sender, EventArgs e){
        if(gameOverPanel != null){
            gameOverPanel.GetComponent<CanvasGroup>().Show();
        }
    }

    private void ShowCardChoosingPanel(object sender, EventArgs e){
        //con gli oggetti Unity uso il confronto esplicito: il "?." non riconosce un oggetto già distrutto
        if(cardChoosingPanel != null){
            cardChoosingPanel.SetActive(true);
        }

        //chiamo il metodo in CardManagerUI che si occupa di ricavare le carte e mostrarle seguendo il template
        CardManagerUI.Instance.ShowCards();

    }

    private void ShowScoreToPass(object sender, GameloopManager.ScoreGoalSetEventArgs e){
    
        scoreToPassText.text = "Minimum required: " + e.requiredScore.ToString();
    }

    //funzione chiamata dal tasto Credits del menu principale, che mostra o nasconde il testo dei crediti delle canzoni
    public void ToggleCreditsText(){
        startCreditSongsText.gameObject.SetActive(!startCreditSongsText.gameObject.activeSelf);
    }

    public void StartGame(){
        startPanel.SetActive(false);
        difficultySettingsPanel.SetActive(false);
        /* gameOverPanel.SetActive(false); */
        OnRunStarted?.Invoke(this, EventArgs.Empty); //GameloopManager applica la difficoltà e fa partire il primo livello, AudioManager ferma la musica del menù
    }

    public void BackToMainMenu(){
        var currentScene = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(currentScene);
    }

    public void Quit(){
        Application.Quit();
    }

    private void OnDestroy(){
        if(Instance == this) Instance = null;

        //durante il cambio scena gli altri manager possono essere già stati distrutti (e la loro Instance azzerata)
        if(GameloopManager.Instance != null){
            GameloopManager.Instance.OnScoreGoalSet -= ShowScoreToPass;
            GameloopManager.Instance.OnLevelCompleted -= ShowCardChoosingPanel;
            GameloopManager.Instance.OnRunEnded -= ShowGameOverPanel;

            GameloopManager.Instance.OnGamePaused -= ShowPausePanelUI;

            GameloopManager.Instance.OnBossLevelStarting -= ShowBossWarningUI;
            GameloopManager.Instance.OnBossDefeated -= ShowCongratulationsPanel;
        }

        if(EuphoriaManager.Instance != null){
            EuphoriaManager.Instance.OnEuphoriaAcquired -= ShowEuphoriaUI;
            EuphoriaManager.Instance.OnEuphoriaMeterChanged -= UpdateEuphoriaUI;
        }

        if(ErrorManager.Instance != null){
            ErrorManager.Instance.OnMaxErrorLimitAcquired -= ShowErrorLimitUI;
            ErrorManager.Instance.OnErrorCountChanged -= UpdateErrorLimitUI;
        }

        if(ScoreChainbuffManager.Instance != null){
            ScoreChainbuffManager.Instance.OnChainBuffActivated -= ShowPointsBoostText;
        }

        if(CardManagerUI.Instance != null){
            CardManagerUI.Instance.OnCardChosen -= HideCardChoosingPanel;
        }
    }

    //carta scelta: il pannello delle carte si chiude (prima lo chiudeva CardManagerUI, cioè una UI che comandava un'altra UI)
    private void HideCardChoosingPanel(object sender, CardManagerUI.CardChosenEventArgs e){
        cardChoosingPanel.SetActive(false);
    }

}
