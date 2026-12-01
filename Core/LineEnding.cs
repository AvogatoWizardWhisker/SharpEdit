namespace SharpEdit.Core;

public enum LineEnding
{
    Lf,
    CrLf
}

public static class LineEndingExtensions
{
    public static string ToText(this LineEnding ending) =>
        ending == LineEnding.CrLf ? "\r\n" : "\n";

    public static string Label(this LineEnding ending) =>
        ending == LineEnding.CrLf ? "CRLF" : "LF";

    public static LineEnding PlatformDefault =>
        Environment.NewLine == "\r\n" ? LineEnding.CrLf : LineEnding.Lf;
}