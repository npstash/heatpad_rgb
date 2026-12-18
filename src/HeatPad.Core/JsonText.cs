using System.Text;

namespace HeatPad.Core;

/// <summary>Prepares JSON text for a parser that does not accept comments.</summary>
public static class JsonText
{
    /// <summary>
    /// Removes each // line comment and each /* */ block comment outside of strings.
    /// Keeps the line breaks, so that the line numbers of errors stay correct.
    /// </summary>
    public static string StripComments(string json)
    {
        var result = new StringBuilder(json.Length);
        int i = 0;
        while (i < json.Length)
        {
            char c = json[i];
            if (c == '"')
            {
                int end = EndOfString(json: json, start: i);
                result.Append(json, i, end - i);
                i = end;
            }
            else if (c == '/' && i + 1 < json.Length && json[i + 1] == '/')
            {
                while (i < json.Length && json[i] != '\n')
                {
                    i++;
                }
            }
            else if (c == '/' && i + 1 < json.Length && json[i + 1] == '*')
            {
                int end = json.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (end < 0)
                {
                    throw new FormatException("A /* comment has no end.");
                }
                for (int k = i; k < end + 2; k++)
                {
                    if (json[k] == '\n')
                    {
                        result.Append('\n');
                    }
                }
                i = end + 2;
            }
            else
            {
                result.Append(c);
                i++;
            }
        }
        return result.ToString();
    }

    /// <summary>Gives the index after the closing quote of the string that starts at start.</summary>
    private static int EndOfString(string json, int start)
    {
        int i = start + 1;
        while (i < json.Length)
        {
            if (json[i] == '\\')
            {
                i += 2;
            }
            else if (json[i] == '"')
            {
                return i + 1;
            }
            else
            {
                i++;
            }
        }
        throw new FormatException("A string has no closing quote.");
    }
}
