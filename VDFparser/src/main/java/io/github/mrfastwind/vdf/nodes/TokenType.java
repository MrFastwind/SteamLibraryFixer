package io.github.mrfastwind.vdf.nodes;

/** Token types used by the VDF parser. */
public enum TokenType {
    STRING,
    INTEGER,
    FLOAT,
    CONTAINER_OPEN,
    CONTAINER_CLOSE,
    SPACER,
    NEWLINE,
    NULL;

    public boolean isValue() {
        return this == STRING || this == INTEGER || this == FLOAT;
    }
}
