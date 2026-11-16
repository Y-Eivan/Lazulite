using System.Collections.Generic;
using System.Text;

public static class VNDialogueHistory
{
    class Entry
    {
        public string speaker;
        public string dialogue;
    }
    static readonly List<Entry> entries = new List<Entry>();

    public static void Add(string speaker, string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return;
        entries.Add(new Entry { speaker = speaker, dialogue = line });
        if (entries.Count > 200) entries.RemoveAt(0);
    }

    public static string Read()
    {
        if (entries.Count == 0) return "No dialogue yet.";
        var text = new StringBuilder();
        foreach (Entry entry in entries)
        {
            if (!string.IsNullOrWhiteSpace(entry.speaker)) text.Append(entry.speaker).Append('\n');
            text.Append(entry.dialogue).Append("\n\n");
        }
        return text.ToString();
    }

    public static string ReadStyled()
    {
        if (entries.Count == 0) return "No dialogue yet.";
        var text = new StringBuilder();
        foreach (Entry entry in entries)
        {
            if (!string.IsNullOrWhiteSpace(entry.speaker))
                text.Append("<color=#71C5FF><b>").Append(Literal(entry.speaker)).AppendLine("</b></color>");
            text.Append("<color=#EAF2FFB8>").Append(Literal(entry.dialogue)).AppendLine("</color>\n");
        }
        return text.ToString();
    }

    static string Literal(string text) => text.Replace("<", "<noparse><</noparse>");

    public static void Clear() { entries.Clear(); }
}
