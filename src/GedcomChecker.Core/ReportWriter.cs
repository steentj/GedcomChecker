using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GedcomChecker.Core;

public static class ReportWriter
{
    public static string Report(Analysis analysis, string fileName, ExportFormat format, Texts texts)
    {
        var orderedFindings = analysis.Findings.OrderBy(finding => finding.ReportPriority)
            .ThenBy(finding => finding.Severity);
        if (format == ExportFormat.Json)
        {
            var findings = orderedFindings.Select(finding => new ValidationReportFinding(
                finding.RuleId, finding.Category.ToString(), finding.Severity.ToString(), finding.Line,
                finding.RecordXref, texts.Message(finding), texts.StandardReference(finding)));
            var report = new ValidationReport(fileName, analysis.Document.Encoding, GedcomVersions.Name(analysis.Version), findings);
            return JsonSerializer.Serialize(report, ReportJsonContext.Default.ValidationReport);
        }

        var result = new StringBuilder().Append("# ").AppendLine(texts.Get("ReportTitle"))
            .AppendLine().AppendLine(Markdown(fileName)).AppendLine();
        if (analysis.Findings.Count == 0)
            WriteHeadings();

        foreach (var section in orderedFindings.GroupBy(finding => finding.ReportSectionKey))
        {
            if (section.Key is { } heading)
            {
                result.Append("<details><summary>").Append(Markdown(texts[heading])).Append(" · ")
                    .Append(Markdown(texts.Get("FindingGroupCount", section.Count()))).AppendLine("</summary>").AppendLine();
            }

            WriteHeadings();
            foreach (var finding in section)
                MarkdownRow(result, finding.RuleId, texts[finding.Severity.ToString()], texts[finding.Category.ToString()],
                    finding.Line?.ToString(texts.Culture) ?? "", finding.RecordXref ?? "", texts.Message(finding),
                    texts.StandardReference(finding) ?? "");

            result.AppendLine();
            if (section.Key is not null)
                result.AppendLine("</details>").AppendLine();
        }
        return result.ToString();

        void WriteHeadings() => Table(result, texts["Rule"], texts["Severity"], texts["Check"], texts["Line"],
            texts["Record"], texts["Message"], texts["StandardReference"]);
    }

    public static string Checklist(IEnumerable<AdvisorGroup> groups,
        IReadOnlyDictionary<AdvisorGroup, AdvisorVariant> choices, ExportFormat format, Texts texts)
    {
        var result = new StringBuilder();
        var headings = new[] { texts.Get("Person"), texts.Get("Record"), texts.Get("Line"), texts.Get("Rule"),
            texts.Get("Variant"), texts.Get("Recommendation"), texts.Get("Example") };
        if (format == ExportFormat.Csv)
            CsvRow(headings);
        else
        {
            result.Append("# ").AppendLine(texts.Get("Checklist")).AppendLine();
            Table(result, headings);
        }

        var rows = from advice in groups
                   let chosen = choices.GetValueOrDefault(advice, advice.Recommended)
                   from variant in advice.Variants
                   where variant != chosen
                   from record in variant.Records
                   orderby record.Name, record.Xref, record.Line
                   select new[] { record.Name, record.Xref ?? "", record.Line.ToString(texts.Culture), advice.Finding.RuleId,
                       texts.Variant(variant), texts.Variant(chosen), record.Example };
        foreach (var row in rows)
        {
            if (format == ExportFormat.Csv)
                CsvRow(row);
            else
                MarkdownRow(result, row);
        }

        return result.ToString();

        void CsvRow(string[] row) => result.AppendJoin(',', row.Select(Csv)).AppendLine();
    }

    public static async Task SaveNewAsync(string path, string content)
    {
        var fullPath = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(fullPath)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllTextAsync(temporary, content, new UTF8Encoding(false)).ConfigureAwait(false);
            try
            {
                File.Move(temporary, fullPath, overwrite: false);
            }
            catch (IOException exception) when (IsDestinationCollision(exception))
            {
                throw new ExportDestinationExistsException(exception);
            }
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static bool IsDestinationCollision(IOException exception) => OperatingSystem.IsWindows()
        ? exception.HResult is unchecked((int)0x80070050) or unchecked((int)0x800700B7)
        : exception.HResult == 17; // EEXIST

    private static void Table(StringBuilder builder, params string[] headings)
    {
        MarkdownRow(builder, headings);
        MarkdownRow(builder, headings.Select(_ => "---").ToArray());
    }

    private static void MarkdownRow(StringBuilder builder, params string[] cells) =>
        builder.Append("| ").AppendJoin(" | ", cells.Select(Markdown)).AppendLine(" |");

    private static string Markdown(string value) => value
        .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\\", "\\\\")
        .Replace("|", "\\|").Replace("`", "\\`").Replace("[", "\\[").Replace("]", "\\]")
        .Replace("\r", " ").Replace("\n", " ");

    private static string Csv(string value)
    {
        if (value.TrimStart().StartsWithAny('=', '+', '-', '@') || value.StartsWith('\t') || value.StartsWith('\r'))
            value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    private static bool StartsWithAny(this string value, params char[] characters) =>
        value.Length > 0 && characters.Contains(value[0]);
}


public sealed class ExportDestinationExistsException : IOException
{
    internal ExportDestinationExistsException(IOException innerException)
        : base("Eksportdestinationen findes allerede.", innerException)
    {
    }
}

internal sealed record ValidationReport(string FileName, string Encoding, string GedcomVersion,
    IEnumerable<ValidationReportFinding> Findings);

internal sealed record ValidationReportFinding(string RuleId, string Category, string Severity, int? Line,
    string? RecordXref, string Message, string? StandardReference);

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(ValidationReport))]
internal sealed partial class ReportJsonContext : JsonSerializerContext;
