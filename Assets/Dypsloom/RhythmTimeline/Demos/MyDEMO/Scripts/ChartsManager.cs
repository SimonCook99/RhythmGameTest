using System.Collections.Generic;
using Dypsloom.RhythmTimeline.Core;
using UnityEngine;

public class ChartsManager : MonoBehaviour{

    [SerializeField] private List<RhythmTimelineAsset> easySongChartsList; //easy charts
    [SerializeField] private List<RhythmTimelineAsset> easyBossChartsList; //easy boss charts

    [SerializeField] private List<RhythmTimelineAsset> normalSongChartsList; //normal charts
    [SerializeField] private List<RhythmTimelineAsset> normalBossChartsList; //normal boss charts

    [SerializeField] private List<RhythmTimelineAsset> hardSongChartsList; //hard charts
    [SerializeField] private List<RhythmTimelineAsset> hardBossChartsList; //hard boss charts

    public static ChartsManager Instance { get; private set; }

    private void Awake(){
        if(Instance != null && Instance != this){
            Debug.LogError("C'è più di un ChartsManager nella scena: questo viene disattivato.", gameObject);
            enabled = false;
            return;
        }
        Instance = this;
    }

    private void OnDestroy(){
        if(Instance == this) Instance = null;
    }


    //questa funzione viene richiamata dal gameloopmanager in changeDifficulty per prendere dinamicamente i chart
    public (List<RhythmTimelineAsset>, List<RhythmTimelineAsset>) GetChartsList (int difficulty){
        switch (difficulty){

            case 0:
            case 1: //stesso chart per chill e easy
                return (easySongChartsList, easyBossChartsList);
            case 2:
                return (normalSongChartsList, normalBossChartsList);
            case 3:
                return (hardSongChartsList, hardBossChartsList);
            default:
                return (easySongChartsList, easyBossChartsList);
        }
    }

}
