using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>
/// The answer to a command that changes something and answers nothing else: done, or a definite refusal.
/// </summary>
/// <param name="Failure">Null when the command succeeded, otherwise what the documented return code means.</param>
internal sealed record CentralNicResult(CentralNicFailure? Failure)
{
    /// <summary>Gets the answer of a command that succeeded.</summary>
    public static CentralNicResult Done { get; } = new((CentralNicFailure?)null);

    /// <summary>Gets a value that says whether the command succeeded.</summary>
    public bool Succeeded => Failure is null;

    /// <summary>Builds the answer of a refused command.</summary>
    /// <param name="failure">What the return code means.</param>
    /// <returns>The answer.</returns>
    public static CentralNicResult Refused(CentralNicFailure failure)
    {
        return new CentralNicResult(failure);
    }
}
