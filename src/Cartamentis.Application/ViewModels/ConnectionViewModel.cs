using Cartamentis.Domain.Connections;

namespace Cartamentis.Application.ViewModels;

/// <summary>
/// ViewModel for a cross-connection between two arbitrary topics (not a tree edge).
/// </summary>
public sealed class ConnectionViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConnectionViewModel"/> class.
    /// </summary>
    public ConnectionViewModel(Connection connection, TopicViewModel from, TopicViewModel to)
    {
        Id = connection.Id.Value;
        From = from ?? throw new ArgumentNullException(nameof(from));
        To = to ?? throw new ArgumentNullException(nameof(to));
    }

    /// <summary>
    /// Gets the unique identifier of the underlying connection (Guid).
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// Gets the source topic view model.
    /// </summary>
    public TopicViewModel From { get; }

    /// <summary>
    /// Gets the target topic view model.
    /// </summary>
    public TopicViewModel To { get; }
}
