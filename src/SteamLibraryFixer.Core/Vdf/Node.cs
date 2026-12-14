namespace SteamLibraryFixer.Core.Vdf;

/// <summary>AST node used by the VDF parser.</summary>
public class Node
{
    public string Value { get; set; }
    public TokenType Type { get; set; }
    public NodeType Kind { get; set; }
    public List<Node> Children { get; } = new();

    public Node(string value, TokenType type, NodeType kind = NodeType.Pair)
    {
        Value = value;
        Type = type;
        Kind = kind;
    }

    /// <summary>Returns the value of the first child whose key matches <paramref name="key"/> (case-insensitive).</summary>
    public string? GetValue(string key)
    {
        foreach (var child in Children)
        {
            if (string.Equals(key, child.Value, StringComparison.OrdinalIgnoreCase) && child.Children.Count > 0)
                return StringMapper.Unwrap(child.Children[0]);
        }
        return null;
    }

    /// <summary>Returns the first child node whose key matches <paramref name="key"/> (case-insensitive).</summary>
    public Node? GetChild(string key)
    {
        foreach (var child in Children)
        {
            if (string.Equals(key, child.Value, StringComparison.OrdinalIgnoreCase))
                return child;
        }
        return null;
    }

    public void SetValue(string value)
    {
        switch (Kind)
        {
            case NodeType.Pair:
                Children[0].Value = value;
                break;
            case NodeType.PairValue:
                Value = StripQuotes(value);
                break;
            default:
                throw new InvalidOperationException($"Unsupported node type: {Kind}");
        }
    }

    public void AddChild(Node child)
    {
        if (Kind == NodeType.Pair && Children.Count > 0)
            throw new InvalidOperationException($"Child already present in type: {Kind}");
        if (Kind != NodeType.Pair && Kind != NodeType.Container)
            throw new InvalidOperationException($"Can't add child to node of type: {Kind}");
        Children.Add(child);
    }

    public int GetAsInt() => int.Parse(Value);
    public float GetAsFloat() => float.Parse(Value, System.Globalization.CultureInfo.InvariantCulture);
    public bool GetAsBoolean() => bool.Parse(Value);

    private static string StripQuotes(string s) =>
        s.Length >= 2 && s.StartsWith('"') && s.EndsWith('"') ? s[1..^1] : s;

    public override string ToString() => $"Node(value={Value}, type={Type}, kind={Kind}, children={Children.Count})";
}

public static class StringMapper
{
    public static string Unwrap(Node node) => node.Kind switch
    {
        NodeType.PairValue => node.Value,
        NodeType.Pair => node.Children.Count == 0 ? "" : Unwrap(node.Children[0]),
        _ => throw new InvalidOperationException($"Unsupported node type: {node.Kind}")
    };

    public static Node Wrap(string value) => new(value, TokenType.String, NodeType.PairValue);
}

public static class StringNodeFactory
{
    public static Node CreatePair(string key, string value)
    {
        var parent = new Node(key, TokenType.String, NodeType.Pair);
        parent.AddChild(new Node(value, TokenType.String, NodeType.PairValue));
        return parent;
    }

    public static Node CreateContainer(string key) => new(key, TokenType.ContainerClose, NodeType.Container);
}
