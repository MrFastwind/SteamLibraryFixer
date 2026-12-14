namespace SteamLibraryFixer.Core.Vdf;

/// <summary>Parses VDF tokens into a <see cref="Node"/> tree using a state machine.</summary>
public static class VdfParser
{
    private enum State { Start, Field, Value, ContainerOpen, ContainerClose }

    public static Node? Parse(IReadOnlyList<Token> tokens)
    {
        Node? root = null;
        var stack = new List<Node>();
        var state = State.Start;
        int line = 1;

        void ChangeState(State next) => state = next;

        void Push(Node node)
        {
            if (root == null)
            {
                root = node;
                stack.Clear();
            }
            if (stack.Count > 0)
                stack[^1].AddChild(node);
            stack.Add(node);
        }

        void NewField(Token token)
        {
            if (stack[^1].Kind != NodeType.Container)
                throw new InvalidOperationException($"Can't add a new field to a non container {stack[^1].Kind} on {token} at line {line}");
            Push(new Node(token.Value, TokenType.String));
            ChangeState(State.Field);
        }

        void CloseContainer(Token token)
        {
            if (stack[^1].Kind != NodeType.Container)
                throw new InvalidOperationException($"Can't close a non container {stack[^1].Kind} on {token} at line {line}");
            stack.RemoveAt(stack.Count - 1);
            ChangeState(State.ContainerClose);
        }

        foreach (var token in tokens)
        {
            if (token.Type == TokenType.Spacer) continue;
            if (token.Type == TokenType.Newline)
            {
                line++;
                continue;
            }

            try
            {
                switch (state)
                {
                    case State.Start:
                        if (!token.Type.IsValue())
                            throw new InvalidOperationException($"Unexpected token at start: {token}");
                        Push(new Node(token.Value, token.Type));
                        ChangeState(State.Field);
                        break;

                    case State.Field:
                        if (token.Type == TokenType.ContainerOpen)
                        {
                            stack[^1].Kind = NodeType.Container;
                            ChangeState(State.ContainerOpen);
                        }
                        else if (token.Type.IsValue())
                        {
                            stack[^1].Kind = NodeType.Pair;
                            stack[^1].AddChild(new Node(token.Value, token.Type, NodeType.PairValue));
                            stack.RemoveAt(stack.Count - 1);
                            ChangeState(State.Value);
                        }
                        else
                        {
                            throw new InvalidOperationException($"Unexpected token in FieldState: {token}");
                        }
                        break;

                    case State.Value:
                    case State.ContainerClose:
                        if (token.Type == TokenType.ContainerClose)
                            CloseContainer(token);
                        else if (token.Type.IsValue())
                            NewField(token);
                        else
                            throw new InvalidOperationException($"Unexpected token in ValueState: {token}");
                        break;

                    case State.ContainerOpen:
                        if (token.Type.IsValue())
                            NewField(token);
                        else if (token.Type == TokenType.ContainerClose)
                            CloseContainer(token);
                        else
                            throw new InvalidOperationException($"Unexpected token in ContainerOpenState: {token}");
                        break;
                }
            }
            catch (Exception ex) when (ex is not InvalidOperationException || !ex.Message.Contains("at line"))
            {
                throw new InvalidOperationException($"at line {line}: {ex.Message}", ex);
            }
        }

        if (stack.Count > 0)
            throw new InvalidOperationException($"at line {line}: unexpected end of file, {stack.Count} unclosed container(s).");
        if (root == null)
            throw new InvalidOperationException("at line 1: input contains no VDF data.");

        return root;
    }
}
