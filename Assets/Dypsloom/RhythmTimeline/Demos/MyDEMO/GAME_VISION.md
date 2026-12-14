# Visione del gioco e titolo

Idee sulla direzione del gioco e ragionamenti sul titolo definitivo, raccolti il 2026-12-05. Il titolo è una **decisione ancora aperta**.

---

## Visione

Un gioco con **progressione roguelike** mescolata al **gameplay dei rhythm game**: "come Balatro, ma rhythm game".

- Una run è una serie di canzoni (livelli) con un obiettivo di punteggio, e alla fine c'è un boss.
- **Meccanica centrale:** a ogni canzone completata si sceglie una carta. Ogni carta unisce un **potenziamento** a un **downgrade** inevitabile. Ogni scelta è un compromesso tra rischio e ricompensa.
- **Feature future desiderate:**
  - consumabili acquistabili;
  - un sistema di valute guadagnate a ogni canzone;
  - nuovi effetti delle carte. Quando saranno molte, conviene valutare il punto C8 (effetti polimorfici) di `ARCHITECTURE.md`.

---

## Il titolo

### Titolo provvisorio: "Ups&Downs"

È il *Product Name* attuale nelle Player Settings e nei profili Web. Richiama gli upgrade e i downgrade delle carte.

**Punti forti:**
- racconta esattamente la meccanica;
- è facile da ricordare;
- regge anche le feature future (valute, consumabili), perché il tema del rischio e della ricompensa resta.

**Punti deboli:**
- **È un'espressione comune, quindi difficile da trovare con una ricerca.** Esistono già piccoli giochi con nomi simili:
  - [ups and downs](https://brian-nether.itch.io/ups-and-downs) (itch);
  - [up and down](https://local-godot.itch.io/up-and-down) (itch);
  - "Up and Down" su [Steam](https://store.steampowered.com/app/776160).
- **Non dice nulla della musica**: per un rhythm game è un'occasione persa.
- **La `&`** complica gli indirizzi web e i nomi dei file.

### Cosa fa funzionare "Balatro"

È una **parola sola, rara o inventata**, che suona bene. Deriva dall'italiano *balatrone*, "buffone", collegato al jolly. Così è **unica nelle ricerche** e può diventare un marchio. Il titolo non spiega le regole: crea un'identità.

### Giochi simili già esistenti (nicchia roguelike + rhythm)

La nicchia si sta affollando, quindi conviene **evitare titoli composti con "Rogue", "Rhythm" o "Tempo"**:
- [Rogue Tempo](https://store.steampowered.com/app/4373730) (Steam);
- [Rogue Rhythm](https://store.steampowered.com/app/3091990/Rogue_Rhythm) (Steam);
- [Rogue Rhythms](https://protogen-posting.itch.io/rogue-rhythms) (itch);
- [Tempo Tactics](https://tempotactics.itch.io/tempo-tactics) (itch);
- [Downbeat](https://www.mobygames.com/game/55964/downbeat/): un vecchio rhythm game, quindi il nome è già usato.

### Proposte

**Parole musicali italiane**, nello stesso spirito di Balatro:
- **Ritornello**: in musica è la parte che torna ciclicamente, come in un roguelike si ricomincia la run ancora e ancora. Suona elegante anche per chi non parla italiano.
- **Sincopa / Syncopa**: l'accento spostato fuori dal tempo, cioè l'imprevisto dentro il ritmo, come un downgrade che scombina la run. Corta e particolare.

**Doppio senso tra musica e svantaggio:**
- **Flipside**: il lato B di un disco, ma anche "il rovescio della medaglia", cioè il prezzo di ogni carta. Si lega anche al gesto di girare una carta.
- **B-Side**: stessa idea, ancora più corta, ma è una parola molto comune.
- ~~Downbeat~~: il primo battito della battuta, più il "down" dei downgrade. Sconsigliato perché esiste già un rhythm game con questo nome.

**Consiglio:** **Ritornello** o **Flipside** come titolo principale. "Ups & Downs" può restare come sottotitolo o come nome della meccanica delle carte, per esempio *Ritornello: Ups & Downs*.

### Prima di decidere

Per i 2-3 titoli preferiti controllare:
- Steam, itch e Google;
- la disponibilità come nome del profilo sui social;
- per un uso commerciale, i marchi registrati (per l'Europa, la banca dati EUIPO).

### Quando il titolo è deciso

- Va cambiato in **tre posti**:
  - *Project Settings → Player* (vale per la build Windows);
  - gli override dei profili *Web - Desktop - Release*;
  - gli override di *Web - Desktop - Development*.
- ⚠️ Su Windows le impostazioni salvate dei giocatori (volumi, tasti, calibrazione, difficoltà) dipendono da *Company Name + Product Name*. Se li cambi, ripartono dai valori predefiniti, quindi conviene farlo **una volta sola**.
- Dati attuali: Company "SeMaC Studios", Product "Ups&Downs", Version "0.5.0".
