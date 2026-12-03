using UnityEngine;

//effetti possibili di un downgrade. None è il valore di default: una carta senza effetto assegnato non fa nulla
//(GameloopManager lo segnala con un warning se la carta è nel pool). Per una carta nuova aggiungere qui il suo valore.
//ATTENZIONE: negli asset Unity salva il NUMERO, non il nome: non cambiare i numeri esistenti, aggiungere i nuovi in fondo
public enum DowngradeEffect{
    None = 0,
    HarderMultiplier = 1,
    MaxErrorLimit = 2,
    DoubleError = 3,
    ScrollSpeed = 4
}

[CreateAssetMenu()]
public class CardDowngradeSO : CardEffectSO{

    [Tooltip("Effetto del downgrade: è questo che il codice controlla, non il nome.")]
    public DowngradeEffect effect;

    [Tooltip("Livello successivo della carta (es. Scrollspeed+ I → Scrollspeed+ II): entra nel pool quando il giocatore sceglie questa. Vuoto se la carta non ha livelli o è l'ultimo.")]
    public CardDowngradeSO nextLevel;
}
