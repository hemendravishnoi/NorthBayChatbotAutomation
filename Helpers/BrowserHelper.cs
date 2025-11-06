namespace NorthBay.AI.Automation.Helpers;

public class BrowserHelper : IAsyncDisposable {
    public IPlaywright Playwright { get; private set; } = default!;
    public IBrowser Browser { get; private set; } = default!;
    public IBrowserContext Context { get; private set; } = default!;
    public IPage Page { get; private set; } = default!;

    private readonly JsonElement _config;

    private readonly BrowserConfig _browserConfig;

    public BrowserHelper(BrowserConfig config) {
        _browserConfig = config;
    }

    public async Task LaunchAsync() {
        Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        var browserChoice = _browserConfig.BrowserChoice ?? "chromium";

        Browser = browserChoice.ToLower() switch {
            "chrome" => await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = false, Channel = "chrome", SlowMo = 200 }),
            "chromium" => await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true }),
            "firefox" => await Playwright.Firefox.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true }),
            "webkit" => await Playwright.Webkit.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true }),
            _ => await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true }),
        };
        Context = await Browser.NewContextAsync(new BrowserNewContextOptions {
            ViewportSize = new ViewportSize { Width = 1280, Height = 800 }
        });

        Page = await Context.NewPageAsync();
    }

    public async ValueTask DisposeAsync() {
        if (Page is not null) await Page.CloseAsync();
        if (Context is not null) await Context.CloseAsync();
        if (Browser is not null) await Browser.CloseAsync();
        Playwright?.Dispose();
    }

    public async Task SetViewPort(int width, int height) {
        LogHelper.Info("Viewport is being set");
        await Page.SetViewportSizeAsync(width, height);
    }
}
