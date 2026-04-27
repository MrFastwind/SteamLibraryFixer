package io.github.mrfastwind.vdf.state;

import io.github.mrfastwind.vdf.nodes.Node;
import io.github.mrfastwind.vdf.nodes.Token;
import io.github.mrfastwind.vdf.nodes.TokenType;

/**
 * Start state – expecting the first field name (a value token).
 */
public class StartState extends SyntaxState {
    @Override
    public void apply(Token token) {
        if (token.type().isValue()) {
            // Push the field name as a Node and move to FieldState to handle value/conainer
            ctx().push(new Node(token.value(), token.type()));
            ctx().changeState(new FieldState());
            return;
        }
        throw new IllegalStateException("Unexpected token at start: " + token);
    }
}
