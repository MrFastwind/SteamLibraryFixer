package io.github.mrfastwind.vdf.nodes;

public final class StringMapper implements NodeMapper<String> {
    public static final StringMapper INSTANCE = new StringMapper();

    private StringMapper() {}

    @Override
    public String wrap(Node node) {
        if (node.nodeType != NodeType.PAIR_VALUE) {
            throw new IllegalArgumentException("Node is not a value");
        }
        if (node.type != TokenType.STRING && node.type != TokenType.INTEGER && node.type != TokenType.FLOAT) {
            throw new IllegalArgumentException("Node is not a value");
        }
        return node.value;
    }

    @Override
    public Node unwrap(String t) {
        return new Node(t, TokenType.STRING, NodeType.PAIR_VALUE);
    }
}