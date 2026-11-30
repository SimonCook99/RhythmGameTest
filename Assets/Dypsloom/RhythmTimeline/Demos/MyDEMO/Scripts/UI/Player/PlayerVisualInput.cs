using System;
using Dypsloom.RhythmTimeline.Core.Input;
using UnityEngine;

[Serializable]
public class InputVisual{
    public GameObject gameObjectInput;
    public SpriteRenderer inputSpriterenderer;
    public Sprite defaultSprite;
    public Sprite pressedSprite;
}

public class PlayerVisualInput : MonoBehaviour{

    //lista degli input visivi
    [SerializeField] private InputVisual[] inputsVisuals;


    //riferimento allo script di rhythmInputManager per vedere gli input della variabile TrackInput e gestire le visuals dinamicamente
    [SerializeField] private RhythmInputManager rhythmInputManager;
    private SimpleInputActionKey[] trackInputsArray;

    private Vector3[] defaultScales; //scala iniziale di ogni input, usata come valore assoluto di riferimento
    private bool visualsReset = true; //evita di reimpostare le visuals a ogni frame quando non si è in Playing

    private void Awake(){
        trackInputsArray = rhythmInputManager.GetInputs();

        defaultScales = new Vector3[inputsVisuals.Length];
        for(int i = 0; i < inputsVisuals.Length; i++){
            defaultScales[i] = inputsVisuals[i].inputSpriterenderer.transform.localScale;
        }
    }


    private void Update(){
        if(GameloopManager.Instance.GetState() != GameloopManager.State.Playing){
            //fuori dal Playing (pausa, scelta carte...) un rilascio andrebbe perso: riporto tutti gli input allo stato di default
            if(!visualsReset){
                ResetAllVisuals();
            }
            return;
        }

        //primo frame di gioco dopo pausa o scelta carte: i tasti ancora tenuti premuti tornano visivamente "premuti"
        if(visualsReset){
            SyncWithHeldKeys();
            visualsReset = false;
        }

        CheckIfPressedInput();
    }

    private void SyncWithHeldKeys(){
        for(int i = 0; i < trackInputsArray.Length && i < inputsVisuals.Length; i++){
            if(trackInputsArray[i].GetInput()){
                SetPressedVisual(i);
            }
        }
    }

    private void SetPressedVisual(int i){
        inputsVisuals[i].inputSpriterenderer.sprite = inputsVisuals[i].pressedSprite;
        inputsVisuals[i].inputSpriterenderer.transform.localScale = defaultScales[i] + Vector3.one;
    }

    private void CheckIfPressedInput(){

        //trackInputsArray tiene traccia degli input di rhythmInputManager, e agisce tramite i metodi GeiInputDown e GetInputUp dello script SimpleInputActionKey
        for(int i = 0; i < trackInputsArray.Length; i++){
            if(trackInputsArray[i].GetInputDown()){
                SetPressedVisual(i);
            }

            if(trackInputsArray[i].GetInputUp()){
                SetDefaultVisual(i);
            }
        }
    }

    private void ResetAllVisuals(){
        for(int i = 0; i < inputsVisuals.Length; i++){
            SetDefaultVisual(i);
        }
        visualsReset = true;
    }

    private void SetDefaultVisual(int i){
        inputsVisuals[i].inputSpriterenderer.sprite = inputsVisuals[i].defaultSprite;
        inputsVisuals[i].inputSpriterenderer.transform.localScale = defaultScales[i];
    }
}
