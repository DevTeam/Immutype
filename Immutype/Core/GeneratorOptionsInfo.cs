namespace Immutype.Core;

using System.Globalization;

// The options of a single generator run. They travel through the pipeline together, so the source
// output step localizes every message with the culture the run was started with.
internal sealed record GeneratorOptionsInfo(bool IsApiEnabled, CultureInfo Culture);
