using System.Collections.Immutable;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record HostSetupStatus(string Title, ImmutableArray<HostSetupCheck> Checks, string ActionLabel, bool ActionRequired);
