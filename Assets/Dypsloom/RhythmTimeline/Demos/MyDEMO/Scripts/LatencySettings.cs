using UnityEngine;

//offset di calibrazione del giocatore, in millisecondi, salvati nei PlayerPrefs.
//- AudioOffsetMs (ritardo audio + input): di quanto il giocatore sente il suono "in ritardo". Sposta giudizio e note.
//- VideoOffsetMs (ritardo video + input): di quanto il giocatore vede l'immagine "in ritardo". Sposta solo il disegno delle note.
//vengono passati al RhythmDirector a ogni inizio canzone (GameloopManager.StartGame)
public static class LatencySettings{

    //intervallo asimmetrico: un ritardo reale è sempre positivo (il suono e l'immagine arrivano DOPO) e con il Bluetooth
    //può superare i 400 ms; i valori negativi servono solo per piccole correzioni (es. giocatore che tende ad anticipare)
    public const float MinOffsetMs = -300f;
    public const float MaxOffsetMs = 750f;

    private const string AudioOffsetKey = "Latency_AudioOffsetMs";
    private const string VideoOffsetKey = "Latency_VideoOffsetMs";

    public static float AudioOffsetMs{
        get => PlayerPrefs.GetFloat(AudioOffsetKey, 0f);
        set => PlayerPrefs.SetFloat(AudioOffsetKey, Clamp(value));
    }

    public static float VideoOffsetMs{
        get => PlayerPrefs.GetFloat(VideoOffsetKey, 0f);
        set => PlayerPrefs.SetFloat(VideoOffsetKey, Clamp(value));
    }

    //i valori vengono arrotondati al millisecondo
    private static float Clamp(float value){
        return Mathf.Round(Mathf.Clamp(value, MinOffsetMs, MaxOffsetMs));
    }
}
