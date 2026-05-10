package io.github.mrfastwind.steamlibraryfixer.core;

import io.github.mrfastwind.vdf.nodes.Node;

import java.io.IOException;

@FunctionalInterface
public interface VdfMutation {
    void apply(Node root) throws IOException;
}
