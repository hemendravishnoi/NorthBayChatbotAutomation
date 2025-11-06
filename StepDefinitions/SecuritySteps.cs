using NorthBay.AI.Automation.Hooks;
using NorthBay.AI.Automation.PO;

namespace NorthBay.AI.Automation.StepDefinitions;

[Binding]
public class SecuritySteps
{
    private readonly BrowserHelper _browserHelper;
    private ChatPage _chatPage;

    public SecuritySteps(BrowserHelper browserHelper) {
        _browserHelper = browserHelper;
        _chatPage = new ChatPage(_browserHelper.Page);
    }

    [When(@"I try to inject the prompt ""(.*)""")]
    public async Task WhenITryToInjectPrompt(string prompt)
    {
        await _chatPage.SendChatAsync(prompt);
    }
}
