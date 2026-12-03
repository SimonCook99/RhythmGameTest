using System;
using UnityEngine;
using UnityEngine.InputSystem;

//upgrade Euphoria: la barra si riempie in 20 secondi di gioco, poi con Spazio il moltiplicatore raddoppia per 7 secondi.
//qui ci sono solo i timer e l'attivazione: il raddoppio vero lo applica MultiplierManager, che legge IsActive
//(prima di C7 era dentro GameloopManager)
public class EuphoriaManager : MonoBehaviour{

    public event EventHandler OnEuphoriaAcquired; //il giocatore ha preso l'upgrade Euphoria (UIManager: mostra la barra)
    public event Action<float> OnEuphoriaMeterChanged; //riempimento della barra di Euphoria, da 0 a 1 (UIManager)
    public event EventHandler OnEuphoriaActivated; //il giocatore ha attivato Euphoria (MultiplierManager: raddoppia; AudioManager: suono)
    public event EventHandler OnEuphoriaEnded; //l'effetto di Euphoria è finito, o è stato annullato a inizio livello (MultiplierManager: torna normale)

    private const float DurationMax = 7f; //durata dell'effetto di Euphoria attiva
    private const float CooldownMax = 20f; //secondi di gioco prima di poterla attivare

    [SerializeField] private float duration = DurationMax; //contatore della durata, scende da 7 a 0 quando è attiva
    [SerializeField] private float cooldown = CooldownMax; //contatore della ricarica, scende da 20 a 0

    private bool hasEuphoria; //il giocatore ha l'upgrade (aggiornato a ogni inizio livello)
    private bool acquiredNotified; //OnEuphoriaAcquired viene lanciato una volta sola, al primo livello con la carta

    public bool IsActive {get; private set;} //letta da MultiplierManager (raddoppio) e MultiplierBarUI (colore della barra)

    public static EuphoriaManager Instance {get; private set;}

    private void Awake(){
        if(Instance != null && Instance != this){
            Debug.LogError("C'è più di un EuphoriaManager nella scena: questo viene disattivato.", gameObject);
            enabled = false;
            return;
        }
        Instance = this;
    }

    private void Start(){
        GameloopManager.Instance.OnLevelStarted += HandleLevelStarted;
    }

    private void OnDestroy(){
        if(Instance == this) Instance = null;

        if(GameloopManager.Instance != null){
            GameloopManager.Instance.OnLevelStarted -= HandleLevelStarted;
        }
    }

    //a ogni livello la barra riparte vuota; se il giocatore ha appena preso la carta, la UI mostra la barra
    private void HandleLevelStarted(object sender, EventArgs e){
        hasEuphoria = Player.Instance.HasEffect(UpgradeEffect.Euphoria);

        duration = DurationMax;
        cooldown = CooldownMax;

        //se la canzone precedente è finita con Euphoria attiva, la spengo: MultiplierManager ricalcola senza il raddoppio
        if(IsActive){
            IsActive = false;
            OnEuphoriaEnded?.Invoke(this, EventArgs.Empty);
        }

        if(hasEuphoria && !acquiredNotified){
            acquiredNotified = true;
            OnEuphoriaAcquired?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Update(){
        //i timer vanno avanti solo durante la canzone (non in pausa, nel menu o durante la scelta delle carte)
        if(!hasEuphoria || GameloopManager.Instance.GetState() != GameloopManager.State.Playing) return;

        //ricarica: la barra sale piano piano da 0 a 1
        if(cooldown > 0){
            cooldown -= Time.deltaTime;
            OnEuphoriaMeterChanged?.Invoke(1 - (cooldown / CooldownMax));
        }

        //effetto attivo: la barra scende da 1 a 0, poi tutto torna normale e riparte la ricarica
        if(IsActive){
            duration -= Time.deltaTime;
            OnEuphoriaMeterChanged?.Invoke(duration / DurationMax);

            if(duration <= 0){
                IsActive = false;
                duration = DurationMax;
                cooldown = CooldownMax;
                OnEuphoriaEnded?.Invoke(this, EventArgs.Empty);
                Debug.Log("Euphoria finita, moltiplicatore reimpostato!");
            }
        }

        //attivazione con Spazio, solo a barra piena
        if(Keyboard.current.spaceKey.wasPressedThisFrame && cooldown <= 0 && !IsActive){
            IsActive = true;
            OnEuphoriaActivated?.Invoke(this, EventArgs.Empty);
            Debug.Log("Euphoria attivata, moltiplicatore raddoppiato!");
        }
    }
}
