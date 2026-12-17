# Prompt 02 - Modelli di dominio, configurazione e utility

Implementa esclusivamente le cartelle `Models/` e `Utilities/` del progetto `HospitalFlow` (.NET 10, `Nullable` abilitato, namespace file-scoped `HospitalFlow.Models` e `HospitalFlow.Utilities`), rispettando l'architettura approvata e le regole di `AGENTS.md`.

Non scrivere ancora codice per `Services/`, `Workers/`, `UI/` o `Program.cs`.

## 1. Cartella `Models/`
Crea i seguenti file:
- `Enums.cs`: `ArrivalSource` (`Autonomo`, `Ambulanza`), `TriageCode` (`Rosso`, `Arancione`, `Verde`, `Bianco`), `PatientStatus` (`InArrivo`, `InAttesaTriage`, `InTriage`, `InAttesaVisita`, `InVisita`, `Dimesso`, `Respinto`, `Dirottato`, `Annullato`), `LogSeverity` (`Info`, `Warning`, `Error`).
- `Patient.cs`: classe con ID univoco, `ArrivalSource`, `TriageCode?` (assegnato in triage), `PatientStatus`, timestamp monotoni (`long`, da `Stopwatch.GetTimestamp()`) per arrivo, inizio/fine triage, ingresso coda visite, inizio/fine visita, più contatori `AgingPromotionsCount` e `ResourceRetryCount`.
- `Nurse.cs`, `Doctor.cs`, `ExamRoom.cs`: record immutabili leggeri (`Id`, `Name`).
- `SimulationConfig.cs`: record immutabile con tutti i parametri della simulazione:
  - `TriageQueueCapacity`, `NurseCount`, `DoctorCount`, `ExamRoomCount`
  - intervalli min/max arrivi (ms) per Autonomi e Ambulanze
  - durate min/max triage (ms) e durate min/max visita (ms) per ciascun `TriageCode`
  - `EnableAging` (`bool`), `AgingIntervalMs`
  - `AmbulanceQueueTimeoutMs`, `ExamRoomTimeoutMs`, `MaxResourceRetries`
  - `MaxDurationSeconds` (`int?`, opzionale) e `Seed` (`int?`, opzionale)
  - includi un metodo `Validate()` che verifichi i vincoli base e 4 preset statici pronti all'uso (`Normal`, `TriageOverload`, `ResourceContention`, `StarvationStress`).
- `VisitQueueItem.cs`: record/classe che associa `Patient`, `SequenceNumber` (`long`, tie-breaker FIFO) ed `EnqueuedTimestamp` (`long`).
- `LogEvent.cs`: record immutabile (`Elapsed`, `Severity`, `Stage`, `Message`, `Code`).
- `SimulationSnapshot.cs`: record immutabile con statistiche aggregate globali, ripartizione per `TriageCode` e per `ArrivalSource`, stato istantaneo code/risorse, conteggi di `AgingPromotions` e `ResourceTimeouts`/`ResourceRetries`, e tempi min/medio/max di attesa e visita.

## 2. Cartella `Utilities/`
Crea i seguenti file:
- `IdGenerator.cs`: generatore thread-safe (`Interlocked.Increment`) per ID paziente e numeri di sequenza FIFO.
- `RandomProvider.cs`: generatore casuale thread-safe che usa `Random.Shared` quando `seed == null`, oppure un'istanza `Random(seed.Value)` protetta da `System.Threading.Lock` per riproducibilità. Espone metodi helper (`NextInt`, `NextDouble`, `NextDelayMs`).
- `TimeHelper.cs`: helper statici su clock monotono (`Stopwatch.GetTimestamp`, `Stopwatch.GetElapsedTime`) e formattazione leggibile di `TimeSpan` / millisecondi.
- `InputValidator.cs`: metodi statici puri per leggere e validare da `System.Console` interi, booleani e interi opzionali con vincoli min/max.

## Vincoli di output
- Il codice deve compilare pulito con `dotnet build` su .NET 10 senza dipendenze esterne.
- Rispondi in modo conciso: fornisci i file richiesti e al massimo 3–5 bullet sintetici sulle scelte principali di design o thread-safety.