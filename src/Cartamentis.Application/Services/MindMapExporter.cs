using System.Text;
using Cartamentis.Domain.MindMaps;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Services;

/// <summary>
/// Pure functions converting a <see cref="MindMap"/> to Markdown or plain text.
/// Export is read-only: it never changes map state, dirty flag, or autosave.
/// </summary>
public static class MindMapExporter
{
    /// <summary>
    /// Exports the map as Markdown: title as a level-1 heading, topics as a nested
    /// bullet list (2 spaces of indentation per depth level, sibling order preserved).
    /// Markdown special characters in topic content are backslash-escaped.
    /// </summary>
    public static string ToMarkdown(MindMap map)
    {
        ArgumentNullException.ThrowIfNull(map);

        var builder = new StringBuilder();
        builder.Append("# ").Append(EscapeMarkdown(map.Title)).Append('\n');
        AppendMarkdownTopic(builder, map.Root, depth: 0);
        return builder.ToString();
    }

    /// <summary>
    /// Exports the map as plain text: title on the first line, topics indented with
    /// one tab per depth level. Content is written verbatim (no escaping).
    /// </summary>
    public static string ToPlainText(MindMap map)
    {
        ArgumentNullException.ThrowIfNull(map);

        var builder = new StringBuilder();
        builder.Append(map.Title).Append('\n');
        AppendPlainTextTopic(builder, map.Root, depth: 0);
        return builder.ToString();
    }

    private static void AppendMarkdownTopic(StringBuilder builder, Topic topic, int depth)
    {
        builder.Append(' ', depth * 2)
            .Append("- ")
            .Append(EscapeMarkdown(topic.Content))
            .Append('\n');
        foreach (var child in topic.Children)
        {
            AppendMarkdownTopic(builder, child, depth + 1);
        }
    }

    private static void AppendPlainTextTopic(StringBuilder builder, Topic topic, int depth)
    {
        builder.Append('\t', depth)
            .Append(topic.Content)
            .Append('\n');
        foreach (var child in topic.Children)
        {
            AppendPlainTextTopic(builder, child, depth + 1);
        }
    }

    private static string EscapeMarkdown(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (c is '\\' or '#' or '*' or '-' or '[' or ']')
            {
                builder.Append('\\');
            }

            builder.Append(c);
        }

        return builder.ToString();
    }
}
