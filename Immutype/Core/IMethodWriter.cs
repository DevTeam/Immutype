namespace Immutype.Core;

internal interface IMethodWriter
{
    void Write(
        MethodContext context,
        string name,
        string title,
        string returnValue,
        string? argument = null,
        string? argumentComment = null,
        string? argumentGuardType = null,
        bool guardReceiver = true);

    // Writes a method whose statements are built by the caller, which a sequence operation with a
    // local variable needs.
    void WriteBody(
        MethodContext context,
        string name,
        string title,
        Action<LineBuilder> body,
        string? argument = null,
        string? argumentComment = null,
        string? argumentGuardType = null,
        bool guardReceiver = true);
}
