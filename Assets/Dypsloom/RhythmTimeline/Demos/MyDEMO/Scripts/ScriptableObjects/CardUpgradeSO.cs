using UnityEngine;

//effetti possibili di un upgrade. None è il valore di default: una carta senza effetto assegnato non fa nulla
//(CardPoolManager lo segnala con un warning se la carta è nel pool). Per una carta nuova aggiungere qui il suo valore.
//ATTENZIONE: negli asset Unity salva il NUMERO, non il nome: non cambiare i numeri esistenti, aggiungere i nuovi in fondo
public enum UpgradeEffect{
    None = 0,
    X2Base = 1,
    X6 = 2,
    Euphoria = 3,
    ChainBuff = 4
}

[CreateAssetMenu()]
public class CardUpgradeSO : CardEffectSO{

    [Tooltip("Effetto dell'upgrade: è questo che il codice controlla, non il nome.")]
    public UpgradeEffect effect;

    [Tooltip("Livello successivo della carta (es. ChainBuff I → ChainBuff II): entra nel pool quando il giocatore sceglie questa. Vuoto se la carta non ha livelli o è l'ultimo.")]
    public CardUpgradeSO nextLevel;
}
