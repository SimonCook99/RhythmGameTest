using UnityEngine;

//difficoltà scelta dal giocatore nel pannello della difficoltà, salvata nei PlayerPrefs.
//è l'indice nella lista difficultyConfigs di GameloopManager (0 Chill, 1 Easy, 2 Normal, 3 Hard).
//sostituisce il vecchio DifficultyAmountSO: scrivere la scelta in un asset modificava il file nell'Editor
//e nella build tornava al valore iniziale a ogni avvio; così invece viene ricordata in entrambi i casi
public static class DifficultySettings{

    private const string SelectedDifficultyKey = "Difficulty_Selected";
    private const int DefaultDifficulty = 1; //Easy alla prima partita

    public static int SelectedDifficulty{
        get => PlayerPrefs.GetInt(SelectedDifficultyKey, DefaultDifficulty);
        set{
            PlayerPrefs.SetInt(SelectedDifficultyKey, value);
            PlayerPrefs.Save(); //salvo subito: nella build web la chiusura della scheda non garantisce il salvataggio
        }
    }
}
