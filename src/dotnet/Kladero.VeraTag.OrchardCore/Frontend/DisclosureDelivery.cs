using System.Collections.Immutable;
using Kladero.VeraTag.OrchardCore.Core;

namespace Kladero.VeraTag.OrchardCore.Frontend;

public sealed record DisclosureDelivery(DisclosurePage Payload, ImmutableArray<RenderRequirement> Renderers);
