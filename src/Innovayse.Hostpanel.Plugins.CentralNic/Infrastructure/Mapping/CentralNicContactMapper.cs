using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure.Mapping;

/// <summary>Maps a contact to the AddContact parameters and a StatusContact reply back to a contact.</summary>
internal static class CentralNicContactMapper
{
    /// <summary>
    /// Builds the AddContact parameters. The required ones (firstname, lastname, street0, city, zip, country, phone,
    /// email) are always sent; organization, a second street line and state only when the contact has them.
    /// </summary>
    /// <param name="contact">The contact. Personal data.</param>
    /// <returns>The parameters.</returns>
    public static List<KeyValuePair<string, string>> ToParameters(RegistrarContact contact)
    {
        var parameters = new List<KeyValuePair<string, string>>
        {
            new(CentralNicParameters.FirstName, contact.FirstName.Trim()),
            new(CentralNicParameters.LastName, contact.LastName.Trim()),
            new(CentralNicParameters.Street0, contact.Address1.Trim()),
            new(CentralNicParameters.City, contact.City.Trim()),
            new(CentralNicParameters.Zip, contact.PostalCode.Trim()),
            new(CentralNicParameters.Country, contact.Country.Trim().ToUpperInvariant()),
            new(CentralNicParameters.Phone, PhoneOf(contact)),
            new(CentralNicParameters.Email, contact.Email.Trim()),
        };
        AddWhenPresent(parameters, CentralNicParameters.Organization, contact.Organization);
        AddWhenPresent(parameters, CentralNicParameters.Street1, contact.Address2);
        AddWhenPresent(parameters, CentralNicParameters.State, contact.State);
        if (contact.FaxNumber is { } fax)
        {
            parameters.Add(new(CentralNicParameters.Fax, fax.ToEpp()));
        }

        return parameters;
    }

    /// <summary>
    /// Gets the phone number in the <c>+CC.NNNN</c> form the API requires. The host's parsed number is formatted from
    /// its parts; a contact without one (an older host, or a number the host could not parse) keeps its stored text.
    /// </summary>
    /// <param name="contact">The contact. Personal data.</param>
    /// <returns>The phone number to send.</returns>
    public static string PhoneOf(RegistrarContact contact)
    {
        return contact.PhoneNumber?.ToEpp() ?? contact.Phone.Trim();
    }

    /// <summary>Reads a contact from a StatusContact reply.</summary>
    /// <param name="reply">The reply.</param>
    /// <returns>The contact, or null when a required field is missing.</returns>
    public static RegistrarContact? FromReply(CentralNicReply reply)
    {
        var firstName = reply.First(CentralNicProperties.FirstName);
        var lastName = reply.First(CentralNicProperties.LastName);
        var email = reply.First(CentralNicProperties.Email);
        var phone = reply.First(CentralNicProperties.Phone);
        var street = reply.At(CentralNicProperties.Street, 0);
        var city = reply.First(CentralNicProperties.City);
        var zip = reply.First(CentralNicProperties.Zip);
        var country = reply.First(CentralNicProperties.Country);
        if (firstName is null
            || lastName is null
            || email is null
            || phone is null
            || street is null
            || city is null
            || zip is null
            || country is null)
        {
            return null;
        }

        return new RegistrarContact(
            firstName,
            lastName,
            reply.First(CentralNicProperties.Organization),
            email,
            phone,
            street,
            reply.At(CentralNicProperties.Street, 1),
            city,
            reply.First(CentralNicProperties.State) ?? string.Empty,
            zip,
            country.ToUpperInvariant());
    }

    /// <summary>Adds a parameter when its value is not empty.</summary>
    /// <param name="parameters">The parameters.</param>
    /// <param name="name">The parameter name.</param>
    /// <param name="value">The value, or null.</param>
    private static void AddWhenPresent(List<KeyValuePair<string, string>> parameters, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parameters.Add(new(name, value.Trim()));
        }
    }
}
