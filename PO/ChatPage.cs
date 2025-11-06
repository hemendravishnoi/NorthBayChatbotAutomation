namespace NorthBay.AI.Automation.PO {
    public class ChatPage : BasePage {
        private readonly IPage _page;

        // --- Locators ---
        private readonly ILocator _chatInput;
        private readonly ILocator _workingElement;
        private readonly ILocator _botResponse;
        private readonly ILocator _botResponseParent;
        private readonly ILocator _speakButton;

        private readonly ILocator _messageInputPanel;
        private readonly ILocator _logo;
        private readonly ILocator _welcomeMessage;
        private readonly ILocator _attachements;
        private readonly ILocator _sendMessage;

        private readonly ILocator _allMessages;
        private readonly ILocator _allUserMessages;
        private readonly ILocator _allResponses;

        public ChatPage(IPage Page) {
            _page = Page;
            _chatInput = _page.Locator("#chat-input").First;
            _workingElement = _page.Locator(".shimmer-text").Last;
            _speakButton = _page.Locator("[id^='speak-button']").Last;
            _botResponse = _page.Locator("#response-content-container").Last;
            _botResponseParent = _botResponse.Locator("xpath=ancestor::div[starts-with(@id,'message')]").First;
            _messageInputPanel = _page.Locator("div.message-input-centered");

            _logo = _messageInputPanel.Locator("div.welcome-text svg");
            _welcomeMessage = _messageInputPanel.Locator("div.welcome-text h1:has-text('Ready to dive in?')");
            _attachements = _messageInputPanel.Locator("#chat-input-container").Locator("xpath=preceding-sibling::*[1]//button");
            _sendMessage = _messageInputPanel.Locator("#chat-input-container").Locator("xpath=following-sibling::*[1]//button[@type='submit']");

            _allMessages = _page.Locator("#messages-container");
            _allUserMessages = _allMessages.Locator("div.user-message[id^='message']");
            _allResponses = _allMessages.Locator("#response-content-container");
        }
        public async Task ProvideInputAsync(string input) {
            await _chatInput.FillAsync(input);
        }

        public async Task PressEnterAsync(ILocator locator) {
            await locator.PressAsync("Enter");
        }

        public async Task SendChatAsync(string prompt, bool rtl = false) {
            await ProvideInputAsync(prompt);
            await PressEnterAsync(_chatInput);
        }

        public async Task<string> ReadLastAIResponseAsync(int timeoutMs) {
            //Wait for response to load
            await _workingElement.WaitForAsync(new LocatorWaitForOptions {
                State = WaitForSelectorState.Detached,
                Timeout = 60000 // optional, default 30s
            });

            // Wait for AI response element to appear
            await _botResponse.WaitForAsync(new LocatorWaitForOptions { Timeout = 60000 });

            // Now wait for the Edit button inside it
            await _speakButton.WaitForAsync(new LocatorWaitForOptions {
                State = WaitForSelectorState.Visible,
                Timeout = 60000
            });

            //shimmer-text svelte-1umi03h
            // Get and print the text
            return await _botResponse.TextContentAsync();
        }

        public async Task LoadingStateShouldAppear(int timeoutMs) {

            await Assertions.Expect(_workingElement).ToBeVisibleAsync(new() { Timeout = 5000 });
            //Wait for response to load
            await _workingElement.WaitForAsync(new LocatorWaitForOptions {
                State = WaitForSelectorState.Detached,
                Timeout = 60000 // optional, default 30s
            });
        }

        public async Task LoadingStateShouldDisappear(int timeoutMs) {
            await Assertions.Expect(_workingElement).ToBeHiddenAsync(new() { Timeout = 5000 });
        }

        public async Task<string> ReadLastAIResponseHTMLAsync(int timeoutMs) {
            //Wait for response to load
            await _workingElement.WaitForAsync(new LocatorWaitForOptions {
                State = WaitForSelectorState.Detached,
                Timeout = 60000 // optional, default 30s
            });

            // Wait for AI response element to appear
            await _botResponse.WaitForAsync(new LocatorWaitForOptions { Timeout = 60000 });

            // Now wait for the Edit button inside it
            await _speakButton.WaitForAsync(new LocatorWaitForOptions {
                State = WaitForSelectorState.Visible,
                Timeout = 60000
            });
            //shimmer-text svelte-1umi03h
            // Get and print the text
            return await _botResponse.InnerHTMLAsync();
        }

        public async Task VerifyChatPanelLoaded() {
            await WaitForElement(_messageInputPanel);
        }

        public async Task VerifyChatWidgetsLoaded() {
            Assert.True(await _logo.IsVisibleAsync(), "Logo should be visible on chat widget.");
            Assert.True(await _welcomeMessage.IsVisibleAsync(), "Welcome message should be visible.");
            Assert.True(await _attachements.IsVisibleAsync(), "Attachment button should be visible.");
            Assert.True(await _sendMessage.IsVisibleAsync(), "Send message button should be visible.");
        }

        public async Task VerifyContentStabilization() {
            string prev = "";
            string curr = "";
            int stableCount = 0;
            for (int i = 0; i < 20; i++) {
                curr = (await _allResponses.Last.InnerTextAsync()).Trim();
                if (!string.IsNullOrEmpty(curr) && curr == prev) {
                    stableCount++;
                    if (stableCount >= 5) break;  // text stayed same for 3 checks
                } else {
                    stableCount = 0;
                    prev = curr;
                }
                await Task.Delay(500);
            }
        }

        public async Task VerifyResponseRendered() {
            await _workingElement.WaitForAsync(new LocatorWaitForOptions {
                State = WaitForSelectorState.Detached,
                Timeout = 60000 // optional, default 30s
            });

            await VerifyContentStabilization();

            string response = (await _allResponses.Last.InnerTextAsync()).Trim();
            Assert.False(string.IsNullOrWhiteSpace(response), "Response text is empty or did not render.");
            // Optionally exclude “loading...” patterns or trailing spinner dots
            Assert.DoesNotContain("...", response);
            Assert.DoesNotContain("Working on it", response);
            Assert.DoesNotContain("Classifying your query", response);
        }



        public async Task<string> IdentifyResponseLanguage() {
            string response = (await _allResponses.Last.InnerTextAsync()).Trim();
            return LanguageHelper.Detect(response);
        }

        public async Task<string> GetInputText() {
            await _workingElement.WaitForAsync(new LocatorWaitForOptions {
                State = WaitForSelectorState.Detached,
                Timeout = 60000 // optional, default 30s
            });
            return (await _chatInput.InnerTextAsync()).Trim();
        }

        public async Task<string> TranslateArabicToEnglish(string text) {
            using var client = new HttpClient();
            string encoded = Uri.EscapeDataString(text);
            string url = $"https://translate.googleapis.com/translate_a/single?client=gtx&sl=ar&tl=en&dt=t&q={encoded}";

            string response = await client.GetStringAsync(url);

            try {
                using var doc = JsonDocument.Parse(response);

                // The structure is [ [ [ "English text", "Arabic text", ...], [ ... ] ] ]
                var sb = new System.Text.StringBuilder();

                foreach (var segment in doc.RootElement[0].EnumerateArray()) {
                    string english = segment[0].GetString();
                    if (!string.IsNullOrWhiteSpace(english))
                        sb.Append(english).Append(' ');
                }

                return sb.ToString().Trim();
            } catch (Exception ex) {
                return $"Parsing failed: {ex.Message}";
            }
        }
    }
}
