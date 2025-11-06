using NorthBay.AI.Automation.Hooks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NorthBay.AI.Automation.PO {
    public class LoginPage {
        private readonly IPage _page;

        // --- Locators ---
        private readonly ILocator _loginWithEmailButton;
        private readonly ILocator _emailField;
        private readonly ILocator _passwordField;
        private readonly ILocator _loginButton;
        private readonly ILocator _errorMessage;

        // --- Constructor ---
        public LoginPage(IPage page) {
            _page = page;
            _loginWithEmailButton = page.Locator("button:has-text('Log in with email')");
            _emailField = page.Locator("input[type='email']");
            _passwordField = page.Locator("input[type='password']");
            _loginButton = page.Locator("button[type='submit'], button:has-text('Sign in'), input[type='submit']");
            _errorMessage = page.Locator(".error-message, .text-red-500, .error"); // fallback selector
        }

        public async Task Login() {
            var _config = PlaywrightHooks.Config.RootElement;
            var baseUrl = _config.GetProperty("baseUrl").GetString()!;

            await GotoAsync(baseUrl);
            var email = _config.GetProperty("credentials").GetProperty("email").GetString();
            var password = _config.GetProperty("credentials").GetProperty("password").GetString();
            await EnsureLoggedInIfRequiredAsync(email, password);
        }

        public async Task EnsureLoggedInIfRequiredAsync(string email, string password) {
            if (await _loginWithEmailButton.CountAsync() > 0) {
                await _loginWithEmailButton.ClickAsync();
                if (await _emailField.CountAsync() > 0 && await _passwordField.CountAsync() > 0) {
                    await EnterEmailAsync(email ?? string.Empty);
                    await EnterPasswordAsync( password ?? string.Empty);
                    await ClickLoginAsync();
                    await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                }
            }
        }

        // --- Page Actions ---
        public async Task GotoAsync(string url) {
            await _page.GotoAsync(url, new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        }

        public async Task ClickLoginWithEmailAsync() {
            await _loginWithEmailButton.ClickAsync();
            await _page.WaitForSelectorAsync("input[type='email']");
        }

        public async Task EnterEmailAsync(string email) {
            await _emailField.FillAsync(email);
        }

        public async Task EnterPasswordAsync(string password) {
            await _passwordField.FillAsync(password);
        }

        public async Task ClickLoginAsync() {
            await _loginButton.ClickAsync();
        }

        public async Task<string> GetErrorMessageAsync() {
            if (await _errorMessage.IsVisibleAsync())
                return await _errorMessage.InnerTextAsync();
            return string.Empty;
        }

        public async Task LoginWithEmailAsync(string email, string password) {
            await ClickLoginWithEmailAsync();
            await EnterEmailAsync(email);
            await EnterPasswordAsync(password);
            await ClickLoginAsync();
        }

        public async Task<bool> IsLoginSuccessfulAsync() {
            await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            return _page.Url.Contains("/dashboard") || _page.Url.Contains("/home");
        }
    }
}
