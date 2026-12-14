using System;
using UnityEngine;
using UnityEngine.Audio;

//canali di volume regolabili dal giocatore, collegati ai parametri esposti del Main Mixer
public enum VolumeChannel{
    Master,
    Music,
    Sfx
}

public class AudioManager : MonoBehaviour{

    [SerializeField] private AudioClip cardAppearanceSound;
    [SerializeField] private AudioClip cardClickSound;
    [SerializeField] private AudioClip difficultySettingsClickSound;
    [SerializeField] private AudioClip euphoriaReadySound;
    [SerializeField] private AudioClip euphoriaActivatedSound;
    [SerializeField] private AudioClip maxErrorLimitIncreasedSound;
    [SerializeField] private AudioClip bossWarningSound;
    [SerializeField] private AudioClip bossDefeatedSound;

    [SerializeField] private AudioMixer mainMixer;
    [Tooltip("Gruppo del mixer per gli SFX. Se vuoto, viene cercato il gruppo \"SFX\" nel Main Mixer.")]
    [SerializeField] private AudioMixerGroup sfxGroup;

    [Header("Volumi dei singoli SFX (moltiplicano il volume del gruppo SFX del mixer)")]
    [Range(0f, 1f)] [SerializeField] private float bossWarningVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float errorSoundVolume = 0.6f;

    [Header("Suono errori (downgrade Max Error Limit)")]
    [Tooltip("Tempo minimo tra due suoni di errore, per evitare che si accavallino durante una serie di errori.")]
    [SerializeField] private float errorSoundMinInterval = 0.08f;
    [Tooltip("Variazione casuale del pitch (+/-) a ogni errore, per rendere meno ripetitivo il suono.")]
    [SerializeField] private float errorPitchRandomRange = 0.03f;
    [Tooltip("Pitch raggiunto quando il contatore degli errori arriva al limite massimo (parte da 1).")]
    [SerializeField] private float errorPitchAtLimit = 1.25f;

    public static AudioManager Instance {get; private set;}

    private AudioSource musicSource; //musica del menù, già presente sul GameObject
    private AudioSource sfxSource; //sorgente 2D condivisa da tutti gli SFX
    private AudioSource errorSource; //sorgente 2D dedicata agli errori, perché il suo pitch cambia a ogni errore

    private float lastErrorSoundTime = -1f;
    private float errorRatio = 0f; //rapporto errori attuali / limite massimo (0 = nessun errore, 1 = limite raggiunto)

    //VOLUMI DEL GIOCATORE: nomi dei parametri esposti nel mixer e chiavi dei PlayerPrefs, nello stesso ordine di VolumeChannel
    private static readonly string[] MixerVolumeParameters = { "MasterVolume", "MusicVolume", "SFXVolume" };
    private static readonly string[] VolumePrefsKeys = { "Volume_Master", "Volume_Music", "Volume_Sfx" };
    private const float MinVolumeDb = -80f; //volume del mixer corrispondente al silenzio

    private readonly float[] channelVolumes = { 1f, 1f, 1f }; //valori dei cursori, da 0 a 1 (1 = livello impostato nel mixer)
    private readonly float[] channelBaseDb = { 0f, 0f, 0f }; //livello di ogni canale nel mixer, letto in Start
    private bool mixerReady = false; //SetFloat funziona solo da Start in poi

    //livello di partenza di ogni canale, letto dal mixer UNA SOLA VOLTA per sessione (static: sopravvive al ricaricamento della scena).
    //il mixer è un asset e conserva i valori impostati da codice: rileggendolo dopo "Back to main menu" si otteneva il volume
    //del giocatore al posto del livello originale (con il master a 0 la base diventava -80 dB e il volume non tornava più)
    private static float[] mixerBaseDb;

    private void Awake(){
        if(Instance != null && Instance != this){
            Debug.LogError("C'è più di un AudioManager nella scena: questo viene disattivato.", gameObject);
            enabled = false;
            return;
        }
        Instance = this;

        //prendo la sorgente della musica PRIMA di aggiungere quelle degli SFX, così GetComponent non le confonde
        musicSource = GetComponent<AudioSource>();

        if(sfxGroup == null && mainMixer != null){
            AudioMixerGroup[] groups = mainMixer.FindMatchingGroups("SFX");
            if(groups.Length > 0){
                sfxGroup = groups[0];
            }
        }

        sfxSource = CreateSfxSource();
        errorSource = CreateSfxSource();

        //leggo subito i volumi salvati (senza applicarli), così il pannello delle opzioni li trova già pronti nel suo Start
        for(int i = 0; i < channelVolumes.Length; i++){
            channelVolumes[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePrefsKeys[i], 1f));
        }
    }

    //crea una sorgente 2D collegata al gruppo SFX del mixer
    private AudioSource CreateSfxSource(){
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; //2D: il volume non dipende dalla distanza dalla camera
        source.outputAudioMixerGroup = sfxGroup;
        return source;
    }

    private void Start(){

        UIManager.Instance.OnEuphoriaReady += PlayEuphoriaReadySound;
        UIManager.Instance.OnRunStarted += StopAmbientMusic;

        GameloopManager.Instance.OnBossLevelStarting += PlayBossWarningSound;
        GameloopManager.Instance.OnBossDefeated += PlayBossDefeatedSound;
        GameloopManager.Instance.OnLevelCompleted += PlayCardAppearanceSound;

        EuphoriaManager.Instance.OnEuphoriaActivated += PlayEuphoriaActivatedSound;

        ErrorManager.Instance.OnErrorRegistered += PlayMaxErrorLimitSound;
        ErrorManager.Instance.OnErrorCountChanged += UpdateErrorRatio;

        CardManagerUI.Instance.OnCardChosen += PlayCardClickSound;

        DifficultySettingsPanelUI.Instance.OnDifficultySelected += PlayDifficultySettingsSound;

        //in caso di back to menù dalla schermata di pausa, mi assicuro che al ricaricamento della scena, l'audio riprenda normalmente alla schermata iniziale
        AudioListener.pause = false;

        InitializeMixerVolumes();
    }

    //legge il livello di ogni canale impostato nel mixer e ci applica sopra i volumi del giocatore.
    //va fatto in Start: in Awake Unity ignora SetFloat sui mixer
    private void InitializeMixerVolumes(){
        if(mainMixer == null) return;

        //primo avvio della sessione: il mixer non è ancora stato toccato, quindi i valori letti sono quelli originali
        if(mixerBaseDb == null){
            mixerBaseDb = new float[MixerVolumeParameters.Length];
            for(int i = 0; i < MixerVolumeParameters.Length; i++){
                if(mainMixer.GetFloat(MixerVolumeParameters[i], out float baseDb)){
                    mixerBaseDb[i] = baseDb;
                }else{
                    Debug.LogWarning("Parametro \"" + MixerVolumeParameters[i] + "\" non trovato tra quelli esposti nel Main Mixer.");
                }
            }
        }

        for(int i = 0; i < MixerVolumeParameters.Length; i++){
            channelBaseDb[i] = mixerBaseDb[i];
        }

        mixerReady = true;

        for(int i = 0; i < channelVolumes.Length; i++){
            ApplyVolume(i);
        }
    }

    //valore del cursore (0-1) per il canale richiesto
    public float GetVolume(VolumeChannel channel){
        return channelVolumes[(int)channel];
    }

    //imposta il volume di un canale (0 = silenzio, 1 = livello del mixer) e lo memorizza nei PlayerPrefs.
    //il salvataggio su disco (PlayerPrefs.Save) viene fatto alla chiusura del pannello delle opzioni
    public void SetVolume(VolumeChannel channel, float value){
        int i = (int)channel;
        channelVolumes[i] = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(VolumePrefsKeys[i], channelVolumes[i]);
        ApplyVolume(i);
    }

    private void ApplyVolume(int i){
        if(!mixerReady) return;
        mainMixer.SetFloat(MixerVolumeParameters[i], channelBaseDb[i] + LinearToDecibel(channelVolumes[i]));
    }

    //il volume si percepisce in modo logaritmico: 1 = 0 dB, 0.5 = circa -6 dB, 0.25 = circa -12 dB, 0 = silenzio
    private static float LinearToDecibel(float value){
        if(value <= 0.0001f) return MinVolumeDb;
        return Mathf.Max(MinVolumeDb, 20f * Mathf.Log10(value));
    }

    //tutti gli SFX passano da qui
    private void PlaySfx(AudioClip clip, float volume = 1f){
        if(clip == null) return;
        sfxSource.PlayOneShot(clip, volume);
    }

    private void PlayDifficultySettingsSound(object sender, EventArgs e){
        PlaySfx(difficultySettingsClickSound);
    }

    private void PlayBossDefeatedSound(object sender, EventArgs e){
        PlaySfx(bossDefeatedSound);
    }

    private void PlayBossWarningSound(object sender, EventArgs e){
        PlaySfx(bossWarningSound, bossWarningVolume);
    }

    private void PlayCardClickSound(object sender, EventArgs e){
        PlaySfx(cardClickSound);
    }

    //salva solo il rapporto errori/limite, usato per alzare il pitch del suono di errore man mano che ci si avvicina al limite
    private void UpdateErrorRatio(int errorCounter, float errorLimit){
        errorRatio = errorLimit > 0 ? Mathf.Clamp01(errorCounter / errorLimit) : 0f;
    }

    private void PlayMaxErrorLimitSound(object sender, EventArgs e){
        if(maxErrorLimitIncreasedSound == null) return;

        //evito che più errori ravvicinati si sovrappongano
        if(lastErrorSoundTime >= 0f && Time.unscaledTime - lastErrorSoundTime < errorSoundMinInterval) return;
        lastErrorSoundTime = Time.unscaledTime;

        float pitch = Mathf.Lerp(1f, errorPitchAtLimit, errorRatio);
        pitch += UnityEngine.Random.Range(-errorPitchRandomRange, errorPitchRandomRange);

        errorSource.pitch = pitch;
        errorSource.PlayOneShot(maxErrorLimitIncreasedSound, errorSoundVolume);
    }

    private void PlayEuphoriaActivatedSound(object sender, EventArgs e){
        PlaySfx(euphoriaActivatedSound);
    }

    private void StopAmbientMusic(object sender, EventArgs e){
        musicSource.Stop();
    }

    //usato dai test di calibrazione: mette in pausa la musica del menù e poi la fa ripartire dal punto in cui era
    public void SetMenuMusicPaused(bool paused){
        if(musicSource == null) return;

        if(paused){
            musicSource.Pause();
        }else{
            musicSource.UnPause();
        }
    }

    private void PlayCardAppearanceSound(object sender, EventArgs e){
        PlaySfx(cardAppearanceSound);
    }

    private void PlayEuphoriaReadySound(object sender, EventArgs e){
        PlaySfx(euphoriaReadySound);
    }

    void OnDestroy(){
        if(Instance == this) Instance = null;

        //durante il cambio scena gli altri manager possono essere già stati distrutti (e la loro Instance azzerata)
        if(UIManager.Instance != null){
            UIManager.Instance.OnEuphoriaReady -= PlayEuphoriaReadySound;
            UIManager.Instance.OnRunStarted -= StopAmbientMusic;
        }

        if(GameloopManager.Instance != null){
            GameloopManager.Instance.OnBossLevelStarting -= PlayBossWarningSound;
            GameloopManager.Instance.OnBossDefeated -= PlayBossDefeatedSound;
            GameloopManager.Instance.OnLevelCompleted -= PlayCardAppearanceSound;
        }

        if(EuphoriaManager.Instance != null){
            EuphoriaManager.Instance.OnEuphoriaActivated -= PlayEuphoriaActivatedSound;
        }

        if(ErrorManager.Instance != null){
            ErrorManager.Instance.OnErrorRegistered -= PlayMaxErrorLimitSound;
            ErrorManager.Instance.OnErrorCountChanged -= UpdateErrorRatio;
        }

        if(CardManagerUI.Instance != null){
            CardManagerUI.Instance.OnCardChosen -= PlayCardClickSound;
        }

        if(DifficultySettingsPanelUI.Instance != null){
            DifficultySettingsPanelUI.Instance.OnDifficultySelected -= PlayDifficultySettingsSound;
        }
    }
}
