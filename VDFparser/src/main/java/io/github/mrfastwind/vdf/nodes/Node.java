package io.github.mrfastwind.vdf.nodes;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;


/** AST node used by the VDF parser. */
public class Node {
    public String value;
    public TokenType type;
    public NodeType nodeType;
    public List<Node> children = new ArrayList<>();

    public Node(String value, TokenType type, NodeType nodeType) {
        this.value = value;
        this.type = type;
        this.nodeType = nodeType;
    }

    public Node(String value, TokenType type) {
        this(value, type, NodeType.PAIR);
    }

    public Optional<String> getValue(final String key) {
        for (Node child : children) {
            if (key.equalsIgnoreCase(child.value) && !child.children.isEmpty()) {
                var value = StringMapper.INSTANCE.unwrap(child.children.getFirst());
                if (value == null)
                    return Optional.empty();
                return Optional.of(value);
            }
        }
        return Optional.empty();
    }


    private static String stripQuotes(String s) {
        if (s != null && s.startsWith("\"") && s.endsWith("\"")) {
            return s.substring(1, s.length() - 1);
        }
        return s;
    }

    public void setValue(String value) throws VDFNodeOperationException {
        switch(this.nodeType){
            case NodeType.PAIR -> this.children.getFirst().value = value;
            case NodeType.PAIR_VALUE -> this.value = stripQuotes(value);
            default -> throw new VDFNodeOperationException(this.nodeType);
        }
    }

    public void addChild(Node child) throws VDFNodeOperationException {
        if (nodeType == NodeType.PAIR && !this.children.isEmpty())
            throw new VDFNodeOperationException("Child already present in Type: " + nodeType);
        if (nodeType != NodeType.PAIR && nodeType !=  NodeType.CONTAINER)
            throw new VDFNodeOperationException("Can't add child to node of type: " + nodeType);
        this.children.add(child);
    }

    public void setType(NodeType type) {
        this.nodeType = type;
    }

    public int getAsInt() {
        return Integer.parseInt(value);
    }

    public float getAsFloat() {
        return Float.parseFloat(value);
    }

    public boolean getAsBoolean() {
        return Boolean.parseBoolean(value);
    }

    @Override
    public String toString() {
        StringBuilder sb = new StringBuilder();
        sb.append("Node(value=").append(value)
          .append(", type=").append(type)
          .append(", nodeType=").append(nodeType)
          .append(", children=").append(children.size())
          .append(")");
        if (!children.isEmpty()) {
            sb.append(" [");
            for (Node c : children) {
                sb.append(c.toString()).append(", ");
            }
            if (!children.isEmpty()) sb.setLength(sb.length() - 2);
            sb.append("]");
        }
        return sb.toString();
    }
}

