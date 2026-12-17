using System;
using System.Collections.Generic;

namespace HospitalFlow.Models;

public sealed record DurationRange(int MinMs, int MaxMs);

public sealed record SimulationConfig(
    int TriageQueueCapacity,
    int NurseCount,
    int DoctorCount,
    int ExamRoomCount,
    DurationRange AutonomousArrivalInterval,
    DurationRange AmbulanceArrivalInterval,
    DurationRange TriageDuration,
    DurationRange VisitDurationRosso,
    DurationRange VisitDurationArancione,
    DurationRange VisitDurationVerde,
    DurationRange VisitDurationBianco,
    bool EnableAging,
    int AgingIntervalMs,
    int AmbulanceQueueTimeoutMs,
    int ExamRoomTimeoutMs,
    int MaxResourceRetries,
    int? MaxDurationSeconds = null,
    int? Seed = null)
{
    public DurationRange GetVisitDuration(TriageCode code) => code switch
    {
        TriageCode.Rosso => VisitDurationRosso,
        TriageCode.Arancione => VisitDurationArancione,
        TriageCode.Verde => VisitDurationVerde,
        TriageCode.Bianco => VisitDurationBianco,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Codice triage non valido.")
    };

    public void Validate()
    {
        var errors = new List<string>();

        if (TriageQueueCapacity < 1)
            errors.Add("TriageQueueCapacity deve essere >= 1.");
        if (NurseCount < 1)
            errors.Add("NurseCount deve essere >= 1.");
        if (DoctorCount < 1)
            errors.Add("DoctorCount deve essere >= 1.");
        if (ExamRoomCount < 1)
            errors.Add("ExamRoomCount deve essere >= 1.");

        ValidateRange(AutonomousArrivalInterval, "AutonomousArrivalInterval", minAllowed: 1, errors);
        ValidateRange(AmbulanceArrivalInterval, "AmbulanceArrivalInterval", minAllowed: 1, errors);
        ValidateRange(TriageDuration, "TriageDuration", minAllowed: 0, errors);
        ValidateRange(VisitDurationRosso, "VisitDurationRosso", minAllowed: 0, errors);
        ValidateRange(VisitDurationArancione, "VisitDurationArancione", minAllowed: 0, errors);
        ValidateRange(VisitDurationVerde, "VisitDurationVerde", minAllowed: 0, errors);
        ValidateRange(VisitDurationBianco, "VisitDurationBianco", minAllowed: 0, errors);

        if (EnableAging && AgingIntervalMs < 1)
            errors.Add("AgingIntervalMs deve essere >= 1 quando EnableAging è attivo.");
        if (AgingIntervalMs < 0)
            errors.Add("AgingIntervalMs non può essere negativo.");
        if (AmbulanceQueueTimeoutMs < 0)
            errors.Add("AmbulanceQueueTimeoutMs non può essere negativo.");
        if (ExamRoomTimeoutMs < 1)
            errors.Add("ExamRoomTimeoutMs deve essere >= 1.");
        if (MaxResourceRetries < 0)
            errors.Add("MaxResourceRetries non può essere negativo.");
        if (MaxDurationSeconds is <= 0)
            errors.Add("MaxDurationSeconds deve essere null oppure > 0.");

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                "Configurazione di simulazione non valida:" + Environment.NewLine +
                string.Join(Environment.NewLine, errors));
        }
    }

    private static void ValidateRange(DurationRange range, string name, int minAllowed, List<string> errors)
    {
        if (range.MinMs < minAllowed)
            errors.Add($"{name}.MinMs deve essere >= {minAllowed}.");
        if (range.MaxMs < range.MinMs)
            errors.Add($"{name}.MaxMs ({range.MaxMs}) deve essere >= MinMs ({range.MinMs}).");
    }

    public static SimulationConfig Normal => new(
        TriageQueueCapacity: 10,
        NurseCount: 3,
        DoctorCount: 3,
        ExamRoomCount: 3,
        AutonomousArrivalInterval: new(400, 900),
        AmbulanceArrivalInterval: new(1200, 2200),
        TriageDuration: new(250, 500),
        VisitDurationRosso: new(900, 1500),
        VisitDurationArancione: new(700, 1200),
        VisitDurationVerde: new(500, 900),
        VisitDurationBianco: new(300, 600),
        EnableAging: true,
        AgingIntervalMs: 1000,
        AmbulanceQueueTimeoutMs: 500,
        ExamRoomTimeoutMs: 300,
        MaxResourceRetries: 3,
        MaxDurationSeconds: 60,
        Seed: null);

    public static SimulationConfig TriageOverload => new(
        TriageQueueCapacity: 4,
        NurseCount: 1,
        DoctorCount: 3,
        ExamRoomCount: 3,
        AutonomousArrivalInterval: new(100, 250),
        AmbulanceArrivalInterval: new(350, 650),
        TriageDuration: new(450, 800),
        VisitDurationRosso: new(600, 1000),
        VisitDurationArancione: new(500, 800),
        VisitDurationVerde: new(350, 600),
        VisitDurationBianco: new(200, 400),
        EnableAging: true,
        AgingIntervalMs: 1000,
        AmbulanceQueueTimeoutMs: 250,
        ExamRoomTimeoutMs: 300,
        MaxResourceRetries: 3,
        MaxDurationSeconds: 45,
        Seed: null);

    public static SimulationConfig ResourceContention => new(
        TriageQueueCapacity: 12,
        NurseCount: 4,
        DoctorCount: 6,
        ExamRoomCount: 2,
        AutonomousArrivalInterval: new(250, 550),
        AmbulanceArrivalInterval: new(700, 1200),
        TriageDuration: new(150, 350),
        VisitDurationRosso: new(900, 1400),
        VisitDurationArancione: new(750, 1200),
        VisitDurationVerde: new(600, 1000),
        VisitDurationBianco: new(450, 800),
        EnableAging: true,
        AgingIntervalMs: 1000,
        AmbulanceQueueTimeoutMs: 400,
        ExamRoomTimeoutMs: 120,
        MaxResourceRetries: 3,
        MaxDurationSeconds: 45,
        Seed: null);

    public static SimulationConfig StarvationStress => new(
        TriageQueueCapacity: 16,
        NurseCount: 3,
        DoctorCount: 1,
        ExamRoomCount: 1,
        AutonomousArrivalInterval: new(150, 300),
        AmbulanceArrivalInterval: new(220, 420),
        TriageDuration: new(100, 250),
        VisitDurationRosso: new(400, 650),
        VisitDurationArancione: new(350, 550),
        VisitDurationVerde: new(300, 450),
        VisitDurationBianco: new(250, 400),
        EnableAging: true,
        AgingIntervalMs: 400,
        AmbulanceQueueTimeoutMs: 300,
        ExamRoomTimeoutMs: 250,
        MaxResourceRetries: 3,
        MaxDurationSeconds: 45,
        Seed: 42);
}