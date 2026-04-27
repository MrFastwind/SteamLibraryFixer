package io.github.mrfastwind.vdf;

import io.github.mrfastwind.vdf.io.Lexer;
import io.github.mrfastwind.vdf.nodes.Token;
import io.github.mrfastwind.vdf.nodes.TokenType;

import org.junit.jupiter.api.Test;

import java.io.File;
import java.io.FileReader;
import java.net.URL;
import java.util.ArrayList;
import java.util.List;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertTrue;

public class LexerTest {

    static List<String> ofValues(List<Token> tokens) {
        List<String> values = new ArrayList<>();
        for (Token t : tokens) {
            values.add(t.value());
        }
        return values;
    }

    static String asString(List<Token> tokens) {
        StringBuilder sb = new StringBuilder();
        for (Token t : tokens) {
            if (t.type().isValue()) {
                sb.append('"').append(t.value()).append('"');
            } else {
                sb.append(t.value());
            }
        }
        return sb.toString();
    }

    @Test
    void tokenizeString() {
        String testString = "\"test\"\n{\n   \"Test1\" \"1\"\n   \"Test2\" \"2\"\n}";
        assertEquals(testString, asString(Lexer.tokenize(testString)), "Lexer generate wrong sequence");
    }

    @Test
    void tokenizeFile() throws Exception {
        URL resource = LexerTest.class.getResource("test.vdf");
        assertNotNull(resource, "test.vdf resource not found");
        File testFile = new File(resource.toURI());
        
        List<Token> tokens;
        try (FileReader reader = new FileReader(testFile)) {
            tokens = Lexer.tokenize(reader);
        }
        
        assertNotNull(tokens, "Tokens should not be null");
        assertTrue(tokens.size() > 10, "Expected meaningful number of tokens from test.vdf");
        
        Token firstToken = tokens.get(0);
        assertEquals(TokenType.STRING, firstToken.type());
        assertFalse(firstToken.value().isEmpty(), "First token should have a value");
    }
}