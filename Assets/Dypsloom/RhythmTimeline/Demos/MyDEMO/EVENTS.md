# Eventi di MyDEMO

Elenco degli eventi C# degli script di MyDEMO, con la convenzione usata per i nomi e lo storico delle rinomine fatte con il refactoring C6 (2026-12-02).

---

## Convenzione per i nomi

**L'evento descrive cosa è successo. Il metodo che lo ascolta descrive cosa fa.**

| Elemento | Regola | Esempio |
|---|---|---|
| Evento | `On` + soggetto + fatto. Participio passato se il fatto è già avvenuto, gerundio se sta per avvenire | `OnLevelCompleted`, `OnBossDefeated`, `OnBossLevelStarting` |
| Metodo che ascolta (handler) | verbo + ciò che fa in risposta | `ShowCardChoosingPanel`, `PlayBossWarningSound` |
| Classe dei dati dell'evento | nome del fatto + `EventArgs` | `CardChosenEventArgs` |

Da evitare nel nome dell'evento:
- suffissi che dicono chi ascolta (`UI`, `Sound`, `Audio`): un evento può avere più ascoltatori, e il nome smette di essere vero appena se ne aggiunge uno di tipo diverso;
- verbi all'imperativo (`OnShowPausePanel`, `OnUpdateEuphoria`): sembrano ordini, ma chi lancia un evento non sa né decide cosa succederà.

Per sapere **cosa succede** quando scatta un evento:
- nel codice: tasto destro sull'evento → *Find All References* (Shift+F12 in VS Code / Visual Studio) mostra tutti gli ascoltatori;
- accanto a ogni dichiarazione c'è un commento con il momento in cui scatta e chi lo ascolta;
- la tabella qui sotto.

---

## Eventi attuali

| Classe che lo lancia | Evento | Quando scatta | Chi ascolta → cosa fa |
|---|---|---|---|
| GameloopManager | `OnScoreGoalSet` | inizio di ogni livello | UIManager → `ShowScoreToPass` |
| | `OnBossLevelStarting` | sta per partire il livello del boss | UIManager → `ShowBossWarningUI`; AudioManager → `PlayBossWarningSound` |
| | `OnLevelCompleted` | livello superato, si passa alla scelta delle carte | UIManager → `ShowCardChoosingPanel`; AudioManager → `PlayCardAppearanceSound` |
| | `OnBossDefeated` | boss battuto, partita vinta | UIManager → `ShowCongratulationsPanel`; AudioManager → `PlayBossDefeatedSound` |
| | `OnRunEnded` | partita persa (punteggio insufficiente o limite errori) | UIManager → `ShowGameOverPanel`; Player → `GameOver` |
| | `OnGamePaused` | il gioco è stato messo in pausa | UIManager → `ShowPausePanelUI` |
| | `OnEuphoriaAcquired` | il giocatore ha preso l'upgrade Euphoria | UIManager → `ShowEuphoriaUI` |
| | `OnMaxErrorLimitAcquired` | il giocatore ha preso il downgrade Max Error Limit | UIManager → `ShowErrorLimitUI` |
| | `OnMultiplierChanged` | il moltiplicatore è cambiato | MultiplierBarUI → `UpdateMultiplierUI` |
| | `OnEuphoriaMeterChanged` (float 0-1) | ogni frame in cui la barra di Euphoria si riempie o si svuota | UIManager → `UpdateEuphoriaUI` |
| | `OnErrorCountChanged` (errori, limite) | errore contato per Max Error Limit, o contatore azzerato | UIManager → `UpdateErrorLimitUI`; AudioManager → `UpdateErrorRatio` |
| | `OnErrorRegistered` | una chain rotta è stata contata per Max Error Limit (una volta per errore) | AudioManager → `PlayMaxErrorLimitSound` |
| | `OnEuphoriaActivated` | il giocatore ha attivato Euphoria con Spazio | AudioManager → `PlayEuphoriaActivatedSound` |
| UIManager | `OnRunStarted` | pulsante Start: inizia una nuova partita | GameloopManager → `StartRun` (difficoltà + primo livello); AudioManager → `StopAmbientMusic` |
| | `OnBossWarningFinished` | finita l'animazione del pannello di warning del boss | GameloopManager → `ChangeGameStateAfterBossWarningPanel` |
| | `OnEuphoriaReady` | la barra di Euphoria è piena | AudioManager → `PlayEuphoriaReadySound` |
| CardManagerUI | `OnCardChosen` (`CardChosenEventArgs`) | il giocatore ha cliccato una carta | Player → `UpdatePlayerCardsList`; ScrollSpeedManager → `HandleScrollSpeed`; AudioManager → `PlayCardClickSound` |
| PausePanelUI | `OnResumeCountdownFinished` | finito il countdown dopo Resume | GameloopManager → `ResumeGame` |
| | `OnYourCardsOpened` | aperto il pannello "Your cards" dalla pausa | YourCardsPanelUI → `ShowPlayerCards` |
| DifficultySettingsPanelUI | `OnDifficultySelected` | il giocatore ha scelto una difficoltà | AudioManager → `PlayDifficultySettingsSound` |
| ScoreChainbuffManager | `OnChainBuffActivated` (float punti) | bonus della chain assegnato | UIManager → `ShowPointsBoostText` |

---

## Storico delle rinomine (C6, 2026-12-02)

### Rinominati

| Classe | Prima | Dopo |
|---|---|---|
| GameloopManager | `OnShowEuphoriaUI` | `OnEuphoriaAcquired` |
| | `OnShowErrorLimitUI` | `OnMaxErrorLimitAcquired` |
| | `OnShowBossWarningUI` | `OnBossLevelStarting` |
| | `OnShowPausePanelUI` | `OnGamePaused` |
| | `OnMultiplierChangedUI` | `OnMultiplierChanged` |
| | `OnUpdateEuphoriaUI` | `OnEuphoriaMeterChanged` |
| | `OnUpdateErrorLimitUI` | `OnErrorCountChanged` |
| | `OnBossDefeatedUI` | `OnBossDefeated` |
| | `OnEuphoriaActivatedSound` | `OnEuphoriaActivated` |
| | `OnIncreasedMaxErrorLimitSound` | `OnErrorRegistered` |
| UIManager | `OnGameStartAfterBossWarning` | `OnBossWarningFinished` |
| | `OnEuphoriaReadySound` | `OnEuphoriaReady` |
| PausePanelUI | `OnResumeGame` | `OnResumeCountdownFinished` |
| | `OnShowYourCardsUI` | `OnYourCardsOpened` |
| DifficultySettingsPanelUI | `OnDifficultySelectedAudio` | `OnDifficultySelected` |

### Uniti

Eventi lanciati nello stesso istante per lo stesso fatto (uno per la UI e uno per l'audio), o eventi che servivano solo a rilanciarne un altro.

| Prima | Dopo |
|---|---|
| GameloopManager `OnCardsAppearSound` + `OnSongEndedUI` | GameloopManager `OnLevelCompleted` |
| UIManager `OnStopMenuSound` + `OnDifficultyChanged` + `OnGameStart` | UIManager `OnRunStarted` (GameloopManager: nuovo metodo `StartRun` = `ApplyDifficulty` + `StartGame`) |
| CardManagerUI `OnCardClickSound` + `OnPlayerCardsListModified` | CardManagerUI `OnCardChosen` |
| UIManager `OnBossWarningSound` (rilanciato da `ShowBossWarningUI`) | eliminato: AudioManager ascolta `GameloopManager.OnBossLevelStarting` |
| UIManager `OnBossDefeatedSound` (rilanciato da `ShowCongratulationsPanel`) | eliminato: AudioManager ascolta `GameloopManager.OnBossDefeated` |

### Invariati
`OnScoreGoalSet`, `OnRunEnded`, `OnChainBuffActivated`: descrivevano già un fatto.
