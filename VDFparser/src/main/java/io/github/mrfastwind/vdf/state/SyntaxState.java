package io.github.mrfastwind.vdf.state;

import io.github.mrfastwind.vdf.nodes.Node;
import io.github.mrfastwind.vdf.nodes.Token;
import io.github.mrfastwind.vdf.nodes.TokenType;
import io.github.mrfastwind.vdf.nodes.NodeType;

/**
 * Abstract base class for all syntax states in the VDF parser.
 * Keeps a reference to the context state machine and exposes helper
 * methods for common actions.
 */
public abstract class SyntaxState {
    private SyntaxContextStateMachine ctx;

    /** Subclasses implement the per-token transition logic. */
    public abstract void apply(Token token);

    /** Accessor used by states to reach the context. */
    protected SyntaxContextStateMachine ctx() {
        return ctx;
    }

    /** Called by the context to wire this state with the machine. */
    public void setCtx(SyntaxContextStateMachine context) {
        this.ctx = context;
    }

    // Common helpers copied from the Kotlin version
    protected void containerCloser(Token token) {
        if (ctx().getNodeType() != NodeType.CONTAINER) {
            throw new IllegalStateException("Cant Close a non container " + ctx().getNodeType() + " on " + token);
        }
        ctx().pop();
        ctx().changeState(new ContainerCloseState());
    }

    protected void newField(Token token) {
        if (ctx().getNodeType() != NodeType.CONTAINER) {
            throw new IllegalStateException("Cant add a new field to a non container " + ctx().getNodeType() + " on " + token);
        }
        ctx().push(new Node(token.value(), TokenType.STRING));
        ctx().changeState(new FieldState());
    }
}
