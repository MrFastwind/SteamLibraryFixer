package io.github.mrfastwind.vdf;

import io.github.mrfastwind.vdf.io.VDFReader;
import io.github.mrfastwind.vdf.nodes.Node;
import io.github.mrfastwind.vdf.nodes.Converter;
import io.github.mrfastwind.vdf.io.VDFWriter;

import org.junit.jupiter.api.Test;

import static org.junit.jupiter.api.Assertions.assertEquals;

public class ConverterTest {

    @Test
    void convert() {
        String inputString = "\"test\"\n{\n\t\"Test1\"\t\"1\"\n\t\"Test2\"\t\"2\"\n}";
        
        Node tree = VDFReader.read(inputString);
        Node convertedTree = Converter.convert(Converter.convert(tree));
        
        String originalWrite = VDFWriter.DEFAULT_WRITER.write(tree);
        String convertedWrite = VDFWriter.DEFAULT_WRITER.write(convertedTree);
        
        assertEquals(originalWrite, convertedWrite, "Converter twice should be idempotent");
    }
}
