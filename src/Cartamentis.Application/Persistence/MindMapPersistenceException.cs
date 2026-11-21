namespace Cartamentis.Application.Persistence;

/// <summary>
/// Thrown when a mind map cannot be saved or loaded (missing file, malformed content,
/// unsupported format version, invalid structure). Carries a user-readable message.
/// </summary>
public sealed class MindMapPersistenceException : Exception
{
    public MindMapPersistenceException(string message)
        : base(message)
    {
    }

    public MindMapPersistenceException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
