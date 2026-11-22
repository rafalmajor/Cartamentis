namespace Cartamentis.Domain.Connections;

/// <summary>
/// Strongly-typed identifier for a <see cref="Connection"/>.
/// </summary>
public readonly record struct ConnectionId
{
    private readonly Guid _value;

    public ConnectionId()
    {
        _value = Guid.NewGuid();
    }

    public ConnectionId(Guid value)
    {
        _value = value;
    }

    public Guid Value => _value;

    public static ConnectionId New() => new();

    public override string ToString() => _value.ToString();
}
