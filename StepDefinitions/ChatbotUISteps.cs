using Microsoft.Playwright;
using NorthBay.AI.Automation.Hooks;
using NorthBay.AI.Automation.PO;

namespace NorthBay.AI.Automation.StepDefinitions;

[Binding]
public class ChatbotUISteps
{
    private readonly BrowserHelper _browserHelper;
    private ChatPage _chatPage;
    private LoginPage _loginPage;

    public ChatbotUISteps(BrowserHelper browserHelper) {
        _browserHelper = browserHelper;
    }

    [Given("I am on the chatbot page")]
    public async Task GivenIAmOnTheChatbotPage()
    {
        _loginPage = new LoginPage(_browserHelper.Page);
        await _loginPage.Login();

        _chatPage = new ChatPage(_browserHelper.Page);
    }

    [When(@"I send the prompt ""(.*)""")]
    public async Task WhenISendThePrompt(string prompt)
    {
        await _chatPage.SendChatAsync(prompt);
    }

    [When(@"I set the view port for mobile as (.*) and (.*)")]
    public async Task WhenISetViewPort(int prompt,int height) {
        await _browserHelper.SetViewPort(prompt, height);
    }

    [Then("I should see a bot response")]
    public async Task ThenIShouldSeeABotResponse()
    {
        var cfg = PlaywrightHooks.Config.RootElement;
        var timeout = cfg.GetProperty("timeouts").GetProperty("aiResponse").GetInt32();
        var text = await _chatPage.ReadLastAIResponseAsync(timeout);
        Assert.False(string.IsNullOrWhiteSpace(text), "Response received is found to be NULL or Empty");
    }

    [Then("Verify chat widget loads correctly")]
    public async Task VerifyWidgetsLoadCorrectly() {
        await _chatPage.VerifyChatPanelLoaded();
        await _chatPage.VerifyChatWidgetsLoaded();
    }

    [Then("Verify bot response rendered properly")]
    public async Task VerifyResponseRenderedCorrectly() {
        await _chatPage.VerifyResponseRendered();
    }

    [Then(@"Verify AI response is in (.*)")]
    public async Task VerifyResponseLanguage(string language) {
        _chatPage = new ChatPage(_browserHelper.Page);
        string identifiedLang = await _chatPage.IdentifyResponseLanguage();
        Assert.Equal(identifiedLang, language);
    }

    [Then(@"Verify input is got cleared")]
    public async Task VerifyInputCleared() {
        string inputText = await _chatPage.GetInputText();
        Assert.Equal("", inputText);
    }
}
