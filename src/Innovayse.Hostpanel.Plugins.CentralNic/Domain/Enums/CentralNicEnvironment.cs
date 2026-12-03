namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

/// <summary>The CentralNic Reseller system a call runs against.</summary>
internal enum CentralNicEnvironment
{
    /// <summary>The live system, where every registration and renewal is billed.</summary>
    Live = 1,

    /// <summary>
    /// The OT&amp;E test system, with its own password, which bills nothing and registers no real domain.
    /// </summary>
    Ote = 2,
}
