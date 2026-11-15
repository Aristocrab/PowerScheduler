using System.Text;

namespace PowerScheduler.Application.Features.Chat.Services;

/// <summary>
/// Reads the value of the <c>text</c> property from a JSON object that is still being streamed, so the
/// chat can show the answer while the model is typing it.
/// </summary>
public static class PartialJsonText
{
    private const string Key = "\"text\"";

    /// <summary>
    /// The decoded text so far, or null while the property has not started yet.
    /// </summary>
    public static string? Extract(string json)
    {
        var keyIndex = json.IndexOf(Key, StringComparison.Ordinal);
        if (keyIndex < 0)
        {
            return null;
        }

        var position = keyIndex + Key.Length;
        position = SkipWhitespace(json, position);
        if (position >= json.Length || json[position] != ':')
        {
            return null;
        }

        position = SkipWhitespace(json, position + 1);
        if (position >= json.Length || json[position] != '"')
        {
            return null;
        }

        position++;
        var text = new StringBuilder();
        while (position < json.Length)
        {
            var ch = json[position];
            if (ch == '"')
            {
                break;
            }

            if (ch != '\\')
            {
                text.Append(ch);
                position++;
                continue;
            }

            // An escape sequence cut off by the end of the data waits for the next chunk.
            if (position + 1 >= json.Length)
            {
                break;
            }

            var next = json[position + 1];
            if (next == 'u')
            {
                if (position + 6 > json.Length
                    || !int.TryParse(json.AsSpan(position + 2, 4), System.Globalization.NumberStyles.HexNumber, null, out var code))
                {
                    break;
                }

                text.Append((char)code);
                position += 6;
                continue;
            }

            text.Append(next switch
            {
                'n' => '\n',
                'r' => '\r',
                't' => '\t',
                'b' => '\b',
                'f' => '\f',
                _ => next
            });
            position += 2;
        }

        return text.ToString();
    }

    private static int SkipWhitespace(string json, int position)
    {
        while (position < json.Length && char.IsWhiteSpace(json[position]))
        {
            position++;
        }

        return position;
    }
}
