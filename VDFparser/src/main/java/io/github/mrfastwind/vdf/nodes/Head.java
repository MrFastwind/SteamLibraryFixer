package io.github.mrfastwind.vdf.nodes;

public class Head {
    public String name = "";
    private Object item = null;

    public boolean hasValue() {
        return item != null;
    }

    public boolean isContainer() {
        return item instanceof Container;
    }

    public String getValue() {
        if (item == null) throw new IllegalArgumentException("Value is null");
        return (String) item;
    }

    public void setValue(String value) {
        this.item = value;
    }

    public Container getPage() {
        if (item == null) throw new IllegalArgumentException("Page is null");
        return (Container) item;
    }

    public void setPage(Container page) {
        this.item = page;
    }
}