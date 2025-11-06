using AventStack.ExtentReports;
using BoDi;
using NorthBay.AI.Automation.Helpers;
using NorthBay.AI.Automation.PO;
using System.Text.Json;
using TechTalk.SpecFlow;

namespace NorthBay.AI.Automation.Hooks {
    [Binding]
    public class PlaywrightHooks {
        public static JsonDocument Config { get; private set; } = default!;
        private static JsonElement _config;
        public BrowserHelper Browser { get; private set; } = default!;
        private readonly IObjectContainer _container;
        private readonly BrowserConfig _browserConfig;

        // ==== Extent integration ====
        private static AventStack.ExtentReports.ExtentReports _extent;
        [ThreadStatic] private static ExtentTest _feature;
        [ThreadStatic] private static ExtentTest _scenario;
        private readonly FeatureContext _featureContext;
        private readonly ScenarioContext _scenarioContext;

        public PlaywrightHooks(IObjectContainer container, FeatureContext featureContext, ScenarioContext scenarioContext) {
            _container = container;
            _featureContext = featureContext;
            _scenarioContext = scenarioContext;
        }

        [BeforeTestRun(Order = 0)]
        public static void BeforeTestRun() {
            _extent = ExtentReportHelper.GetReporter();
            LogHelper.Info("Test run started");
        }

        [BeforeFeature(Order = 0)]
        public static void BeforeFeature(FeatureContext featureContext) {
            _feature = _extent.CreateTest(featureContext.FeatureInfo.Title);
        }

        [BeforeScenario(Order = 0)]
        public void LoadConfig() {
            var configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (!File.Exists(configPath))
                throw new FileNotFoundException($"Configuration file not found: {configPath}");

            var json = File.ReadAllText(configPath);
            Config = JsonDocument.Parse(json);
            _config = Config.RootElement;

            var config = JsonSerializer.Deserialize<BrowserConfig>(json);
            _container.RegisterInstanceAs(config);

            Browser = new BrowserHelper(config);
            _container.RegisterInstanceAs(Browser);

            // Extent: create scenario node
            _scenario = _feature.CreateNode(_scenarioContext.ScenarioInfo.Title);
            LogHelper.Info("Test case run has started for scenario " + _scenarioContext.ScenarioInfo.Title);
        }

        [BeforeScenario(Order = 1)]
        public async Task LaunchBrowser() {
            await Browser.LaunchAsync();
            LogHelper.Info("Browser has been launched successfully");
        }

        [AfterStep]
        public async Task AfterStep() {
            var stepInfo = _scenarioContext.StepContext.StepInfo;
            var stepText = $"{stepInfo.StepDefinitionType} {stepInfo.Text}";

            if (_scenarioContext.TestError == null) {
                _scenario.CreateNode(stepInfo.StepDefinitionType.ToString(), stepText)
                         .Pass("Step passed");
            } else {
                var failureNode = _scenario.CreateNode(stepInfo.StepDefinitionType.ToString(), stepText)
                                           .Fail(_scenarioContext.TestError);

                // Take screenshot using Playwright
                if (Browser?.Page != null) {
                    string basePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\"));
                    string screenshotDir = Path.Combine(basePath, "TestResults", "Screenshots");
                    Directory.CreateDirectory(screenshotDir);
                    string filePath = Path.Combine(screenshotDir, $"Fail_{DateTime.Now:yyyyMMdd_HHmmssfff}.png");

                    await Browser.Page.ScreenshotAsync(new() { Path = filePath, FullPage = true });
                    failureNode.AddScreenCaptureFromPath(filePath);
                    LogHelper.Info("Screenshot taken and added to path " + filePath);
                }
            }
        }

        [AfterScenario(Order = 100)]
        public async Task StopBrowser() {
            try {
                if (Browser != null)
                    await Browser.DisposeAsync();
            } catch (Exception ex) {
                Console.WriteLine($"[Warning] Browser cleanup failed: {ex.Message}");
            }
        }

        [AfterTestRun(Order = 1000)]
        public static void AfterTestRun() {
            ExtentReportHelper.Flush();
            LogHelper.Info("Test run completed");
        }
    }
}
