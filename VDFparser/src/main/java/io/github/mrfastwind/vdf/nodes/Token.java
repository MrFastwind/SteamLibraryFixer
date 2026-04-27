package io.github.mrfastwind.vdf.nodes;

/** Simple token representation produced by the lexer. */
public record Token(TokenType type, String value) {}
