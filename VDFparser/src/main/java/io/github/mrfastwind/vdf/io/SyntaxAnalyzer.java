package io.github.mrfastwind.vdf.io;

import io.github.mrfastwind.vdf.nodes.Node;
import io.github.mrfastwind.vdf.nodes.Token;
import io.github.mrfastwind.vdf.state.StartState;
import io.github.mrfastwind.vdf.state.SyntaxContextStateMachine;
import java.util.List;

public final class SyntaxAnalyzer {
    private SyntaxAnalyzer() {}

    public static Node analyze(List<Token> tokens) {
        SyntaxContextStateMachine context = new SyntaxContextStateMachine(new StartState());
        for (Token token : tokens) {
            context.apply(token);
        }
        return context.getTree();
    }
}