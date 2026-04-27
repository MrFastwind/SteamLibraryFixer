package io.github.mrfastwind.vdf;

import io.github.mrfastwind.vdf.io.VDFWriter;
import io.github.mrfastwind.vdf.io.Lexer;
import io.github.mrfastwind.vdf.io.SyntaxAnalyzer;

import org.junit.jupiter.api.Test;

import static org.junit.jupiter.api.Assertions.assertEquals;

public class NodeWriterTest {

    @Test
    void writer() {
        
        String inputString = "\"test\"\n{\n\t\"Test1\"\t\"1\"\n\t\"Test2\"\t\"2\"\n}";
        String result = VDFWriter.DEFAULT_WRITER.write(SyntaxAnalyzer.analyze(Lexer.tokenize(inputString)));
        assertEquals(inputString, result);
    }
}
