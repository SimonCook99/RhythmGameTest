using System.Collections.Generic;
using Dypsloom.RhythmTimeline.Core;
using UnityEngine;

//configurazione di una difficoltà (un asset per ognuna: Chill, Easy, Normal, Hard).
//è un dato di progetto: il codice lo LEGGE e basta, non va mai modificato durante la partita
//(nell'Editor le modifiche a runtime di uno ScriptableObject finiscono salvate sul file)
[CreateAssetMenu(menuName = "MyDEMO/Difficulty Config")]
public class DifficultyConfigSO : ScriptableObject{

    [Header("Score goals")]
    [Tooltip("Punteggio minimo per superare ogni livello, in ordine. L'ultimo è il livello del boss. Il numero di elementi è il numero di livelli della partita.")]
    public uint[] levelScoreGoals = new uint[5];

    [Tooltip("Errori massimi concessi con il downgrade Max Error Limit.")]
    public float maxErrorLimit = 50f;

    [Header("Options")]
    [Tooltip("Il giocatore può premere P durante una canzone per completarla subito (100% Chill).")]
    public bool canSkipSongs;

    [Tooltip("Nel pannello della difficoltà compare la spunta VFX enabled (i chart di questa difficoltà hanno gli effetti collegati).")]
    public bool hasVfxOption;

    [Header("Charts")]
    [Tooltip("Canzoni normali, pescate a caso senza ripetizioni.")]
    public List<RhythmTimelineAsset> songCharts = new List<RhythmTimelineAsset>();

    [Tooltip("Canzoni del boss, giocate all'ultimo livello.")]
    public List<RhythmTimelineAsset> bossCharts = new List<RhythmTimelineAsset>();
}
