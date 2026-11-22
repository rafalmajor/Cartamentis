using Cartamentis.Application.Services;

namespace Cartamentis.Application.Tests.Services;

public class WindowTitleFormatterTests
{
    [Fact]
    public void Build_WithFilePathAndTitle_IncludesFileNameAndMapTitle()
    {
        var result = WindowTitleFormatter.Build("My Map", @"C:\maps\My Map.mindmap.json", isDirty: false);

        Assert.Equal("Cartamentis - My Map.mindmap.json - My Map", result);
    }

    [Fact]
    public void Build_WithFilePathAndDirty_AppendsDirtyMarker()
    {
        var result = WindowTitleFormatter.Build("My Map", @"C:\maps\My Map.mindmap.json", isDirty: true);

        Assert.Equal("Cartamentis - My Map.mindmap.json - My Map ●", result);
    }

    [Fact]
    public void Build_WithoutFilePath_MarksAsUnsaved()
    {
        var result = WindowTitleFormatter.Build("My Map", filePath: null, isDirty: false);

        Assert.Equal("Cartamentis - My Map (unsaved)", result);
    }

    [Fact]
    public void Build_WithoutFilePathAndDirty_MarksUnsavedAndDirty()
    {
        var result = WindowTitleFormatter.Build("My Map", filePath: null, isDirty: true);

        Assert.Equal("Cartamentis - My Map (unsaved) ●", result);
    }

    [Fact]
    public void Build_WithNullTitle_FallsBackToUntitledMap()
    {
        var result = WindowTitleFormatter.Build(null, filePath: null, isDirty: false);

        Assert.Equal("Cartamentis - Untitled Map (unsaved)", result);
    }

    [Fact]
    public void Build_WithEmptyTitleAndFilePath_UsesFileNameAndUntitledMap()
    {
        var result = WindowTitleFormatter.Build("", @"C:\maps\draft.mindmap.json", isDirty: false);

        Assert.Equal("Cartamentis - draft.mindmap.json - Untitled Map", result);
    }

    [Fact]
    public void Build_WithNullFilePath_DoesNotThrow()
    {
        var result = WindowTitleFormatter.Build("T", null, isDirty: false);

        Assert.StartsWith("Cartamentis - T", result);
        Assert.DoesNotContain(".json", result);
    }
}
