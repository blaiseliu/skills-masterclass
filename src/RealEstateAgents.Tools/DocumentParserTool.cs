using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace RealEstateAgents.Tools;

/// <summary>
/// Tools for parsing real estate documents.
/// </summary>
public class DocumentParserTool
{
    private readonly IDocumentParser _parser;

    public DocumentParserTool(IDocumentParser parser)
    {
        _parser = parser;
    }

    [KernelFunction, Description("Extract financial data from property documents")]
    public async Task<ParsedDocument> ParseDocument(
        [Description("Path to document file")] string filePath,
        [Description("Document type: 'rent_roll', 'operating_statement', 'appraisal', 'listing'")] string documentType)
    {
        return await _parser.ParseAsync(filePath, documentType);
    }

    [KernelFunction, Description("Extract key terms from a lease agreement")]
    public async Task<LeaseTerms> ExtractLeaseTerms(
        [Description("Path to lease document")] string filePath)
    {
        var doc = await _parser.ParseAsync(filePath, "lease");
        return _parser.ExtractLeaseTerms(doc);
    }
}

public interface IDocumentParser
{
    Task<ParsedDocument> ParseAsync(string filePath, string documentType);
    LeaseTerms ExtractLeaseTerms(ParsedDocument document);
}

public class ParsedDocument
{
    public string DocumentType { get; set; } = "";
    public string RawText { get; set; } = "";
    public Dictionary<string, object> ExtractedFields { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public decimal Confidence { get; set; }
}

public class LeaseTerms
{
    public decimal MonthlyRent { get; set; }
    public DateTime? LeaseStart { get; set; }
    public DateTime? LeaseEnd { get; set; }
    public decimal SecurityDeposit { get; set; }
    public string? TenantName { get; set; }
    public List<string> SpecialConditions { get; set; } = new();
}
