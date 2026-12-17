# Prompt 03 - Revisione architetturale della proposta di sviluppo

## Contesto e richiesta
Portata in revisione la proposta architetturale completa generata dalla chat di sviluppo in risposta a `prompts/development/01-project-definition.md`, comprensiva di:
- Analisi del problema, requisiti funzionali (FR1–FR8) e non funzionali (NFR1–NFR6) e modello di shutdown a cascata (`Q` drain vs `Ctrl+C` abort).
- Struttura delle classi suddivise in `Models/`, `Services/`, `Workers/`, `UI/` e `Utilities/`.
- Scelta delle primitive di sincronizzazione (`Channel` bounded con `FullMode.Wait`, `List` + `System.Threading.Lock` + `SemaphoreSlim(0)` con *lazy aging*, `NursePoolService`, coppia `Doctor → ExamRoom` con timeout/backoff/jitter e `VisitLease`, statistiche `Interlocked`, `ConsoleLiveMonitor` asincrono).
- Analisi dei rischi di race condition, deadlock, livelock e starvation.

Richiesta di valutazione tecnica della proposta e correzione della prolissità eccessiva nelle risposte della chat di sviluppo.

## Esito e decisioni
Architettura **approvata** nel suo impianto tecnico (idonea a coprire le aree A, B, C, D e ben difendibile all'esame orale), con **3 aggiustamenti** da applicare prima della scrittura del codice:
1. **Semplificazione `ConsoleLiveMonitor`:** eliminati header fisso e manipolazione del cursore; sostituiti con uno stream cronologico di log e una riga periodica di stato generata via `PeriodicTimer`.
2. **Flag `EnableAging` in `SimulationConfig`:** introdotto un booleano esplicito per poter eseguire esperimenti ripetibili a parità di `Seed` (con e senza aging) e documentare la prevenzione della starvation in `docs/EXPERIMENTS.md`.
3. **Snellimento `TriageDispatcherWorker`:** tracciamento dei task di triage attivi mantenuto minimale tramite una `List<Task>` locale al loop single-reader, ripulita periodicamente prima del `Task.WhenAll` finale.

**Aggiornamento metodo di lavoro:** aggiunta una sezione `## Stile delle risposte` in `AGENTS.md` e inviato un messaggio di allineamento alla chat di sviluppo per vincolarla a risposte concise (solo file richiesti e 3–5 bullet sintetici).