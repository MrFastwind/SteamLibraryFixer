package io.github.mrfastwind.vdf.nodes;

public final class StringMapper implements NodeMapper<String> {
    public static final StringMapper INSTANCE = new StringMapper();

    private StringMapper() {}

    @Override
    public String unwrap(Node node) throws VDFNodeOperationException {
        switch (node.nodeType){
            case PAIR_VALUE -> {return node.value;}
            case PAIR ->  {
                if (node.children.isEmpty()) return "";
                return unwrap(node.children.getFirst());
            }
            default -> throw new VDFNodeOperationException("Unsupported node type: " + node.nodeType);
        }
    }

    @Override
    public Node wrap(String t) {
        return new Node(t, TokenType.STRING, NodeType.PAIR_VALUE);
    }
}