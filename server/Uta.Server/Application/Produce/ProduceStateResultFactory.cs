using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;

namespace Uta.Server.Application.Produce;

public sealed class ProduceStateResultFactory(ProduceEngine engine, ProduceCatalog catalog)
{
    public ProduceStateResult Create(ProduceState state, ExamReport? examResult, ProduceEndResult? end)
    {
        var weekSelect = state.Phase == ProducePhase.WeekSelect;
        var npcScores = state.Phase == ProducePhase.Exam
            ? ProduceFormulas.NpcScores(catalog.GetScenario(state.Input.ScenarioId).GetWeek(state.Week).RivalBaseScore)
            : [];
        var usableHand = state.Lesson is null ? [] : state.Lesson.Zones.Hand.Select(id => engine.CanUse(state, id) == UseCheckResultKind.Ok).ToArray();
        var report = examResult ?? (state.Phase == ProducePhase.ExamResult ? state.LastExam : null);
        var consult = state.Phase == ProducePhase.Consult
            ? new ConsultView(
                engine.GetConsultItems(state), engine.GetConsultEnhanceCost(state), engine.GetConsultRemoveCost(state),
                engine.GetEnhanceableCards(state), engine.GetRemovableCards(state))
            : null;
        var cardSelect = state.Phase == ProducePhase.CardSelect;
        return new ProduceStateResult(
            state,
            weekSelect ? engine.GetWeekChoices(state) : [],
            weekSelect ? engine.GetClassOptions(state) : [],
            npcScores,
            report,
            end,
            usableHand,
            weekSelect ? engine.GetOutingOptions(state) : [],
            consult,
            cardSelect ? engine.GetSelectableCards(state) : [],
            cardSelect ? catalog.GetOutingEvent(state.OutingEventId).Options[state.OutingOptionIndex].Effect : OutingEffect.Nothing);
    }
}
