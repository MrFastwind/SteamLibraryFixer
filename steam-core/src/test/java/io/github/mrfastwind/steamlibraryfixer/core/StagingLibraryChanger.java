package io.github.mrfastwind.steamlibraryfixer.core;

import io.github.mrfastwind.vdf.nodes.Node;
import io.github.mrfastwind.vdf.nodes.NodeType;
import io.github.mrfastwind.vdf.nodes.TokenType;
import org.junit.jupiter.api.Test;
import static org.junit.jupiter.api.Assertions.*;

public class StagingLibraryChanger {

    @Test
    void testAddStagingLineToNodeTree() {
        // Build an app node WITHOUT a StagingFolder entry (as parsed from VDF)
        Node appEntry = new Node("730", TokenType.STRING, NodeType.PAIR);
        appEntry.addChild(new Node("1", TokenType.STRING, NodeType.PAIR_VALUE));

        assertEquals(1, appEntry.children.size());

        // Add staging folder pointing to library ID 2
        StagingOperation.setOrCreateStagingFolder(appEntry, 2);

        // Verify a new child was added
        assertEquals(2, appEntry.children.size());

        // Verify the StagingFolder PAIR was created
        Node stagingNode = appEntry.children.get(1);
        assertEquals(NodeType.PAIR, stagingNode.nodeType);
        assertEquals("StagingFolder", stagingNode.value);

        // Verify the value node holds the target library ID
        assertEquals(1, stagingNode.children.size());
        assertEquals(NodeType.PAIR_VALUE, stagingNode.children.get(0).nodeType);
        assertEquals("2", stagingNode.children.get(0).value);
    }

    @Test
    void testChangeValueInNodeTree() {
        // Build an app node WITH an existing StagingFolder entry (library ID 3)
        Node appEntry = new Node("ROOT", TokenType.STRING, NodeType.CONTAINER);
        appEntry.addChild(new Node("FIELD1", TokenType.STRING, NodeType.PAIR));
        appEntry.children.getFirst().addChild(new Node("VALUE1", TokenType.STRING, NodeType.PAIR_VALUE));

        Node existingStaging = new Node("StagingFolder", TokenType.STRING, NodeType.PAIR);
        existingStaging.addChild(new Node("3", TokenType.STRING, NodeType.PAIR_VALUE));
        appEntry.addChild(existingStaging);

        assertEquals(2, appEntry.children.size());
        assertEquals("3", appEntry.children.get(1).children.getFirst().value);

        // Change staging folder to library ID 5
        StagingOperation.setOrCreateStagingFolder(appEntry, 5);

        // Verify no new child was added — existing one was updated
        assertEquals(2, appEntry.children.size());

        // Verify the StagingFolder value was updated
        assertEquals("5", appEntry.children.get(1).children.getFirst().value);
    }
}
