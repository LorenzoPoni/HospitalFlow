# Requisiti — HospitalFlow

## 1. Obiettivo
Realizzare un simulatore di pronto soccorso in **C# (.NET 10)** con interfaccia Console standard, strutturato come pipeline concorrente a due stadi (*Triage* → *Visita*), focalizzato sui meccanismi di concorrenza, asincronia, produttori/consumatori e sincronizzazione di risorse limitate.

## 2. Vincoli tecnologici e di perimetro
- **Stack:** C#, .NET 10, Applicazione Console basata esclusivamente su `System.Console` (zero librerie UI esterne).
- **Aree core coperte:** A (Programmazione concorrente), B (Programmazione asincrona), C (Produttori e consumatori), D (Sincronizzazione e risorse condivise).
- **Area E (Programmazione parallela):** esclusa dalla fase core; prevista come eventuale estensione finale.
- **Versionamento:** codice, documentazione e prompt tracciati su Git/GitHub.

## 3. Requisiti funzionali
- **FR1 — Generazione dual-source:** due produttori asincroni indipendenti generano arrivi *Autonomi* e in *Ambulanza*, con frequenze e distribuzioni di gravità distinte.
- **FR2 — Coda di ingresso al Triage limitata:** buffer condiviso a capacità massima configurabile. A coda piena gli arrivi autonomi vengono respinti immediatamente; le ambulanze possono attendere un breve timeout configurabile prima di essere dirottate.
- **FR3 — Stadio 1 (Triage):** un pool limitato di Infermieri valuta asincronamente i pazienti e assegna il codice colore (`Rosso`, `Arancione`, `Verde`, `Bianco`).
- **FR4 — Coda visite a priorità con aging:** i pazienti triagiati vengono ordinati per urgenza clinica (FIFO a parità di punteggio). Un flag configurabile (`EnableAging`) abilita o disabilita l'aumento progressivo di priorità basato sul tempo di attesa, permettendo il confronto sperimentale contro la starvation.
- **FR5 — Stadio 2 (Visita):** un pool limitato di Medici e un pool limitato di Ambulatori operano in modo concorrente. Ogni visita richiede simultaneamente 1 Medico e 1 Ambulatorio, acquisiti con ordine fisso e timeout sulla seconda risorsa.
- **FR6 — Menu Console e configurazione:** menu testuale con preset di carico (normale, sovraffollamento triage, contesa medici/ambulatori, stress starvation/aging) e modifica manuale dei parametri con validazione dell'input, incluso un `Seed` opzionale per riprodurre scenari identici.
- **FR7 — Ciclo di vita e shutdown controllato:** supporto a durata massima opzionale, arresto graduale da tastiera (`Q`, ferma gli arrivi e completa i pazienti già accettati) e arresto immediato (`Ctrl+C`, cancellazione cooperativa via `CancellationToken`).
- **FR8 — Monitoraggio live e report finale:** stream cronologico di log con riga di stato periodica durante l'esecuzione; schermata finale con statistiche aggregate globali, per codice colore e per fonte (arrivi, respinti/dirottati, triagiati, visitati, interrotti, tempi min/medio/max, promozioni aging, timeout/retry risorse).

## 4. Requisiti non funzionali
- **NFR1 — Correttezza concorrente:** assenza di race condition, prevenzione di deadlock e livelock, prevenzione dimostrabile della starvation e rilascio garantito delle risorse in ogni percorso di uscita.
- **NFR2 — Asincronia non bloccante:** uso sistematico di `async/await` e `Task.WhenAll`; divieto di `Thread.Sleep`, `.Wait()`, `.Result` e busy-waiting.
- **NFR3 — Osservabilità errori:** nessun task fire-and-forget non tracciato; gestione esplicita di `OperationCanceledException` e di eventuali eccezioni impreviste.
- **NFR4 — Decoupling I/O:** la stampa su `System.Console` non deve bloccare sezioni critiche né generare output sovrapposti.
- **NFR5 — Leggibilità didattica:** architettura modulare secondo principi SOLID, priva di over-engineering e completamente spiegabile in sede di discussione orale.