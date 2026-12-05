using System.Collections.Immutable;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record PullSnapshot(ChannelDetails ChannelDetails, ImmutableDictionary<string, Configuration> Configurations, ImmutableDictionary<string, Placement> Placements, ImmutableDictionary<string, TextTemplate> TextTemplates, ImmutableArray<ContentPage> Pages)
{
    public static PullSnapshot Empty() => new(new ChannelDetails(null, new ChannelPaths("", "", "", "", "", ""), "", "", null), ImmutableDictionary<string, Configuration>.Empty, ImmutableDictionary<string, Placement>.Empty, ImmutableDictionary<string, TextTemplate>.Empty, []);
}
