using System;
using Dypsloom.RhythmTimeline.Core.Managers;
using UnityEngine;

public class ScrollSpeedManager : MonoBehaviour{

    [SerializeField] private RhythmDirector rhythmDirector;

    void Start(){
        CardManagerUI.Instance.OnCardChosen += HandleScrollSpeed;
    }

    public void HandleScrollSpeed(object sender, CardManagerUI.CardChosenEventArgs e){
        CardDowngradeSO downgrade = e.chosenCard.downgrade;
        if(downgrade.effect != DowngradeEffect.ScrollSpeed) return; //il downgrade scelto non cambia la velocità

        //ogni livello si applica sopra quello precedente (la velocità viene moltiplicata di nuovo)
        switch(downgrade.level){
            case 1:
                Debug.Log("Scroll Speed I chosen, increasing note speed by 10%");
                rhythmDirector.SetNoteSpeed(rhythmDirector.GetNoteSpeed() * 1.1f); //aumento la velocità del 10%
                break;
            case 2:
                Debug.Log("Scroll Speed II chosen, increasing note speed by 30%");
                rhythmDirector.SetNoteSpeed(rhythmDirector.GetNoteSpeed() * 1.15f); //moltiplico per 1.15 perchè ho considerato l'1.1 precedente, quindi circa il 30% della velocità iniziale
                break;
            case 3:
                Debug.Log("Scroll Speed III chosen, increasing note speed by 50%");
                rhythmDirector.SetNoteSpeed(rhythmDirector.GetNoteSpeed() * 1.15f); //stesso discorso, 1.1*1.15*1.15 è circa il 50% della velocità iniziale (anche se il valore non sarà preciso dato che sono valori concatenate)
                break;
            default:
                Debug.LogWarning("Scrollspeed con livello " + downgrade.level + " non previsto: " + downgrade.name, downgrade);
                break;
        }

        
    }

    private void OnDestroy(){
        if(CardManagerUI.Instance != null){
            CardManagerUI.Instance.OnCardChosen -= HandleScrollSpeed;
        }
    }
}
