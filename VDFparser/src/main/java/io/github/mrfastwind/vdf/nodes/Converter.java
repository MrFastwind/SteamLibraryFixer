package io.github.mrfastwind.vdf.nodes;

import io.github.mrfastwind.vdf.nodes.TokenType;
import java.util.List;
import java.util.LinkedHashMap;

public final class Converter {
    private Converter() {}

    public static Head convert(Node node) {
        if (node.nodeType != NodeType.CONTAINER && node.nodeType != NodeType.PAIR) {
            throw new IllegalArgumentException("Node is not a container nor a pair");
        }
        Head head = new Head();
        head.name = node.value;
        if (node.nodeType == NodeType.CONTAINER) {
            head.setPage(fillContainer(node.children));
        } else {
            head.setValue(node.children.get(0).value);
        }
        return head;
    }

    public static Node convert(Head head) {
        if (!head.hasValue()) {
            throw new IllegalArgumentException("Item is null");
        }
        if (head.isContainer()) {
            Node node = new Node(head.name, TokenType.STRING, NodeType.CONTAINER);
            fromContainer(node, head.getPage());
            return node;
        } else {
            Node node = new Node(head.name, TokenType.STRING, NodeType.PAIR);
            node.children.add(new Node(head.getValue(), TokenType.STRING, NodeType.PAIR_VALUE));
            return node;
        }
    }

    private static void fromContainer(Node node, Container page) {
        if (node.nodeType != NodeType.CONTAINER) {
            throw new IllegalArgumentException("Node is not a container");
        }
        for (var entry : page.items.entrySet()) {
            if (entry.getValue() instanceof Container) {
                node.children.add(new Node(entry.getKey(), TokenType.STRING, NodeType.CONTAINER));
                fromContainer(node.children.get(node.children.size() - 1), (Container) entry.getValue());
            } else {
                node.children.add(new Node(entry.getKey(), TokenType.STRING, NodeType.PAIR));
                node.children.get(node.children.size() - 1).children.add(
                    new Node((String) entry.getValue(), TokenType.STRING, NodeType.PAIR_VALUE));
            }
        }
    }

    private static Container fillContainer(List<Node> items) {
        Container container = new Container();
        for (Node item : items) {
            if (item.nodeType == NodeType.CONTAINER) {
                container.add(item.value, fillContainer(item.children));
            } else {
                container.add(item.value, item.children.get(0).value);
            }
        }
        return container;
    }
}