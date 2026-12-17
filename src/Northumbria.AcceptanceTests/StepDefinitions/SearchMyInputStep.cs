using Northumbria.AcceptanceTests.Configuration;
using Northumbria.AcceptanceTests.Pages;
using Northumbria.AcceptanceTests.Support;
using NUnit.Framework;
using Reqnroll;
using static Microsoft.Playwright.Assertions;

namespace Northumbria.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class SearchMyInputStep(HomePage homePage, SearchState state)
{
    private const int ResultsPerPage = 10;

    [Given("I am on the Northumbria Healthcare home page")]
    public Task GivenIAmOnTheHomePage() => homePage.OpenAsync();

    [When("I enter {string} in the search box")]
    public async Task WhenIEnterInTheSearchBox(string term)
    {
        state.SearchTerm = term;
        await homePage.EnterSearchTermAsync(term);
    }

    [When("I perform the search from the page")]
    public Task WhenIPerformTheSearchFromThePage() => homePage.SubmitSearchAsync();

    [When("I search for {string}")]
    public async Task WhenISearchFor(string term)
    {
        state.SearchTerm = term;
        await homePage.SearchForAsync(term);
    }

    [When("I navigate through representative pages of the search results")]
    public async Task WhenINavigateThroughRepresentativePages() =>
        state.OpenedPages = await homePage.OpenRepresentativePageResultsAsync();

    [When("I navigate through representative files of the search results")]
    public async Task WhenINavigateThroughRepresentativeFiles() =>
        state.OpenedFiles = await homePage.OpenRepresentativeFileResultsAsync(TestSettings.Current.DefaultTimeoutMs);

    [When("I request the first search result link through the API")]
    public async Task WhenIRequestTheFirstSearchResultLinkThroughTheApi()
    {
        var (linkText, url) = await homePage.GetResultLinkAsync(ResultsSection.Page, 0);
        state.RequestedLink = (linkText, url, await homePage.GetStatusCodeAsync(url));
    }

    [When("I use the page numbers and arrows on the {word} results")]
    public async Task WhenIUseThePageNumbersAndArrows(string type)
    {
        var run = new PaginationRun(ParseSection(type));
        state.PaginationRuns.Add(run);

        await RecordAsync(run, 1);
        var lastPage = await homePage.GetLastPageNumberAsync(run.Section);
        run.LastPageNumber = lastPage;

        if (lastPage < 2)
        {
            return;
        }

        var visibleRun = (await homePage.GetVisiblePageNumbersAsync(run.Section))
            .Where(n => n < lastPage)
            .Distinct()
            .OrderBy(n => n)
            .ToList();

        var middleVisible = visibleRun[(visibleRun.Count - 1) / 2];
        var lastVisible = visibleRun[^1];

        await ClickNumberAsync(run, middleVisible);
        await ClickNumberAsync(run, lastVisible);
        await ClickNumberAsync(run, lastPage);

        await homePage.GoToPreviousPageAsync(run.Section);
        await RecordAsync(run, lastPage - 1);

        await homePage.GoToNextPageAsync(run.Section);
        await RecordAsync(run, lastPage);

        await ClickNumberAsync(run, 1);
    }

    [When("I go from the first to the last page of the {word} results")]
    public async Task WhenIGoFromTheFirstToTheLastPage(string type)
    {
        var run = new PaginationRun(ParseSection(type));
        state.PaginationRuns.Add(run);

        run.PreviousDisabledOnFirstPage = await homePage.IsPreviousDisabledAsync(run.Section);
        run.LastPageNumber = await homePage.GetLastPageNumberAsync(run.Section);

        await homePage.GoToPageNumberAsync(run.Section, run.LastPageNumber);
        await RecordAsync(run, run.LastPageNumber);
        run.NextDisabledOnLastPage = await homePage.IsNextDisabledAsync(run.Section);
    }

    [When("I open the About us link")]
    public Task WhenIOpenTheAboutUsLink() => homePage.OpenAboutUsWithIncorrectXPathAsync();

    [Then("the Search Results section shows the page and file counts with results relevant to {string}")]
    public async Task ThenTheSearchResultsSectionShowsRelevantResults(string keyword)
    {
        await homePage.ExpectSearchedForAsync(keyword);
        await Expect(homePage.ResultsHeading).ToBeVisibleAsync();
        await Expect(homePage.PageCountLink).ToHaveTextAsync(HomePage.PageCountTextPattern);
        await Expect(homePage.FileCountLink).ToHaveTextAsync(HomePage.FileCountTextPattern);

        var reportedPages = await homePage.GetReportedPageCountAsync();
        var reportedFiles = await homePage.GetReportedFileCountAsync();
        var listedPages = await homePage.CountListedResultsAsync(ResultsSection.Page);
        var listedFiles = await homePage.CountListedResultsAsync(ResultsSection.File);
        var pageTexts = await homePage.GetDisplayedResultTextsAsync();

        var words = keyword.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        Assert.Multiple(() =>
        {
            Assert.That(reportedPages, Is.GreaterThan(0), "Pages found");
            Assert.That(listedPages, Is.InRange(1, ResultsPerPage), "Page results listed on the first page");
            Assert.That(pageTexts, Has.Some.Matches<string>(text =>
                    words.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase))),
                $"At least one page result should mention '{keyword}'");

            if (reportedFiles > 0)
            {
                Assert.That(listedFiles, Is.InRange(1, ResultsPerPage), "File results listed on the first page");
            }
            else
            {
                Assert.That(listedFiles, Is.Zero, "No file results should be listed when 0 files are found");
            }
        });

        if (reportedFiles == 0)
        {
            await Expect(homePage.NoFileResultsMessage).ToBeVisibleAsync();
            await Expect(homePage.PaginationOf(ResultsSection.File)).ToHaveCountAsync(0);
        }
    }

    [Then("no search results are listed")]
    public async Task ThenNoSearchResultsAreListed()
    {
        await homePage.ExpectSearchedForAsync(state.SearchTerm!);

        var pageResults = await homePage.CountListedResultsAsync(ResultsSection.Page);
        var fileResults = await homePage.CountListedResultsAsync(ResultsSection.File);

        Assert.Multiple(() =>
        {
            Assert.That(pageResults, Is.Zero, "Page results listed");
            Assert.That(fileResults, Is.Zero, "File results listed");
        });
    }

    [Then("every page opened has a title matching its result link")]
    public void ThenEveryPageOpenedHasAMatchingTitle()
    {
        Assert.That(state.OpenedPages, Is.Not.Empty, "No page results were opened");
        Assert.Multiple(() =>
        {
            foreach (var opened in state.OpenedPages)
            {
                Assert.That(opened.Title, Does.StartWith(opened.LinkText),
                    $"The {opened.Position} '{opened.LinkText}' opened a page titled '{opened.Title}'");
            }
        });
    }

    [Then("every file opened loads successfully")]
    public void ThenEveryFileOpenedLoadsSuccessfully()
    {
        Assert.That(state.OpenedFiles, Is.Not.Empty, "No file results were opened");
        Assert.Multiple(() =>
        {
            foreach (var file in state.OpenedFiles)
            {
                Assert.That(file.FileName, Is.Not.Empty, $"The {file.Position} '{file.LinkText}' did not open a file");
                if (!file.Downloaded)
                {
                    Assert.That(file.Status, Is.EqualTo(200), $"The {file.Position} '{file.LinkText}' returned HTTP {file.Status}");
                    Assert.That(file.ContentType, Does.Not.Contain("text/html"),
                        $"The {file.Position} '{file.LinkText}' opened a web page instead of a file");
                }
            }
        });
    }

    [Then("the search result link responds successfully")]
    public void ThenTheSearchResultLinkRespondsSuccessfully()
    {
        Assert.That(state.RequestedLink, Is.Not.Null, "No search result link was requested");
        var (linkText, url, status) = state.RequestedLink!.Value;
        Assert.That(status, Is.EqualTo(200), $"Result '{linkText}' ({url}) returned HTTP {status}");
    }

    [Then("the selected page is highlighted with its own results")]
    public void ThenTheSelectedPageIsHighlightedWithItsOwnResults()
    {
        var run = state.PaginationRuns.Single();
        var steps = run.Steps;
        var name = DisplayName(run.Section);

        Assert.That(run.LastPageNumber, Is.GreaterThan(1), $"{name}: there should be more than one page to navigate");
        Assert.Multiple(() =>
        {
            foreach (var step in steps)
            {
                Assert.That(step.ActualPageNumber, Is.EqualTo(step.ExpectedPageNumber), $"{name}: page highlighted");
                Assert.That(step.ResultTexts, Is.Not.Empty, $"{name}: page {step.ActualPageNumber} lists results");
            }

            for (var i = 1; i < steps.Count; i++)
            {
                Assert.That(steps[i].ResultTexts, Is.Not.EquivalentTo(steps[i - 1].ResultTexts),
                    $"{name}: page {steps[i].ActualPageNumber} lists the same results as page {steps[i - 1].ActualPageNumber}");
            }
        });
    }

    [Then("the previous arrow is disabled on the first page and the next arrow on the last page")]
    public void ThenTheArrowsAreDisabledOnTheFirstAndLastPages()
    {
        var run = state.PaginationRuns.Single();
        var name = DisplayName(run.Section);

        Assert.Multiple(() =>
        {
            Assert.That(run.LastPageNumber, Is.GreaterThan(1), $"{name}: there should be more than one page");
            Assert.That(run.PreviousDisabledOnFirstPage, Is.True, $"{name}: previous arrow disabled on page 1");
            Assert.That(run.Steps[^1].ActualPageNumber, Is.EqualTo(run.LastPageNumber), $"{name}: last page highlighted");
            Assert.That(run.NextDisabledOnLastPage, Is.True, $"{name}: next arrow disabled on the last page");
        });
    }

    [Then("the {string} page is displayed")]
    public Task ThenThePageIsDisplayed(string pageName) => homePage.ExpectTitleToContainAsync(pageName);

    private async Task ClickNumberAsync(PaginationRun run, int pageNumber)
    {
        if (pageNumber == run.Steps[^1].ActualPageNumber)
        {
            return;
        }

        await homePage.GoToPageNumberAsync(run.Section, pageNumber);
        await RecordAsync(run, pageNumber);
    }

    private async Task RecordAsync(PaginationRun run, int expectedPageNumber) =>
        run.Steps.Add(new PaginationStep(
            expectedPageNumber,
            await homePage.GetCurrentPageNumberAsync(run.Section),
            await homePage.GetResultTextsAsync(run.Section)));

    private static string DisplayName(ResultsSection section) =>
        section == ResultsSection.Page ? "page results" : "file results";

    private static ResultsSection ParseSection(string type) => type.ToLowerInvariant() switch
    {
        "page" => ResultsSection.Page,
        "file" => ResultsSection.File,
        _ => throw new ArgumentException($"Unknown results type '{type}'. Use 'page' or 'file'.")
    };
}
