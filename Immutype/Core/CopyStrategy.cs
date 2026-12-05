namespace Immutype.Core;

// How the generated method builds the modified copy of the original instance.
internal enum CopyStrategy
{
    // new Target(all constructor arguments)
    Constructor,

    // original with { Member = value } — a record or a record struct, where every parameter is a
    // settable member, so `with` copies all the other members itself.
    With,

    // new Target { Member = value, ... } — a class without a constructor with parameters, where the
    // parameters are its settable members, so the initializer sets every one of them.
    Initializer
}
