namespace SteamLibraryFixer.Core.Vdf;

public enum TokenType
{
    String,
    Integer,
    Float,
    ContainerOpen,
    ContainerClose,
    Spacer,
    Newline,
    Null
}

public static class TokenTypeExtensions
{
    public static bool IsValue(this TokenType type) =>
        type == TokenType.String || type == TokenType.Integer || type == TokenType.Float;
}
