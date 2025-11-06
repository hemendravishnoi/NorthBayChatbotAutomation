namespace NorthBay.AI.Automation.Helpers;

public record TestItem(string Id, string Language, string Prompt, string Reference_Answer);

public static class TestDataHelper {
    public static List<TestItem> Load(string path) {
        var json = File.ReadAllText(path);
        using var doc = JsonDocument.Parse(json);
        var list = new List<TestItem>();
        foreach (var el in doc.RootElement.GetProperty("tests").EnumerateArray()) {
            list.Add(new TestItem(
                el.GetProperty("id").GetString()!,
                el.GetProperty("language").GetString()!,
                el.GetProperty("prompt").GetString()!,
                el.GetProperty("reference_answer").GetString()!
            ));
        }
        return list;
    }
}
