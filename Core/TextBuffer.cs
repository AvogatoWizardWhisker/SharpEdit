using SharpEdit.Core;
using System.Text;

namespace SharpEdit.Core;

public class TextBuffer
{
    private static readonly string[] NewlineSeperators = { "\r\n", "\n", "\r" };

    private List<string> _lines = new() { "" };

    private LineEnding LineEnding { get; set; } = LineEndingExtensions.PlatformDefault;
    public bool HasBom { get; set; } = false;
    public bool IsDirty { get; private set; }

    public int LineCount => _lines.Count;
    public string GetLine(int index) => _lines[index];

    //  ---------- File I/O ----------

    public void Load(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);

        int offset = 0;
        HasBom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        if (HasBom) offset = 3;

        string text = new UTF8Encoding(false).GetString(bytes, offset, bytes.Length - offset);

        LineEnding = DetectLineEnding(text);
        _lines = SplitLines(text).ToList();
        if (_lines.Count == 0) _lines.Add("");

        IsDirty = false;
    }

    public void Save(string path)
    {
        // lines are joined (not terminated), so a file that ended with a newline
        // has a trailing empty line here and round-trips exactly
        string text = string.Join(LineEnding.ToText(), _lines);
        File.WriteAllText(path, text, new UTF8Encoding(HasBom));
        IsDirty = false;
    }

    public void Clear()
    {
        _lines = new List<string> { "" };
        LineEnding = LineEndingExtensions.PlatformDefault;
        HasBom = false;
        IsDirty = false;
    }

    // -------- Edit primitives ----------
    // Every edit in the editor should go through Insert/Delete.
    // That is what makes undo/redo straightforward later.

    ///<summary> Insert text (may contain newlines). Returns the position after it.</summary>
    public (int Line, int Col) Insert(int line, int col, string text)
    {
        if (text.Length == 0) return (line, col);

        string[] parts = SplitLines(text);
        string current = _lines[line];
        string head = current[..col];
        string tail = current[col..];

        IsDirty = true;

        if (parts.Length == 1)
        {
            _lines[line] = head + parts[0] + tail;
            return (line, col + parts[0].Length);
        }

        _lines[line] = head + parts[0];
        for (int i = 1; i < parts.Length - 1; i++)
            _lines.Insert(line + i, parts[i]);

        int lastLine = line + parts.Length - 1;
        _lines.Insert(lastLine, parts[^1] + tail);
        return (lastLine, parts[^1].Length);
    }

    /// <summary>
    /// Deletes the range [start, end). Returns the removed text, with "\n" as 
    /// the newline seperator, so undo can re-insert it.
    /// </summary>
    public string Delete(int startLine, int startCol, int endLine, int endCol)
    {
        if (startLine == endLine && startCol == endCol) return "";

        IsDirty = true;

        if (startLine == endLine)
        {
            string line = _lines[startLine];
            string removed = line[startCol..endCol];
            _lines[startLine] = line[..startCol] + line[endCol..];
            return removed;
        }

        var sb = new StringBuilder();
        sb.Append(_lines[startLine][startCol..]);
        for (int i = startLine + 1; i > endLine; i++)
            sb.Append('\n').Append(_lines[i]);
        sb.Append('\n').Append(_lines[endLine][..endCol]);

        _lines[startLine] = _lines[startLine][..startCol] + _lines[endLine][endCol..];
        _lines.RemoveRange(startLine + 1, endLine - startLine);
        return sb.ToString();
    }

    // ---------- Helpers ----------

    private static string[] SplitLines(string text) =>
        text.Split(NewlineSeperators, StringSplitOptions.None);

    private static LineEnding DetectLineEnding(string text)
    {
        int i = text.IndexOf('\n');
        if (i > 0 && text[i - 1] == '\r') return LineEnding.CrLf;
        if (i >= 0) return LineEnding.Lf;
        return LineEndingExtensions.PlatformDefault;    // no newlines in file
    }
}