package io.github.mrfastwind.vdf.state;

import io.github.mrfastwind.vdf.nodes.TokenType;
import io.github.mrfastwind.vdf.nodes.Token;

/**
 * Value state – handles primitive values or container closures within a field value.
 */
public class ValueState extends SyntaxState {
    @Override
    public void apply(Token token) {
        if (token.type() == TokenType.CONTAINER_CLOSE) {
            containerCloser(token);
            return;
        }
        if (token.type().isValue()) {
            newField(token);
            return;
        }
        throw new IllegalStateException("Unexpected token in ValueState: " + token);
    }
}
