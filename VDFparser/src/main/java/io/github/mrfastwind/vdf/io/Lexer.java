package io.github.mrfastwind.vdf.io;

import io.github.mrfastwind.vdf.nodes.Token;
import io.github.mrfastwind.vdf.nodes.TokenType;

import java.io.*;
import java.util.ArrayList;
import java.util.Collection;
import java.util.List;

/**
 * Public final Lexer with static tokenize methods. Mirrors the Kotlin Lexer.
 */
public final class Lexer {
    private Lexer() { }

    public static List<Token> tokenize(String string) {
        return tokenize(new StringReader(string));
    }

    public static List<Token> tokenize(File file) {
        try (Reader reader = new FileReader(file)) {
            return tokenize(reader);
        } catch (IOException e) {
            throw new RuntimeException(e);
        }
    }

    public static List<Token> tokenize(Collection<Character> chars) {
        char[] array = new char[chars.size()];
        int idx = 0;
        for (Character ch : chars) {
            array[idx++] = ch;
        }
        return tokenize(new java.io.CharArrayReader(array));
    }

    public static List<Token> tokenize(Reader reader) {
        List<Token> tokens = new ArrayList<>();
        try (BufferedReader br = new BufferedReader(reader)) {
            String line;
            while ((line = br.readLine()) != null) {
                String lineContent = line;
                StringReader lineReader = new StringReader(lineContent);
                int r;
                while ((r = lineReader.read()) != -1) {
                    char c = (char) r;
                    if (LexerFunctions.isWhitespace(c)) {
                        tokens.add(new Token(TokenType.SPACER, String.valueOf(c)));
                        continue;
                    }
                    if (LexerFunctions.isContainerOpen(c)) {
                        tokens.add(new Token(TokenType.CONTAINER_OPEN, String.valueOf(c)));
                        continue;
                    }
                    if (LexerFunctions.isContainerClose(c)) {
                        tokens.add(new Token(TokenType.CONTAINER_CLOSE, String.valueOf(c)));
                        continue;
                    }
                    if (LexerFunctions.isField(c)) {
                        tokens.add(readField(lineReader));
                    }
                }
                tokens.add(new Token(TokenType.NEWLINE, "\n"));
            }
            // Remove trailing newlines, matching Kotlin behavior
            while (!tokens.isEmpty() && tokens.get(tokens.size() - 1).type() == TokenType.NEWLINE) {
                tokens.remove(tokens.size() - 1);
            }
            return tokens;
        } catch (IOException e) {
            throw new RuntimeException(e);
        }
    }

    private static Token readField(Reader reader) throws IOException {
        boolean numeric = true;
        int dividers = 0;
        StringBuilder field = new StringBuilder();
        int chInt;
        do {
            chInt = reader.read();
            if (chInt == -1) break;
            char c = (char) chInt;
            if (c == '"') break;
            if (LexerFunctions.isFloatDivider(c)) {
                dividers++;
            } else if (!LexerFunctions.isDigit(c)) {
                numeric = false;
            }
            field.append(c);
        } while (true);
        String value = field.toString();
        if (numeric && dividers == 1) {
            return new Token(TokenType.FLOAT, value);
        }
        if (numeric) {
            return new Token(TokenType.INTEGER, value);
        }
        return new Token(TokenType.STRING, value);
    }
}
