using Cartamentis.Application.Services;
using Cartamentis.Domain.MindMaps;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Tests.Services;

public class MindMapExporterTests
{
    private static MindMap BuildSampleMap()
    {
        var map = MindMap.Create("Project", "Central idea");
        var childA = Topic.CreateChild("Child A", map.Id, map.Root);
        Topic.CreateChild("Child B", map.Id, map.Root);
        Topic.CreateChild("Grandchild A1", map.Id, childA);
        return map;
    }

    [Fact]
    public void ToMarkdown_UsesTitleAsHeadingAndRootAsFirstBullet()
    {
        var map = MindMap.Create("My Map", "Root node");

        var result = MindMapExporter.ToMarkdown(map);

        Assert.Equal("# My Map\n- Root node\n", result);
    }

    [Fact]
    public void ToMarkdown_IndentsChildrenByDepthAndPreservesSiblingOrder()
    {
        var map = BuildSampleMap();

        var result = MindMapExporter.ToMarkdown(map);

        Assert.Equal(
            "# Project\n" +
            "- Central idea\n" +
            "  - Child A\n" +
            "    - Grandchild A1\n" +
            "  - Child B\n",
            result);
    }

    [Fact]
    public void ToMarkdown_EscapesMarkdownSpecialCharactersInContent()
    {
        var map = MindMap.Create("T", "a#b*c-d[e]f\\g");

        var result = MindMapExporter.ToMarkdown(map);

        Assert.Equal("# T\n- a\\#b\\*c\\-d\\[e\\]f\\\\g\n", result);
    }

    [Fact]
    public void ToPlainText_UsesTabsForDepthAndDoesNotEscape()
    {
        var map = BuildSampleMap();

        var result = MindMapExporter.ToPlainText(map);

        Assert.Equal(
            "Project\n" +
            "Central idea\n" +
            "\tChild A\n" +
            "\t\tGrandchild A1\n" +
            "\tChild B\n",
            result);
    }

    [Fact]
    public void ToPlainText_KeepsSpecialCharactersVerbatim()
    {
        var map = MindMap.Create("T", "a#b*c-d");

        var result = MindMapExporter.ToPlainText(map);

        Assert.Equal("T\na#b*c-d\n", result);
    }

    [Fact]
    public void ToMarkdown_RootOnlyMap_ProducesHeadingAndSingleBullet()
    {
        var map = MindMap.Create("Solo", "Only node");

        var result = MindMapExporter.ToMarkdown(map);

        Assert.Equal("# Solo\n- Only node\n", result);
    }
}
