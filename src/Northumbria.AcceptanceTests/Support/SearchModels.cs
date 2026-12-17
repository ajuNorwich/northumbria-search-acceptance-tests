namespace Northumbria.AcceptanceTests.Support;

public enum ResultsSection
{
    Page,
    File
}

public sealed record OpenedPage(string Position, string LinkText, string Title);

public sealed record OpenedFile(string Position, string LinkText, bool Downloaded, int? Status, string? ContentType, string FileName);

public sealed record PaginationStep(int ExpectedPageNumber, int ActualPageNumber, IReadOnlyList<string> ResultTexts);
