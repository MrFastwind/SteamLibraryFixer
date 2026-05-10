package io.github.mrfastwind.vdf.nodes;

public class IntegerMapper implements NodeMapper<Integer> {
    @Override
    public Integer unwrap(Node node) {
        if (node.nodeType != NodeType.PAIR_VALUE || node.type != TokenType.INTEGER) {
            throw new IllegalArgumentException("Node is not an Integer");
        }
        return node.getAsInt();
    }

    @Override
    public Node wrap(Integer t) {
        return new Node(t.toString(), TokenType.INTEGER, NodeType.PAIR_VALUE);
    }
}