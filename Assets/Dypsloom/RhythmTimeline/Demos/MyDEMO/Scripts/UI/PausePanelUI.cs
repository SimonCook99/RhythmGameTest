using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PausePanelUI : MonoBehaviour{
    
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button yourCardsButton;
    [SerializeField] private GameObject yourCardsPanel;
    [SerializeField] private Button backToMenuButton;
    [SerializeField] private TextMeshProUGUI countdownTextUI;

    private bool hasResumed;

    private float resumeTimer;

    private CanvasGroup canvasGroup; //canvas group del pannello di pausa
    private CanvasGroup yourCardsPanelCanvasGroup; //canvas group del pannello yourCards

    public static PausePanelUI Instance {get; private set;}

    public event EventHandler OnResumeCountdownFinished; //finito il countdown dopo Resume (GameloopManager: riprende la canzone)
    public event EventHandler OnYourCardsOpened; //aperto il pannello "Your cards" dalla pausa (YourCardsPanelUI: mostra le carte del giocatore)



    private void Awake(){
        if(Instance != null && Instance != this){
            Debug.LogError("C'è più di un PausePanelUI nella scena: questo viene disattivato.", gameObject);
            enabled = false;
            return;
        }
        Instance = this;

        resumeTimer = 3f;
        hasResumed = false;
        canvasGroup = GetComponent<CanvasGroup>();

        //non posso disattivare yorCardsPanel altrimenti la prima volta che lo chiamo non ascolta l'evento
        //quindi prendo il suo canvasGroup e lo disattivo da lì, e lo riattivo nella funzione ShowYourCardsPanel
        yourCardsPanelCanvasGroup = yourCardsPanel.GetComponent<CanvasGroup>();
        yourCardsPanelCanvasGroup.Hide();

        resumeButton.onClick.AddListener(ResumeGame);
        yourCardsButton.onClick.AddListener(ShowYourCardsPanel);
    }

    private void OnDestroy(){
        if(Instance == this) Instance = null;
    }

    private void ShowYourCardsPanel(){
        yourCardsPanelCanvasGroup.Show();
        
        OnYourCardsOpened?.Invoke(this, EventArgs.Empty);
    }

    private void Update(){
        if(hasResumed){
            countdownTextUI.gameObject.SetActive(true);

            //rendo invisibile il pannello di pausa
            canvasGroup.Hide();

            resumeTimer -= Time.unscaledDeltaTime;
            countdownTextUI.text = Mathf.Ceil(resumeTimer).ToString();

            if(resumeTimer <= 0f){
                //resetto i dati PRIMA di invocare l'evento: se un listener lancia un'eccezione,
                //il countdown non rimane bloccato richiamando ResumeGame a ogni frame
                countdownTextUI.gameObject.SetActive(false);
                resumeTimer = 3f;
                hasResumed = false;

                OnResumeCountdownFinished?.Invoke(this, EventArgs.Empty); //gameloopmanager ascolterà l'evento
            }
        }
    }

    private void ResumeGame(){
        hasResumed = true;
    }
}
