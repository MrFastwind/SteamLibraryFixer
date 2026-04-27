package io.github.mrfastwind.vdf;

import io.github.mrfastwind.vdf.io.SyntaxAnalyzer;
import io.github.mrfastwind.vdf.io.Lexer;
import io.github.mrfastwind.vdf.io.VDFWriter;

import org.junit.jupiter.api.Test;

import java.io.File;
import java.io.FileReader;
import java.net.URL;
import java.nio.file.Files;
import java.nio.charset.StandardCharsets;

import static org.junit.jupiter.api.Assertions.assertEquals;

public class SyntaxAnalyzerTest {

    @Test
    void analyze() throws Exception {
        String inputString = "\"test\"\n{\n\t\"Test1\"\t\"1\"\n\t\"Test2\"\t\"2\"\n}";
        String result = VDFWriter.DEFAULT_WRITER.write(SyntaxAnalyzer.analyze(Lexer.tokenize(inputString)));
        assertEquals(inputString, result, "SyntaxAnalyzer -> VDFWriter round-trip failed");
    }

    @Test
    void print() throws Exception {
        URL resource = SyntaxAnalyzerTest.class.getResource("test.vdf");
        if (resource == null) {
            return;
        }
        File testFile = new File(resource.toURI());
        String content = new String(Files.readAllBytes(testFile.toPath()), StandardCharsets.UTF_8);
        String result = VDFWriter.DEFAULT_WRITER.write(SyntaxAnalyzer.analyze(Lexer.tokenize(new FileReader(testFile))));
        System.out.println(result);
    }
}