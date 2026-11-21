using Cartamentis.Domain.Topics;

namespace Cartamentis.Domain.MindMaps;

public sealed class MindMap
{
    public const int MaxTitleLength = 200;

    public MindMapId Id { get; }
    public string Title { get; private set; }
    public Topic Root { get; private set; }

    private MindMap(MindMapId id, string title, Topic? root)
    {
        Id = id;
        Title = title;
        if (root != null)
        {
            Root = root;
            root.AttachToMindMap(this); // Set the mind map reference on the whole tree
        }
    }

    public static MindMap Create(string title, string rootContent)
    {
        ValidateTitle(title);
        var mindMapId = MindMapId.New();
        var mindMap = new MindMap(mindMapId, title, null);
        var root = new Topic(TopicId.NewUnique(), rootContent, mindMap);
        mindMap.Root = root;
        return mindMap;
    }

    public static MindMap Create(string rootContent)
    {
        return Create(rootContent, rootContent);
    }

    public static MindMap CreateFromRoot(Topic root, string? title = null)
    {
        // For extracting a subtree, the root topic already has a mind map ID
        // We create a new mind map ID for the extracted map
        var mindMapId = MindMapId.New();
        var effectiveTitle = title ?? root.Content;
        ValidateTitle(effectiveTitle);
        return new MindMap(mindMapId, effectiveTitle, root);
    }

    /// <summary>
    /// Restores a mind map from persisted data, preserving the original identifiers.
    /// </summary>
    /// <param name="id">The original mind map identifier.</param>
    /// <param name="title">The persisted title.</param>
    /// <param name="root">The persisted root topic (already rebuilt with its original IDs).</param>
    public static MindMap Restore(MindMapId id, string title, Topic root)
    {
        ArgumentNullException.ThrowIfNull(root);
        ValidateTitle(title);
        return new MindMap(id, title, root);
    }

    /// <summary>
    /// Renames the mind map. The title must be non-empty and at most <see cref="MaxTitleLength"/> characters.
    /// </summary>
    public void Rename(string newTitle)
    {
        ValidateTitle(newTitle);
        Title = newTitle;
    }

    private static void ValidateTitle(string? title)
    {
        ArgumentNullException.ThrowIfNull(title);
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Mind map title must not be empty or whitespace.", nameof(title));
        }
        if (title.Length > MaxTitleLength)
        {
            throw new ArgumentException($"Mind map title must not exceed {MaxTitleLength} characters.", nameof(title));
        }
    }
}
