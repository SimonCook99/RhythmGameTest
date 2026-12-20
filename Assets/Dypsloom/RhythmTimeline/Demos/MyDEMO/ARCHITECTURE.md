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
- Stati del gioco (`Menu`, `Playing`, `Pause`, `ChoosingCard`) e flusso della partita: `StartRun` → `StartGame` (un livello) → `VictoryCheck` → `HandleCardChosen` → `NextLevel`.
- Carta scelta (`CardManagerUI.OnCardChosen`): la dà al giocatore con `Player.AddCard` e **poi** avvia il livello successivo. L'ordine è garantito qui, perché `OnLevelStarted` rilegge le carte.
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
| `Player` | contenitore delle carte possedute: `AddCard` (chiamato da GameloopManager), `HasEffect`, `GetEffectLevel`, `GetCardsList` | `OnRunEnded` (svuota le carte) | — |

Altre classi del gameplay:
- **`ProgressiveHoldNote`** (`Scripts/Notes/`): hold note con punteggio progressivo in stile Guitar Hero, sottoclasse di `HoldNote` di Dypsloom.
- **`Card`**: normale classe C#, la coppia upgrade + downgrade proposta a fine livello.

### Presentazione

- **`UIManager`**: pannelli principali (start, difficoltà, opzioni, carte, game over, boss, congratulazioni), obiettivo di punteggio, barra di Euphoria, contatore degli errori. Lancia `OnRunStarted`, `OnBossWarningFinished` e `OnEuphoriaReady`.
- **Pannelli**:
  - `DifficultySettingsPanelUI` e `DifficultySettingsButtonUI`: difficoltà e spunta VFX;
  - `CardManagerUI`: le 3 carte, con `OnCardChosen` (non chiude il pannello: lo fa `UIManager`);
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

`AudioManager` legge dal mixer il livello di partenza di ogni canale **una sola volta per sessione** (campo statico `mixerBaseDb`). Il mixer è un asset e conserva i valori impostati da codice: rileggerlo dopo il ricaricamento della scena ("Back to main menu") restituiva il volume del giocatore al posto del livello originale.

**Build web:** il profilo *Web - Desktop - Release* usa il template `Assets/WebGLTemplates/Fit16x9`, che adatta il gioco alla finestra in 16:9 (a schermo intero riempie i monitor 16:9). Nella build web il pulsante Exit del menu è nascosto da `UIManager`. Dettagli e procedura per creare un template: sezione 7, "Build web e template WebGL".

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
         └─ CardManagerUI.OnCardChosen
               ├─ UIManager: chiude il pannello delle carte
               ├─ ScrollSpeedManager (Scrollspeed+) / AudioManager (suono)
               └─ GameloopManager.HandleCardChosen → Player.AddCard → NextLevel → StartGame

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

**Un chart (o note in un chart)**

Come Dypsloom usa le clip:

| Tipo di nota | Dove arriva sulla linea ed è giudicata "perfetta" |
|---|---|
| Tap | a **metà della clip** (inizio + durata / 2): con le tap di mezzo battito, 1/4 di battito dopo l'inizio |
| Hold | testa a **inizio + mezzo battito**, rilascio a **fine − mezzo battito** (mezzo battito = HalfCrochet del BPM dell'asset) |

**Finestra di colpo.** I prefab delle tap hanno `m_ActivateDeactivateTimeOffset` a (0,01, -0,01): la nota è colpibile da 10 ms prima dell'inizio della clip a 10 ms dopo la fine. Allarga solo la finestra, non sposta il momento perfetto (`TapNote.cs` modificato, vedi `DYPSLOOM_EDITS.md`). Quei 20 ms in più danno comunque *Bad* invece di *Miss*: per rendere il gioco più permissivo si alzano le soglie di `MyScoreSetting` (Perfect 35%, Good 50%, Great 70% di mezza clip).

Il procedimento:
1. **BPM giusto in due posti.** Nel *BPM dell'asset* (Inspector del chart) e nel *Tempo Track* (BPM + Offset = inizio dell'audio, poi genera i marker una volta sola). Il BPM dell'asset decide anche la velocità delle note (`RhythmDirector`: `ScaleNoteSpeedToBpm`, 0,07 × BPM) e il tempo delle hold.
2. **Controlla la griglia sulla forma d'onda.** I marker on-beat devono cadere all'inizio dei colpi di cassa all'inizio, a metà e alla fine del brano. Se a fine brano la griglia "scivola", il BPM non è esatto.
   **Se tutta la griglia è in anticipo o in ritardo della stessa quantità**, il BPM è giusto ma l'audio è tagliato nel punto sbagliato: si corregge il *Clip In* della clip audio, senza toccare griglia e note. Clip In è il punto del file da cui parte la traccia. TPazolite: 1,304 s (era 1,296, cioè 8 ms di silenzio prima del primo colpo).
3. **Piazza le note in modo che il momento perfetto cada sul suono**, agganciato alla griglia. Per una tap: il **centro** della clip sul colpo. Per una hold: la testa mezzo battito dopo l'inizio della clip.
   Nella Timeline i rombi mostrano già il momento perfetto: per le tap sono al centro della clip, per le hold sulla testa e sul rilascio veri, cioè mezzo battito dentro la clip. La fascia sbiadita ai lati di una hold è il mezzo battito di "rincorsa". Basta mettere il rombo sul colpo nella forma d'onda. Fino al 2026-12-19 i rombi delle hold erano disegnati sui bordi della clip e facevano sembrare le hold in ritardo; ora li disegna `RhythmClipEditor.cs` di Dypsloom, modificato (vedi `DYPSLOOM_EDITS.md`).
4. **Nessuna compensazione della latenza nel chart.** Quella la gestisce la calibrazione. La frase della documentazione Dypsloom ("the sound happen a little bit after it is shown in the waveform") riguarda l'**ascolto in anteprima nell'Editor**: lì il suono esce in ritardo, quindi non correggere a orecchio.
5. **Verifica** con *Tools → MyDEMO → Chart Aligner*: *Analizza* deve dire "suono sul MOMENTO PERFETTO, compensazione 0 ms" e tutte le note sulla griglia.

**Chart Aligner** (`MyDEMO/Editor/ChartAlignerWindow.cs`):
- **Analizza** legge la griglia dal Tempo Track e segnala BPM diversi tra asset e griglia, oppure griglie sovrapposte. Indica dove il suono sembra essere (inizio clip o momento perfetto) e con quale compensazione, scegliendo l'ipotesi che mette più note su battiti e mezzi battiti.
- **Anteprima** calcola gli spostamenti: il momento perfetto di ogni nota va sul punto di griglia più vicino (1/4, 1/2 o 1/4 + terzine). Le note a metà strada tra due punti, o sovrapposte nella stessa corsia, vengono solo elencate.
- **Applica** sposta le clip (Ctrl+Z annulla) e poi bisogna salvare con Ctrl+S. *Seleziona nella Timeline le note da controllare* evidenzia quelle saltate.
- **Come sceglie le ipotesi.** Se meno di metà delle note è già sulla griglia, il chart è "vecchio stile" e il suono è sull'inizio delle clip; altrimenti è sul momento perfetto. La compensazione è quella che mette più note su battiti e mezzi battiti. Nei chart vecchio stile le hold a volte sono spostate di un sedicesimo rispetto alle tap: per ognuna lo strumento sceglie, tra le due posizioni possibili, quella su battito o mezzo battito, la applica e la elenca come "hold da verificare".
- **Margine di incertezza:** 0,2 di default. Nei brani veloci (195 BPM) lascia molte note da controllare; con 0,1 ne aggancia di più.
- **Dopo l'allineamento** restano in elenco anche le hold con il *rilascio* fuori griglia: è normale, la fine di una hold è una scelta e non un attacco. Non premere *Applica* in automatico su un chart già sistemato: in Ápeiron Hard, per esempio, sposterebbe un rullo voluto (41,24 → 41,34 → 41,41 s).
- **Stato al 2026-12-19:** tutti i 15 chart sono allineati, con il momento perfetto sull'attacco (verificato sull'audio: 0-4 ms). Ápeiron è a 125 BPM anche nell'asset.

---

## 6. Punti aperti

**Decisioni in sospeso**
- **Titolo definitivo del gioco.** Quello provvisorio è "Ups&Downs" (Product Name nelle Player Settings e nei profili Web). È un'espressione molto comune e poco ricercabile, e la `&` è scomoda nei nomi dei file. Alternative discusse: *Ritornello*, *Sincopa/Syncopa*, *Flipside*, *B-Side*, oppure "Ups & Downs" come sottotitolo. Cambiare Company o Product Name azzera le impostazioni salvate dei giocatori su Windows: va fatto una volta sola. Ragionamenti completi, giochi simili e visione del gioco: **`GAME_VISION.md`**.

**Da fare a breve**
- **E, build web.**
  - *Fase 1, 2026-12-05.* Build Release senza LTO, con Decompression Fallback. Audio, sync e calibrazione funzionano nel browser; lo scorrimento delle note era meno fluido che in Editor.
  - *Fase 2, 2026-12-05.* Diagnostica temporanea nel browser: 144 FPS stabili e orologio della Timeline regolare. Lo scorrimento non ha problemi misurabili, quindi il tempo livellato che avevo provato è stato tolto (vedi `DYPSLOOM_EDITS.md`, "Modifiche provate e annullate"). LTO non necessario.
  - Restano, solo se in futuro ne emerge il bisogno: attesa del caricamento dell'audio, Canvas divisi, rimozione dei `Debug.Log`, `devicePixelRatio`.
  - Ora: build finale web (stesse impostazioni della prova: Runtime Speed senza LTO, Decompression Fallback) e Windows, partita completa, upload su itch con la nota "la versione scaricabile è la migliore".

**Migliorie note, senza urgenza**
- **Pannelli UI come singleton** (`CardManagerUI`, `PausePanelUI`, `DifficultySettingsPanelUI`): sono "cose", non sistemi. Funzionano perché c'è una sola scena e un solo pannello per tipo.

**Futuro (non a medio termine)**
- **C8, effetti polimorfici**: quando le carte diventeranno molte, ogni effetto potrebbe essere una classe con i propri agganci (`OnNoteScored`, `OnLevelStarted`, …) invece di logica negli specialisti. Da valutare quando aggiungere una carta comincerà a richiedere modifiche ai manager ogni volta.

**Risolti**
- ~~`Player` chiamava `GameloopManager.NextLevel`~~ (2026-12-04): ora `GameloopManager` ascolta `OnCardChosen` e `Player` è solo un contenitore di carte.
- ~~`CardManagerUI` spegneva il pannello di `UIManager`~~ (2026-12-04): ora `UIManager` chiude il proprio pannello ascoltando `OnCardChosen`.

---

## 7. Ambiente di sviluppo

| Strumento | Versione | Note |
|---|---|---|
| Unity | 6000.3.2f1 | installato su **C:** (`C:\Program Files\Unity\Hub\Editor\…`); il progetto sta su **D:** |
| VS Code | 1.109.x | soluzione predefinita: `RhythmGameTest.slnx` |
| Estensione **C#** (`ms-dotnettools.csharp`) | **2.160.4**, bloccata | non aggiornare: vedi sotto |
| Estensione **C# Dev Kit** (`ms-dotnettools.csdevkit`) | **3.40.215**, bloccata | non aggiornare: vedi sotto |
| Unity per VS Code (`visualstudiotoolsforunity.vstuc`) | 1.3.2 | richiede C# Dev Kit |
| .NET SDK | 10.0.404 (anche 8 e 6) | runtime usato dall'estensione: 10.0.5 |

**Problema delle estensioni (2026-12-04).** Il 4 dicembre C# e C# Dev Kit si sono aggiornate da sole a 11.10.7 / 11.12.6. Da quel momento VS Code segnalava centinaia di errori finti (`CS0518 Predefined type 'System.Object' is not defined`, `CS0246 MonoBehaviour could not be found`), mentre Unity e `dotnet build` compilavano senza errori.
- **Causa:** la nuova C# Dev Kit salva una cache dei progetti (`.lscache`, ora in `%LOCALAPPDATA%\Microsoft\dotnet-projectdata\`) con percorsi *relativi* alla cartella del progetto. Con il progetto su D: e Unity su C: il percorso `../../../../C:/Program Files/Unity/...` non si risolve, quindi i progetti vengono caricati senza riferimenti.
- **Soluzione:** reinstallate le versioni precedenti con `code --install-extension ms-dotnettools.csharp@2.160.4 --force` e `code --install-extension ms-dotnettools.csdevkit@3.40.215 --force`, poi **aggiornamento automatico disattivato** per entrambe. Il badge "aggiornamento disponibile" nella vista Estensioni è normale: va ignorato.
- **Prima di aggiornarle in futuro:** controlla se nelle note di rilascio di C# Dev Kit il problema dei percorsi tra dischi diversi è stato corretto. Se dopo un aggiornamento tornano gli errori, reinstalla le versioni sopra.
- **Altre impostazioni legate a questo problema:**
  - `*.lscache` è nel `.gitignore`, perché è una cache locale con percorsi della macchina;
  - in `.vscode/settings.json` c'è `"dotnet.projects.enableFileBasedPrograms": false`, per evitare che un `.cs` aperto venga trattato come programma a sé.
- **Come riconoscere il problema:** se un file aperto mostra le graffe `{ }` vuote in basso a destra invece di `Assembly-CSharp`, VS Code non lo sta associando al progetto. I log sono in `%APPDATA%\Code\logs\<sessione>\window1\exthost\ms-dotnettools.csharp\C#.log`.

### Build web e template WebGL

**Impostazioni delle build** (2026-12):

| Profilo | Impostazioni da tenere |
|---|---|
| *Web - Desktop - Release* | Code Optimization **Runtime Speed** (senza LTO: con LTO la build richiedeva più di un'ora e 14 GB di RAM, senza benefici visibili), Brotli + **Decompression Fallback**, canvas 1280×720, WebGL Template **Fit16x9** |
| *Windows* | usa le Player Settings globali. Nello zip va esclusa la cartella `…_BurstDebugInformation_DoNotShip` |

I profili Web hanno una **copia propria** di nome, azienda e versione: quando cambiano vanno aggiornati in tutti e tre i posti (Player Settings globali + i due profili Web).

**Perché un template personalizzato.** Il template Default di Unity fissa il gioco a *Default Canvas Width/Height* in **pixel** (`canvas.style.width = "{{{ WIDTH }}}px"` in `index.html`), e nessuna impostazione lo rende dinamico. A schermo intero su itch il gioco restava quindi 1280×720 al centro, con bordi neri tanto più grandi quanto più grande era lo schermo. Le alternative sono peggiori:
- modificare `index.html` nella cartella della build va rifatto a mano a ogni build, perché Unity lo riscrive;
- modificare i template nella cartella di installazione di Unity cambia tutti i progetti, non finisce in git e si perde a ogni aggiornamento di Unity.

**Come si crea un template WebGL:**
1. Crea la cartella `Assets/WebGLTemplates/<NomeTemplate>/`. Il nome `WebGLTemplates` è obbligatorio: Unity cerca i template solo lì.
2. Copia un template di partenza da `C:\Program Files\Unity\Hub\Editor\<versione>\Editor\Data\PlaybackEngines\WebGLSupport\BuildTools\WebGLTemplates\Base\` (`Default`, `Minimal`, `PWA`). Ti servono:
   - `index.html`, l'unico obbligatorio;
   - `TemplateData/`, con immagini e CSS della pagina di caricamento;
   - `thumbnail.png`, l'anteprima mostrata nelle impostazioni.
3. Modifica `index.html` e il CSS:
   - le parti tra `{{{ }}}` (`{{{ WIDTH }}}`, `{{{ PRODUCT_NAME }}}`…) vengono sostituite da Unity con i valori delle Player Settings durante la build;
   - le righe `#if …` sono condizioni, per esempio `DEVELOPMENT_PLAYER` per le sole build Development.
4. Selezionalo in *Player Settings* (o negli override del profilo) → *Resolution and Presentation* → *WebGL Template*. Unity lo trova da solo.

**`Fit16x9`, il template del progetto.** Rispetto a Default:
- nel CSS il canvas è largo `min(100vw, 100vh × WIDTH/HEIGHT)` e alto in proporzione, cioè "il più grande 16:9 che entra nella finestra". Nella pagina itch (1280×720) resta uguale; a schermo intero riempie i monitor 16:9, mentre su schermi di formato diverso restano due bande sottili;
- niente barra inferiore (logo, titolo, pulsante fullscreen), perché su itch c'è il pulsante fullscreen di itch;
- niente stile mobile;
- titolo della scheda = solo il nome del gioco.

Il 16:9 è voluto: l'interfaccia è progettata per 1920×1080 (CanvasScaler con Match Width), e su schermi più larghi i pulsanti in basso verrebbero tagliati.

**Limite di risoluzione a 1080p: rimandato di proposito (2026-12-19).** A schermo intero il gioco viene disegnato alla risoluzione piena dello schermo (in 2K sono 4 volte i pixel del riquadro 1280×720), quindi con una scheda grafica debole può andare a scatti. Si può limitare la risoluzione a 1080p e lasciare che il browser ingrandisca l'immagine.
- **Perché non è applicato:** aiuta solo chi ha uno schermo più grande di 1080p *e* una scheda debole (su schermi 1080p o più piccoli non cambia nulla), ammorbidisce un po' testi e interfaccia in 2K, e la pagina itch consiglia già la versione Windows.
- **Quando applicarlo:** se i giocatori segnalano scatti eccessivi a schermo intero. Prima va chiesto se nel riquadro piccolo il gioco è fluido: se scatta anche lì, la causa non è la risoluzione. Vanno chiesti anche monitor, scheda grafica, browser e se l'accelerazione hardware è attiva.
- **Come (da provare):** in `index.html`, dentro `config`, impostare `devicePixelRatio` al minimo tra `window.devicePixelRatio` e `1080 / altezza CSS del canvas`, aggiornandolo quando si passa a schermo intero. Va modificato nel template `Fit16x9` per le build future; per una build già fatta basta cambiare il suo `index.html` e rifare lo zip.

---

## 8. Storico

| Data | Modifica |
|---|---|
| 2026-11-29 | C1: singleton uniformi in tutti i manager; C2: `CanvasGroupExtensions`; C3: formula unica del moltiplicatore |
| 2026-11-30 | Pannello delle opzioni a schede (audio, comandi, calibrazione); calibrazione della latenza |
| 2026-12-01 | Spunta VFX (`VfxSettings`) |
| 2026-12-02 | C4: `DifficultyConfigSO` e `DifficultySettings` (eliminati `LevelScoreSO`, `DifficultyAmountSO`, `ChartsManager`); C6: convenzione dei nomi degli eventi (`EVENTS.md`) |
| 2026-12-03 | C5: carte con base `CardEffectSO`, enum degli effetti, `nextLevel`, classe `Card`. C7: `GameloopManager` diviso in regista + `MultiplierManager`, `EuphoriaManager`, `ErrorManager`, `CardPoolManager`. Creato questo file |
| 2026-12-04 | Scelta della carta: `GameloopManager.HandleCardChosen` (`Player.AddCard` + `NextLevel`), `UIManager` chiude il proprio pannello; tolto `GetCardChoosingPanel`. Aggiunta la sezione "Ambiente di sviluppo" (estensioni C# bloccate) |
| 2026-12-19 | Annotato il limite di risoluzione a 1080p per la build web, rimandato di proposito (sezione 7) |
| 2026-12-19 | Tutti i chart riallineati sull'attacco dei suoni; momento perfetto delle tap al centro esatto della clip (`TapNote.cs` di Dypsloom, *Chart Aligner*); Clip In di TPazolite a 1,304 |
| 2026-12-19 | Timeline: i rombi delle hold sono disegnati sulla testa e sul rilascio veri, mezzo battito dentro la clip (`RhythmClipEditor.cs` di Dypsloom) |
| 2026-12-14 | Strumento Editor *Chart Aligner* (analisi e allineamento delle note alla griglia); metodo per piazzare le note (sezione 5) |
| 2026-12-13 | Fix del volume dopo il ritorno al menu (`AudioManager`); avviso nella calibrazione con Master o SFX a 0; Exit nascosto nel browser; template web `Fit16x9` |
| 2026-12-05 | Punto E: prima build web di prova. Provati e poi tolti il tempo livellato delle note e la diagnostica `TimingDiagnostics`: nel browser il gioco era già regolare. Creato `GAME_VISION.md` (visione e titolo) |
