package io.github.mrfastwind.vdf.nodes;

// Generic mapper interface for converting between Node trees and primitive values
public interface NodeMapper<T> {
    T unwrap(Node node) throws VDFNodeOperationException;
    Node wrap(T t);
}
