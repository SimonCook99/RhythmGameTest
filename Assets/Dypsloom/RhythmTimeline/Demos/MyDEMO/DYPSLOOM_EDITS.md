# Modifiche all'asset pack Dypsloom (Rhythm Timeline)

Questo file elenca tutti i cambiamenti e gli aggiornamenti fatti sui file dell'asset pack **Rhythm Timeline 2** di Dypsloom (versione 2.1.3, file originali datati 2025-10-11).

Le cartelle `Assets/Dypsloom/RhythmTimeline/Scripts/` e `Assets/Dypsloom/RhythmTimeline/Editor/` sono escluse da git (`.gitignore`), perché contengono il codice dell'asset a pagamento. Le modifiche fatte lì **non vengono salvate nel repository**: se l'asset viene reinstallato o aggiornato, vanno rifatte a mano seguendo questo elenco. Il codice originale non viene copiato qui, per rispettare la licenza dell'Asset Store.

Accanto ad alcuni file c'è una copia dell'originale con estensione `.backup~` (Unity ignora i file che finiscono con `~`).

Le modifiche nel codice sono riconoscibili dai commenti `AGGIUNTO DA ME`, `AGGIUNTE DA ME`, `INSERITA DA ME` o `BUG FIX`.

---

## Modifiche confermate

### `Scripts/Core/Notes/HoldNote.cs`
**Data:** 2026-11-26
**Perché:** una hold note rilasciata prima della fine veniva contata due volte (il rilascio automatico scattava una seconda volta).
- In `OnTriggerInput`, nel ramo del rilascio: aggiunto `m_Holding = false;` dopo aver assegnato il punteggio.
- In `HybridUpdate`, come prima istruzione: `if (Application.isPlaying && m_IsTriggered) { return; }`.

> Nota: in MyDEMO i prefab Hold Note usano `ProgressiveHoldNote` (in `MyDEMO/Scripts`), una sottoclasse di `HoldNote`. Le due correzioni sopra restano necessarie, perché la sottoclasse si appoggia al comportamento di base.

### `Scripts/Core/Input/RhythmInputManager.cs`
**Data:** 2026-11-29 (backup: `RhythmInputManager.cs.backup~`)
- Aggiunto `public SimpleInputActionKey[] GetInputs()`, che restituisce `m_TrackInput`. Lo usano `PlayerVisualInput` e `OptionsPanelUI`.
- Aggiunto il blocco dell'input durante pausa e countdown:
  - campi `protected bool m_InputBlocked` e `protected bool[] m_PressedWhenBlocked`;
  - metodo `public void SetInputBlocked(bool blocked)`: quando blocca, salva quali tasti sono tenuti premuti; quando sblocca, invia un rilascio (`TriggerInput(..., 1)`) per ogni tasto che era premuto e ora non lo è più. Così una hold lasciata durante la pausa viene chiusa solo dopo il countdown;
  - come prima istruzione di `Update()`: `if (m_InputBlocked) { return; }`.
- Chiamato da `GameloopManager.PauseGame()` (blocca) e `GameloopManager.ResumeGame()` (sblocca).

### `Scripts/Core/Input/SimpleInputActionKey.cs`
**Data:** 2026-05-16
- Aggiunti `public Key GetKey()` (restituisce `m_NewKey`) e `public InputAction GetInputAction()` (restituisce `m_InputAction`). Li usa `OptionsPanelUI` per il remapping dei tasti.

### `Scripts/Core/Managers/RhythmDirector.cs`
**Data:** 2026-11-30 (backup: `RhythmDirector.cs.backup~`)
- Aggiunti `public void SetNoteSpeed(float newNoteSpeed)` e `public float GetNoteSpeed()`, per cambiare la velocità delle note (carte Scrollspeed, signal di velocità). `SetNoteSpeed` chiama `RefreshBpm()` per applicare il cambio durante il brano.
- In `Pause()` e `UnPause()`, subito dopo il controllo su `m_PlayableDirector == null`: `if (!m_PlayableDirector.playableGraph.IsValid()) { return; }`. Evita l'eccezione "The PlayableGraph is null" quando si mette in pausa o si riprende a canzone già ferma.
- **Calibrazione (2026-11-30, backup della versione precedente: `RhythmDirector.cs.backup2~`):** sotto `AudioDelay` aggiunti i campi `protected double m_InputOffset` e `m_VisualOffset`, le proprietà `public double InputOffset` e `VisualOffset` (restituiscono 0 fuori dal Play mode) e il metodo `public void SetLatencyOffsets(float audioOffsetMs, float videoOffsetMs)`, che converte i millisecondi in secondi. Lo chiama `GameloopManager.StartGame()` con i valori di `LatencySettings`.

### `Scripts/Core/Playables/RhythmBehaviour.cs`
**Data:** 2026-11-30 (backup: `RhythmBehaviour.cs.backup~`)
- In `MixerProcessFrame`, prima di calcolare `globalClipStartTime`: `timelineCurrentTime -= RhythmClipData.RhythmDirector.InputOffset;`. Comparsa, attivazione e movimento delle note seguono così il tempo calibrato del giocatore.

### `Scripts/Core/Notes/Note.cs`
**Data:** 2026-11-30 (backup: `Note.cs.backup~`)
- `CurrentTime`: all'espressione originale viene sottratto `m_RhythmClipData.RhythmDirector.InputOffset`. È il tempo usato per giudicare le pressioni (`TimeFromActivate` / `TimeFromDeactivate`).
- `TimelineUpdate` e `Update`: la chiamata finale a `HybridUpdate` riceve i due tempi **più** `RhythmDirector.VisualOffset`, che sposta solo il disegno delle note. Effetto collaterale accettabile: anche il "miss forzato" e il rilascio automatico delle hold si spostano di quei pochi millisecondi.

### `Scripts/Scoring/ScoreManager.cs`
**Data:** 2026-04-21
- Aggiunto `public float GetMultiplier()`, che restituisce `m_ScoreMultiplier`. Lo usano Euphoria e la barra del moltiplicatore.
- Aggiunto `public virtual void AddScoreFlat(float score)`: come `AddScore` ma senza il moltiplicatore. Lo usano i bonus della chain (`ScoreChainbuffManager`). Confermato come aggiunta dal confronto con il pacchetto originale; il commento `FUNZIONE AGGIUNTA DA ME` è stato aggiunto il 2026-12-02 (backup: `ScoreManager.cs.backup~`).

### `Scripts/Core/Notes/TapNote.cs`
**Data:** 2026-12-19 (backup: `TapNote.cs.backup~`)
**Perché:** i prefab delle tap hanno `m_ActivateDeactivateTimeOffset` a (0.01, -0.01), per allargare di 10 ms per lato la finestra in cui la nota si può colpire. `TimeFromActivate` sottrae quell'offset, quindi il giudizio "perfetto" cadeva 10 ms dopo il centro della clip, mentre la nota era disegnata sulla linea esattamente al centro.
- In `OnTriggerInput`: `timeDifference = TimeFromActivate + NoteClipStartOffset - perfectTime`. Il momento perfetto è il centro della clip, la finestra resta larga com'era.
- Se si reinstalla l'asset senza rifare questa modifica, tutte le tap vengono giudicate 10 ms in ritardo rispetto al suono.
- Collegati: `PerfectHead` e `Preview` di `ChartAlignerWindow` (MyDEMO) usano lo stesso centro.

### `Editor/Scripts/Timeline/RhythmClipEditor.cs`
**Data:** 2026-12-19 (backup: `RhythmClipEditor.cs.backup~`)
**Perché:** nella Timeline i rombi delle hold note erano disegnati sui bordi della clip, ma il gioco giudica la testa **mezzo battito dopo** l'inizio e il rilascio **mezzo battito prima** della fine (`HoldNote.HybridUpdate`, `HalfCrochet = 30 / BPM`). Chi metteva il rombo sul suono si ritrovava la hold in ritardo di mezzo battito (154 ms a 195 BPM). Le tap non avevano il problema, perché il loro rombo è al centro della clip, cioè proprio sul momento perfetto.
- Riguarda solo l'Editor: il gioco non cambia.
- In `DrawBackground`, dopo il calcolo di `iconSize`: se `DrawHoldNoteBackground(...)` restituisce `true`, il metodo esce senza fare il disegno originale.
- Nuovo metodo privato `DrawHoldNoteBackground`:
  - se il prefab della nota ha un componente `HoldNote` e il chart è un `RhythmTimelineAsset`, calcola testa = `NoteClipStartOffset + 30 / BPM dell'asset` e rilascio = `durata + NoteClipEndOffset − 30 / BPM`, in tempo locale della clip;
  - disegna una fascia sbiadita (alfa × 0,3) su tutta la clip e una fascia piena tra testa e rilascio, che è il corpo visibile in gioco;
  - disegna le icone `Left` / `Right` (o `Center` se mancano) centrate sulla testa e sul rilascio;
  - converte i tempi in pixel con `region.startTime` / `region.endTime`, quindi funziona anche quando la clip è visibile solo in parte;
  - restituisce `false` per tutte le altre note, che restano disegnate come prima.

---

## Modifiche provate e annullate

### Tempo livellato della canzone (2026-12-05)
- **Cosa era:** una proprietà `SongTime` in `RhythmDirector`, usata da `RhythmBehaviour.MixerProcessFrame` e `Note.CurrentTime` al posto di `PlayableDirector.time`. Doveva rendere più fluido lo scorrimento delle note nella build web.
- **Perché è stata tolta:** la diagnostica nel browser (Chrome, 144 Hz) ha mostrato che il tempo della Timeline in `DSPClock` avanza già in modo perfettamente regolare: 0 frame fermi e jitter 0,0 ms, a 144 FPS stabili. La modifica non portava benefici misurabili.
- I tre file sono stati riportati alla versione precedente e i backup temporanei sono stati eliminati.
- **Da non riprovare** senza nuovi dati.

---

## Verifica completa (2026-12-02)

Tutti i 52 script di `Scripts/` sono stati confrontati con quelli del pacchetto originale (`Rhythm Timeline 2 - Rhythm Game Framework Editor.unitypackage`, nella cache dell'Asset Store in `%APPDATA%/Unity/Asset Store-5.x/dypsloom/`), ignorando le differenze di fine riga.

- **Sono diversi solo i 7 file di `Scripts/` elencati sopra** (escluso `TapNote.cs`: quella modifica e quella a `Editor/` sono successive, del 2026-12-19), e ogni blocco modificato ha il suo commento di riferimento. Non ci sono altre modifiche, file aggiunti o file mancanti.
- I 4 file che erano "da verificare" (`ScoreEventReceiver.cs`, `CrossPlatformInput.cs`, `NoteRaycaster.cs`, `SongChooserPanelHandler.cs`) sono **identici agli originali**: la data di modifica diversa veniva da un salvataggio o da una reimportazione senza cambiamenti nel contenuto.

---

## Come aggiornare questo file
Ogni volta che si modifica un file dentro `Assets/Dypsloom/RhythmTimeline/Scripts/` o `Assets/Dypsloom/RhythmTimeline/Editor/`:
1. fare prima una copia `NomeFile.cs.backup~`;
2. segnare la modifica nel codice con un commento `AGGIUNTO DA ME`;
3. aggiungere qui file, data, motivo e descrizione della modifica.
