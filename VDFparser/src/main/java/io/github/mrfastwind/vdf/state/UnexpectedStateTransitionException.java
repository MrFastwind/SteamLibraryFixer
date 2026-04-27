package io.github.mrfastwind.vdf.state;

/**
 * Runtime exception used when a state machine transition result is invalid.
 */
public class UnexpectedStateTransitionException extends RuntimeException {
    private final Object currentState;

    public UnexpectedStateTransitionException(Object currentState, String message) {
        super(message);
        this.currentState = currentState;
    }

    public Object getCurrentState() {
        return currentState;
    }
}
