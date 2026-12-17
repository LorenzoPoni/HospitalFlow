# Architettura — HospitalFlow

## 1. Struttura dell'applicazione
```text
HospitalFlow/
├── Program.cs          # Composition root, menu loop e gestione Ctrl+C
├── Models/             # Entità di dominio, enum, configurazione e DTO immutabili
├── Services/           # Code concorrenti, pool risorse, statistiche e orchestratore
├── Workers/            # Produttori e consumatori asincroni dei due stadi
├── UI/                 # Menu testuale e monitor console asincrono
└── Utilities/          # Generatore ID, RNG riproducibile, tempi monotoni, validazione
```

Non viene introdotto alcun container DI né interfacce ridondanti: le dipendenze sono istanziate e collegate in modo esplicito per ogni sessione di simulazione.

## 2. Responsabilità delle principali classi
- **Models/**
  - `Enums.cs`: `ArrivalSource`, `TriageCode`, `PatientStatus`, `LogSeverity`.
  - `Patient.cs`: stato e timestamp monotoni del paziente lungo la pipeline (un solo owner logico per fase).
  - `Nurse.cs`, `Doctor.cs`, `ExamRoom.cs`: entità nominali leggere per tracciare le risorse nei log.
  - `SimulationConfig.cs`: record immutabile con tutti i parametri (capienze, risorse, tempi, `EnableAging`, intervallo aging, timeout, durata, `Seed`).
  - `VisitQueueItem.cs`, `LogEvent.cs`, `SimulationSnapshot.cs`: wrapper coda visite, eventi di log e fotografia immutabile delle statistiche.
- **Services/**
  - `TriageQueueService.cs`: incapsula il `Channel<Patient>` bounded (ingresso non bloccante per autonomi, con timeout per ambulanze, `Complete()`).
  - `VisitPriorityQueueService.cs`: coda visite thread-safe a priorità con *lazy aging* (disattivabile via `EnableAging`) e tie-breaker FIFO.
  - `NursePoolService.cs`: pool limitato di infermieri per lo Stadio 1.
  - `VisitResourcePoolService.cs`: acquisizione coordinata e deadlock-free di `Doctor + ExamRoom` con rilascio garantito via `VisitLease` (`IDisposable`).
  - `StatisticsService.cs`: aggregazione thread-safe dei contatori e calcolo degli snapshot.
  - `SimulationEngine.cs`: orchestratore del ciclo di vita, avvio worker, shutdown a cascata e raccolta errori.
- **Workers/**
  - `PatientGeneratorWorker.cs`: produttore asincrono riutilizzabile (istanziato per Autonomi e Ambulanze).
  - `TriageDispatcherWorker.cs`: consumatore singolo della coda triage; acquisisce un infermiere prima di estrarre il paziente e avvia la valutazione asincrona.
  - `VisitWorker.cs`: consumatore dello Stadio 2; estrae il paziente più urgente, acquisisce `Doctor + ExamRoom` con gestione retry/timeout ed esegue la visita.
- **UI/**
  - `ConsoleMenu.cs`: menu iniziale, preset, modifica parametri e stampa tabellare del report finale.
  - `ConsoleLiveMonitor.cs`: singolo consumer asincrono su `System.Console` per stream cronologico di log, riga periodica di stato (`PeriodicTimer`) e lettura non bloccante del tasto `Q`.
- **Utilities/**
  - `IdGenerator.cs`, `RandomProvider.cs`, `TimeHelper.cs`, `InputValidator.cs`.

## 3. Relazioni tra i componenti
```text
[Autonomi]  ──┐                                 ┌──> [VisitWorker 1..K] ──> (Doctor + ExamRoom)
              ├─> [TriageQueue (bounded)] ──> [TriageDispatcher + NursePool] ──> [VisitPriorityQueue]
[Ambulanze] ──┘           │                                                              │
                     (respinti/dirottati)                                         (lazy aging)
                          └───────────────────> [StatisticsService] <────────────────────┘
                                                        │
                                               [ConsoleLiveMonitor]
```

## 4. Gestione dei task e ciclo di vita
`SimulationEngine` avvia in parallelo i due `PatientGeneratorWorker`, il `TriageDispatcherWorker`, `K` istanze di `VisitWorker` (dimensionate su `Math.Max(NumMedici, NumAmbulatori)` per rendere osservabile la contesa) e il `ConsoleLiveMonitor`. Nel `TriageDispatcherWorker` i task di triage attivi sono tracciati in una semplice `List<Task>` gestita dal solo loop del dispatcher e ripulita periodicamente dai task completati.

Lo spegnimento supporta due modalità cooperative:
1. **Arresto graduale (`Q` o fine durata):** annulla il token dei soli generatori → attende fine produttori → chiama `Complete()` sulla coda triage → attende `TriageDispatcherWorker` e i task di triage residui (`Task.WhenAll`) → chiama `Complete()` sulla coda visite → attende tutti i `VisitWorker` (`Task.WhenAll`) → ferma il monitor e stampa il report.
2. **Arresto immediato (`Ctrl+C`):** annulla un `CancellationToken` globale collegato a tutti i worker e alle attese asincrone; tutti i blocchi `finally`/`using` rilasciano le risorse e `Task.WhenAll` attende il rientro pulito di ogni task prima del report.

## 5. Strategie di sincronizzazione
| Componente | Struttura dati | Primitive | Scopo |
| --- | --- | --- | --- |
| Coda Triage | `Channel<Patient>` bounded (`FullMode = Wait`) | Internamente thread-safe | Backpressure reale; `TryWrite` restituisce `false` a buffer pieno per contare esattamente i respinti (a differenza di `DropWrite`). |
| Coda Visite | `List<VisitQueueItem>` | `System.Threading.Lock` + `SemaphoreSlim(0)` + CTS chiusura | Supporta *lazy aging* ricalcolando la priorità in estrazione (non possibile con `PriorityQueue` standard) senza timer dedicati. |
| Pool Infermieri | `ConcurrentQueue<Nurse>` | `SemaphoreSlim(N, N)` | Acquisizione dopo `WaitToReadAsync` per non sprecare permessi a coda vuota e non estrarre pazienti senza infermiere libero. |
| Medico + Ambulatorio | Due `ConcurrentQueue` | Due `SemaphoreSlim` (`M, M` e `A, A`) | Ordine globale fisso `Doctor → ExamRoom`, timeout su `ExamRoom` con rilascio immediato di `Doctor` e backoff esponenziale con jitter (prevenzione deadlock e livelock). Rilascio inverso via `VisitLease`. |
| Statistiche | Campi `long` + array fissi per enum | `Interlocked` (`Increment`, `Add`, `Read`, `CompareExchange`) | Zero contesa da lock su percorsi caldi; snapshot finale esatto al 100% dopo `Task.WhenAll`. |
| Console I/O | `Channel<LogEvent>` bounded (`DropOldest`) | Singolo consumer + `PeriodicTimer` + `System.Threading.Lock` | Disaccoppia l'I/O lento dai worker e impedisce corruzione di colori/righe. |

**Prevenzione starvation:** quando `EnableAging = true`, la priorità effettiva scala con il tempo di attesa monotono (`Stopwatch`) fino a superare codici più gravi arrivati successivamente; a parità di punteggio vince il `SequenceNumber` FIFO. In Stadio 2, dopo `MaxResourceRetries` timeout sull'ambulatorio, il worker passa a un'attesa estesa controllata evitando cicli infiniti di rilascio.

## 6. Gestione degli errori
- **Propagazione e tracciamento:** nessun task fire-and-forget; ogni eccezione inattesa nei worker viene catturata, registrata e riportata a fine simulazione.
- **Cancellazione pulita:** `OperationCanceledException` è gestita esplicitamente nei loop dei worker come normale terminazione cooperativa, distinguendola dagli errori applicativi.
- **Integrità delle risorse:** ogni risorsa acquisita (`Nurse`, `Doctor`, `ExamRoom