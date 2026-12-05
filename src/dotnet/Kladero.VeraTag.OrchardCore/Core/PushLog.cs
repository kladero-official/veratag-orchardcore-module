namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record PushLog(long Id, string ReceivedAt, string Instruction, string? Ref, bool AppliedSuccessfully, string? ErrorMessage);
