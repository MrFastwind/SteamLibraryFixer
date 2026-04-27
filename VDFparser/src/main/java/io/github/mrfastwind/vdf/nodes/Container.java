package io.github.mrfastwind.vdf.nodes;

import java.util.LinkedHashMap;
import java.util.Map;

public class Container {
    public final Map<String, Object> items = new LinkedHashMap<>();

    public void add(String key, Container value) {
        items.put(key, value);
    }

    public void add(String key, String value) {
        items.put(key, value);
    }

    public String getValue(String key) {
        Object val = items.get(key);
        return val instanceof String ? (String) val : null;
    }

    public Container getPage(String key) {
        Object val = items.get(key);
        return val instanceof Container ? (Container) val : null;
    }
}