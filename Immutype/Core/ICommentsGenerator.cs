namespace Immutype.Core;

internal interface ICommentsGenerator
{
    void Write(
        LineBuilder code,
        string title,
        ParameterSpec parameter,
        string? targetComment);
}
