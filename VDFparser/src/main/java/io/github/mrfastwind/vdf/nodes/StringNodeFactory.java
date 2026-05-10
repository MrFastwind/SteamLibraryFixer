package io.github.mrfastwind.vdf.nodes;

public final class StringNodeFactory {
    public static Node createPair(String key, String value) {
        var parent = new Node(key, TokenType.STRING, NodeType.PAIR);
        parent.addChild(new Node(value, TokenType.STRING, NodeType.PAIR_VALUE));
        return parent;
    }

    public static Node createContainer(String key) {
        return new Node(key, TokenType.CONTAINER_CLOSE, NodeType.CONTAINER);
    }
}
