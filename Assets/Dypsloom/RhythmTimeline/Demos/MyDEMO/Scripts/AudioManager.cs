using System;
using UnityEngine;
using UnityEngine.Audio;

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
    [Range(0f, 1f)] [SerializeField] private float errorSoundVolume = 0.5f;

    [Header("Suono errori (downgrade Max Error Limit)")]
    [Tooltip("Tempo minimo tra due suoni di errore, per evitare che si accavallino durante una serie di errori.")]
    [SerializeField] private float errorSoundMinInterval = 0.08f;
    [Tooltip("Variazione casuale del pitch (+/-) a ogni errore, per rendere meno ripetitivo il suono.")]
    [SerializeField] private float errorPitchRandomRange = 0.03f;
    [Tooltip("Pitch raggiunto quando il contatore degli errori arriva al limite massimo (parte da 1).")]
    [SerializeField] private float errorPitchAtLimit = 1.25f;

    public static AudioManager instance;

    private AudioSource musicSource; //musica del menù, già presente sul GameObject
    private AudioSource sfxSource; //sorgente 2D condivisa da tutti gli SFX
    private AudioSource errorSource; //sorgente 2D dedicata agli errori, perché il suo pitch cambia a ogni errore

    private float lastErrorSoundTime = -1f;
    private float errorRatio = 0f; //rapporto errori attuali / limite massimo (0 = nessun errore, 1 = limite raggiunto)

    private void Awake(){
        instance = this;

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

        UIManager.Instance.OnEuphoriaReadySound += PlayEuphoriaReadySound;
        UIManager.Instance.OnStopMenuSound += StopAmbientMusic;
        UIManager.Instance.OnBossWarningSound += PlayBossWarningSound;
        UIManager.Instance.OnBossDefeatedSound += PlayBossDefeatedSound;

        GameloopManager.Instance.OnCardsAppearSound += PlayCardAppearanceSound;
        GameloopManager.Instance.OnEuphoriaActivatedSound += PlayEuphoriaActivatedSound;
        GameloopManager.Instance.OnIncreasedMaxErrorLimitSound += PlayMaxErrorLimitSound;
        GameloopManager.Instance.OnUpdateErrorLimitUI += UpdateErrorRatio;

        CardManagerUI.Instance.OnCardClickSound += PlayCardClickSound;

        DifficultySettingsPanelUI.instance.OnDifficultySelectedAudio += PlayDifficultySettingsSound;

        //in caso di back to menù dalla schermata di pausa, mi assicuro che al ricaricamento della scena, l'audio riprenda normalmente alla schermata iniziale
        AudioListener.pause = false;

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

    private void PlayCardAppearanceSound(object sender, EventArgs e){
        PlaySfx(cardAppearanceSound);
    }

    private void PlayEuphoriaReadySound(object sender, EventArgs e){
        PlaySfx(euphoriaReadySound);
    }

    void OnDestroy(){
        UIManager.Instance.OnEuphoriaReadySound -= PlayEuphoriaReadySound;
        UIManager.Instance.OnStopMenuSound -= StopAmbientMusic;
        UIManager.Instance.OnBossWarningSound -= PlayBossWarningSound;
        UIManager.Instance.OnBossDefeatedSound -= PlayBossDefeatedSound;

        GameloopManager.Instance.OnCardsAppearSound -= PlayCardAppearanceSound;
        GameloopManager.Instance.OnEuphoriaActivatedSound -= PlayEuphoriaActivatedSound;
        GameloopManager.Instance.OnIncreasedMaxErrorLimitSound -= PlayMaxErrorLimitSound;
        GameloopManager.Instance.OnUpdateErrorLimitUI -= UpdateErrorRatio;

        CardManagerUI.Instance.OnCardClickSound -= PlayCardClickSound;

        DifficultySettingsPanelUI.instance.OnDifficultySelectedAudio -= PlayDifficultySettingsSound;
    }
}
