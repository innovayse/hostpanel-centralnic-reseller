using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>The answer to a command that reads a value: the value, or a definite refusal.</summary>
/// <typeparam name="T">The value the command answers.</typeparam>
/// <param name="Value">The value; set exactly when <paramref name="Failure"/> is null.</param>
/// <param name="Failure">Null when the command succeeded, otherwise what the documented return code means.</param>
internal sealed record CentralNicResult<T>(T? Value, CentralNicFailure? Failure)
    where T : class
{
    /// <summary>Builds the answer of a command that succeeded.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The answer.</returns>
    public static CentralNicResult<T> Of(T value)
    {
        return new CentralNicResult<T>(value, null);
    }

    /// <summary>Builds the answer of a refused command.</summary>
    /// <param name="failure">What the return code means.</param>
    /// <returns>The answer.</returns>
    public static CentralNicResult<T> Refused(CentralNicFailure failure)
    {
        return new CentralNicResult<T>(null, failure);
    }
}
