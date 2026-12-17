using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Northumbria.AcceptanceTests.Support;
using static Microsoft.Playwright.Assertions;

namespace Northumbria.AcceptanceTests.Pages;

public sealed partial class HomePage(IPage page) : BasePage(page)
{
    private const string FileUrlFragment = "/application/files/";
    private const string IncorrectAboutUsXPath = "//a[contains(@class,'nav-link') and normalize-space()='About us']";

    private ILocator SearchBox => Page.GetByLabel("Enter your search", new() { Exact = true });

    private ILocator SearchButton =>
        SearchBox.Locator("xpath=ancestor::form").GetByRole(AriaRole.Button, new() { Name = "Search" });

    public ILocator ResultsHeading => Page.GetByRole(AriaRole.Heading, new() { Name = "Search Results", Level = 1 });

    public ILocator PageCountLink => Page.Locator(".result-info a[href='#page-results']");

    public ILocator FileCountLink => Page.Locator(".result-info a[href='#file-results']");

    public ILocator NoFileResultsMessage => Section(ResultsSection.File).GetByText("No file results found.");

    public static Regex PageCountTextPattern => PagesFoundLinkRegex();

    public static Regex FileCountTextPattern => FilesFoundLinkRegex();

    private ILocator ResultsSearchBox => Page.Locator("#search-anchor").GetByRole(AriaRole.Textbox);

    private ILocator PageCountStatus =>
        Page.GetByRole(AriaRole.Status).Filter(new() { HasTextRegex = PagesFoundRegex() });

    private ILocator FileCountStatus =>
        Page.GetByRole(AriaRole.Status).Filter(new() { HasTextRegex = FilesFoundRegex() });

    private ILocator Section(ResultsSection section) =>
        Page.Locator(section == ResultsSection.Page ? "#page-results" : "#file-results");

    private ILocator Results(ResultsSection section) => Section(section).Locator("li.search-result");

    private ILocator ResultLinks(ResultsSection section) => Results(section).Locator(".title a");

    private ILocator Pagination(ResultsSection section) =>
        Section(section).GetByRole(AriaRole.Navigation, new() { Name = "Pagination" });

    private ILocator NextLink(ResultsSection section) =>
        Pagination(section).GetByRole(AriaRole.Link, new() { NameRegex = NextRegex() });

    private ILocator PreviousLink(ResultsSection section) =>
        Pagination(section).GetByRole(AriaRole.Link, new() { NameRegex = PreviousRegex() });

    private ILocator CurrentPageLink(ResultsSection section) =>
        Pagination(section).Locator("a[aria-current='page']");

    public ILocator PaginationOf(ResultsSection section) => Pagination(section);

    public async Task OpenAsync()
    {
        await NavigateToAsync("/");
        await DismissCookieBannerIfShownAsync();
        await Expect(SearchBox).ToBeVisibleAsync();
    }

    public Task EnterSearchTermAsync(string term) => FillAsync(SearchBox, term);

    public async Task SubmitSearchAsync()
    {
        await ClickAsync(SearchButton);
        await WaitForUrlAsync(SearchUrlRegex());
    }

    public async Task SearchForAsync(string term)
    {
        await EnterSearchTermAsync(term);
        await SubmitSearchAsync();
    }

    public Task OpenAboutUsWithIncorrectXPathAsync() =>
        Page.Locator($"xpath={IncorrectAboutUsXPath}").First.ClickAsync();

    public Task ExpectSearchedForAsync(string term) => Expect(ResultsSearchBox).ToHaveValueAsync(term);

    public Task<int> GetReportedPageCountAsync() => ReadCountAsync(PageCountStatus);

    public Task<int> GetReportedFileCountAsync() => ReadCountAsync(FileCountStatus);

    public Task<int> CountListedResultsAsync(ResultsSection section) => Results(section).CountAsync();

    public async Task<IReadOnlyList<string>> GetDisplayedResultTextsAsync()
    {
        await Results(ResultsSection.Page).First.WaitForAsync();
        return await Results(ResultsSection.Page).AllInnerTextsAsync();
    }

    public async Task<IReadOnlyList<string>> GetResultTextsAsync(ResultsSection section) =>
        (await ResultLinks(section).AllInnerTextsAsync()).Select(text => text.Trim()).ToList();

    public async Task<(string LinkText, string Url)> GetResultLinkAsync(ResultsSection section, int index)
    {
        var link = ResultLinks(section).Nth(index);
        var text = await GetTextAsync(link);
        var url = await link.EvaluateAsync<string>("a => a.href");
        return (text, url);
    }

    public async Task<IReadOnlyList<OpenedPage>> OpenRepresentativePageResultsAsync()
    {
        var opened = new List<OpenedPage>();
        var resultsUrl = CurrentUrl;

        foreach (var (label, index) in await GetRepresentativeIndexesAsync(ResultsSection.Page))
        {
            var link = ResultLinks(ResultsSection.Page).Nth(index);
            var linkText = await GetTextAsync(link);

            await ClickAsync(link);
            await WaitForUrlChangeAsync(resultsUrl);
            opened.Add(new OpenedPage(label, linkText, await GetTitleAsync()));

            await GoBackAsync();
            await ResultLinks(ResultsSection.Page).First.WaitForAsync();
        }

        return opened;
    }

    public async Task<IReadOnlyList<OpenedFile>> OpenRepresentativeFileResultsAsync(int timeoutMs)
    {
        var opened = new List<OpenedFile>();
        var resultsUrl = CurrentUrl;

        foreach (var (label, index) in await GetRepresentativeIndexesAsync(ResultsSection.File))
        {
            var link = ResultLinks(ResultsSection.File).Nth(index);
            var linkText = await GetTextAsync(link);

            opened.Add(await OpenFileAsync(link, label, linkText, timeoutMs));

            if (CurrentUrl != resultsUrl)
            {
                await GoBackAsync();
            }

            await ResultLinks(ResultsSection.File).First.WaitForAsync();
        }

        return opened;
    }

    public async Task<int> GetCurrentPageNumberAsync(ResultsSection section)
    {
        var text = await CurrentPageLink(section).InnerTextAsync();
        return int.Parse(TrailingNumberRegex().Match(text).Value);
    }

    public async Task<IReadOnlyList<int>> GetVisiblePageNumbersAsync(ResultsSection section)
    {
        var texts = await Pagination(section).Locator("li a").AllInnerTextsAsync();
        return texts
            .Select(text => TrailingNumberRegex().Match(text.Trim()))
            .Where(match => match.Success)
            .Select(match => int.Parse(match.Value))
            .ToList();
    }

    public async Task<int> GetLastPageNumberAsync(ResultsSection section) =>
        (await GetVisiblePageNumbersAsync(section)).DefaultIfEmpty(1).Max();

    public async Task<bool> IsNextDisabledAsync(ResultsSection section) =>
        await NextLink(section).GetAttributeAsync("aria-disabled") == "true";

    public async Task<bool> IsPreviousDisabledAsync(ResultsSection section) =>
        await PreviousLink(section).GetAttributeAsync("aria-disabled") == "true";

    public Task<bool> GoToNextPageAsync(ResultsSection section) =>
        MovePageAsync(section, NextLink(section), +1);

    public Task<bool> GoToPreviousPageAsync(ResultsSection section) =>
        MovePageAsync(section, PreviousLink(section), -1);

    public async Task GoToPageNumberAsync(ResultsSection section, int pageNumber)
    {
        var numberLink = Pagination(section).Locator("li a")
            .Filter(new() { HasTextRegex = new Regex($@"^\s*(Page\s*)?{pageNumber}\s*$") });

        await ClickAsync(numberLink.First);
        await Expect(CurrentPageLink(section)).ToHaveTextAsync(new Regex($@"\b{pageNumber}\s*$"));
    }

    private async Task<bool> MovePageAsync(ResultsSection section, ILocator link, int direction)
    {
        if (await link.GetAttributeAsync("aria-disabled") == "true")
        {
            return false;
        }

        var target = await GetCurrentPageNumberAsync(section) + direction;
        await ClickAsync(link);
        await Expect(CurrentPageLink(section)).ToHaveTextAsync(new Regex($@"\b{target}\s*$"));
        return true;
    }

    private async Task<IReadOnlyList<(string Label, int Index)>> GetRepresentativeIndexesAsync(ResultsSection section)
    {
        var count = await ResultLinks(section).CountAsync();
        if (count == 0)
        {
            return [];
        }

        var positions = new List<(string Label, int Index)> { ("first link", 0) };
        var middle = (count - 1) / 2;
        if (middle > 0 && middle < count - 1)
        {
            positions.Add(("middle link", middle));
        }

        if (count > 1)
        {
            positions.Add(("last link", count - 1));
        }

        return positions;
    }

    private async Task<OpenedFile> OpenFileAsync(ILocator link, string position, string linkText, int timeoutMs)
    {
        var outcome = new TaskCompletionSource<OpenedFile>(TaskCreationOptions.RunContinuationsAsynchronously);

        void OnDownload(object? sender, IDownload download) =>
            outcome.TrySetResult(new OpenedFile(position, linkText, true, null, null, download.SuggestedFilename));

        void OnResponse(object? sender, IResponse response)
        {
            if (response.Request.ResourceType != "document" ||
                !response.Url.Contains(FileUrlFragment, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            response.Headers.TryGetValue("content-type", out var contentType);
            var fileName = Uri.UnescapeDataString(new Uri(response.Url).Segments[^1]);
            outcome.TrySetResult(new OpenedFile(position, linkText, false, response.Status, contentType, fileName));
        }

        Page.Download += OnDownload;
        Page.Response += OnResponse;
        try
        {
            await ClickAsync(link);
            return await outcome.Task.WaitAsync(TimeSpan.FromMilliseconds(timeoutMs));
        }
        finally
        {
            Page.Download -= OnDownload;
            Page.Response -= OnResponse;
        }
    }

    private static async Task<int> ReadCountAsync(ILocator status)
    {
        var text = await status.InnerTextAsync();
        return int.Parse(LeadingNumberRegex().Match(text.Trim()).Value);
    }

    [GeneratedRegex(@"/search\?query=")]
    private static partial Regex SearchUrlRegex();

    [GeneratedRegex(@"Pages? found", RegexOptions.IgnoreCase)]
    private static partial Regex PagesFoundRegex();

    [GeneratedRegex(@"Files? found", RegexOptions.IgnoreCase)]
    private static partial Regex FilesFoundRegex();

    [GeneratedRegex(@"^\d+ Pages? found that matched your search$", RegexOptions.IgnoreCase)]
    private static partial Regex PagesFoundLinkRegex();

    [GeneratedRegex(@"^\d+ Files? found that matched your search$", RegexOptions.IgnoreCase)]
    private static partial Regex FilesFoundLinkRegex();

    [GeneratedRegex(@"Next", RegexOptions.IgnoreCase)]
    private static partial Regex NextRegex();

    [GeneratedRegex(@"Previous", RegexOptions.IgnoreCase)]
    private static partial Regex PreviousRegex();

    [GeneratedRegex(@"^\d+")]
    private static partial Regex LeadingNumberRegex();

    [GeneratedRegex(@"\d+$")]
    private static partial Regex TrailingNumberRegex();
}
