using System.Text.RegularExpressions;
using Serilog.Events;
using Serilog.Formatting;

namespace AcademicAdvising.Api.Observability;

/// <summary>
/// Masks any 14-digit number in the finished line. It catches a national id where no property name gives it
/// away, such as SQL Server's "The duplicate key value is (...)".
/// </summary>
public sealed partial class MaskingTextFormatter(ITextFormatter inner) : ITextFormatter
{
    public void Format(LogEvent logEvent, TextWriter output)
    {
        using var line = new StringWriter();
        inner.Format(logEvent, line);
        output.Write(NationalId().Replace(line.ToString(), "***"));
    }

    // A decimal's fraction is left alone, or the line would stop being valid JSON.
    [GeneratedRegex(@"(?<![\w.])[0-9]{14}(?!\w)")]
    private static partial Regex NationalId();
}
