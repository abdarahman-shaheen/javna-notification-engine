using System.Text.RegularExpressions;

namespace Javna.Domain.ValueObjects;

/// <summary>E.164 formatted phone number value object (e.g. +962791234567).</summary>
public sealed partial record PhoneNumber
{
    private PhoneNumber(string value) => Value = value;

    public string Value { get; }

    public static bool IsValid(string? raw) =>
        !string.IsNullOrWhiteSpace(raw) && E164().IsMatch(Normalize(raw));

    public static PhoneNumber Create(string raw)
    {
        var normalized = Normalize(raw ?? string.Empty);
        return E164().IsMatch(normalized)
            ? new PhoneNumber(normalized)
            : throw new ArgumentException($"'{raw}' is not a valid E.164 phone number.", nameof(raw));
    }

    private static string Normalize(string raw) =>
        new([.. raw.Where(c => char.IsDigit(c) || c == '+')]);

    public override string ToString() => Value;

    [GeneratedRegex(@"^\+[1-9]\d{7,14}$")]
    private static partial Regex E164();
}
