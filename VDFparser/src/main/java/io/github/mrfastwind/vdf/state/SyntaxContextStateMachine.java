package io.github.mrfastwind.vdf.state;

import io.github.mrfastwind.vdf.nodes.Node;
import io.github.mrfastwind.vdf.nodes.Token;
import io.github.mrfastwind.vdf.nodes.TokenType;
import io.github.mrfastwind.vdf.nodes.NodeType;

import java.util.ArrayDeque;
import java.util.Deque;

/** Context/state machine that drives the parsing of VDF using the states above. */
public class SyntaxContextStateMachine {
    private SyntaxState state;
    private Node root;
    private final Deque<Node> stack = new ArrayDeque<>();
    private boolean newline = false;
    private int line = 1;
    private int indent = 0;

    public SyntaxContextStateMachine(SyntaxState initialState) {
        changeState(initialState);
    }

    public void changeState(SyntaxState state) {
        this.state = state;
        state.setCtx(this);
    }

    public void apply(Token token) {
        if (token.type() == TokenType.SPACER) {
            if (newline) indent++;
            return;
        }
        if (token.type() == TokenType.NEWLINE) {
            newline = true;
            line++;
            indent = 0;
            return;
        }
        newline = false;
        try {
            state.apply(token);
        } catch (IllegalStateException e) {
            throw new IllegalStateException("at Line " + line + ": " + e.getMessage() + "\nLast node on stack was: " + stack.getLast().toString(), e);
        } catch (RuntimeException e) {
            // Normalize to a consistent exception type for downstream consumers.
            throw new RuntimeException("at Line " + line + ": " + e.getMessage(), e);
        }
    }

    public Node getTree() {
        return root;
    }

    public void addChild(Node node) {
        if (!stack.isEmpty()) {
            stack.peekLast().addChild(node);
        }
    }

    public void push(Node node) {
        if (root == null) {
            root = node;
            stack.clear();
        }
        if (!stack.isEmpty()) {
            addChild(node);
        }
        stack.addLast(node);
    }

    public void pop() {
        stack.removeLast();
    }

    public void setNodeType(NodeType type) {
        stack.peekLast().setType(type);
    }

    public NodeType getNodeType() {
        return stack.peekLast().nodeType;
    }

    public String getCurrentValue() {
        return stack.peekLast().value;
    }
}
