using System.Globalization;
using System.Net;
using System.Text;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;

/// <summary>
/// A fake CentralNic Reseller HTTP API behind an in-process handler. It keeps the domains, contacts, zones and mail
/// forwardings of one account, checks the login and the password of every call, applies the commands it is sent,
/// answers
/// reply blocks in the documented shape and records every request. A test can make the next call of a command answer a
/// given code, drop its answer after applying it, or never answer.
/// </summary>
internal sealed class FakeCentralNicServer : HttpMessageHandler
{
    /// <summary>The login the fake accepts.</summary>
    private readonly string _login;

    /// <summary>The password the fake accepts.</summary>
    private readonly string _password;

    /// <summary>The codes the next call of a command answers instead of running it, by command.</summary>
    private readonly Dictionary<string, Queue<int>> _forcedCodes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The commands whose next call is applied and then answered with a broken connection.</summary>
    private readonly HashSet<string> _dropAnswer = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The commands whose next call never answers until the caller gives up.</summary>
    private readonly HashSet<string> _stall = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The number of contacts created so far, used to name new handles.</summary>
    private int _contactCount;

    /// <summary>Initializes a new instance of the <see cref="FakeCentralNicServer"/> class.</summary>
    /// <param name="login">The login the fake accepts.</param>
    /// <param name="password">The password the fake accepts.</param>
    public FakeCentralNicServer(string login, string password)
    {
        _login = login;
        _password = password;
    }

    /// <summary>Gets the domains of the account, by name.</summary>
    public Dictionary<string, FakeDomain> Domains { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the contacts of the account: handle to StatusContact property name to value.</summary>
    public Dictionary<string, Dictionary<string, string>> Contacts { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the DNS zones: zone name to record lines.</summary>
    public Dictionary<string, List<string>> Zones { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the mail forwardings: source address to destination.</summary>
    public Dictionary<string, string> MailForwards { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the domains with a pending transfer in.</summary>
    public HashSet<string> PendingTransfers { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets or sets the code a transfer cancel is refused with, or null to run it.</summary>
    public int? CancelRefusalCode { get; set; }

    /// <summary>Gets the names CheckDomain answers as taken, besides the domains of the account.</summary>
    public HashSet<string> TakenNames { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets or sets the body QueryZoneList answers; the default carries two zones.</summary>
    public string ZoneListBody { get; set; } = ReplyBlocks.Block(
        200,
        ReplyBlocks.Property("ZONE", "com", "net", "example"),
        ReplyBlocks.Property("PERIODTYPE", "YEAR", "YEAR", "YEAR"),
        ReplyBlocks.Property("SETUP", "0.00", "1.50", "0.00"),
        ReplyBlocks.Property("ANNUAL", "9.99", "11.25", "5.00"),
        ReplyBlocks.Property("TRANSFER", "8.99", "10.00", "5.00"),
        ReplyBlocks.Property("RESTORE", "60.00", "60.00", "60.00"),
        ReplyBlocks.Property("CURRENCY", "USD", "USD", "USD"),
        ReplyBlocks.Property("ACTIVE", "1", "1", "0"));

    /// <summary>Gets every request received, in order.</summary>
    public List<RecordedCall> Requests { get; } = [];

    /// <summary>Counts the requests of a command.</summary>
    /// <param name="command">The command.</param>
    /// <returns>The number of requests that carried it.</returns>
    public int Count(string command)
    {
        return Requests.Count(call => string.Equals(call.Command, command, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Makes the next call of a command answer a code instead of running.</summary>
    /// <param name="command">The command.</param>
    /// <param name="code">The return code.</param>
    public void Answer(string command, int code)
    {
        if (!_forcedCodes.TryGetValue(command, out var codes))
        {
            codes = new Queue<int>();
            _forcedCodes[command] = codes;
        }

        codes.Enqueue(code);
    }

    /// <summary>Makes the next call of a command take effect and then lose its answer.</summary>
    /// <param name="command">The command.</param>
    public void DropAnswerOf(string command)
    {
        _dropAnswer.Add(command);
    }

    /// <summary>Makes the next call of a command never answer.</summary>
    /// <param name="command">The command.</param>
    public void Stall(string command)
    {
        _stall.Add(command);
    }

    /// <summary>Adds a contact handle with the details of a made-up person.</summary>
    /// <param name="handle">The handle.</param>
    /// <param name="email">The e-mail address.</param>
    public void AddContact(string handle, string email)
    {
        Contacts[handle] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["FIRST_NAME"] = "Ada",
            ["LAST_NAME"] = "Example",
            ["ORGANIZATION"] = string.Empty,
            ["STREET"] = "1 Example Street",
            ["CITY"] = "Exampletown",
            ["STATE"] = "EX",
            ["ZIP"] = "12345",
            ["COUNTRY"] = "US",
            ["PHONE"] = "+1.5550100",
            ["EMAIL"] = email,
        };
    }

    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(ct);
        var fields = ParseForm(body);
        var call = new RecordedCall(
            request.Method,
            request.RequestUri ?? throw new InvalidOperationException("The request has no address."),
            request.Content?.Headers.ContentType?.MediaType ?? string.Empty,
            body,
            fields);
        Requests.Add(call);

        if (_stall.Remove(call.Command))
        {
            await Task.Delay(Timeout.Infinite, ct);
        }

        string reply;
        if (_forcedCodes.TryGetValue(call.Command, out var codes) && codes.Count > 0)
        {
            reply = ReplyBlocks.Block(codes.Dequeue());
        }
        else if (call.Field("s_login") != _login || call.Field("s_pw") != _password)
        {
            reply = ReplyBlocks.Block(530);
        }
        else
        {
            reply = Run(call);
        }

        if (_dropAnswer.Remove(call.Command))
        {
            throw new HttpRequestException("The connection was reset.");
        }

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            RequestMessage = request,
            Content = new StringContent(reply, Encoding.UTF8, "text/plain"),
        };
    }

    /// <summary>Runs a command against the state.</summary>
    /// <param name="call">The request.</param>
    /// <returns>The reply block.</returns>
    private string Run(RecordedCall call)
    {
        var domain = call.Field("domain") ?? string.Empty;
        var zone = call.Field("dnszone") ?? string.Empty;
        return call.Command switch
        {
            "CheckDomain" => ReplyBlocks.Block(Domains.ContainsKey(domain) || TakenNames.Contains(domain) ? 211 : 210),
            "StatusDomain" => StatusDomain(domain),
            "StatusDomainTransfer" => PendingTransfers.Contains(domain)
                ? ReplyBlocks.Block(200, ReplyBlocks.Property("TRANSFERSTATUS", "PENDING"))
                : ReplyBlocks.Block(545),
            "AddContact" => AddContactFrom(call),
            "StatusContact" => StatusContact(call.Field("contact") ?? string.Empty),
            "AddDomain" => AddDomain(call, domain),
            "TransferDomain" => TransferDomain(call, domain),
            "RenewDomain" => RenewDomain(call, domain),
            "ModifyDomain" => ModifyDomain(call, domain),
            "SetAuthCode" => SetAuthCode(domain),
            "SetDomainRenewalMode" => WithDomain(domain, held => held.RenewalMode = call.Field("renewalmode") ?? ""),
            "QueryDomainList" => ReplyBlocks.Block(
                200,
                ReplyBlocks.Property("TOTAL", Domains.Count.ToString(CultureInfo.InvariantCulture))),
            "QueryZoneList" => ZoneListBody,
            "StatusDNSZone" => ReplyBlocks.Block(Zones.ContainsKey(zone) ? 200 : 545),
            "QueryDNSZoneRRList" => Zones.TryGetValue(zone, out var lines)
                ? ReplyBlocks.Block(200, ReplyBlocks.Property("RR", [.. lines]))
                : ReplyBlocks.Block(545),
            "AddDNSZone" => AddDnsZone(call, zone),
            "ModifyDNSZone" => ModifyDnsZone(call, zone),
            "DeleteDNSZone" => ReplyBlocks.Block(Zones.Remove(zone) ? 200 : 545),
            "QueryMailFwdList" => QueryMailForwards(zone),
            "AddMailFwd" => AddMailForward(call),
            "DeleteMailFwd" => ReplyBlocks.Block(MailForwards.Remove(call.Field("from") ?? string.Empty) ? 200 : 545),
            _ => ReplyBlocks.Block(500),
        };
    }

    /// <summary>Answers StatusDomain.</summary>
    /// <param name="domain">The domain.</param>
    /// <returns>The reply block.</returns>
    private string StatusDomain(string domain)
    {
        if (!Domains.TryGetValue(domain, out var held))
        {
            return ReplyBlocks.Block(545);
        }

        var properties = new List<(string, string[])>
        {
            ReplyBlocks.Property("DOMAIN", domain),
            ReplyBlocks.Property("STATUS", held.Status),
            ReplyBlocks.Property("CREATED_DATE", "2024-03-01 10:00:00"),
            ReplyBlocks.Property("REGISTRATION_EXPIRATION_DATE", Date(held.ExpiresAt)),
            ReplyBlocks.Property("TRANSFER_LOCK", held.TransferLock),
            ReplyBlocks.Property("RENEWALMODE", held.RenewalMode),
            ReplyBlocks.Property("NAMESERVER", [.. held.Nameservers]),
            ReplyBlocks.Property("OWNER_CONTACT", held.OwnerContact),
            ReplyBlocks.Property("ADMIN_CONTACT", held.AdminContact),
        };
        if (held.AuthCode.Length > 0)
        {
            properties.Add(ReplyBlocks.Property("AUTH", held.AuthCode));
        }

        return ReplyBlocks.Block(200, [.. properties]);
    }

    /// <summary>Runs AddContact.</summary>
    /// <param name="call">The request.</param>
    /// <returns>The reply block with the new handle.</returns>
    private string AddContactFrom(RecordedCall call)
    {
        if (string.IsNullOrEmpty(call.Field("email")) || string.IsNullOrEmpty(call.Field("lastname")))
        {
            return ReplyBlocks.Block(504);
        }

        _contactCount++;
        var handle = "P-NEW" + _contactCount.ToString(CultureInfo.InvariantCulture);
        Contacts[handle] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["FIRST_NAME"] = call.Field("firstname") ?? string.Empty,
            ["LAST_NAME"] = call.Field("lastname") ?? string.Empty,
            ["ORGANIZATION"] = call.Field("organization") ?? string.Empty,
            ["STREET"] = call.Field("street0") ?? string.Empty,
            ["CITY"] = call.Field("city") ?? string.Empty,
            ["STATE"] = call.Field("state") ?? string.Empty,
            ["ZIP"] = call.Field("zip") ?? string.Empty,
            ["COUNTRY"] = call.Field("country") ?? string.Empty,
            ["PHONE"] = call.Field("phone") ?? string.Empty,
            ["EMAIL"] = call.Field("email") ?? string.Empty,
        };
        return ReplyBlocks.Block(200, ReplyBlocks.Property("CONTACT", handle));
    }

    /// <summary>Answers StatusContact.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The reply block.</returns>
    private string StatusContact(string handle)
    {
        if (!Contacts.TryGetValue(handle, out var contact))
        {
            return ReplyBlocks.Block(545);
        }

        var properties = contact.Select(pair => ReplyBlocks.Property(pair.Key, pair.Value)).ToList();
        properties.Add(ReplyBlocks.Property("CONTACT", handle));
        return ReplyBlocks.Block(200, [.. properties]);
    }

    /// <summary>Runs AddDomain.</summary>
    /// <param name="call">The request.</param>
    /// <param name="domain">The domain.</param>
    /// <returns>The reply block.</returns>
    private string AddDomain(RecordedCall call, string domain)
    {
        if (Domains.ContainsKey(domain) || TakenNames.Contains(domain))
        {
            return ReplyBlocks.Block(554);
        }

        if (call.Field("nameserver0") is null
            || call.Field("nameserver1") is null
            || call.Field("ownercontact0") is null)
        {
            return ReplyBlocks.Block(504);
        }

        var years = int.Parse(call.Field("period") ?? "1", CultureInfo.InvariantCulture);
        var held = new FakeDomain
        {
            ExpiresAt = new DateTimeOffset(2026, 11, 12, 10, 0, 0, TimeSpan.Zero).AddYears(years),
            OwnerContact = call.Field("ownercontact0") ?? string.Empty,
            AdminContact = call.Field("admincontact0") ?? string.Empty,
        };
        held.Nameservers.Clear();
        held.Nameservers.AddRange(Numbered(call, "nameserver"));
        Domains[domain] = held;
        return ReplyBlocks.Block(200, ReplyBlocks.Property("REGISTRATIONEXPIRATIONDATE", Date(held.ExpiresAt)));
    }

    /// <summary>Runs TransferDomain.</summary>
    /// <param name="call">The request.</param>
    /// <param name="domain">The domain.</param>
    /// <returns>The reply block.</returns>
    private string TransferDomain(RecordedCall call, string domain)
    {
        var action = call.Field("action");
        if (action == "CANCEL")
        {
            if (CancelRefusalCode is { } refusal)
            {
                return ReplyBlocks.Block(refusal);
            }

            return ReplyBlocks.Block(PendingTransfers.Remove(domain) ? 200 : 545);
        }

        if (PendingTransfers.Contains(domain))
        {
            return ReplyBlocks.Block(536);
        }

        if (call.Field("auth") != "Transfer-Code-0001")
        {
            return ReplyBlocks.Block(541);
        }

        PendingTransfers.Add(domain);
        return ReplyBlocks.Block(200, ReplyBlocks.Property("TRANSFERSTATUS", "REQUESTED"));
    }

    /// <summary>Runs RenewDomain, refusing a renewal whose expiry year is not the current one.</summary>
    /// <param name="call">The request.</param>
    /// <param name="domain">The domain.</param>
    /// <returns>The reply block.</returns>
    private string RenewDomain(RecordedCall call, string domain)
    {
        if (!Domains.TryGetValue(domain, out var held))
        {
            return ReplyBlocks.Block(545);
        }

        var expiration = int.Parse(call.Field("expiration") ?? "0", CultureInfo.InvariantCulture);
        if (expiration != held.ExpiresAt.Year)
        {
            return ReplyBlocks.Block(555);
        }

        held.ExpiresAt = held.ExpiresAt.AddYears(int.Parse(call.Field("period") ?? "1", CultureInfo.InvariantCulture));
        return ReplyBlocks.Block(200, ReplyBlocks.Property("REGISTRATION_EXPIRATION_DATE", Date(held.ExpiresAt)));
    }

    /// <summary>Runs ModifyDomain.</summary>
    /// <param name="call">The request.</param>
    /// <param name="domain">The domain.</param>
    /// <returns>The reply block.</returns>
    private string ModifyDomain(RecordedCall call, string domain)
    {
        return WithDomain(
            domain,
            held =>
            {
                var nameservers = Numbered(call, "nameserver");
                if (nameservers.Count > 0)
                {
                    held.Nameservers.Clear();
                    held.Nameservers.AddRange(nameservers);
                }

                held.TransferLock = call.Field("transferlock") ?? held.TransferLock;
                held.OwnerContact = call.Field("ownercontact0") ?? held.OwnerContact;
                held.AdminContact = call.Field("admincontact0") ?? held.AdminContact;
            });
    }

    /// <summary>Runs SetAuthCode.</summary>
    /// <param name="domain">The domain.</param>
    /// <returns>The reply block with the new code.</returns>
    private string SetAuthCode(string domain)
    {
        if (!Domains.TryGetValue(domain, out var held))
        {
            return ReplyBlocks.Block(545);
        }

        held.AuthCode = "Auth-Code-New1";
        return ReplyBlocks.Block(200, ReplyBlocks.Property("AUTH", held.AuthCode));
    }

    /// <summary>Runs AddDNSZone.</summary>
    /// <param name="call">The request.</param>
    /// <param name="zone">The zone.</param>
    /// <returns>The reply block.</returns>
    private string AddDnsZone(RecordedCall call, string zone)
    {
        if (Zones.ContainsKey(zone))
        {
            return ReplyBlocks.Block(541);
        }

        Zones[zone] = Numbered(call, "rr");
        return ReplyBlocks.Block(200);
    }

    /// <summary>Runs ModifyDNSZone: the removals first, then the additions.</summary>
    /// <param name="call">The request.</param>
    /// <param name="zone">The zone.</param>
    /// <returns>The reply block.</returns>
    private string ModifyDnsZone(RecordedCall call, string zone)
    {
        if (!Zones.TryGetValue(zone, out var lines))
        {
            return ReplyBlocks.Block(545);
        }

        foreach (var removed in Numbered(call, "delrr"))
        {
            lines.Remove(removed);
        }

        lines.AddRange(Numbered(call, "addrr"));
        return ReplyBlocks.Block(200);
    }

    /// <summary>Answers QueryMailFwdList with WIDE=1.</summary>
    /// <param name="zone">The zone.</param>
    /// <returns>The reply block.</returns>
    private string QueryMailForwards(string zone)
    {
        var forwards = MailForwards.Where(pair => pair.Key.EndsWith("@" + zone, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return ReplyBlocks.Block(
            200,
            ReplyBlocks.Property("DNSZONE", [.. forwards.Select(_ => zone)]),
            ReplyBlocks.Property("FROM", [.. forwards.Select(pair => pair.Key)]),
            ReplyBlocks.Property("TO", [.. forwards.Select(pair => pair.Value)]));
    }

    /// <summary>Runs AddMailFwd.</summary>
    /// <param name="call">The request.</param>
    /// <returns>The reply block.</returns>
    private string AddMailForward(RecordedCall call)
    {
        var from = call.Field("from") ?? string.Empty;
        if (MailForwards.ContainsKey(from))
        {
            return ReplyBlocks.Block(562);
        }

        MailForwards[from] = call.Field("to") ?? string.Empty;
        return ReplyBlocks.Block(200);
    }

    /// <summary>Changes a domain of the account.</summary>
    /// <param name="domain">The domain.</param>
    /// <param name="change">The change.</param>
    /// <returns>Success, or 545 for a domain the account does not hold.</returns>
    private string WithDomain(string domain, Action<FakeDomain> change)
    {
        if (!Domains.TryGetValue(domain, out var held))
        {
            return ReplyBlocks.Block(545);
        }

        change(held);
        return ReplyBlocks.Block(200);
    }

    /// <summary>Reads the numbered fields of a prefix, from 0 up to the first gap.</summary>
    /// <param name="call">The request.</param>
    /// <param name="prefix">The prefix.</param>
    /// <returns>The values.</returns>
    private static List<string> Numbered(RecordedCall call, string prefix)
    {
        var values = new List<string>();
        for (var index = 0; call.Field(prefix + index.ToString(CultureInfo.InvariantCulture)) is { } value; index++)
        {
            values.Add(value);
        }

        return values;
    }

    /// <summary>Writes a date the way the fake answers it.</summary>
    /// <param name="moment">The moment.</param>
    /// <returns>The date text.</returns>
    private static string Date(DateTimeOffset moment)
    {
        return moment.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    /// <summary>Parses a form body.</summary>
    /// <param name="body">The body.</param>
    /// <returns>The fields by name without regard to case.</returns>
    private static Dictionary<string, string> ParseForm(string body)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in body.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var equals = pair.IndexOf('=', StringComparison.Ordinal);
            var name = Decode(equals < 0 ? pair : pair[..equals]);
            fields[name] = equals < 0 ? string.Empty : Decode(pair[(equals + 1)..]);
        }

        return fields;
    }

    /// <summary>Decodes one form value.</summary>
    /// <param name="text">The encoded text.</param>
    /// <returns>The value.</returns>
    private static string Decode(string text)
    {
        return Uri.UnescapeDataString(text.Replace('+', ' '));
    }
}
