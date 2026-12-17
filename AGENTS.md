# AGENTS.md — Istruzioni di progetto per HospitalFlow

## Contesto
Stiamo sviluppando `HospitalFlow`, un'applicazione Console in C# (.NET 10) che simula un pronto soccorso a due stadi per un progetto universitario di programmazione concorrente e asincrona.

## Vincoli tecnici inderogabili
- Linguaggio e runtime: C# su .NET 10.
- Tipologia: Applicazione Console basata esclusivamente su `System.Console` (nessuna libreria UI esterna come Spectre.Console).
- Aree core da coprire: Concorrenza (Task, thread-safety, Interlocked/lock), Asincronia (async/await, Task.WhenAll, CancellationToken, gestione errori/timeout), Produttori-Consumatori (buffer limitati e code concorrenti), Sincronizzazione risorse limitate (SemaphoreSlim, prevenzione deadlock e starvation).
- L'Area E (Parallel.For/ForEach) è rimandata a una fase successiva: non implementarla ora.

## Regole di sviluppo e stile
- Privilegia codice chiaro, idiomatico e facilmente spiegabile a un esame orale: evita over-engineering, pattern non necessari o astrazioni eccessive.
- Rispetta i principi SOLID e separa le responsabilità nelle cartelle `Models/`, `Services/`, `Workers/`, `UI/`, `Utilities/`.
- Procedi sempre in modo incrementale: genera solo i file richiesti dal prompt corrente.
- Commenta brevemente solo le scelte di sincronizzazione non banali (perché un lock, perché un SemaphoreSlim, ordine di acquisizione risorse).
- Non modificare scelte architetturali già concordate senza segnalarlo prima.

## Stile delle risposte
- Sii conciso e diretto: niente premesse, ripetizioni o riassunti lunghi.
- Quando scrivi codice, fornisci solo i file richiesti e al massimo 3–5 bullet sintetici sulle scelte di sincronizzazione non ovvie.
- Quando rispondi a domande teoriche o di design, usa elenchi compatti e vai subito al punto.