namespace NetEvolve.HealthChecks.Tests.Integration.SystemResources;

using System;
using System.Text.RegularExpressions;

internal static partial class MeasuredValues
{
    /// <summary>
    /// Replaces the values that differ in every run and on every system.
    /// </summary>
    public static Argon.JToken? Clear(Argon.JToken? token) =>
        token is null ? null : Argon.JToken.Parse(MeasuredValue().Replace(token.ToString(), "$1 <n> MB"));

    [GeneratedRegex(@"(Only|uses) \d+ MB", RegexOptions.None, 1000)]
    private static partial Regex MeasuredValue();
}
