namespace HospitalFlow.Models;

public enum ArrivalSource
{
    Autonomo = 0,
    Ambulanza = 1
}

public enum TriageCode
{
    Rosso = 0,
    Arancione = 1,
    Verde = 2,
    Bianco = 3
}

public enum PatientStatus
{
    InArrivo,
    InAttesaTriage,
    InTriage,
    InAttesaVisita,
    InVisita,
    Dimesso,
    Respinto,
    Dirottato,
    Annullato
}

public enum LogSeverity
{
    Info,
    Warning,
    Error
}