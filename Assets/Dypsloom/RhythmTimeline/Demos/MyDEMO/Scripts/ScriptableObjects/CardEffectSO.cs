using UnityEngine;

//base comune degli upgrade (CardUpgradeSO) e dei downgrade (CardDowngradeSO): contiene i campi che le due classi condividono.
//l'effetto della carta NON si riconosce dal nome, ma dal campo "effect" delle sottoclassi (enum scelto dall'Inspector):
//il nome è solo il testo mostrato a schermo e può essere cambiato liberamente
public abstract class CardEffectSO : ScriptableObject{

    [Tooltip("Nome mostrato sulla carta. È solo testo: il codice riconosce l'effetto dal campo Effect.")]
    public string Name;

    [Tooltip("Descrizione mostrata sulla carta.")]
    public string description;

    [Tooltip("Icona mostrata sulla carta.")]
    public Sprite sprite;

    [Tooltip("Livello delle carte progressive (I = 1, II = 2, III = 3). Per le carte senza livelli resta 1.")]
    [Range(1, 3)] public int level = 1;
}
