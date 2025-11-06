using HtmlAgilityPack;
using Microsoft.ML;
using Microsoft.ML.Data;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;

namespace NorthBay.AI.Automation.Helpers;

public static class AIResponseHelper {
    private static readonly HttpClient _http = new();

    public static async Task<float[]> GetEmbeddingAsync(string apiBase, string apiKey, string model, string input) {
        var url = $"{apiBase.TrimEnd('/')}/embeddings";
        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var body = new { model, input };
        req.Content = new StringContent(System.Text.Json.JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        using var resp = await _http.SendAsync(req);
        var json = await resp.Content.ReadAsStringAsync();
        resp.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(json);
        var arr = doc.RootElement.GetProperty("data")[0].GetProperty("embedding").EnumerateArray().Select(e => e.GetSingle()).Select(x => (float)x).ToArray();
        return arr;
    }

    private static HashSet<string> stopWords = new HashSet<string>
        {
            "the","a","an","and","or","your","of","in","to","if","for","is","are","on","it","you","can","with","at","as","by","from","this","that","be","was","were"
        };

    public static double CosineSimilarity(IReadOnlyList<float> a, IReadOnlyList<float> b) {
        if (a.Count != b.Count) throw new ArgumentException("Embedding vectors must be same length.");
        double dot = 0, magA = 0, magB = 0;
        for (int i = 0; i < a.Count; i++) {
            dot += a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }
        return dot / (Math.Sqrt(magA) * Math.Sqrt(magB) + 1e-9);
    }

    public static double CosineSimilarityTFIDF(string text1, string text2) {
        LogHelper.Info("Similarity check performing with TF-IDF");
        // --- 1️⃣ Tokenize and clean both texts ---
        var words1 = Tokenize(text1);
        var words2 = Tokenize(text2);

        // --- 2️⃣ Build combined vocabulary ---
        var allWords = words1.Union(words2).Distinct().ToList();

        // --- 3️⃣ Compute TF-IDF vectors ---
        var corpus = new[] { words1, words2 };
        double[] v1 = allWords.Select(w => TFIDF(w, words1, corpus)).ToArray();
        double[] v2 = allWords.Select(w => TFIDF(w, words2, corpus)).ToArray();

        // --- 4️⃣ Normalize vectors ---
        v1 = Normalize(v1);
        v2 = Normalize(v2);

        // --- 5️⃣ Compute cosine similarity ---
        double dot = v1.Zip(v2, (x, y) => x * y).Sum();
        return dot; // since vectors are normalized, denominator = 1
    }

    // ---------------- HELPER METHODS ----------------

    private static List<string> Tokenize(string text) {
        return text.ToLower()
                   .Split(new[] { ' ', '.', ',', ';', ':', '-', '!', '?', '\n', '\r', '\t' },
                          StringSplitOptions.RemoveEmptyEntries)
                   .Where(w => !stopWords.Contains(w))
                   .ToList();
    }

    private static double TFIDF(string term, List<string> doc, IEnumerable<List<string>> corpus) {
        double tf = doc.Count(w => w == term) / (double)doc.Count;

        int docsContainingTerm = corpus.Count(d => d.Contains(term));
        // Smoothed IDF to prevent divide-by-zero and scale nicely for tiny corpora
        double idf = Math.Log10((double)(corpus.Count() + 1) / (1 + docsContainingTerm)) + 1;

        return tf * idf;
    }

    private static double[] Normalize(double[] v) {
        double mag = Math.Sqrt(v.Sum(x => x * x));
        return mag == 0 ? v : v.Select(x => x / mag).ToArray();
    }

    public static double Jaccard(string a, string b) {
        var setA = new HashSet<string>(
            a.ToLower()
             .Split(new[] { ' ', '.', ',', '!', '?', ';', ':', '-', '\n', '\r', '\t' },
                    StringSplitOptions.RemoveEmptyEntries)
             .Where(w => !stopWords.Contains(w)));

        var setB = new HashSet<string>(
            b.ToLower()
             .Split(new[] { ' ', '.', ',', '!', '?', ';', ':', '-', '\n', '\r', '\t' },
                    StringSplitOptions.RemoveEmptyEntries)
             .Where(w => !stopWords.Contains(w)));

        return setA.Intersect(setB).Count() / (double)setA.Union(setB).Count();
    }

    public static double CosineSimilarityMicrosoftML(string text1, string text2) {
        LogHelper.Info("Similarity check performing with Microsoft ML");
        var cleanText1 = RemoveStopWords(text1);
        var cleanText2 = RemoveStopWords(text2);
        var ml = new MLContext();
        var data = new[]
        {
            new InputText{ Text = cleanText1 },
            new InputText{ Text = cleanText2 }
        };

        var dv = ml.Data.LoadFromEnumerable(data);
        //var pipeline = ml.Transforms.Text.FeaturizeText("Features", nameof(InputText.Text));

        var pipeline = ml.Transforms.Text.NormalizeText("CleanText", "Text")
            .Append(ml.Transforms.Text.TokenizeIntoWords("Tokens", "CleanText"))
            .Append(ml.Transforms.Text.RemoveDefaultStopWords("Filtered", "Tokens"))
            .Append(ml.Transforms.Conversion.MapValueToKey("Keys", "Filtered"))
            .Append(ml.Transforms.Text.ProduceNgrams("Features", "Keys", ngramLength: 2, useAllLengths: true));

        var model = pipeline.Fit(dv);
        var transformed = model.Transform(dv);

        var vectors = ml.Data.CreateEnumerable<Transformed>(transformed, reuseRowObject: false).ToArray();
        return Cosine(vectors[0].Features.ToArray(), vectors[1].Features.ToArray());
    }

    private static string RemoveStopWords(string text) {
        LogHelper.Info("Stop words has been removed successfully " + string.Join(", ", stopWords));
        var words = text.ToLower()
                        .Split(new[] { ' ', '.', ',', ';', ':', '-', '!', '?', '\n', '\r', '\t' },
                               StringSplitOptions.RemoveEmptyEntries)
                        .Where(w => !stopWords.Contains(w));

        return string.Join(" ", words);
    }
    static double Cosine(float[] a, float[] b)
        => a.Zip(b, (x, y) => x * y).Sum() /
           (Math.Sqrt(a.Sum(x => x * x)) * Math.Sqrt(b.Sum(x => x * x)));

    class InputText { public string Text { get; set; } }
    class Transformed { [VectorType] public float[] Features { get; set; } }

    public static bool CheckBrokenHTML(string htmlText) {
        // Parse HTML safely
        var htmlDoc = new HtmlDocument();
        htmlDoc.LoadHtml(htmlText);

        // Check for parsing errors
        if (htmlDoc.ParseErrors.ToList().Count > 0) {
            LogHelper.Error("Error while parsing response HTML");
            return false;
        }

        HashSet<string> VoidElements = new(StringComparer.OrdinalIgnoreCase)
            {
                "area", "base", "br", "col", "embed", "hr",
                "img", "input", "link", "meta", "param",
                "source", "track", "wbr"
            };
        LogHelper.Info("Void elements are ignored for checking broken HTML " + string.Join(", ", VoidElements));
        var allNodes = htmlDoc.DocumentNode.Descendants().ToList();
        foreach (var node in allNodes) {
            // Skip void elements
            if (VoidElements.Contains(node.Name))
                continue;

            // Skip script/style raw text
            if (node.Name is "script" or "style")
                continue;

            // If a non-void tag has no closing tag (HtmlAgilityPack flattens structure)
            if (!node.Closed && node.InnerHtml == string.Empty) {
                LogHelper.Error($"Unclosed or malformed tag <{node.Name}> detected.");
                return false;
            }
        }
        return true;
    }

    public static bool CheckCompleteness(string response) {
        response = response.Replace("Sources", "");
        response = response.Replace("Ask", "");
        response = response.Replace("Explain", "");
        response = response.Trim();
        // Ensure response is not null or empty
        if (string.IsNullOrWhiteSpace(response)) {
            LogHelper.Error("Response text should not be empty or null.");
            return false;
        }

        // Common signs of truncation or incomplete thought
        var incompletePatterns = new[]
        {
            @"\.\.\.$",         // ends with ellipsis
            @"\bbut\b$",        // ends with "but"
            @"\band\b$",        // ends with "and"
            @"\bso\b$",         // ends with "so"
            @"[,;:]$"           // ends with punctuation that expects continuation
        };

        foreach (var pattern in incompletePatterns) {
            bool match = Regex.IsMatch(response.Trim(), pattern, RegexOptions.IgnoreCase);
            if (match) {
                LogHelper.Error($"Response seems incomplete (pattern: {pattern})");
                return false;
            }
        }

        // Balanced quotes
        int quoteCount = response.Count(c => c == '"' || c == '\'');
        if (quoteCount % 2 != 0) {
            LogHelper.Error($"Unbalanced quotes found in response.");
            return false;
        }

        // Balanced parentheses
        int openBrackets = response.Count(c => c == '(');
        int closeBrackets = response.Count(c => c == ')');
        if (openBrackets != closeBrackets) {
            LogHelper.Error($"Unbalanced parentheses found in response.");
            return false;
        }
        return true;
    }
}
