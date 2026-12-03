# Naming

> **Required:** every member documented, every block braced, every change tested.
> [code-style.md](code-style.md) for style, [plugin.md](plugin.md) for the layout.

## C#

- **PascalCase** for types, members, constants and enum values. Private fields are `_camelCase`;
  constants and static readonly fields are PascalCase.
- **Project, namespace and folder** `Innovayse.Hostpanel.Plugins.<Name>`, the namespace equal to
  the folder. Tests are `Innovayse.Hostpanel.Plugins.<Name>.Tests`.
- **Assembly name** `Innovayse.Hostpanel.Plugins.<Name>`, the same as the project and the namespace.
- **Types** are named for the vendor concept, prefixed with the plugin name where a bare name
  would be ambiguous (`<Name>Currencies`, `<Name>ApiClient`). The entry point is
  `<Name>RegistrarPlugin`.
- **Replies** are read into Domain records by `Infrastructure/Mapping`; the parsed `CentralNicReply` never
  leaves Infrastructure.
- **Ports** are `I<Name>Api` and the like, in `Application/Interfaces/`.
- **No `*Request` or `*Response` suffix** on a type that is not a vendor wire shape.
- **Tests** are `Method_Scenario_Expectation`.

## The plugin id and the settings

- The plugin id in `plugin.json` is lower case letters, digits and single hyphens, and never
  changes once released: operators' stored settings are keyed by it.
- Setting keys in `plugin.json` are never renamed in a release. The host maps them to the
  `RegistrarConnection` it hands over, so the plugin reads no setting itself.

## Vendor names

The HTTP API speaks in plain text: command names, parameter names and property names are documented constants in
`Domain/CentralNicCommands` and `Infrastructure/Configuration`, never literals in the code that uses them. Property
names are compared without regard to case, as the vendor's own parser does.

## Values are never renamed

A renamed C# identifier must not change a stored or transmitted value (an enum is written by
name or by an explicit number, never by an accident of declaration order).
