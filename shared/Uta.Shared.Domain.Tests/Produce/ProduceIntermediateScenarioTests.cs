using System.Linq;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Xunit;

namespace Uta.Shared.Domain.Tests.Produce
{
    /// <summary>中級（シナリオ 3）の週の構成と、最後までの通し。</summary>
    public class ProduceIntermediateScenarioTests
    {
        private const int ScenarioId = 3;

        private static readonly ProduceCatalog Catalog = TestProduceMaster.Create();

        // 中間試験（週 7）の RivalBaseScore を差し替える
        private static ProduceCatalog CreateWithMidRival(int rival)
        {
            var rows = TestProduceMaster.LoadRows();
            rows.ScenarioWeeks = rows.ScenarioWeeks
                .Select(w => w.ScenarioId == ScenarioId && w.Week == 7
                    ? new ScenarioWeekRow(w.ScenarioId, w.Week, w.Kind, w.TurnsSense, w.TurnsLogic, w.ClearTarget, w.PerfectTarget, w.ExamEarlyEndScore, rival)
                    : w)
                .ToArray();
            return TestProduceMaster.Create(rows);
        }

        [Fact]
        public void Scenario_HasSixteenWeeksAndCap1500()
        {
            var scenario = Catalog.GetScenario(ScenarioId);

            Assert.Equal(16, scenario.WeekCount);
            Assert.Equal(16, scenario.Weeks.Count);
            Assert.Equal(1500, scenario.ParamCap);
            Assert.Equal(3, scenario.RetryCount);
        }

        [Theory]
        [InlineData(1, WeekKind.Action, 5, 6, 30, 60, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(2, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Class, ActionKind.Supply })]
        [InlineData(3, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply, ActionKind.Outing })]
        [InlineData(4, WeekKind.Action, 5, 6, 30, 60, 0, 0, new[] { ActionKind.Lesson, ActionKind.Class })]
        [InlineData(5, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply, ActionKind.Outing, ActionKind.Consult })]
        [InlineData(6, WeekKind.Finishing, 9, 9, 90, 360, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(7, WeekKind.MidExam, 0, 0, 0, 0, 1800, 1800, new ActionKind[0])]
        [InlineData(8, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Outing, ActionKind.Consult })]
        [InlineData(9, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Class, ActionKind.Supply })]
        [InlineData(10, WeekKind.Action, 6, 7, 55, 110, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(11, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply, ActionKind.Outing })]
        [InlineData(12, WeekKind.Action, 6, 7, 60, 120, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(13, WeekKind.Action, 6, 7, 75, 150, 0, 0, new[] { ActionKind.Lesson, ActionKind.Class })]
        [InlineData(14, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply, ActionKind.Outing, ActionKind.Consult })]
        [InlineData(15, WeekKind.Finishing, 12, 11, 165, 600, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(16, WeekKind.FinalExam, 0, 0, 0, 0, 0, 4500, new ActionKind[0])]
        public void Week_MatchesSpec(int number, WeekKind kind, int turnsSense, int turnsLogic, int clear, int perfect, int earlyEnd, int rival, ActionKind[] actions)
        {
            var week = Catalog.GetScenario(ScenarioId).GetWeek(number);

            Assert.Equal(kind, week.Kind);
            Assert.Equal(turnsSense, week.TurnsSense);
            Assert.Equal(turnsLogic, week.TurnsLogic);
            Assert.Equal(clear, week.ClearTarget);
            Assert.Equal(perfect, week.PerfectTarget);
            Assert.Equal(earlyEnd, week.ExamEarlyEndScore);
            Assert.Equal(rival, week.RivalBaseScore);
            Assert.Equal(actions, week.Actions.ToArray());
        }

        [Theory]
        [InlineData(2, 40, 30, 15)]
        [InlineData(4, 40, 30, 15)]
        [InlineData(9, 80, 55, 30)]
        [InlineData(13, 80, 55, 30)]
        public void ClassOptions_MatchSpec(int number, int hp8, int hp4, int free)
        {
            var options = Catalog.GetScenario(ScenarioId).GetWeek(number).ClassOptions;

            Assert.Equal(new[] { 8, 4, 0 }, options.Select(o => o.HpCost).ToArray());
            Assert.Equal(new[] { hp8, hp4, free }, options.Select(o => o.ParamGain).ToArray());
            Assert.All(options, o => Assert.True(o.GivesCard));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void BotPlay_MidExamPassed_VisitsEveryWeekAndFinishes(int idol)
        {
            var catalog = CreateWithMidRival(1);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var state = engine.Start(new ProduceStartInput(ScenarioId, idol, 1, new SupportCardInput[0]), streams);

            ProduceBot.Run(engine, catalog, state, streams);

            Assert.Equal(ProducePhase.Finished, state.Phase);
            Assert.Equal(16, state.Week);
            Assert.Equal(Enumerable.Range(1, 16).ToArray(), state.Operations.Select(o => o.Week).Distinct().ToArray());
            Assert.True(state.MidExam.Passed);
            Assert.Equal(ExamKind.Final, state.LastExam.Kind);
            Assert.Equal(new[] { 3600, 2925, 2250, 1575, 900 }, state.LastExam.NpcScores.ToArray());
            Assert.NotEqual(ExamResultKind.MidFailed, state.Result.ResultKind);
        }

        [Fact]
        public void BotPlay_UntilMidExam_HasNineTurnsAndEarlyEnd1800()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = engine.Start(new ProduceStartInput(ScenarioId, 1, 1, new SupportCardInput[0]), streams);

            ProduceBot.RunUntil(engine, Catalog, state, streams, s => s.Phase == ProducePhase.Exam);

            Assert.Equal(7, state.Week);
            Assert.Equal(LessonKind.MidExam, state.Lesson.Setup.Kind);
            Assert.Equal(9, state.Lesson.Setup.Exam.Turns.Count);
            Assert.Equal(1800, state.Lesson.Setup.Exam.EarlyEndScore);
        }
    }
}
