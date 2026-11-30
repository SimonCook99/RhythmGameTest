using System;
using Dypsloom.RhythmTimeline.Core.Managers;
using UnityEngine;

public class ScrollSpeedManager : MonoBehaviour{

    [SerializeField] private RhythmDirector rhythmDirector;

    void Start(){
        CardManagerUI.Instance.OnPlayerCardsListModified += HandleScrollSpeed;
    }

    public void HandleScrollSpeed(object sender, CardManagerUI.CardChosenEventArgs e){
        //float newScrollSpeed;

        switch(e.chosenCard.downgrade.Name){
            case "Scrollspeed+ I":
                Debug.Log("Scroll Speed I chosen, increasing note speed by 10%");
                rhythmDirector.SetNoteSpeed(rhythmDirector.GetNoteSpeed() * 1.1f); //aumento la velocità del 10%
                break;
            case "Scrollspeed+ II":
                Debug.Log("Scroll Speed II chosen, increasing note speed by 30%");
                rhythmDirector.SetNoteSpeed(rhythmDirector.GetNoteSpeed() * 1.15f); //moltiplico per 1.15 perchè ho considerato l'1.1 precedente, quindi circa il 30% della velocità iniziale
                break;
            case "Scrollspeed+ III":
                Debug.Log("Scroll Speed III chosen, increasing note speed by 50%");
                rhythmDirector.SetNoteSpeed(rhythmDirector.GetNoteSpeed() * 1.15f); //stesso discorso, 1.1*1.15*1.15 è circa il 50% della velocità iniziale (anche se il valore non sarà preciso dato che sono valori concatenate)
                break;
            default:
                Debug.Log("Il downgrade scelto non è di tipo scroll speed");
                //se il downgrade non è un aumento di velocità, non faccio nulla
                break;
        }

        
    }

    private void OnDestroy(){
        if(CardManagerUI.Instance != null){
            CardManagerUI.Instance.OnPlayerCardsListModified -= HandleScrollSpeed;
        }
    }
}
