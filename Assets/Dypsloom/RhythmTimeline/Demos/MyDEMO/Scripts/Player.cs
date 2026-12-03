using System;
using System.Collections.Generic;
using UnityEngine;

public class Player : MonoBehaviour
{
    [SerializeField] private List<Card> playerCardsList; //lista delle carte che il giocatore possiede

    public static Player Instance {get; private set;}

    void Awake(){
        if(Instance != null && Instance != this){
            Debug.LogError("C'è più di un Player nella scena: questo viene disattivato.", gameObject);
            enabled = false;
            return;
        }
        Instance = this;

        playerCardsList = new List<Card>();
    }

    void Start(){
        CardManagerUI.Instance.OnCardChosen += UpdatePlayerCardsList;

        GameloopManager.Instance.OnRunEnded += GameOver;
    }


    //a run finita, se il player non raggiunge l'obiettivo di punteggio, svuoto la lista di cards in suo possesso
    private void GameOver(object sender, EventArgs e){
        playerCardsList.Clear();
        Debug.Log("Carte del giocatore dopo la sconfitta: " + playerCardsList.Count);
    }

    private void UpdatePlayerCardsList(object sender, CardManagerUI.CardChosenEventArgs e){
        playerCardsList.Add(e.chosenCard);
        Debug.Log("Carte del giocatore: " + playerCardsList.Count);
        Debug.Log("Upgrade carta: " + e.chosenCard.upgrade.Name);
        Debug.Log("Downgrade carta: " + e.chosenCard.downgrade.Name);

        //Una volta aggiunta la carta scelta del giocatore, passo al livello successivo con un nuovo brano (sempre random)
        GameloopManager.Instance.NextLevel(e.chosenCard);
    }


    //il giocatore ha almeno una carta con questo upgrade? (es. HasEffect(UpgradeEffect.X2Base))
    public bool HasEffect(UpgradeEffect effect){
        return playerCardsList.Exists(card => card.upgrade.effect == effect);
    }

    //il giocatore ha almeno una carta con questo downgrade? (es. HasEffect(DowngradeEffect.DoubleError))
    public bool HasEffect(DowngradeEffect effect){
        return playerCardsList.Exists(card => card.downgrade.effect == effect);
    }

    //livello più alto posseduto di un upgrade progressivo (0 = non posseduto, 1-3 = I-III), es. per ChainBuff
    public int GetEffectLevel(UpgradeEffect effect){
        int level = 0;
        foreach(Card card in playerCardsList){
            if(card.upgrade.effect == effect) level = Mathf.Max(level, card.upgrade.level);
        }
        return level;
    }

    //livello più alto posseduto di un downgrade progressivo (0 = non posseduto, 1-3 = I-III), es. per ScrollSpeed
    public int GetEffectLevel(DowngradeEffect effect){
        int level = 0;
        foreach(Card card in playerCardsList){
            if(card.downgrade.effect == effect) level = Mathf.Max(level, card.downgrade.level);
        }
        return level;
    }

    //funzione richiamata dal pannello yourCardsPanel per mostrare le carte attualmente in possesso del giocatore
    public List<Card> GetCardsList(){
        return playerCardsList;
    }

    private void OnDestroy(){
        if(Instance == this) Instance = null;

        if(CardManagerUI.Instance != null){
            CardManagerUI.Instance.OnCardChosen -= UpdatePlayerCardsList;
        }

        if(GameloopManager.Instance != null){
            GameloopManager.Instance.OnRunEnded -= GameOver;
        }
    }
}
