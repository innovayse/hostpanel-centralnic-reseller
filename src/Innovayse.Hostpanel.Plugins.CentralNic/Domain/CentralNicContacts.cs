using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>Compares contacts, so a repeat of a contact change is answered as applied.</summary>
internal static class CentralNicContacts
{
    /// <summary>
    /// Tells whether two contacts hold the same details. Texts compare after trimming; the e-mail address and the
    /// country without regard to case; a missing optional field equals an empty one.
    /// </summary>
    /// <param name="left">One contact.</param>
    /// <param name="right">The other contact.</param>
    /// <returns>True when every field is the same.</returns>
    public static bool SameDetails(RegistrarContact left, RegistrarContact right)
    {
        return Same(left.FirstName, right.FirstName)
            && Same(left.LastName, right.LastName)
            && Same(left.Organization, right.Organization)
            && string.Equals(left.Email.Trim(), right.Email.Trim(), StringComparison.OrdinalIgnoreCase)
            && string.Equals(PhoneDigits(left), PhoneDigits(right), StringComparison.Ordinal)
            && Same(left.Address1, right.Address1)
            && Same(left.Address2, right.Address2)
            && Same(left.City, right.City)
            && Same(left.State, right.State)
            && Same(left.PostalCode, right.PostalCode)
            && string.Equals(left.Country.Trim(), right.Country.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets the digits of a contact's phone number, so the host's stored text (any punctuation) and the registrar's
    /// <c>+CC.NNNN</c> form compare as the same number.
    /// </summary>
    /// <param name="contact">The contact. Personal data.</param>
    /// <returns>The digits of the parsed number when the host has one, otherwise of the stored text.</returns>
    private static string PhoneDigits(RegistrarContact contact)
    {
        var text = contact.PhoneNumber?.E164 ?? contact.Phone;
        return new string(text.Where(char.IsAsciiDigit).ToArray());
    }

    /// <summary>Compares two optional texts after trimming; null and empty are the same.</summary>
    /// <param name="left">One text.</param>
    /// <param name="right">The other text.</param>
    /// <returns>True when equal.</returns>
    private static bool Same(string? left, string? right)
    {
        return string.Equals(left?.Trim() ?? string.Empty, right?.Trim() ?? string.Empty, StringComparison.Ordinal);
    }
}
