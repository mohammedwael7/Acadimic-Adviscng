using System.Text;
using CsvHelper;

namespace AcademicAdvising.Infrastructure.DataLoading;

/// <summary>The name of a file and the columns it may have. Every column must be present, even when it is empty.</summary>
internal sealed record CsvFile(string Name, params string[] Columns)
{
    /// <summary>Reads the file from every folder that has it. Problems go to <paramref name="errors"/>.</summary>
    public List<CsvRow> Read(IEnumerable<string> folders, List<ImportError> errors)
    {
        var rows = new List<CsvRow>();
        foreach (var path in folders.Select(folder => Path.Combine(folder, Name)).Where(File.Exists))
        {
            try
            {
                rows.AddRange(ReadOne(path, errors));
            }
            catch (DecoderFallbackException)
            {
                errors.Add(new(Name, null, "The file is not UTF-8. In Excel, save it as 'CSV UTF-8'."));
            }
            catch (CsvFormatException exception)
            {
                errors.Add(new(Name, (int)exception.LineNumber, "The line is not valid CSV. Check its quotes."));
            }
        }

        return rows;
    }

    private List<CsvRow> ReadOne(string path, List<ImportError> errors)
    {
        var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        using var text = new StreamReader(path, strictUtf8);

        // The separator is detected, because Excel writes a semicolon in some regional settings.
        using var reader = CsvReader.Create(text, new CsvReaderOptions
        {
            MalformedData = CsvMalformedDataHandling.Throw,
            TrackLineNumbers = true,
            TrimInsideQuotes = true,
            TrimWhitespace = true,
        });
        reader.ReadHeader();
        var header = reader.Headers.ToArray();
        var wrong = Columns.Except(header).Select(c => $"Column {c} is missing.")
            .Concat(header.Except(Columns).Select(c => $"Column '{c}' is unknown."))
            .Concat(header.GroupBy(c => c).Where(g => g.Count() > 1).Select(g => $"Column '{g.Key}' is repeated."))
            .Select(message => new ImportError(Name, null, message)).ToList();
        if (wrong.Count > 0)
        {
            errors.AddRange(wrong);
            return [];
        }

        var rows = new List<CsvRow>();
        while (reader.Read())
        {
            var (line, values) = ((int)reader.LineNumber, reader.Current.ToArray());
            if (values.All(value => value.Length == 0))
            {
                continue;
            }

            if (values.Length != header.Length)
            {
                errors.Add(new(Name, line, $"The line has {values.Length} values instead of {header.Length}."));
            }
            else
            {
                rows.Add(new(Name, line, header.Zip(values).ToDictionary(p => p.First, p => p.Second), errors));
            }
        }

        return rows;
    }
}
