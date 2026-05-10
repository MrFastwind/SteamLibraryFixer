package io.github.mrfastwind.vdf.nodes;

// Maps Node to Float with validation
public class FloatMapper implements NodeMapper<Float> {
    @Override
    public Float unwrap(Node node) {
        if (node.nodeType != NodeType.PAIR_VALUE || node.type != TokenType.FLOAT) {
            throw new IllegalArgumentException("Node is not a Float");
        }
        return node.getAsFloat();
    }

    @Override
    public Node wrap(Float t) {
        return new Node(t.toString(), TokenType.FLOAT, NodeType.PAIR_VALUE);
    }
}
