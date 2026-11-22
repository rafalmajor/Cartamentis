using Cartamentis.Application.Services;

namespace Cartamentis.Application.Commands.Undoable;

/// <summary>
/// Renames the current mind map. Undo restores the previous title.
/// </summary>
public sealed class RenameMindMapCommand : IUndoableCommand
{
    private readonly MindMapService _service;
    private readonly string _newTitle;
    private string _oldTitle = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="RenameMindMapCommand"/> class.
    /// </summary>
    /// <param name="service">The mind map service to operate on.</param>
    /// <param name="newTitle">The new title of the mind map.</param>
    public RenameMindMapCommand(MindMapService service, string newTitle)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _newTitle = newTitle ?? throw new ArgumentNullException(nameof(newTitle));
    }

    /// <inheritdoc />
    public string Description => "Rename mind map";

    /// <inheritdoc />
    public void Execute()
    {
        _oldTitle = _service.CurrentMindMap.Title;
        _service.CurrentMindMap.Rename(_newTitle);
    }

    /// <inheritdoc />
    public void Undo() => _service.CurrentMindMap.Rename(_oldTitle);
}
