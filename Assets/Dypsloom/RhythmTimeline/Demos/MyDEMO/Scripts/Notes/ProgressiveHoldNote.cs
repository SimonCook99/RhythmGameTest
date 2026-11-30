using System;
using Dypsloom.RhythmTimeline.Core.Input;
using Dypsloom.RhythmTimeline.Core.Notes;
using Dypsloom.RhythmTimeline.Core.Playables;
using Dypsloom.RhythmTimeline.Scoring;
using Dypsloom.Shared;
using UnityEngine;

//Hold note con punteggio in stile Guitar Hero:
//- la "testa" viene giudicata appena la si colpisce (punteggio base della nota, con il moltiplicatore attuale, e +1 alla chain)
//- mentre il tasto resta premuto, la "coda" (sustain) dà punti per ogni beat di durata, anch'essi con il moltiplicatore attuale
//- rilasciando in anticipo si smette di guadagnare: i punti già accumulati restano e non ci sono penalità
//I campi e il comportamento visivo restano quelli di HoldNote (Dypsloom), quindi i prefab mantengono le loro impostazioni.
public class ProgressiveHoldNote : HoldNote{

    [Header("Punteggio progressivo (stile Guitar Hero)")]
    [Tooltip("Punti assegnati per ogni beat di hold, prima del moltiplicatore. In Guitar Hero sono 25 su 50 di una nota (metà); qui la Perfect vale 200, quindi 100.")]
    [SerializeField] private float sustainPointsPerBeat = 100f;
    [Tooltip("In quante parti viene diviso ogni beat per assegnare i punti (più alto = incremento più fluido, ma più aggiornamenti del punteggio).")]
    [SerializeField] private int sustainTicksPerBeat = 8;

    private ScoreManager scoreManager;
    private bool headHit; //la testa della nota è stata colpita
    private double sustainCountedUntil; //tempo della canzone fino a cui il sustain è già stato conteggiato
    private float pendingSustainBeats; //beat di sustain conteggiati ma non ancora trasformati in punti
    private float pendingSustainPoints; //frazione di punto avanzata dagli scatti precedenti: si assegnano solo punti interi

    //il sustain inizia quando la testa è "perfetta" e finisce quando scatta il rilascio automatico (stessi riferimenti di HoldNote)
    private double SustainStartTime => NoteStart + m_RhythmClipData.RhythmDirector.HalfCrochet;
    private double SustainEndTime => NoteEnd - m_RhythmClipData.RhythmDirector.HalfCrochet;

    public override void Initialize(RhythmClipData rhythmClipData){
        base.Initialize(rhythmClipData);

        //le note vengono riutilizzate dal pool: azzero lo stato a ogni inizializzazione
        headHit = false;
        sustainCountedUntil = 0;
        pendingSustainBeats = 0f;
        pendingSustainPoints = 0f;

        if(Application.isPlaying && scoreManager == null){
            scoreManager = Toolbox.Get<ScoreManager>(rhythmClipData.RhythmDirector.PlayerID);
        }
    }

    public override void OnTriggerInput(InputEventData inputEventData){

        //TESTA: giudizio immediato con il punteggio base della nota
        if(inputEventData.Tap && !headHit && !m_IsTriggered){
            headHit = true;
            m_Holding = true;

            m_StartNote.position = m_RhythmClipData.TrackObject.EndPoint.position;

            var perfectTime = m_RhythmClipData.RhythmDirector.HalfCrochet;
            var timeDifference = TimeFromActivate - perfectTime;
            var timeDifferencePercentage = Mathf.Abs((float)(100f * timeDifference)) / perfectTime;

            InvokeNoteTriggerEvent(inputEventData, timeDifference, timeDifferencePercentage);

            //se la testa viene presa in anticipo, il sustain si conta solo dal momento "perfetto" in poi
            sustainCountedUntil = Math.Max(CurrentTime, SustainStartTime);
            return;
        }

        //RILASCIO (anticipato, a fine nota o automatico): niente secondo giudizio, si chiude solo il sustain
        if(inputEventData.Release && m_Holding && !m_IsTriggered){
            FinishHold();
        }
    }

    protected override void HybridUpdate(double timeFromStart, double timeFromEnd){
        //HoldNote gestisce posizioni, miss e rilascio automatico (che richiama OnTriggerInput qui sopra)
        base.HybridUpdate(timeFromStart, timeFromEnd);

        if(!Application.isPlaying || !headHit || !m_Holding || m_IsTriggered) return;

        UpdateSustain();
        AwardSustainPoints(false);
    }

    protected override void DeactivateNote(){
        //sicurezza: se la nota viene disattivata mentre è ancora tenuta, la chiudo senza contarla come miss
        if(Application.isPlaying && headHit && !m_IsTriggered){
            FinishHold();
        }

        base.DeactivateNote();
    }

    //aggiunge i beat passati dall'ultimo aggiornamento, senza superare la fine della nota.
    //usa il tempo della canzone: in pausa non avanza, quindi non si guadagnano punti
    private void UpdateSustain(){
        double now = Math.Min(CurrentTime, SustainEndTime);
        if(now <= sustainCountedUntil) return;

        pendingSustainBeats += (float)((now - sustainCountedUntil) / m_RhythmClipData.RhythmDirector.Crochet);
        sustainCountedUntil = now;
    }

    //trasforma i beat accumulati in punti, a "scatti" di 1/sustainTicksPerBeat di beat (o tutto il resto se flush = true).
    //vengono assegnati solo punti INTERI: la frazione avanza e si somma agli scatti successivi,
    //così il punteggio non mostra mai decimali (il moltiplicatore è sempre intero)
    private void AwardSustainPoints(bool flush){
        if(scoreManager == null) return;

        float beatsToAward;
        if(flush){
            beatsToAward = pendingSustainBeats;
        }else{
            float tick = 1f / Mathf.Max(1, sustainTicksPerBeat);
            beatsToAward = Mathf.Floor(pendingSustainBeats / tick) * tick;
        }

        if(beatsToAward > 0f){
            pendingSustainBeats -= beatsToAward;
            pendingSustainPoints += beatsToAward * sustainPointsPerBeat;
        }

        //durante la hold arrotondo per difetto; alla fine della hold arrotondo l'ultimo resto al punto più vicino
        int points = flush ? Mathf.RoundToInt(pendingSustainPoints) : Mathf.FloorToInt(pendingSustainPoints);
        pendingSustainPoints = flush ? 0f : pendingSustainPoints - points;

        if(points > 0){
            scoreManager.AddScore(points); //AddScore applica il moltiplicatore attuale
        }
    }

    private void FinishHold(){
        UpdateSustain();
        AwardSustainPoints(true);

        m_Holding = false;
        m_IsTriggered = true;
        gameObject.SetActive(false);
        RhythmClipData.TrackObject.RemoveActiveNote(this);
    }
}
