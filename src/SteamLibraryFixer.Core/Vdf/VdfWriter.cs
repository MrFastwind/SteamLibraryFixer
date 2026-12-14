using System.Text;

namespace SteamLibraryFixer.Core.Vdf;

/// <summary>Serializes a VDF <see cref="Node"/> tree back to text.</summary>
public sealed class VdfWriter
{
    private readonly string _spacer;
    private readonly int _repetition;

    public static readonly VdfWriter Default = new("\t", 1);

    public VdfWriter(string spacer, int repetition)
    {
        if (repetition < 0) throw new ArgumentOutOfRangeException(nameof(repetition), "repetition can't be negative");
        _spacer = spacer;
        _repetition = repetition;
    }

    public string Write(Node tree)
    {
        var sb = new StringBuilder();
        sb.Append(TreeNode(tree, 0));
        return sb.ToString();
    }

    public void Write(Node tree, string outputPath)
    {
        string text = Write(tree);
        // Validate the serialized tree before replacing the live file.
        var check = VdfReader.Read(text);
        if (check == null) throw new InvalidOperationException("Refusing to write a VDF tree that cannot be parsed back.");
        SteamLibraryFixer.Core.Steam.AtomicFile.WriteAllText(outputPath, text, new UTF8Encoding(false));
    }

    private string TreeNode(Node node, int index)
    {
        switch (node.Kind)
        {
            case NodeType.PairValue:
                return node.Value;

            case NodeType.Container:
            {
                var sb = new StringBuilder();
                string indent = Repeat(_spacer, _repetition * index);
                sb.Append(indent).Append('"').Append(node.Value).Append('"').Append('\n');
                sb.Append(indent).Append('{').Append('\n');
                foreach (var child in node.Children)
                    sb.Append(TreeNode(child, index + 1)).Append('\n');
                sb.Append(indent).Append('}');
                if (index > 0) sb.Append('\n');
                return sb.ToString();
            }

            case NodeType.Pair:
            {
                string indent = Repeat(_spacer, _repetition * index);
                string second = Repeat(_spacer, _repetition);
                string value = node.Children.Count == 0 ? "null" : node.Children[0].Value;
                return indent + '"' + node.Value + '"' + second + '"' + value + '"';
            }

            default:
                return "";
        }
    }

    private static string Repeat(string s, int count)
    {
        if (count <= 0) return "";
        var sb = new StringBuilder(s.Length * count);
        for (int i = 0; i < count; i++) sb.Append(s);
        return sb.ToString();
    }
}

public static class VdfReader
{
    public static Node? Read(string data) => VdfParser.Parse(VdfLexer.Tokenize(data));

    public static Node? ReadFile(string path) => VdfParser.Parse(VdfLexer.TokenizeFile(path));
}
