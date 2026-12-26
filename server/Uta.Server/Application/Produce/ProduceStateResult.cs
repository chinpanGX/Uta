using Uta.Shared.Domain.Produce;

namespace Uta.Server.Application.Produce;

/// <summary>RPC のレスポンスを作るための材料。State が null は「進行中のセッション無し」。</summary>
public sealed record ProduceStateResult(
    ProduceState? State, IReadOnlyList<WeekChoice> WeekChoices, IReadOnlyList<ClassOption> ClassOptions,
    IReadOnlyList<int> NpcScores, ExamReport? ExamResult, ProduceEndResult? End, IReadOnlyList<bool> UsableHand,
    IReadOnlyList<OutingOption> OutingOptions, ConsultView? Consult, IReadOnlyList<int> SelectableCards, OutingEffect SelectEffect)
{
    public static readonly ProduceStateResult None = new(null, [], [], [], null, null, [], [], null, [], OutingEffect.Nothing);
}

/// <summary>相談の局面の表示用の値。</summary>
public sealed record ConsultView(
    IReadOnlyList<ConsultItem> Items, int EnhanceCost, int RemoveCost, IReadOnlyList<int> EnhanceableCards, IReadOnlyList<int> RemovableCards);
