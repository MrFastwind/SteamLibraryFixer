package io.github.mrfastwind.vdf.nodes;


/**
 * {@code VDFNodeOperationException} is an exception while using a method on the wrong type of node
 */
class VDFNodeOperationException extends RuntimeException {
    public VDFNodeOperationException() {
        super("Operation not supported for this type of node");
    }

    public VDFNodeOperationException(String message) {
        super(message);
    }

    public VDFNodeOperationException(NodeType nodeType) {
        super("Operation not supported for type " + nodeType);
    }
}
