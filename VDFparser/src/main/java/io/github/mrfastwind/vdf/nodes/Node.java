package io.github.mrfastwind.vdf.nodes;

import java.util.ArrayList;
import java.util.List;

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

    public void addChild(Node child) {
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
