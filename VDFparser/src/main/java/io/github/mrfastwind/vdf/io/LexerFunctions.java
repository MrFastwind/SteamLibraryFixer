package io.github.mrfastwind.vdf.io;

// Utility class for VDF lexical analysis helpers
public final class LexerFunctions {
    private LexerFunctions() { }

    public static boolean isNewLine(char c) {
        return c == '\n' || c == '\r';
    }

    public static boolean isWhitespace(char c) {
        return VDF_WHITESPACES.indexOf(c) >= 0;
    }

    public static boolean isSyntax(char c) {
        return isContainerOpen(c) || isContainerClose(c) || isField(c);
    }

    public static boolean isContainerOpen(char c) {
        return c == '{';
    }

    public static boolean isContainerClose(char c) {
        return c == '}';
    }

    public static boolean isField(char c) {
        return c == '"';
    }

    public static boolean isDigit(char c) {
        return Character.isDigit(c) || c == '.';
    }

    public static boolean isFloatDivider(char c) {
        return c == '.';
    }

    // Constants copied from Kotlin source
    public static final String VDF_WHITESPACES = " \t";
}
