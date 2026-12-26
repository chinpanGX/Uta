using System.Linq;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Xunit;

namespace Uta.Shared.Domain.Tests.Produce
{
    /// <summary>上級（シナリオ 4）の週の構成・休むの制限と、最後までの通し。</summary>
    public class ProduceAdvancedScenarioTests
    {
        private const int ScenarioId = 4;

        private static readonly ProduceCatalog Catalog = TestProduceMaster.Create();

        // 中間試験（週 8）の RivalBaseScore を差し替える
        private static ProduceCatalog CreateWithMidRival(int rival)
        {
            var rows = TestProduceMaster.LoadRows();
            rows.ScenarioWeeks = rows.ScenarioWeeks
                .Select(w => w.ScenarioId == ScenarioId && w.Week == 8
                    ? new ScenarioWeekRow(w.ScenarioId, w.Week, w.Kind, w.TurnsSense, w.TurnsLogic, w.ClearTarget, w.PerfectTarget, w.ExamEarlyEndScore, rival)
                    : w)
                .ToArray();
            return TestProduceMaster.Create(rows);
        }

        // 上級の RestStartWeek を差し替える
        private static ProduceCatalog CreateWithRestStartWeek(int restStartWeek)
        {
            var rows = TestProduceMaster.LoadRows();
            rows.Scenarios = rows.Scenarios
                .Select(s => s.ScenarioId == ScenarioId
                    ? new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, s.ParamCap, s.RetryCount, restStartWeek, s.ClearDrinkRatePerTenThousand, s.LessonClearPt, s.FinishingClearPt)
                    : s)
                .ToArray();
            return TestProduceMaster.Create(rows);
        }

        private static ProduceState Start(ProduceEngine engine, TestRandomStreamSource streams)
        {
            return engine.Start(new ProduceStartInput(ScenarioId, 1, 1, new SupportCardInput[0]), streams);
        }

        [Fact]
        public void Scenario_HasEighteenWeeksAndCap1800()
        {
            var scenario = Catalog.GetScenario(ScenarioId);

            Assert.Equal(Difficulty.Advanced, scenario.Difficulty);
            Assert.Equal(18, scenario.WeekCount);
            Assert.Equal(18, scenario.Weeks.Count);
            Assert.Equal(1800, scenario.ParamCap);
            Assert.Equal(3, scenario.RetryCount);
            Assert.Equal(6, scenario.RestStartWeek);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void OtherScenarios_RestStartWeekIsOne(int scenarioId)
        {
            Assert.Equal(1, Catalog.GetScenario(scenarioId).RestStartWeek);
        }

        [Theory]
        [InlineData(1, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Class })]
        [InlineData(2, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Class })]
        [InlineData(3, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply })]
        [InlineData(4, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Outing, ActionKind.Consult })]
        [InlineData(5, WeekKind.Action, 5, 6, 30, 60, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(6, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply, ActionKind.Consult })]
        [InlineData(7, WeekKind.Finishing, 9, 9, 90, 360, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(8, WeekKind.MidExam, 0, 0, 0, 0, 0, 1800, new ActionKind[0])]
        [InlineData(9, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Outing, ActionKind.Consult })]
        [InlineData(10, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Class })]
        [InlineData(11, WeekKind.Action, 6, 7, 55, 110, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(12, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Outing })]
        [InlineData(13, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply, ActionKind.Outing })]
        [InlineData(14, WeekKind.Action, 6, 7, 60, 120, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(15, WeekKind.Action, 6, 7, 75, 150, 0, 0, new[] { ActionKind.Lesson, ActionKind.Class })]
        [InlineData(16, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply, ActionKind.Outing, ActionKind.Consult })]
        [InlineData(17, WeekKind.Finishing, 12, 11, 165, 600, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(18, WeekKind.FinalExam, 0, 0, 0, 0, 0, 4500, new ActionKind[0])]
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
        [InlineData(1, new[] { 5, 5, 0 }, new[] { 50, 50, 25 })]
        [InlineData(2, new[] { 5, 5, 0 }, new[] { 50, 50, 25 })]
        [InlineData(10, new[] { 8, 4, 0 }, new[] { 80, 55, 30 })]
        [InlineData(15, new[] { 8, 0 }, new[] { 110, 45 })]
        public void ClassOptions_MatchSpec(int number, int[] hpCosts, int[] gains)
        {
            var options = Catalog.GetScenario(ScenarioId).GetWeek(number).ClassOptions;

            Assert.Equal(hpCosts, options.Select(o => o.HpCost).ToArray());
            Assert.Equal(gains, options.Select(o => o.ParamGain).ToArray());
            Assert.All(options, o => Assert.True(o.GivesCard));
        }

        [Fact]
        public void Rest_UnselectableUntilWeek5_FromWeek6FollowsHp()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Start(engine, streams);

            for (var number = 2; number <= 6; number++)
            {
                ProduceBot.RunUntil(engine, Catalog, state, streams, s => s.Phase == ProducePhase.WeekSelect && s.Week == number);
                Assert.Equal(number, state.Week);
                var rest = engine.GetWeekChoices(state).Last();
                Assert.Equal(WeekChoiceKind.Rest, rest.Kind);
                Assert.Equal(number >= 6 && state.Hp < state.MaxHp, rest.Selectable);

                if (number == 2)
                {
                    // 週 1 の授業（体力5）で体力が減っていても、休むは選べない
                    Assert.True(state.Hp < state.MaxHp);
                    Assert.Equal(ProduceApplyResultKind.InvalidArgument, engine.Apply(state, ProduceCommand.ChooseOther(rest.SlotIndex), streams));
                }
            }
        }

        [Fact]
        public void Rest_RestStartWeekOne_SelectableAtWeek2()
        {
            var catalog = CreateWithRestStartWeek(1);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Start(engine, streams);

            ProduceBot.RunUntil(engine, catalog, state, streams, s => s.Phase == ProducePhase.WeekSelect && s.Week == 2);

            Assert.True(state.Hp < state.MaxHp);
            var rest = engine.GetWeekChoices(state).Last();
            Assert.Equal(WeekChoiceKind.Rest, rest.Kind);
            Assert.True(rest.Selectable);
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
            Assert.Equal(18, state.Week);
            Assert.Equal(Enumerable.Range(1, 18).ToArray(), state.Operations.Select(o => o.Week).Distinct().ToArray());
            Assert.True(state.MidExam.Passed);
            Assert.Equal(ExamKind.Final, state.LastExam.Kind);
            Assert.Equal(new[] { 3600, 2925, 2250, 1575, 900 }, state.LastExam.NpcScores.ToArray());
        }

        [Fact]
        public void BotPlay_UntilMidExam_HasNineTurnsAndNoEarlyEnd()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Start(engine, streams);

            ProduceBot.RunUntil(engine, Catalog, state, streams, s => s.Phase == ProducePhase.Exam);

            Assert.Equal(8, state.Week);
            Assert.Equal(LessonKind.MidExam, state.Lesson.Setup.Kind);
            Assert.Equal(9, state.Lesson.Setup.Exam.Turns.Count);
            Assert.Equal(0, state.Lesson.Setup.Exam.EarlyEndScore);
        }
    }
}
