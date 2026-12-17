using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Northumbria.AcceptanceTests.Pages;

public abstract class BasePage(IPage page)
{
    private const int CookieBannerTimeoutMs = 5000;

    protected IPage Page { get; } = page;

    private ILocator DenyCookiesButton =>
        Page.GetByRole(AriaRole.Button, new() { Name = "Deny additional cookies" });

    public string CurrentUrl => Page.Url;

    public Task<string> GetTitleAsync() => Page.TitleAsync();

    public Task ExpectTitleToContainAsync(string text) =>
        Expect(Page).ToHaveTitleAsync(new Regex(Regex.Escape(text), RegexOptions.IgnoreCase));

    public async Task<int> GetStatusCodeAsync(string url)
    {
        var response = await Page.APIRequest.GetAsync(url);
        return response.Status;
    }

    protected async Task NavigateToAsync(string path)
    {
        var options = new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded };
        try
        {
            await Page.GotoAsync(path, options);
        }
        catch (System.TimeoutException)
        {
            await Page.GotoAsync(path, options);
        }
    }

    protected Task WaitForUrlAsync(Regex pattern) =>
        Page.WaitForURLAsync(pattern, new PageWaitForURLOptions { WaitUntil = WaitUntilState.DOMContentLoaded });

    protected Task WaitForUrlChangeAsync(string fromUrl) =>
        Page.WaitForURLAsync(url => url != fromUrl, new PageWaitForURLOptions { WaitUntil = WaitUntilState.DOMContentLoaded });

    protected Task GoBackAsync() =>
        Page.GoBackAsync(new PageGoBackOptions { WaitUntil = WaitUntilState.DOMContentLoaded });

    protected Task ScrollIntoViewAsync(ILocator locator) => locator.ScrollIntoViewIfNeededAsync();

    protected async Task ClickAsync(ILocator locator)
    {
        await ScrollIntoViewAsync(locator);
        await locator.ClickAsync();
    }

    protected async Task FillAsync(ILocator locator, string text)
    {
        await ScrollIntoViewAsync(locator);
        await locator.FillAsync(text);
    }

    protected static async Task<string> GetTextAsync(ILocator locator) =>
        (await locator.InnerTextAsync()).Trim();

    protected async Task DismissCookieBannerIfShownAsync()
    {
        try
        {
            await DenyCookiesButton.ClickAsync(new LocatorClickOptions { Timeout = CookieBannerTimeoutMs });
        }
        catch (System.TimeoutException)
        {
        }
    }
}
