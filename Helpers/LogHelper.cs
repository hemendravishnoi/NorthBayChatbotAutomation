using Serilog;

namespace NorthBay.AI.Automation.Helpers {
    public static class LogHelper {
        static LogHelper() {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Console()
                .WriteTo.File("Logs/log.txt", rollingInterval: RollingInterval.Day)
                .CreateLogger();
        }

        public static void Info(string message) => Log.Logger.Information(message);
        public static void Error(string message) => Log.Logger.Error(message);
    }
}
