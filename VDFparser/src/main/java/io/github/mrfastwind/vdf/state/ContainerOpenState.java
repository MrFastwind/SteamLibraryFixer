package io.github.mrfastwind.vdf.state;

import io.github.mrfastwind.vdf.nodes.Node;
import io.github.mrfastwind.vdf.nodes.TokenType;
import io.github.mrfastwind.vdf.nodes.Token;

/**
 * ContainerOpenState – inside a container, expecting field-value pairs or nested containers.
 */
public class ContainerOpenState extends SyntaxState {
    @Override
    public void apply(Token token) {
        if (token.type().isValue()) {
            // Start a new field inside the opened container
            newField(token);
            return;
        }
        if (token.type() == TokenType.CONTAINER_CLOSE) {
            containerCloser(token);
            return;
        }
        throw new IllegalStateException("Unexpected token in ContainerOpenState: " + token);
    }
}
