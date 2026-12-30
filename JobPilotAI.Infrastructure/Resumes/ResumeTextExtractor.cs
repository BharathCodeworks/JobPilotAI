using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using JobPilotAI.Application.Interfaces;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace JobPilotAI.Infrastructure.Resumes;

public sealed class ResumeTextExtractor : IResumeTextExtractor
{
    private static readonly string[] Sections = ["SUMMARY", "PROFILE", "EXPERIENCE", "WORK EXPERIENCE", "EMPLOYMENT", "EDUCATION", "SKILLS", "TECHNICAL SKILLS", "CERTIFICATIONS", "PROJECTS"];

    public Task<ResumeExtractedInfo> ExtractAsync(Stream content, string extension, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!content.CanSeek) throw new InvalidDataException("Resume stream must be seekable.");
        content.Position = 0;
        string text;
        if (extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            using var document = PdfDocument.Open(content);
            text = string.Join(Environment.NewLine, document.GetPages().Select(page => ContentOrderTextExtractor.GetText(page)));
        }
        else if (extension.Equals(".docx", StringComparison.OrdinalIgnoreCase))
        {
            using var archive = new ZipArchive(content, ZipArchiveMode.Read, leaveOpen: true);
            if (archive.Entries.Count > 2000 || archive.Entries.Sum(entry => entry.Length) > 50 * 1024 * 1024 || archive.GetEntry("word/document.xml") is null)
                throw new InvalidDataException("DOCX document structure is invalid or exceeds extraction limits.");
            content.Position = 0;
            using var document = WordprocessingDocument.Open(content, false);
            text = document.MainDocumentPart?.Document?.Body?.InnerText ?? string.Empty;
        }
        else throw new InvalidDataException("Unsupported resume type.");

        text = text.Replace('\0', ' ').Trim();
        if (text.Length > 200_000) text = text[..200_000];
        var info = Parse(text);
        return Task.FromResult(info);
    }

    private static ResumeExtractedInfo Parse(string text)
    {
        var lines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(line => line.Trim()).Where(line => line.Length > 0).ToArray();
        var email = Regex.Match(text, @"[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}", RegexOptions.IgnoreCase).Value;
        var phone = Regex.Match(text, @"(?<!\w)(\+?[0-9][0-9 .()/-]{7,18}[0-9])(?!\w)").Value;
        var summary = ExtractSection(lines, "SUMMARY", "PROFILE");
        return new ResumeExtractedInfo(
            string.IsNullOrWhiteSpace(email) ? null : email,
            string.IsNullOrWhiteSpace(phone) ? null : phone,
            summary,
            ExtractSectionLines(lines, "EXPERIENCE", "WORK EXPERIENCE", "EMPLOYMENT"),
            ExtractSectionLines(lines, "EDUCATION"),
            ExtractSectionLines(lines, "SKILLS", "TECHNICAL SKILLS"),
            ExtractSectionLines(lines, "CERTIFICATIONS"),
            ExtractSectionLines(lines, "PROJECTS"),
            text);
    }

    private static string? ExtractSection(string[] lines, params string[] headings) =>
        string.Join(Environment.NewLine, ExtractSectionLines(lines, headings)) is { Length: > 0 } value ? value : null;

    private static IReadOnlyList<string> ExtractSectionLines(string[] lines, params string[] headings)
    {
        var normalizedHeadings = headings.Select(NormalizeHeading).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var start = Array.FindIndex(lines, line => normalizedHeadings.Contains(NormalizeHeading(line)));
        if (start < 0) return [];
        var output = new List<string>();
        for (var index = start + 1; index < lines.Length; index++)
        {
            if (Sections.Contains(NormalizeHeading(lines[index]), StringComparer.OrdinalIgnoreCase)) break;
            output.Add(lines[index]);
        }
        return output;
    }

    private static string NormalizeHeading(string value) => Regex.Replace(value.Trim().TrimEnd(':'), @"\s+", " ").ToUpperInvariant();
}
