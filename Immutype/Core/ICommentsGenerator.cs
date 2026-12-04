namespace Immutype.Core;

internal interface ICommentsGenerator
{
    void Write(
        LineBuilder code,
        TypeSpec spec,
        string title,
        ParameterSpec parameter,
        string? targetComment);
}
