using System.Collections.Generic;
using UnityEngine;

//pool delle carte: quali upgrade e downgrade possono ancora uscire, creazione delle 3 carte proposte a fine livello
//e aggiornamento del pool dopo la scelta (con il livello successivo delle carte progressive).
//GameloopManager chiama CreateCards (livello superato) e ApplyChosenCard (carta scelta); CardManagerUI legge GetCardsToChoose
//(prima di C7 era dentro GameloopManager)
public class CardPoolManager : MonoBehaviour{

    [SerializeField] private List<CardUpgradeSO> allUpgradesList; //lista di partenza di tutti gli upgrades del gioco (non viene modificata durante la partita)
    [SerializeField] private List<CardDowngradeSO> allDowngradesList; //lista di partenza di tutti i downgrades del gioco (non viene modificata durante la partita)

    //copie delle liste di partenza, modificate durante la partita in base alle carte scelte dal giocatore
    private List<CardUpgradeSO> upgradesPool;
    private List<CardDowngradeSO> downgradesPool;

    private const int CardsToChoose = 3; //numero di carte proposte a fine canzone

    private List<Card> cardsToChoose = new List<Card>(); //carte proposte adesso al giocatore

    public static CardPoolManager Instance {get; private set;}

    private void Awake(){
        if(Instance != null && Instance != this){
            Debug.LogError("C'è più di un CardPoolManager nella scena: questo viene disattivato.", gameObject);
            enabled = false;
            return;
        }
        Instance = this;

        //lavoro su copie: le liste dell'Inspector restano intatte e una nuova partita può ripartire da quelle
        upgradesPool = new List<CardUpgradeSO>(allUpgradesList);
        downgradesPool = new List<CardDowngradeSO>(allDowngradesList);
        WarnCardsWithoutEffect();
    }

    private void OnDestroy(){
        if(Instance == this) Instance = null;
    }

    public List<Card> GetCardsToChoose(){
        return cardsToChoose;
    }

    //crea le carte da scegliere evitando i doppioni finché le liste lo permettono:
    //1) prima cerca carte con upgrade E downgrade non ancora usati nelle altre carte
    //2) poi carte con almeno uno dei due nuovo
    //3) poi qualsiasi combinazione non ancora proposta
    //4) solo se le combinazioni possibili sono meno delle carte da mostrare, accetta carte uguali
    public List<Card> CreateCards(){
        cardsToChoose = new List<Card>();

        if(upgradesPool.Count == 0 || downgradesPool.Count == 0){
            Debug.LogError("Impossibile creare le carte: upgrade disponibili " + upgradesPool.Count + ", downgrade disponibili " + downgradesPool.Count + ". Aggiungi carte alle liste del CardPoolManager.");
            return cardsToChoose;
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
            chosen.Add(combinations[Random.Range(0, combinations.Count)]);
        }

        foreach(var combination in chosen){
            cardsToChoose.Add(new Card(combination.up, combination.down)); //normale oggetto C#: lo libera il garbage collector
        }

        return cardsToChoose;
    }

    //upgrade e downgrade scelti escono dal pool, così non vengono più proposti nelle carte future.
    //se la carta ha un livello successivo (es. ChainBuff I → ChainBuff II), è quello a entrare nel pool al suo posto
    public void ApplyChosenCard(Card chosenCard){
        upgradesPool.Remove(chosenCard.upgrade);
        if(chosenCard.upgrade.nextLevel != null) upgradesPool.Add(chosenCard.upgrade.nextLevel);

        downgradesPool.Remove(chosenCard.downgrade);
        if(chosenCard.downgrade.nextLevel != null) downgradesPool.Add(chosenCard.downgrade.nextLevel);
    }

    //mescola una lista sul posto (algoritmo di Fisher-Yates)
    private void Shuffle<T>(List<T> list){
        for(int i = list.Count - 1; i > 0; i--){
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    //una carta nel pool senza effetto assegnato (Effect = None) non farebbe nulla: lo segnalo subito, indicando l'asset
    private void WarnCardsWithoutEffect(){
        foreach(CardUpgradeSO upgrade in allUpgradesList){
            if(upgrade != null && upgrade.effect == UpgradeEffect.None)
                Debug.LogWarning("L'upgrade " + upgrade.name + " non ha un Effect assegnato: scelto, non farà nulla.", upgrade);
        }
        foreach(CardDowngradeSO downgrade in allDowngradesList){
            if(downgrade != null && downgrade.effect == DowngradeEffect.None)
                Debug.LogWarning("Il downgrade " + downgrade.name + " non ha un Effect assegnato: scelto, non farà nulla.", downgrade);
        }
    }
}
