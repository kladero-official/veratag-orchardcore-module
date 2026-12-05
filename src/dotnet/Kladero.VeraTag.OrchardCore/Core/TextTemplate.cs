using System.Collections.Immutable;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record TextTemplate(string Name, ImmutableArray<Issue> Issues, ImmutableDictionary<string, string> Texts);
