namespace Bbone.Application;

public sealed record ArticleInput(string Title, string Slug, string Category, string Content, bool RequiresMedicalReview, Guid? Version, string CoverImageUrl = "");
public sealed record ScreeningQuestion(string Id, string Label, string[] Options, Dictionary<string, string>? VisibleWhen = null);
public sealed record ScreeningRule(Dictionary<string, string> Matches, string Level, string Advice, bool Priority = false, Guid[]? ServiceIds = null, string[]? ArticleSlugs = null);
public sealed record ScreeningCase(Dictionary<string, string> Answers, string ExpectedLevel);
public sealed record ScreeningInput(
    string Region,
    string Label,
    ScreeningQuestion[] Questions,
    ScreeningRule[] Rules,
    ScreeningCase[] TestCases,
    string Advice,
    int Revision
);
public sealed record ScreeningSubmit(Guid DefinitionId, Dictionary<string, string> Answers, bool SharedWithDoctor);
public sealed record ClinicalInput(string Notes, string Diagnosis, string PrescriptionJson, Guid? AmendmentOf, string AmendmentReason);


