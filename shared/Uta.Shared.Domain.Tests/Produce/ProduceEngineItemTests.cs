using System.Collections.Generic;
using System.Linq;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Uta.Shared.Domain.Rng;
using Xunit;

namespace Uta.Shared.Domain.Tests.Produce
{
    /// <summary>プロデュースのエンジンの育成アイテム（produce.md 3.7）。</summary>
    public class ProduceEngineItemTests
    {
        private static readonly ProduceCatalog Catalog = TestProduceMaster.Create();

        private static ProduceState Start(ProduceEngine engine, TestRandomStreamSource streams, int scenario = 1, int idol = 1)
        {
            return engine.Start(new ProduceStartInput(scenario, idol, 1, new SupportCardInput[0]), streams);
        }

        private static void Accept(ProduceEngine engine, ProduceState state, TestRandomStreamSource streams, ProduceCommand command)
        {
            Assert.Equal(ProduceApplyResultKind.Accepted, engine.Apply(state, command, streams));
        }

        // 育成アイドル 1 の固有育成アイテムを差し替える
        private static ProduceCatalog WithUniqueItem(int limitPerLesson, PersistentTrigger trigger, int effectGroupId)
        {
            var rows = TestProduceMaster.LoadRows();
            rows.ProduceItems = rows.ProduceItems
                .Select(x => x.ProduceItemId == 301 ? new ProduceItemRow(301, x.Plan, trigger, 0, effectGroupId, limitPerLesson, x.InExamPool) : x)
                .ToArray();
            return TestProduceMaster.Create(rows);
        }

        // 初級の中間試験（週 6）を必ず合格にする。poolItemIds 以外は抽選から外す（null は変えない）
        private static ProduceCatalog WithMidExamPass(IReadOnlyCollection<int> poolItemIds = null)
        {
            var rows = TestProduceMaster.LoadRows();
            rows.ScenarioWeeks = rows.ScenarioWeeks
                .Select(w => w.ScenarioId == 2 && w.Week == 6
                    ? new ScenarioWeekRow(w.ScenarioId, w.Week, w.Kind, w.TurnsSense, w.TurnsLogic, w.ClearTarget, w.PerfectTarget, w.ExamEarlyEndScore, 1)
                    : w)
                .ToArray();
            if (poolItemIds != null)
            {
                rows.ProduceItems = rows.ProduceItems
                    .Select(x => new ProduceItemRow(
                        x.ProduceItemId, x.Plan, x.Trigger, x.ConditionGroupId, x.EffectGroupId, x.LimitPerLesson, poolItemIds.Contains(x.ProduceItemId)))
                    .ToArray();
            }

            return TestProduceMaster.Create(rows);
        }

        private static ProduceState ToWeek7(ProduceEngine engine, ProduceCatalog catalog, TestRandomStreamSource streams, int idol)
        {
            var state = Start(engine, streams, 2, idol);
            ProduceBot.RunUntil(engine, catalog, state, streams, s => s.Week == 7, playCards: false);
            Assert.Equal(7, state.Week);
            return state;
        }

        [Theory]
        [InlineData(1, 301)]
        [InlineData(2, 302)]
        [InlineData(3, 303)]
        [InlineData(4, 304)]
        public void Start_HasUniqueItemOnly(int idol, int itemId)
        {
            var state = Start(new ProduceEngine(Catalog), new TestRandomStreamSource(1), 1, idol);

            Assert.Equal(new[] { itemId }, state.ProduceItems);
        }

        [Fact]
        public void Lesson_LimitedItem_CountResetsEachLesson()
        {
            // ターン開始時、元気+5（レッスン内 1 回）
            var catalog = WithUniqueItem(1, PersistentTrigger.TurnStart, 600011);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Start(engine, streams);

            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            Assert.Equal(5, state.Lesson.Shield);
            Assert.Equal(0, Assert.Single(state.Lesson.Items).RemainingCount);
            Accept(engine, state, streams, ProduceCommand.Skip());
            Assert.Equal(5, state.Lesson.Shield);

            while (state.Phase == ProducePhase.Lesson)
            {
                Accept(engine, state, streams, ProduceCommand.Skip());
            }

            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            Assert.Equal(5, state.Lesson.Shield);
        }

        [Fact]
        public void Lesson_UnlimitedItem_FiresEveryTurn()
        {
            // マスタの 0（制限なし）
            var catalog = WithUniqueItem(0, PersistentTrigger.TurnStart, 600011);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Start(engine, streams);

            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            Assert.Equal(PersistentEffect.Unlimited, Assert.Single(state.Lesson.Items).RemainingCount);
            Assert.Equal(5, state.Lesson.Shield);
            Accept(engine, state, streams, ProduceCommand.Skip());
            Assert.Equal(10, state.Lesson.Shield);
        }

        [Fact]
        public void Exam_ItemCountResetsOnRetry()
        {
            var catalog = WithUniqueItem(1, PersistentTrigger.TurnStart, 600011);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Start(engine, streams);
            ProduceBot.RunUntil(engine, catalog, state, streams, s => s.Phase == ProducePhase.ExamResult, playCards: false);

            Accept(engine, state, streams, ProduceCommand.ExamRetry());

            Assert.Equal(5, state.Lesson.Shield);
            Assert.Equal(new[] { 301 }, state.ProduceItems);
        }

        [Theory]
        [InlineData(1, new[] { 1, 2, 101, 102 })]
        [InlineData(2, new[] { 1, 2, 201, 202 })]
        public void MidExam_Pass_GainsItemOfPlanOrFree(int idol, int[] candidates)
        {
            var catalog = WithMidExamPass();
            var engine = new ProduceEngine(catalog);
            var seen = new SortedSet<int>();
            for (ulong seed = 1; seed <= 40; seed++)
            {
                var state = ToWeek7(engine, catalog, new TestRandomStreamSource(seed), idol);

                Assert.Equal(2, state.ProduceItems.Count);
                Assert.Equal(300 + idol, state.ProduceItems[0]);
                seen.Add(state.ProduceItems[1]);
            }

            Assert.Equal(candidates, seen);
        }

        [Fact]
        public void MidExam_Pass_DrawsFromWeekStreamOfExamWeek()
        {
            var catalog = WithMidExamPass();
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);

            ToWeek7(engine, catalog, streams, 1);

            Assert.Contains(new RandomStreamKey(RandomStreamKind.Week, 6, 0), streams.Requests);
        }

        [Fact]
        public void MidExam_Pass_NoCandidate_GainsNothingAndDrawsNothing()
        {
            // 固有育成アイテム（301）だけを抽選に入れる。もう持っているので候補は 0
            var catalog = WithMidExamPass(new[] { 301 });
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);

            var state = ToWeek7(engine, catalog, streams, 1);

            Assert.Equal(new[] { 301 }, state.ProduceItems);
            Assert.DoesNotContain(new RandomStreamKey(RandomStreamKind.Week, 6, 0), streams.Requests);
        }
    }
}
