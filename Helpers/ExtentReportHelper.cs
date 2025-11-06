using AventStack.ExtentReports;
using AventStack.ExtentReports.Reporter;

namespace NorthBay.AI.Automation.Helpers {
    public static class ExtentReportHelper {
        private static readonly object _lock = new();
        private static ExtentReports _extent;

        public static ExtentReports GetReporter() {
            if (_extent != null) return _extent;

            lock (_lock) {
                if (_extent != null) return _extent;
                string basePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\"));
                string reportsDir = Path.Combine(basePath, "TestResults", "Extent");
                Directory.CreateDirectory(reportsDir);
                string reportPath = Path.Combine(reportsDir, $"ExtentReport_{DateTime.Now:yyyyMMdd_HHmmss}.html");
                LogHelper.Info("Report has been created to the path " + reportPath);

                var spark = new ExtentSparkReporter(reportPath);
                spark.Config.DocumentTitle = "Automation Report";
                spark.Config.ReportName = "Test Run";

                _extent = new ExtentReports();
                _extent.AttachReporter(spark);
                _extent.AddSystemInfo("Environment", Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Local");
                _extent.AddSystemInfo("OS", Environment.OSVersion.ToString());
            }

            return _extent;
        }

        public static void Flush() {
            _extent?.Flush();
        }
    }
}
