 #if !IMMUTYPE_API_SUPPRESSION
#pragma warning disable
 
namespace Immutype
{
    using System;

    // Options of the extension methods; every property keeps the default behaviour when it is not set.
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Constructor, Inherited = false)]
    public class TargetAttribute: Attribute
    {
        // Generates the Add and Remove methods for collections.
        public bool Collections { get; set; } = true;

        // Generates the WithDefault methods for parameters that have a default value.
        public bool Defaults { get; set; } = true;

        // Generates the Clear and WithDefault methods, set to false to omit them.
        public bool Clear { get; set; } = true;

        // Generates the With methods with the given prefix instead of "With", for example "SetName".
        public string Prefix { get; set; } = "With";

        // Marks the generated methods as pure; set to false when a member getter has side effects.
        public bool Pure { get; set; } = true;

        // Adds AggressiveInlining to the generated methods.
        public bool Inline { get; set; } = true;

        // Throws ArgumentNullException for a null receiver and null reference arguments.
        public bool NullGuard { get; set; } = true;
    }

    // Excludes a constructor parameter from the generated methods.
    [AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
    public class IgnoreAttribute: Attribute { }
}

#pragma warning restore
#endif
