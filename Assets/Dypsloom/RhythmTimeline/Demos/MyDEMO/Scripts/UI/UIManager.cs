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

    public event EventHandler OnGameStart;
    public event EventHandler OnGameStartAfterBossWarning; //evento intercettato dal gameloopManager per impostare lo stato di gioco a play solo dopo l'animazione del pannello di warning
    public event EventHandler OnDifficultyChanged;
    public event EventHandler OnEuphoriaReadySound; //evento che sarà intercettato dall'audioMamager
    public event EventHandler OnStopMenuSound;
    public event EventHandler OnBossWarningSound;
    public event EventHandler OnBossDefeatedSound;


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

        GameloopManager.Instance.OnScoreGoalSet += ShowScoreToPass;

        GameloopManager.Instance.OnSongEndedUI += ShowCardChoosingPanel;
        GameloopManager.Instance.OnRunEnded += ShowGameOverPanel;

        GameloopManager.Instance.OnShowEuphoriaUI += ShowEuphoriaUI;
        GameloopManager.Instance.OnShowErrorLimitUI += ShowErrorLimitUI;

        GameloopManager.Instance.OnShowPausePanelUI += ShowPausePanelUI;

        GameloopManager.Instance.OnShowBossWarningUI += ShowBossWarningUI;
        GameloopManager.Instance.OnBossDefeatedUI += ShowCongratulationsPanel;

        GameloopManager.Instance.OnUpdateErrorLimitUI += UpdateErrorLimitUI;

        GameloopManager.Instance.OnUpdateEuphoriaUI += UpdateEuphoriaUI;

        ScoreChainbuffManager.Instance.OnChainBuffActivated += ShowPointsBoostText;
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
        OnBossDefeatedSound?.Invoke(this, EventArgs.Empty);
    }

    private void ShowBossWarningUI(object sender, EventArgs e){
        bossWarningPanel.SetActive(true);
        OnBossWarningSound?.Invoke(this, EventArgs.Empty);
    }

    
    public void HideBossWarningPanel(){
        bossWarningPanel.SetActive(false);

        OnGameStartAfterBossWarning?.Invoke(this, EventArgs.Empty);

        GameloopManager.Instance.GetPlayableDirector().Play(); //faccio partire la canzone una volta finita l'animazione del pannello
    }

    //il primo parametro è il countdown attuale, che scende dal timer massimo a 0, il secondo è il timer massimo
    private void UpdateEuphoriaUI(float fillAmount){
        euphoriaBarMeter.GetComponent<RoundedImage>().fillAmount = fillAmount;

        if(fillAmount >= 1f){
            euphoriaButtonInput.SetActive(true);
            OnEuphoriaReadySound?.Invoke(this, EventArgs.Empty);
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

    private void ShowScoreToPass(object sender, GameloopManager.ScoreToPass e){
    
        scoreToPassText.text = "Minimum required: " + e.levelScore.requiredScore.ToString();
    }

    //funzione chiamata dal tasto Credits del menu principale, che mostra o nasconde il testo dei crediti delle canzoni
    public void ToggleCreditsText(){
        startCreditSongsText.gameObject.SetActive(!startCreditSongsText.gameObject.activeSelf);
    }

    public void StartGame(){
        startPanel.SetActive(false);
        difficultySettingsPanel.SetActive(false);
        /* gameOverPanel.SetActive(false); */
        OnStopMenuSound?.Invoke(this, EventArgs.Empty); //fermo la musica del menù
        OnDifficultyChanged?.Invoke(this, EventArgs.Empty);
        OnGameStart?.Invoke(this, EventArgs.Empty);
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
            GameloopManager.Instance.OnSongEndedUI -= ShowCardChoosingPanel;
            GameloopManager.Instance.OnRunEnded -= ShowGameOverPanel;

            GameloopManager.Instance.OnShowEuphoriaUI -= ShowEuphoriaUI;
            GameloopManager.Instance.OnShowErrorLimitUI -= ShowErrorLimitUI;

            GameloopManager.Instance.OnShowPausePanelUI -= ShowPausePanelUI;

            GameloopManager.Instance.OnShowBossWarningUI -= ShowBossWarningUI;
            GameloopManager.Instance.OnBossDefeatedUI -= ShowCongratulationsPanel;

            GameloopManager.Instance.OnUpdateEuphoriaUI -= UpdateEuphoriaUI;

            GameloopManager.Instance.OnUpdateErrorLimitUI -= UpdateErrorLimitUI;
        }

        if(ScoreChainbuffManager.Instance != null){
            ScoreChainbuffManager.Instance.OnChainBuffActivated -= ShowPointsBoostText;
        }
    }

    public GameObject GetCardChoosingPanel(){
        return cardChoosingPanel;
    }

}
