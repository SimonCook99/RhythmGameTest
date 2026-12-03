using System;

//carta proposta al giocatore a fine livello: la coppia upgrade + downgrade.
//è una normale classe C# (prima era lo ScriptableObject CardSO creato con CreateInstance): non è un asset,
//viene creata a runtime da GameloopManager.CreateRandomCards e la libera il garbage collector.
//[Serializable] serve solo a vederla nella lista delle carte del Player nell'Inspector
[Serializable]
public class Card{

    public CardUpgradeSO upgrade;
    public CardDowngradeSO downgrade;

    public Card(CardUpgradeSO upgrade, CardDowngradeSO downgrade){
        this.upgrade = upgrade;
        this.downgrade = downgrade;
    }
}
