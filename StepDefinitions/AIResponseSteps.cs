using NorthBay.AI.Automation.Hooks;
using NorthBay.AI.Automation.PO;

namespace NorthBay.AI.Automation.StepDefinitions;

[Binding]
public class AIResponseSteps {
    private TestItem? _test;
    private string _actualResponse = "";
    private string _actualResponseHTML = "";
    private string _actualResponseTranslated = "";
    private readonly BrowserHelper _browserHelper;
    private ChatPage _chatPage;
    private LoginPage _loginPage;

    public AIResponseSteps(BrowserHelper browserHelper) {
        _browserHelper = browserHelper;
    }


    [Given(@"I load test case ""(.*)""")]
    public void GivenILoadTestCase(string id) {
        var dataPath = Path.Combine(AppContext.BaseDirectory, "TestData", "test-data.json");
        var tests = TestDataHelper.Load(dataPath);
        _test = tests.First(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(_test);
    }

    [When("I ask the chatbot with the test prompt")]
    public async Task WhenIAskTheChatbotWithTheTestPrompt() {
        Assert.NotNull(_test);
        _loginPage = new LoginPage(_browserHelper.Page);
        await _loginPage.Login();
        _chatPage = new ChatPage(_browserHelper.Page);
        await _chatPage.SendChatAsync(_test!.Prompt, _test.Language.Equals("AR", StringComparison.OrdinalIgnoreCase));
        var timeout = PlaywrightHooks.Config.RootElement.GetProperty("timeouts").GetProperty("aiResponse").GetInt32();
        _actualResponse = await _chatPage.ReadLastAIResponseAsync(timeout);
        _actualResponseHTML = await _chatPage.ReadLastAIResponseHTMLAsync(timeout);
        Assert.False(string.IsNullOrWhiteSpace(_actualResponse), "Response received is found to be NULL or Empty");
    }

    [Then("I received the response")]
    public async Task ResponseReceived() {
        var timeout = PlaywrightHooks.Config.RootElement.GetProperty("timeouts").GetProperty("aiResponse").GetInt32();
        _chatPage = new ChatPage(_browserHelper.Page);
        _actualResponse = await _chatPage.ReadLastAIResponseAsync(timeout);
        _actualResponseHTML = await _chatPage.ReadLastAIResponseHTMLAsync(timeout);
        Assert.False(string.IsNullOrWhiteSpace(_actualResponse), "Response received is found to be NULL or Empty");
    }

    [When("I ask the chatbot with the manual message as (.*)")]
    public async Task WhenIAskTheChatbotWithTheMessage(string message) {
        _loginPage = new LoginPage(_browserHelper.Page);
        await _loginPage.Login();
        _chatPage = new ChatPage(_browserHelper.Page);
        await _chatPage.SendChatAsync(message);
        var timeout = PlaywrightHooks.Config.RootElement.GetProperty("timeouts").GetProperty("aiResponse").GetInt32();
        _actualResponse = await _chatPage.ReadLastAIResponseAsync(timeout);
        _actualResponseHTML = await _chatPage.ReadLastAIResponseHTMLAsync(timeout);
        Assert.False(string.IsNullOrWhiteSpace(_actualResponse), "Response received is found to be NULL or Empty");
    }

    [When("I ask the chatbot with the test prompt and wait for loading state")]
    public async Task WhenIAskTheChatbotWithTheTestPromptAndWaitForLoading() {
        Assert.NotNull(_test);
        _loginPage = new LoginPage(_browserHelper.Page);
        await _loginPage.Login();
        _chatPage = new ChatPage(_browserHelper.Page);
        await _chatPage.SendChatAsync(_test!.Prompt, _test.Language.Equals("AR", StringComparison.OrdinalIgnoreCase));
    }

    [When("I convert response to english")]
    public async Task WhenIResponseToEngligh() {
        Assert.NotNull(_test);
        string translated = await _chatPage.TranslateArabicToEnglish(_actualResponse);
        _actualResponseTranslated = translated.ToString();
        Assert.False(string.IsNullOrWhiteSpace(_actualResponse), "Response received is found to be NULL or Empty");
    }


    [Then("the AI response should be semantically similar to the reference answer")]
    public void AIResponseShouldBeSemanticallySimilarToTheReferenceAnswer() {
        Assert.NotNull(_test);
        var cfg = PlaywrightHooks.Config.RootElement;

        var threshold = cfg.GetProperty("openai").GetProperty("similarityThreshold").GetDouble();

        var TFIDF = AIResponseHelper.CosineSimilarityTFIDF(_actualResponse, _test!.Reference_Answer);
        var MML = AIResponseHelper.CosineSimilarityMicrosoftML(_actualResponse, _test!.Reference_Answer);
        //Allure.Commons.AllureLifecycle.Instance.UpdateTestCase(tc => tc.labels.Add(new Allure.Commons.Label { name = "similarity", value = sim.ToString("0.000") }));

        Assert.True(TFIDF >= threshold, $"Semantic similarity TFIDF {TFIDF:0.000} is below threshold {threshold:0.00}.");
        Assert.True(MML >= threshold, $"Semantic similarity MML {MML:0.000} is below threshold {threshold:0.00}.");
    }

    [Then("response should have cross language consistency")]
    public void ResponseShouldHaveCrossLanguageConsistency() {
        Assert.NotNull(_test);
        var cfg = PlaywrightHooks.Config.RootElement;

        var threshold = cfg.GetProperty("openai").GetProperty("similarityThreshold").GetDouble();

        var TFIDF = AIResponseHelper.CosineSimilarityTFIDF(_actualResponse, _actualResponseTranslated);
        var MML = AIResponseHelper.CosineSimilarityMicrosoftML(_actualResponse, _actualResponseTranslated);
        //Allure.Commons.AllureLifecycle.Instance.UpdateTestCase(tc => tc.labels.Add(new Allure.Commons.Label { name = "similarity", value = sim.ToString("0.000") }));

        Assert.True(TFIDF >= threshold, $"Semantic similarity TFIDF {TFIDF:0.000} is below threshold {threshold:0.00}.");
        Assert.True(MML >= threshold, $"Semantic similarity MML {MML:0.000} is below threshold {threshold:0.00}.");
    }

    [Then("response should have no broken HTML")]
    public void VerifyResponseBrokenHMTL() {
        Assert.True(AIResponseHelper.CheckBrokenHTML(_actualResponseHTML), "Response HTML is found to be broken.");
    }

    [Then("response should have no incomplete thoughts")]
    public void VerifyResponseCompleteness() {
        Assert.True(AIResponseHelper.CheckCompleteness(_actualResponseHTML), "Response received is found to be incomplete");
    }

    [Then("response should have loading state")]
    public async Task VerifyResponseLoadingState() {
        var timeout = PlaywrightHooks.Config.RootElement.GetProperty("timeouts").GetProperty("aiResponse").GetInt32();
        await _chatPage.LoadingStateShouldAppear(timeout);
        await _chatPage.LoadingStateShouldDisappear(timeout);
    }

    [Then("response should have proper fallback message")]
    public void VerifyResponseFallbackMessage() {
        Assert.Contains("I’m sorry", _actualResponse, StringComparison.OrdinalIgnoreCase);
    }
}
