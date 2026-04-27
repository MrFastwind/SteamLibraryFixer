package io.github.mrfastwind.vdf.io;

import io.github.mrfastwind.vdf.nodes.Node;
import io.github.mrfastwind.vdf.io.SyntaxAnalyzer;
import java.io.File;

public final class VDFReader {
    private VDFReader() {}

    public static Node read(String data) {
        return SyntaxAnalyzer.analyze(Lexer.tokenize(data));
    }

    public static Node read(File file) {
        return SyntaxAnalyzer.analyze(Lexer.tokenize(file));
    }
}