namespace Northumbria.AcceptanceTests.Support;

public sealed class SearchState
{
    public string? SearchTerm { get; set; }

    public IReadOnlyList<OpenedPage> OpenedPages { get; set; } = [];

    public IReadOnlyList<OpenedFile> OpenedFiles { get; set; } = [];

    public (string LinkText, string Url, int Status)? RequestedLink { get; set; }

    public List<PaginationRun> PaginationRuns { get; } = [];
}

public sealed class PaginationRun(ResultsSection section)
{
    public ResultsSection Section { get; } = section;

    public List<PaginationStep> Steps { get; } = [];

    public int LastPageNumber { get; set; }

    public bool? PreviousDisabledOnFirstPage { get; set; }

    public bool? NextDisabledOnLastPage { get; set; }
}
