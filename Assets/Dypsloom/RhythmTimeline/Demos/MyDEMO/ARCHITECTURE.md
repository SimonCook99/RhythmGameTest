# Architettura di MyDEMO

Come è organizzato il codice del gioco: chi fa cosa, come si parlano i componenti e quali regole seguire quando si aggiunge qualcosa.
**Da tenere aggiornato** a ogni modifica strutturale: un nuovo manager, uno spostamento di responsabilità, un nuovo tipo di dato. Lo storico delle modifiche è in fondo.

Documenti collegati, nella stessa cartella:
- [`EVENTS.md`](EVENTS.md): tutti gli eventi, chi li lancia e chi li ascolta;
- [`DYPSLOOM_EDITS.md`](DYPSLOOM_EDITS.md): le modifiche fatte al codice dell'asset Dypsloom (fuori da git).

---

## 1. Lo schema: regista + specialisti

```
                 ┌──────────────── GameloopManager (regista) ────────────────┐
                 │  stati, livelli, canzoni, vittoria/sconfitta, pausa       │
                 └───┬──────────── OnLevelStarted ─────────────┬─────────────┘
                     ▼                    ▼                    ▼
           MultiplierManager      EuphoriaManager        ErrorManager      CardPoolManager
                     │                    │                    │ OnErrorLimitReached ─► GameloopManager
                     ▼                    ▼                    ▼
                  eventi  ───────►  UIManager / AudioManager / MultiplierBarUI  (ascoltano e basta)
```

Il codice è diviso in **livelli**, ognuno con un compito preciso:

| Livello | Cosa fa | Chi ne fa parte |
|---|---|---|
| **Regista** | decide *quando* succedono le cose: inizio partita e livello, vittoria, sconfitta, pausa | `GameloopManager` |
| **Specialisti** | sanno fare *una* cosa del gameplay e reagiscono agli eventi del regista | `MultiplierManager`, `EuphoriaManager`, `ErrorManager`, `CardPoolManager`, `ScoreChainbuffManager`, `ScrollSpeedManager`, `VisualAnimationsManager`, `Player` |
| **Presentazione** | mostrano e suonano: ascoltano gli eventi, non decidono nulla sul gioco | `UIManager`, i pannelli `*UI`, `MultiplierBarUI`, `AudioManager` |
| **Dati** | asset di progetto letti dal codice, mai modificati durante la partita | `DifficultyConfigSO`, `CardUpgradeSO`, `CardDowngradeSO` |
| **Impostazioni del giocatore** | scelte salvate nei PlayerPrefs, valide tra una sessione e l'altra | `DifficultySettings`, `VfxSettings`, `LatencySettings`, volumi in `AudioManager` |
| **Motore ritmico (Dypsloom)** | timeline, note, input, punteggio di base | `RhythmDirector`, `ScoreManager`, `RhythmInputManager`, `Note`/`HoldNote` |

**Direzione delle dipendenze:** la presentazione conosce il gameplay, il gameplay non conosce la presentazione.
L'unica eccezione voluta sono gli **input del giocatore** che passano dalla UI: il pulsante Start (`UIManager.OnRunStarted`), la fine del countdown di ripresa (`PausePanelUI.OnResumeCountdownFinished`) e la carta scelta (`CardManagerUI.OnCardChosen`).

---

## 2. I componenti

### Regista

**`GameloopManager`**, su `Managers`.
- Stati del gioco (`Menu`, `Playing`, `Pause`, `ChoosingCard`) e flusso della partita: `StartRun` → `StartGame` (un livello) → `VictoryCheck` → `NextLevel`.
- Difficoltà: la lista `difficultyConfigs` e `CurrentDifficulty`, letta da `DifficultySettings`.
- Scelta delle canzoni (normali e boss) e VFX: con VFX off scollega le Signal Track prima del `Play`.
- Pausa (`PauseGame`, collegato anche al pulsante di pausa nella scena) e ripresa.
- Debug: tasto P sulle difficoltà con `canSkipSongs`.

### Specialisti del gameplay

Sono tutti su `Managers`.

| Componente | Responsabilità | Ascolta | Lancia |
|---|---|---|---|
| `MultiplierManager` | unico punto in cui si imposta il moltiplicatore: soglie di chain, X2 Base, X6, Harder Multiplier, raddoppio di Euphoria | `ScoreManager.OnNoteScore`, `OnLevelStarted`, `OnEuphoriaActivated/Ended` | `OnMultiplierChanged` |
| `EuphoriaManager` | timer di ricarica e durata, tasto Spazio, `IsActive` | `OnLevelStarted` | `OnEuphoriaAcquired`, `OnEuphoriaMeterChanged`, `OnEuphoriaActivated`, `OnEuphoriaEnded` |
| `ErrorManager` | Double Error (penalità doppia), Max Error Limit (contatore e limite) | `ScoreManager.OnNoteScore`, `OnLevelStarted` | `OnMaxErrorLimitAcquired`, `OnErrorCountChanged`, `OnErrorRegistered`, `OnErrorLimitReached` |
| `CardPoolManager` | liste di partenza delle carte, pool, creazione delle 3 carte, avanzamento con `nextLevel` | (chiamato da GameloopManager) | — |
| `ScoreChainbuffManager` | bonus Chain Buff ogni 20 note, in base al livello posseduto | `ScoreManager.OnContinueChain` | `OnChainBuffActivated` |
| `ScrollSpeedManager` | aumento della velocità delle note con Scrollspeed+ | `CardManagerUI.OnCardChosen` | — |
| `VisualAnimationsManager` | funzioni chiamate dai Signal delle timeline (velocità, animazione dei tasti) | SignalReceiver di `Managers` | — |
| `Player` | carte possedute: `HasEffect`, `GetEffectLevel`, `GetCardsList` | `OnCardChosen`, `OnRunEnded` | — |

Altre classi del gameplay:
- **`ProgressiveHoldNote`** (`Scripts/Notes/`): hold note con punteggio progressivo in stile Guitar Hero, sottoclasse di `HoldNote` di Dypsloom.
- **`Card`**: normale classe C#, la coppia upgrade + downgrade proposta a fine livello.

### Presentazione

- **`UIManager`**: pannelli principali (start, difficoltà, opzioni, carte, game over, boss, congratulazioni), obiettivo di punteggio, barra di Euphoria, contatore degli errori. Lancia `OnRunStarted`, `OnBossWarningFinished` e `OnEuphoriaReady`.
- **Pannelli**:
  - `DifficultySettingsPanelUI` e `DifficultySettingsButtonUI`: difficoltà e spunta VFX;
  - `CardManagerUI`: le 3 carte, con `OnCardChosen`;
  - `PausePanelUI`: pausa e countdown;
  - `YourCardsPanelUI`;
  - `BossWarningPanelUI`;
  - `MultiplierBarUI`.
- **Opzioni**: `OptionsPanelUI` gestisce le schede. Ogni scheda ha il suo script:
  - `AudioSettingsUI`;
  - `ControlsSettingsUI` (remapping con scambio dei tasti);
  - `CalibrationSettingsUI` + `LatencyCalibrationTest`.
- **`PlayerVisualInput`**: sprite dei tasti premuti.
- **`AudioManager`**: musica del menu, effetti sonori, volumi (Main Mixer: Master → Music / SFX).
- **`CanvasGroupExtensions`**: `Show()`, `Hide()` e `SetVisible()` per mostrare e nascondere i pannelli senza disattivarli, così continuano ad ascoltare gli eventi.

### Dati (ScriptableObject)

Cartelle: `ScriptableObjects/` per gli asset, `Scripts/ScriptableObjects/` per le classi.

| Tipo | Asset | Contenuto |
|---|---|---|
| `DifficultyConfigSO` | `Difficulties/0_Chill … 3_Hard` | obiettivi dei 5 livelli, limite errori, `canSkipSongs`, `hasVfxOption`, chart normali e boss |
| `CardEffectSO` (base astratta) | — | `Name` (solo testo), `description`, `sprite`, `level` |
| `CardUpgradeSO` / `CardDowngradeSO` | `CardUpgrades/`, `CardDowngrades/` | `effect` (enum `UpgradeEffect` / `DowngradeEffect`), `nextLevel` |

### Impostazioni del giocatore

Sono classi statiche sui PlayerPrefs: `DifficultySettings`, `VfxSettings`, `LatencySettings`. I volumi stanno invece in `AudioManager` (`Volume_*`) e i tasti in `ControlsSettingsUI` (`InputBinding0-3`).

---

## 3. Come si parlano i componenti

1. **Eventi C#**, la scelta normale. Chi lancia l'evento non sa chi ascolta.
   - Nome: `On` + soggetto + fatto (`OnLevelCompleted`), mai la reazione (`…UI`, `…Sound`).
   - Iscrizione in `Start`, disiscrizione in `OnDestroy`, con controllo `if(X.Instance != null)`.
   - Ogni evento nuovo va aggiunto a `EVENTS.md`.
2. **Chiamate dirette** solo dal regista verso uno specialista che gli "appartiene", per esempio `CardPoolManager.Instance.CreateCards()`, oppure per leggere uno stato (`GetState()`, `IsActive`).
3. **Riferimenti nell'Inspector** per i componenti dello stesso oggetto o della stessa gerarchia, per esempio `scoreManager` o i pulsanti di un pannello.

### Il flusso di una partita

```
Pulsante Start → UIManager.OnRunStarted
   ├─ AudioManager: ferma la musica del menu
   └─ GameloopManager.StartRun → ApplyDifficulty → StartGame
         ├─ sceglie la canzone (boss all'ultimo livello: OnBossLevelStarting → pannello di warning → Play)
         ├─ ScoreManager.SetSong (punteggio e moltiplicatore azzerati)
         ├─ OnScoreGoalSet → UIManager mostra l'obiettivo
         └─ OnLevelStarted → Multiplier / Euphoria / Error si aggiornano e si azzerano

Durante la canzone: ScoreManager.OnNoteScore → MultiplierManager (moltiplicatore) + ErrorManager (errori)

Fine canzone (PlayableDirector.stopped) → GameloopManager.VictoryCheck
   ├─ punteggio insufficiente → OnRunEnded (game over)
   ├─ ultimo livello → OnBossDefeated (vittoria)
   └─ altrimenti → CardPoolManager.CreateCards → OnLevelCompleted → pannello delle carte
         └─ CardManagerUI.OnCardChosen → Player aggiunge la carta → GameloopManager.NextLevel → StartGame

Troppi errori → ErrorManager.OnErrorLimitReached → GameloopManager.EndRunByErrors → OnRunEnded
```

---

## 4. Regole del progetto

- **Singleton per i sistemi, non per le cose.** Un singleton è giustificato quando l'oggetto è unico per natura (audio, flusso di gioco, un sistema del gameplay). Schema standard:
  - `public static X Instance {get; private set;}`;
  - in `Awake`: un duplicato fa `LogError` + `enabled = false`;
  - in `OnDestroy`: `if(Instance == this) Instance = null`.
- **Una responsabilità per classe.** Se una classe comincia a occuparsi di due sistemi, va divisa (vedi C7).
- **Gli asset non si modificano a runtime.** Gli ScriptableObject sono dati di progetto: nell'Editor le modifiche fatte giocando finiscono salvate sul file. Lo stato della partita va in variabili o in copie (es. le liste dei chart e il pool delle carte sono copie).
- **Gli effetti si riconoscono dall'enum, mai dal nome.** Negli enum delle carte i numeri sono espliciti: i nuovi valori vanno in fondo e quelli esistenti non si cambiano.
- **Testi del gioco in inglese**, commenti nel codice in italiano.
- **Codice Dypsloom**: ogni modifica va segnata con `AGGIUNTO DA ME`, con un backup `.backup~` e una voce in `DYPSLOOM_EDITS.md`.

---

## 5. Come aggiungere…

**Un upgrade o un downgrade**
1. Aggiungi il valore in fondo all'enum (`UpgradeEffect` o `DowngradeEffect`), con un numero nuovo.
2. Crea l'asset (*Create → Card Upgrade SO / Card Downgrade SO*) e compila Name, Description, Sprite, **Effect**, Level e Next Level.
3. Aggiungi l'asset alla lista di `CardPoolManager` (per le carte a livelli basta il livello I).
4. Scrivi la logica nello specialista del sistema che la carta modifica (es. `MultiplierManager` per il moltiplicatore), con `Player.Instance.HasEffect(...)` o `GetEffectLevel(...)`. Se la carta non riguarda nessun sistema esistente, valuta un nuovo specialista.

**Una difficoltà**
Crea un `DifficultyConfigSO`, aggiungilo a `difficultyConfigs` di `GameloopManager` e aggiungi un pulsante al pannello della difficoltà (l'indice deve corrispondere).

**Un nuovo sistema del gameplay**
Crea un componente su `Managers` con lo schema singleton. Si iscrive a `GameloopManager.OnLevelStarted` se deve azzerarsi a ogni livello, e comunica con eventi propri. Poi aggiorna questo file ed `EVENTS.md`.

---

## 6. Punti aperti

Migliorie note, da valutare:
- **`Player` chiama `GameloopManager.Instance.NextLevel(...)`.** Il passaggio di livello è nascosto dentro il giocatore. Sarebbe più chiaro se `GameloopManager` ascoltasse `OnCardChosen` e `Player` tenesse solo le carte.
- **`CardManagerUI` spegne il pannello di `UIManager`** (`GetCardChoosingPanel().SetActive(false)`): una UI che comanda un'altra UI.
- **Pannelli UI come singleton** (`CardManagerUI`, `PausePanelUI`, `DifficultySettingsPanelUI`): sono "cose", non sistemi. Funzionano perché c'è una sola scena e un solo pannello per tipo.
- **C8, effetti polimorfici**: quando le carte diventeranno molte, ogni effetto potrebbe essere una classe con i propri agganci (`OnNoteScored`, `OnLevelStarted`, …) invece di logica negli specialisti.
- **E, build web**: `PlayScheduled` e click in WebGL, attesa del caricamento dell'audio, Canvas divisi, DSP Buffer Size, profilazione, verifica della calibrazione.

---

## 7. Storico

| Data | Modifica |
|---|---|
| 2026-11-29 | C1: singleton uniformi in tutti i manager; C2: `CanvasGroupExtensions`; C3: formula unica del moltiplicatore |
| 2026-11-30 | Pannello delle opzioni a schede (audio, comandi, calibrazione); calibrazione della latenza |
| 2026-12-01 | Spunta VFX (`VfxSettings`) |
| 2026-12-02 | C4: `DifficultyConfigSO` e `DifficultySettings` (eliminati `LevelScoreSO`, `DifficultyAmountSO`, `ChartsManager`); C6: convenzione dei nomi degli eventi (`EVENTS.md`) |
| 2026-12-03 | C5: carte con base `CardEffectSO`, enum degli effetti, `nextLevel`, classe `Card`. C7: `GameloopManager` diviso in regista + `MultiplierManager`, `EuphoriaManager`, `ErrorManager`, `CardPoolManager`. Creato questo file |
