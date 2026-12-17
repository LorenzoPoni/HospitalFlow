using System;

namespace HospitalFlow.Utilities;

public static class InputValidator
{
    public static int ReadInt(string prompt, int min, int max, int defaultValue)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(min, max);

        while (true)
        {
            Console.Write($"{prompt} [{min}-{max}, default {defaultValue}]: ");
            string? input = Console.ReadLine();

            if (input is null)
            {
                return defaultValue;
            }

            input = input.Trim();
            if (input.Length == 0)
            {
                return defaultValue;
            }

            if (int.TryParse(input, out int value) && value >= min && value <= max)
            {
                return value;
            }

            Console.WriteLine($"Valore non valido. Inserisci un intero tra {min} e {max}.");
        }
    }

    public static int? ReadOptionalInt(string prompt, int min, int max, int? defaultValue)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(min, max);

        string defaultText = defaultValue?.ToString() ?? "nessuno";

        while (true)
        {
            Console.Write($"{prompt} [{min}-{max}, 'none' per disabilitare, default {defaultText}]: ");
            string? input = Console.ReadLine();

            if (input is null)
            {
                return defaultValue;
            }

            input = input.Trim();
            if (input.Length == 0)
            {
                return defaultValue;
            }

            if (string.Equals(input, "none", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(input, "null", StringComparison.OrdinalIgnoreCase) ||
                input == "-")
            {
                return null;
            }

            if (int.TryParse(input, out int value) && value >= min && value <= max)
            {
                return value;
            }

            Console.WriteLine($"Valore non valido. Inserisci un intero tra {min} e {max} oppure 'none'.");
        }
    }

    public static bool ReadBool(string prompt, bool defaultValue)
    {
        string defaultText = defaultValue ? "s" : "n";

        while (true)
        {
            Console.Write($"{prompt} [s/n, default {defaultText}]: ");
            string? input = Console.ReadLine();

            if (input is null)
            {
                return defaultValue;
            }

            input = input.Trim().ToLowerInvariant();
            if (input.Length == 0)
            {
                return defaultValue;
            }

            switch (input)
            {
                case "s":
                case "si":
                case "sì":
                case "y":
                case "yes":
                case "true":
                case "1":
                    return true;
                case "n":
                case "no":
                case "false":
                case "0":
                    return false;
                default:
                    Console.WriteLine("Valore non valido. Inserisci 's' oppure 'n'.");
                    break;
            }
        }
    }
}