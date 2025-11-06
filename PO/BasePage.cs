using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NorthBay.AI.Automation.PO {
    public class BasePage {
        public async Task WaitForElement(ILocator element) {
            await element.WaitForAsync(new LocatorWaitForOptions {
                State = WaitForSelectorState.Attached,
                Timeout = 60000 // optional, default 30s
            });
        }
    }
}
