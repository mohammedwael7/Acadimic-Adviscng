using Serilog.Core;
using Serilog.Events;

namespace AcademicAdvising.Api.Observability;

/// <summary>Replaces personal data in log properties by name, at any depth, before any sink sees them.</summary>
public sealed class SensitiveDataEnricher : ILogEventEnricher
{
    private static readonly ScalarValue Masked = new("***");

    private static readonly string[] SensitiveParts =
        ["NationalId", "StudentCode", "StudentNumber", "Password", "Token", "Authorization", "Secret"];

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        foreach (var (name, value) in logEvent.Properties.ToList())
        {
            var clean = Clean(name, value);
            if (!ReferenceEquals(clean, value))
            {
                logEvent.AddOrUpdateProperty(new LogEventProperty(name, clean));
            }
        }
    }

    private static LogEventPropertyValue Clean(string name, LogEventPropertyValue value) =>
        SensitiveParts.Any(part => name.Contains(part, StringComparison.OrdinalIgnoreCase))
            ? Masked
            : value switch
            {
                StructureValue s => new StructureValue(
                    s.Properties.Select(p => new LogEventProperty(p.Name, Clean(p.Name, p.Value))), s.TypeTag),
                SequenceValue s => new SequenceValue(s.Elements.Select(e => Clean("", e))),
                DictionaryValue d => new DictionaryValue(d.Elements.Select(e =>
                    KeyValuePair.Create(e.Key, Clean(e.Key.Value?.ToString() ?? "", e.Value)))),
                _ => value,
            };
}
