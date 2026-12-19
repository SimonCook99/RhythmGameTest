using System;
using System.Collections.Generic;
using System.Text;
using Dypsloom.RhythmTimeline.Core;
using Dypsloom.RhythmTimeline.Core.Notes;
using Dypsloom.RhythmTimeline.Core.Playables;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Timeline;

//STRUMENTO EDITOR: analizza un chart (RhythmTimelineAsset) e allinea le note alla griglia del Tempo Track.
//Menu: Tools → MyDEMO → Chart Aligner.
//
//Come Dypsloom giudica e disegna le note (è il "momento perfetto", quello che deve coincidere con il suono):
//- tap note: a metà della clip (inizio + durata / 2);
//- hold note: la testa a inizio + HalfCrochet, il rilascio a fine − HalfCrochet (HalfCrochet = mezzo battito del BPM dell'asset).
//
//L'allineamento: per ogni nota prende un punto di riferimento (l'inizio della clip oppure il momento perfetto, a scelta),
//aggiunge una compensazione costante, lo aggancia al punto di griglia più vicino e sposta la clip in modo che il suo
//momento perfetto cada esattamente lì. Le note incerte (a metà strada tra due punti della griglia, o che finirebbero
//sopra un'altra nota della stessa corsia) non vengono toccate e vengono elencate per un controllo a mano.
//Tutto si annulla con Ctrl+Z; i chart sono comunque in git.
public class ChartAlignerWindow : EditorWindow{

    private enum ReferencePoint{
        ClipStart = 0,     //il suono è all'inizio della clip (come sono stati piazzati i chart di MyDEMO fino al 2026-12)
        PerfectMoment = 1  //il suono è già nel momento perfetto della nota (chart costruiti con il metodo corretto)
    }

    private enum GridType{
        Quarter = 0,            //1/4 di battito (sedicesimi)
        Eighth = 1,             //1/2 battito (ottavi)
        QuarterAndTriplets = 2  //sedicesimi + terzine (1/3 di battito)
    }

    //dati di una nota letti dal chart
    private class NoteInfo{
        public TimelineClip clip;
        public TrackAsset track;
        public bool isHold;
        public double offsetStart, offsetEnd; //m_ActivateDeactivateTimeOffset del prefab
        //tap: centro esatto della clip (l'offset del prefab allarga solo la finestra di colpo, vedi TapNote.OnTriggerInput)
        public double PerfectHead(double halfCrochet) => isHold ? clip.start + offsetStart + halfCrochet : clip.start + clip.duration / 2.0;
        public double PerfectRelease(double halfCrochet) => clip.end + offsetEnd - halfCrochet;
    }

    //spostamento calcolato per una nota
    private class Move{
        public NoteInfo note;
        public double newStart, newDuration;
        public string skipReason; //null = da applicare
        public string reviewNote; //applicata, ma da verificare a orecchio
    }

    [SerializeField] private RhythmTimelineAsset chart;
    [SerializeField] private ReferencePoint referencePoint = ReferencePoint.ClipStart;
    [SerializeField] private GridType gridType = GridType.Quarter;
    [SerializeField] private float compensationMs = 0f;
    [SerializeField, Range(0.05f, 0.45f)] private float ambiguityMargin = 0.2f;

    private string report = "";
    private Vector2 scroll;
    private readonly List<NoteInfo> notes = new List<NoteInfo>();
    private readonly List<Move> moves = new List<Move>();
    private double gridAnchor, beatLength, assetHalfCrochet;
    private bool gridValid, bpmMismatch;

    [MenuItem("Tools/MyDEMO/Chart Aligner")]
    private static void Open(){
        GetWindow<ChartAlignerWindow>("Chart Aligner");
    }

    private void OnGUI(){
        EditorGUILayout.LabelField("Chart", EditorStyles.boldLabel);
        using(new EditorGUILayout.HorizontalScope()){
            var newChart = (RhythmTimelineAsset)EditorGUILayout.ObjectField(chart, typeof(RhythmTimelineAsset), false);
            if(newChart != chart){ chart = newChart; ClearResults(); }
            if(GUILayout.Button("Da Timeline", GUILayout.Width(90))){
                chart = TimelineEditor.inspectedAsset as RhythmTimelineAsset;
                ClearResults();
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Impostazioni dell'allineamento", EditorStyles.boldLabel);
        var newReference = (ReferencePoint)EditorGUILayout.EnumPopup(new GUIContent("Il suono è su", "Inizio clip: come sono stati piazzati finora i chart di MyDEMO. Momento perfetto: chart già costruiti centrando le note sul suono."), referencePoint);
        if(newReference != referencePoint){
            referencePoint = newReference;
            //la compensazione dipende dal riferimento: la ricalcolo (scegliendo la direzione più "musicale")
            if(gridValid && notes.Count > 0){
                var hypotheses = Hypotheses(referencePoint, beatLength / 4.0);
                var best = hypotheses[0].odd <= hypotheses[1].odd ? hypotheses[0] : hypotheses[1];
                compensationMs = (float)Math.Round(best.compMs);
            }
        }
        gridType = (GridType)EditorGUILayout.EnumPopup(new GUIContent("Griglia", "Punti a cui agganciare le note"), gridType);
        compensationMs = EditorGUILayout.FloatField(new GUIContent("Compensazione (ms)", "Quanto aggiungere al punto di riferimento prima di agganciarlo alla griglia. Analizza la calcola in automatico."), compensationMs);
        ambiguityMargin = EditorGUILayout.Slider(new GUIContent("Margine di incertezza", "Più è alto, più note vengono lasciate da controllare a mano invece di essere spostate."), ambiguityMargin, 0.05f, 0.45f);

        EditorGUILayout.Space();
        using(new EditorGUI.DisabledScope(chart == null)){
            using(new EditorGUILayout.HorizontalScope()){
                if(GUILayout.Button("1. Analizza")) Analyze(true);
                if(GUILayout.Button("2. Anteprima")) Preview();
                using(new EditorGUI.DisabledScope(moves.Count == 0 || !gridValid || bpmMismatch)){
                    if(GUILayout.Button("3. Applica")) Apply();
                }
            }
            using(new EditorGUI.DisabledScope(moves.Count == 0 && toReview.Count == 0)){
                if(GUILayout.Button("Seleziona nella Timeline le note da controllare (non spostate + hold da verificare)")) SelectSkipped();
            }
        }

        EditorGUILayout.Space();
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.TextArea(report, EditorStyles.wordWrappedLabel);
        EditorGUILayout.EndScrollView();
    }

    private void ClearResults(){
        report = "";
        notes.Clear();
        moves.Clear();
        toReview.Clear();
    }

    // ---------- LETTURA DEL CHART ----------

    private bool ReadChart(StringBuilder sb){
        notes.Clear();
        gridValid = false;
        bpmMismatch = false;

        assetHalfCrochet = 30.0 / chart.Bpm;
        var onBeats = new List<double>();
        int markerCount = 0;

        foreach(var track in chart.GetOutputTracks()){
            if(track is TempoTrack tempoTrack){
                foreach(var marker in tempoTrack.GetMarkers()){
                    markerCount++;
                    if(marker is TempoMarker tm && IsOnBeat(tempoTrack, tm)) onBeats.Add(tm.time);
                }
            }

            foreach(var clip in track.GetClips()){
                if(!(clip.asset is RhythmClip rhythmClip)) continue;
                var definition = rhythmClip.RhythmPlayableBehaviour.NoteDefinition;
                var prefab = definition != null && definition.NotePrefab != null ? definition.NotePrefab.GetComponent<Note>() : null;
                notes.Add(new NoteInfo{
                    clip = clip,
                    track = track,
                    isHold = prefab is HoldNote,
                    offsetStart = prefab != null ? prefab.NoteClipStartOffset : 0,
                    offsetEnd = prefab != null ? prefab.NoteClipEndOffset : 0
                });
            }
        }
        notes.Sort((a, b) => a.clip.start.CompareTo(b.clip.start));

        sb.AppendLine(chart.name + "  —  " + notes.Count + " note (" + notes.FindAll(n => n.isHold).Count + " hold)");

        //griglia: dai marker "on beat" del Tempo Track
        onBeats.Sort();
        var beats = new List<double>();
        foreach(var t in onBeats) if(beats.Count == 0 || t - beats[beats.Count - 1] > 0.001) beats.Add(t);
        if(beats.Count < 4){
            sb.AppendLine("⚠ Nessuna griglia: il Tempo Track non ha marker on-beat. Crea la griglia (BPM e Offset) nel Tempo Track e riprova.");
            return false;
        }

        var diffs = new List<double>();
        for(int i = 1; i < beats.Count; i++) diffs.Add(beats[i] - beats[i - 1]);
        diffs.Sort();
        beatLength = diffs[diffs.Count / 2];
        gridAnchor = beats[0];
        //un marker mancante (distanza = 2 battiti) non è un problema; lo è un marker fuori posto (griglie sovrapposte)
        int irregular = 0;
        for(int i = 1; i < beats.Count; i++){
            double d = beats[i] - beats[i - 1];
            double k = Math.Round(d / beatLength);
            if(k < 1 || Math.Abs(d - k * beatLength) > 0.001) irregular++;
        }

        double gridBpm = 60.0 / beatLength;
        sb.AppendLine("Griglia del Tempo Track: " + gridBpm.ToString("0.##") + " BPM, primo battito a " + gridAnchor.ToString("0.000") + " s (" + markerCount + " marker)");
        if(irregular > 0){
            sb.AppendLine("⚠ " + irregular + " battiti non regolari: probabilmente ci sono più griglie sovrapposte. Nel Tempo Track cancella i marker e rigenerali una volta sola.");
            return false;
        }

        if(Math.Abs(gridBpm - chart.Bpm) > 0.5){
            bpmMismatch = true;
            sb.AppendLine("⚠ Il BPM dell'asset (" + chart.Bpm + ") è diverso da quello della griglia (" + gridBpm.ToString("0.##") + ").");
            sb.AppendLine("   Il gioco usa il BPM dell'asset per il tempo delle hold note: correggilo nell'Inspector del chart prima di applicare.");
        }

        gridValid = true;
        return true;
    }

    private static bool IsOnBeat(TempoTrack track, TempoMarker marker){
        if(track.OnBeat != null) return marker.ID == track.OnBeat.ID;
        return marker.name.Contains("On Beat");
    }

    // ---------- ANALISI ----------

    private void Analyze(bool setCompensation){
        var sb = new StringBuilder();
        moves.Clear();
        if(!ReadChart(sb)){ report = sb.ToString(); return; }

        double quarter = beatLength / 4.0;

        //note già sulla griglia (momento perfetto entro ±3 ms da un sedicesimo)
        int onGrid = 0;
        foreach(var n in notes){
            double x = (n.PerfectHead(assetHalfCrochet) - gridAnchor) / quarter;
            if(Math.Abs(x - Math.Round(x)) * quarter <= 0.003) onGrid++;
        }
        sb.AppendLine("Note già sulla griglia (±3 ms): " + onGrid + "/" + notes.Count);
        sb.AppendLine();

        //1) riferimento: per le tap "inizio + X" e "momento perfetto − Y" danno lo stesso risultato, per le hold no
        //   (la testa è mezzo battito dopo l'inizio). Si decide in base a come è stato costruito il chart:
        //   - pochi momenti perfetti sulla griglia → chart "vecchio stile", con il suono sull'inizio delle clip
        //     (verificato sull'audio, dicembre 2026, sia per le tap sia per le hold);
        //   - la maggior parte sulla griglia → chart già allineato, il suono è sul momento perfetto.
        bool aligned = notes.Count > 0 && onGrid >= notes.Count / 2;
        var suggested = aligned ? ReferencePoint.PerfectMoment : ReferencePoint.ClipStart;
        sb.AppendLine(aligned
            ? "Chart già allineato in gran parte: il suono è sul MOMENTO PERFETTO delle note."
            : "Chart non ancora allineato: come nei chart di MyDEMO fino a dicembre 2026, il suono è sull'INIZIO delle clip.");

        //2) compensazione: può portare al sedicesimo successivo o al precedente. Si sceglie quella che rende il chart
        //   "musicale": in un chart la maggior parte delle note cade su battiti e mezzi battiti, poche sui sedicesimi dispari
        sb.AppendLine("Dove cadono le note (battito / mezzo battito / sedicesimi dispari):");
        RefStats best = default;
        bool first = true;
        foreach(var candidate in Hypotheses(suggested, quarter)){
            sb.AppendLine("  compensazione " + candidate.compMs.ToString("+0;-0").PadLeft(4) + " ms:  " + candidate.onBeat + " / " + candidate.onHalf + " / " + candidate.odd);
            if(first || candidate.odd < best.odd){ best = candidate; first = false; }
        }
        sb.AppendLine("→ Proposta: suono sull'" + (suggested == ReferencePoint.ClipStart ? "INIZIO della clip" : "MOMENTO PERFETTO") + ", compensazione " + best.compMs.ToString("+0;-0") + " ms (coerenza con la griglia " + best.coherence.ToString("0.00") + ", 1 = perfetta).");
        sb.AppendLine("  Se il chart è stato costruito in modo diverso, cambia \"Il suono è su\" a mano e premi Anteprima.");

        if(best.coherence < 0.3f){
            sb.AppendLine("⚠ Coerenza bassa: le note non seguono la griglia in modo regolare. Controlla BPM e Offset del Tempo Track prima di allineare.");
        }

        if(setCompensation){
            referencePoint = suggested;
            compensationMs = (float)Math.Round(best.compMs);
            sb.AppendLine("Impostazioni aggiornate con questi valori. Premi Anteprima per vedere gli spostamenti.");
        }

        report = sb.ToString();
    }

    private struct RefStats{ public ReferencePoint reference; public int onBeat, onHalf, odd; public double compMs; public float coherence; }

    //le due compensazioni possibili per un riferimento: verso il sedicesimo successivo e verso il precedente
    private List<RefStats> Hypotheses(ReferencePoint reference, double quarter){
        //media circolare della fase dei punti di riferimento rispetto ai sedicesimi
        double sx = 0, sy = 0;
        foreach(var n in notes){
            double phase = 2 * Math.PI * ((Reference(n, reference) - gridAnchor) / quarter);
            sx += Math.Cos(phase);
            sy += Math.Sin(phase);
        }
        double mean = Math.Atan2(sy, sx) / (2 * Math.PI); //da -0.5 a 0.5 sedicesimi
        float coherence = notes.Count > 0 ? (float)(Math.Sqrt(sx * sx + sy * sy) / notes.Count) : 0f;

        double shortest = -mean * quarter; //compensazione più corta (secondi)
        double other = shortest >= 0 ? shortest - quarter : shortest + quarter;

        var result = new List<RefStats>();
        foreach(double comp in new[]{ shortest, other }){
            var stats = new RefStats{ reference = reference, compMs = comp * 1000.0, coherence = coherence };
            foreach(var n in notes){
                long index = (long)Math.Round((Reference(n, reference) + comp - gridAnchor) / quarter);
                long position = ((index % 4) + 4) % 4;
                if(position == 0) stats.onBeat++;
                else if(position == 2) stats.onHalf++;
                else stats.odd++;
            }
            result.Add(stats);
        }
        return result;
    }

    private double Reference(NoteInfo n, ReferencePoint reference){
        return reference == ReferencePoint.ClipStart ? n.clip.start : n.PerfectHead(assetHalfCrochet);
    }

    private double ReferenceRelease(NoteInfo n, ReferencePoint reference){
        return reference == ReferencePoint.ClipStart ? n.clip.end : n.PerfectRelease(assetHalfCrochet);
    }

    // ---------- ANTEPRIMA ----------

    private void Preview(){
        var sb = new StringBuilder();
        moves.Clear();
        if(!ReadChart(sb)){ report = sb.ToString(); return; }

        double compensation = compensationMs / 1000.0;
        var usedByTrack = new Dictionary<TrackAsset, HashSet<long>>();

        foreach(var n in notes){
            var move = new Move{ note = n };
            moves.Add(move);

            if(!Snap(Reference(n, referencePoint) + compensation, out double head, out string reason)){
                move.skipReason = reason;
                continue;
            }

            //due note della stessa corsia sullo stesso punto: la seconda resta da controllare
            if(!usedByTrack.TryGetValue(n.track, out var used)){ used = new HashSet<long>(); usedByTrack[n.track] = used; }
            long key = (long)Math.Round(head * 10000.0);
            if(used.Contains(key)){ move.skipReason = "sovrapposta a un'altra nota della stessa corsia"; continue; }

            if(n.isHold){
                //nei chart "vecchio stile" le hold non seguono sempre la stessa regola delle tap: in alcuni brani sono
                //spostate di un sedicesimo. Tra le due posizioni possibili scelgo quella su battito o mezzo battito
                //(le hold partono quasi sempre lì) e la segnalo da verificare
                double holdShift = 0;
                double quarter = beatLength / 4.0;
                if(referencePoint == ReferencePoint.ClipStart && gridType != GridType.Eighth){
                    double index = (head - gridAnchor) / quarter;
                    long rounded = (long)Math.Round(index);
                    bool onQuarterGrid = Math.Abs(index - rounded) < 0.01;
                    if(onQuarterGrid && rounded % 2 != 0){
                        holdShift = quarter;
                        head += holdShift;
                        move.reviewNote = "hold: testa spostata sul battito/mezzo battito successivo (" + (head - quarter).ToString("0.000") + " s → " + head.ToString("0.000") + " s)";
                        key = (long)Math.Round(head * 10000.0);
                        if(used.Contains(key)){ move.skipReason = "sovrapposta a un'altra nota della stessa corsia"; move.reviewNote = null; continue; }
                    }
                }

                if(!Snap(ReferenceRelease(n, referencePoint) + compensation, out double release, out reason)){
                    move.skipReason = "fine della hold: " + reason;
                    move.reviewNote = null;
                    continue;
                }
                release += holdShift;
                move.newStart = head - assetHalfCrochet - n.offsetStart;
                double newEnd = release + assetHalfCrochet - n.offsetEnd;
                move.newDuration = newEnd - move.newStart;
                if(release - head < beatLength / 4.0 - 0.0001){ move.skipReason = "hold troppo corta dopo l'aggancio"; move.reviewNote = null; continue; }
            }else{
                move.newStart = head - n.clip.duration / 2.0;
                move.newDuration = n.clip.duration;
            }
            used.Add(key);
        }

        //riepilogo
        int toMove = 0, unchanged = 0, skipped = 0;
        double sum = 0, maxAbs = 0;
        foreach(var m in moves){
            if(m.skipReason != null){ skipped++; continue; }
            double delta = m.newStart - m.note.clip.start;
            if(Math.Abs(delta) < 0.0005 && Math.Abs(m.newDuration - m.note.clip.duration) < 0.0005){ unchanged++; continue; }
            toMove++;
            sum += delta;
            maxAbs = Math.Max(maxAbs, Math.Abs(delta));
        }

        sb.AppendLine();
        sb.AppendLine("ANTEPRIMA (riferimento: " + (referencePoint == ReferencePoint.ClipStart ? "inizio clip" : "momento perfetto") + ", compensazione " + compensationMs.ToString("0") + " ms, griglia " + gridType + ")");
        sb.AppendLine("  da spostare: " + toMove + "   (spostamento medio " + (toMove > 0 ? (sum / toMove * 1000).ToString("+0;-0") : "0") + " ms, massimo " + (maxAbs * 1000).ToString("0") + " ms)");
        sb.AppendLine("  già a posto: " + unchanged);
        sb.AppendLine("  da controllare a mano (non verranno toccate): " + skipped);
        if(bpmMismatch) sb.AppendLine("⚠ Applica è disattivato finché il BPM dell'asset non coincide con quello della griglia.");

        int reviews = 0;
        foreach(var m in moves) if(m.skipReason == null && m.reviewNote != null) reviews++;
        if(reviews > 0) sb.AppendLine("  di cui hold da verificare a orecchio dopo l'applicazione: " + reviews);

        if(skipped > 0){
            sb.AppendLine();
            sb.AppendLine("Note NON spostate, da controllare a mano (tempo nella timeline, corsia, motivo):");
            int shown = 0;
            foreach(var m in moves){
                if(m.skipReason == null) continue;
                if(shown++ >= 80){ sb.AppendLine("  …"); break; }
                sb.AppendLine("  " + m.note.clip.start.ToString("0.000") + " s  " + m.note.track.name + "  " + m.skipReason);
            }
        }

        if(reviews > 0){
            sb.AppendLine();
            sb.AppendLine("Hold spostate ma da verificare (se la testa ti sembra in ritardo di un sedicesimo, anticipala a mano):");
            int shown = 0;
            foreach(var m in moves){
                if(m.skipReason != null || m.reviewNote == null) continue;
                if(shown++ >= 80){ sb.AppendLine("  …"); break; }
                sb.AppendLine("  " + m.note.track.name + "  " + m.reviewNote);
            }
        }

        report = sb.ToString();
    }

    //aggancia un tempo al punto di griglia più vicino; false se è troppo vicino alla metà tra due punti
    private bool Snap(double time, out double snapped, out string reason){
        var candidates = new List<double>();
        AddNearest(candidates, time, gridType == GridType.Eighth ? beatLength / 2.0 : beatLength / 4.0);
        if(gridType == GridType.QuarterAndTriplets) AddNearest(candidates, time, beatLength / 3.0);
        candidates.Sort((a, b) => Math.Abs(a - time).CompareTo(Math.Abs(b - time)));

        snapped = candidates[0];
        reason = null;

        //secondo candidato diverso dal primo
        double second = double.NaN;
        foreach(var c in candidates) if(Math.Abs(c - snapped) > 0.0005){ second = c; break; }
        if(double.IsNaN(second)) return true;

        double ratio = Math.Abs(time - snapped) / Math.Abs(second - snapped); //0 = sul punto, 0.5 = a metà strada
        if(ratio > 0.5 - ambiguityMargin){
            reason = "a metà strada tra due punti della griglia (" + ((time - snapped) * 1000).ToString("+0;-0") + " ms dal più vicino)";
            return false;
        }
        return true;
    }

    private void AddNearest(List<double> list, double time, double step){
        double x = (time - gridAnchor) / step;
        double floor = Math.Floor(x);
        list.Add(gridAnchor + floor * step);
        list.Add(gridAnchor + (floor + 1) * step);
    }

    // ---------- APPLICAZIONE ----------

    private void Apply(){
        var tracks = new HashSet<UnityEngine.Object>();
        foreach(var m in moves) if(m.skipReason == null) tracks.Add(m.note.track);
        tracks.Add(chart);

        var targets = new List<UnityEngine.Object>(tracks).ToArray();
        Undo.RecordObjects(targets, "Chart Aligner");

        int applied = 0;
        foreach(var m in moves){
            if(m.skipReason != null) continue;
            if(Math.Abs(m.newStart - m.note.clip.start) < 0.0005 && Math.Abs(m.newDuration - m.note.clip.duration) < 0.0005) continue;
            m.note.clip.start = m.newStart;
            m.note.clip.duration = m.newDuration;
            applied++;
        }

        foreach(var t in targets) EditorUtility.SetDirty(t);
        TimelineEditor.Refresh(RefreshReason.ContentsModified);

        //tengo da parte le note da controllare: dopo l'applicazione si possono ancora selezionare nella Timeline
        toReview.Clear();
        var reviewText = new StringBuilder();
        foreach(var m in moves){
            if(m.skipReason == null && m.reviewNote == null) continue;
            toReview.Add(m.note.clip);
            reviewText.AppendLine("  " + m.note.clip.start.ToString("0.000") + " s  " + m.note.track.name + "  " + (m.skipReason ?? m.reviewNote));
        }

        moves.Clear();
        Analyze(false);
        report = "Applicato: " + applied + " note spostate. Salva il progetto (Ctrl+S) per scrivere il chart su disco; Ctrl+Z per annullare.\n"
               + (toReview.Count > 0 ? "\nDa controllare (" + toReview.Count + "): note non spostate e hold da verificare\n" + reviewText + "\n" : "\n")
               + report;
    }

    private readonly List<TimelineClip> toReview = new List<TimelineClip>();

    private void SelectSkipped(){
        var clips = new List<TimelineClip>();
        foreach(var m in moves) if(m.skipReason != null || m.reviewNote != null) clips.Add(m.note.clip);
        if(clips.Count == 0) clips.AddRange(toReview); //dopo Applica
        TimelineEditor.selectedClips = clips.ToArray();
        TimelineEditor.Refresh(RefreshReason.WindowNeedsRedraw);
    }
}
