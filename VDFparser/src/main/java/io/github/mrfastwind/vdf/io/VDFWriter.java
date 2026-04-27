package io.github.mrfastwind.vdf.io;

import io.github.mrfastwind.vdf.nodes.Node;
import io.github.mrfastwind.vdf.nodes.NodeType;

import java.io.File;
import java.io.FileWriter;
import java.io.IOException;
import java.io.Writer;
import java.util.Objects;

/**
 * Java port of the Kotlin VDFWriter. Serializes a VDF Node tree back to text.
 */
public final class VDFWriter {
    private final String spacer;
    private final int repetition;

    public static final VDFWriter DEFAULT_WRITER = new VDFWriter("\t", 1);

    public VDFWriter(String spacer, int repetition) {
        if (repetition < 0) {
            throw new IllegalArgumentException("repetition can't be negative");
        }
        this.spacer = spacer;
        this.repetition = repetition;
    }

    public String write(Node tree) {
        return treeToString(tree, 0);
    }

    public void write(Node tree, File output) {
        if (!output.isFile()) {
            try {
                if (!output.createNewFile()) {
                    throw new IllegalArgumentException("Can't create " + output.getAbsoluteFile());
                }
            } catch (IOException e) {
                throw new RuntimeException(e);
            }
        }
        try (Writer w = new FileWriter(output)) {
            write(tree, w);
        } catch (IOException e) {
            throw new RuntimeException(e);
        }
    }

    public void write(Node tree, Writer writer) {
        // Mirror Kotlin's use(builder) semantics by closing the writer after write
        try (Writer w = writer) {
            w.write(write(tree));
        } catch (IOException e) {
            throw new RuntimeException(e);
        }
    }

    private String treeToString(Node node, int index) {
        if (node.nodeType == NodeType.PAIR_VALUE) return node.value;
        if (node.nodeType == NodeType.CONTAINER) {
            StringBuilder sb = new StringBuilder();
            sb.repeat(Objects.requireNonNull(spacer), repetition * index).append('"').append(node.value).append('"').append('\n');
            sb.repeat(spacer, repetition * index).append('{').append('\n');
            for (Node child : node.children) {
                sb.append(treeToString(child, index + 1)).append('\n');
            }
            sb.append('}');
            if (index > 0) sb.append('\n');
            return sb.toString();
        }
        if (node.nodeType == NodeType.PAIR) {
            String indent = spacer.repeat(repetition * index);
            String second = spacer.repeat(repetition);
            String value = node.children.isEmpty() ? "null" : node.children.getFirst().value;
            return indent + '"' + node.value + '"' + second + '"' + value + '"';
        }
        return "";
    }
}
