using Dypsloom.RhythmTimeline.Core.Managers;
using UnityEngine;


//questo script gestisce le animazioni visive del gioco, con funzioni gestite tramite signal all'interno delle timeline di specifici brani
public class VisualAnimationsManager : MonoBehaviour{
    
    [SerializeField] private RhythmDirector rhythmDirector;

    [SerializeField] private Animator playerAnimator;

    //velocità delle note prima del primo signal di cambio velocità (-1 = nessun cambio in corso)
    private float speedBeforeSignals = -1f;

    void Start(){
        //se la canzone si ferma (fine, game over, skip) prima del signal di reset, la velocità torna comunque a quella di partenza
        rhythmDirector.PlayableDirector.stopped += ResetSpeedOnSongStopped;
    }

    private void OnDestroy(){
        if(rhythmDirector != null && rhythmDirector.PlayableDirector != null){
            rhythmDirector.PlayableDirector.stopped -= ResetSpeedOnSongStopped;
        }
    }

    private void ResetSpeedOnSongStopped(UnityEngine.Playables.PlayableDirector director){
        ResetSpeedSignal();
    }

    //funziona che verrà chiamata dal signal che aumenterà la velocità del 20% in momenti specifici della canzone
    public void IncreaseSpeedSignal(){
        SaveBaseSpeed();
        rhythmDirector.SetNoteSpeed(rhythmDirector.GetNoteSpeed() * 1.2f);
    }

    public void DecreaseSpeedSignal(){
        SaveBaseSpeed();
        rhythmDirector.SetNoteSpeed(rhythmDirector.GetNoteSpeed() / 1.2f);
    }


    //funziona che verrà chiamata dal signal che resetterà la velocità al valore iniziale
    public void ResetSpeedSignal(){
        if(speedBeforeSignals < 0) return; //nessun cambio di velocità da annullare

        rhythmDirector.SetNoteSpeed(speedBeforeSignals);
        speedBeforeSignals = -1f;
    }

    //salva la velocità solo al primo cambio, così più signal consecutivi tornano tutti alla stessa base
    //(la base include già gli eventuali bonus delle carte Scrollspeed)
    private void SaveBaseSpeed(){
        if(speedBeforeSignals < 0){
            speedBeforeSignals = rhythmDirector.GetNoteSpeed();
        }
    }

    public void InputMovingSignal(){
        playerAnimator.SetTrigger("TriggerMove");
    }

}
