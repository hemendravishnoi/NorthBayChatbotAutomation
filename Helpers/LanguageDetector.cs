using LanguageDetection;

namespace NorthBay.AI.Automation.Helpers {
    public static class LanguageHelper {
        private static readonly LanguageDetector _detector;

        static LanguageHelper() {
            _detector = new LanguageDetector();
            _detector.AddAllLanguages();
        }

        /// <summary>
        /// Detects the ISO code of the language (e.g., "ar", "en", "hi", etc.).
        /// Returns "unknown" if the text is empty or undetectable.
        /// </summary>
        public static string Detect(string text) {
            LogHelper.Info("Language detection requested");
            if (string.IsNullOrWhiteSpace(text)) {
                LogHelper.Error("Text received for language detection found to be NULL");
                return "unknown";
            }

            return _detector.Detect(text);
        }

        /// <summary>
        /// Optional: quick check if the text contains Arabic characters.
        /// </summary>
        public static bool IsArabic(string text) {
            if (string.IsNullOrEmpty(text)) {
                LogHelper.Error("Text received to check arabic detection found to be NULL");
                return false;
            }

            foreach (char c in text) {
                if (c >= 0x0600 && c <= 0x06FF)
                    return true;
            }

            return false;
        }
    }
}
