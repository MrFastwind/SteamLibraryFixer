package io.github.mrfastwind.vdf.nodes;

public class LongMapper implements NodeMapper<Long> {
    @Override
    public Long unwrap(Node node) {
        if (node.nodeType != NodeType.PAIR_VALUE || node.type != TokenType.INTEGER) {
            throw new IllegalArgumentException("Node is not a Long");
        }
        return Long.parseLong(node.value);
    }

    @Override
    public Node wrap(Long t) {
        return new Node(t.toString(), TokenType.INTEGER, NodeType.PAIR_VALUE);
    }
}