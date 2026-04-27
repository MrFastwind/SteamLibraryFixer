package io.github.mrfastwind.vdf.state;

import io.github.mrfastwind.vdf.nodes.Node;
import io.github.mrfastwind.vdf.nodes.NodeType;
import io.github.mrfastwind.vdf.nodes.TokenType;
import io.github.mrfastwind.vdf.nodes.Token;

/**
 * Field state – decides if a field value is a primitive or a nested container.
 */
public class FieldState extends SyntaxState {
    @Override
    public void apply(Token token) {
        if (token.type() == TokenType.CONTAINER_OPEN) {
            // The field's value is a container
            ctx().setNodeType(NodeType.CONTAINER);
            ctx().changeState(new ContainerOpenState());
            return;
        }
        if (token.type().isValue()) {
            // The field's value is a primitive value; finalize the field as a PAIR with a value
            ctx().setNodeType(NodeType.PAIR);
            ctx().addChild(new Node(token.value(), token.type(), NodeType.PAIR_VALUE));
            ctx().pop();
            ctx().changeState(new ValueState());
            return;
        }
        throw new IllegalStateException("Unexpected token in FieldState: " + token);
    }
}
