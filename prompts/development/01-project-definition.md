# Prompt 01 - Definizione del progetto e architettura (Hospital Flow)

Voglio sviluppare un'applicazione Console in C# con .NET 10 chiamata `HospitalFlow`, rispettando le regole definite in `AGENTS.md`.

L'obiettivo è simulare un pronto soccorso con flusso a due stadi:
1. Generazione concorrente dei pazienti da due fonti distinte (accessi autonomi e ambulanze).
2. Coda di ingresso al Triage con capacità massima limitata (gestione dei pazienti respinti/dirottati in caso di sovraffollamento).
3. Stadio 1 (Triage): un numero limitato di Infermieri valuta i pazienti in modo asincrono e assegna un codice colore di priorità (Rosso, Arancione, Verde, Bianco).
4. Coda visite a priorità con meccanismo di aging per prevenire la starvation dei codici meno urgenti.
5. Stadio 2 (Visita): un numero limitato di Medici e un numero limitato di Ambulatori lavorano in modo concorrente; ogni visita richiede contemporaneamente 1 Medico e 1 Ambulatorio, gestendo correttamente l'ordine di acquisizione e i timeout per prevenire deadlock.
6. Interfaccia Console standard (`System.Console`) con menu iniziale, configurazione dei parametri di simulazione, interruzione controllata tramite `CancellationToken` e schermata finale con statistiche aggregate.

Prima di scrivere qualsiasi riga di codice:
1. Analizza il problema e formalizza i requisiti funzionali e non funzionali.
2. Proponi la struttura dettagliata delle classi (suddivise in `Models`, `Services`, `Workers`, `UI`, `Utilities`) con le responsabilità di ciascuna.
3. Specifica esattamente quali primitive di sincronizzazione e strutture dati useremo per: coda di triage limitata, coda visite a priorità con aging, pool Infermieri, coppia Medico + Ambulatorio, e contatori delle statistiche.
4. Evidenzia i rischi principali di race condition, deadlock e starvation e come il design proposto li previene.

Per ora non scrivere codice C#: voglio prima revisionare e approvare il progetto.