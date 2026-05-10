package io.github.mrfastwind.steamlibraryfixer.core;

import io.github.mrfastwind.vdf.io.VDFWriter;
import io.github.mrfastwind.vdf.nodes.Node;

import java.io.File;
import java.io.IOException;
import java.util.ArrayList;
import java.util.List;

public class VdfCommand {
    private final File vdfFile;
    private final List<VdfMutation> mutations = new ArrayList<>();

    public VdfCommand(File vdfFile) {
        this.vdfFile = vdfFile;
    }

    public VdfCommand add(VdfMutation mutation) {
        mutations.add(mutation);
        return this;
    }

    public void execute() throws IOException {
        if (mutations.isEmpty()) return;

        Node root = SteamVDFWrapper.readLibraryFolders(vdfFile);
        if (root == null) {
            throw new IOException("Failed to parse " + vdfFile);
        }

        for (VdfMutation mutation : mutations) {
            mutation.apply(root);
        }

        VDFWriter.DEFAULT_WRITER.write(root, vdfFile);
    }
}
