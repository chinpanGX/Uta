using NUnit.Framework;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class WeekDtoFactoryTests
    {
        private static WeekDtoFactory Build()
        {
            var db = TestMasterData.Build(b =>
            {
                b.Append(new[]
                {
                    new Uta.MasterData.Scenario { ScenarioId = 1, Name = "テスト", Difficulty = Uta.MasterData.Difficulty.Beginner, WeekCount = 3, ParamCap = 1000, RetryCount = 1 },
                });
                b.Append(new[]
                {
                    new Uta.MasterData.ScenarioWeek { ScenarioId = 1, Week = 1, Kind = Uta.MasterData.WeekKind.Action },
                    new Uta.MasterData.ScenarioWeek { ScenarioId = 1, Week = 2, Kind = Uta.MasterData.WeekKind.Finishing, TurnsSense = 1, TurnsLogic = 1, ClearTarget = 1, PerfectTarget = 1 },
                    new Uta.MasterData.ScenarioWeek { ScenarioId = 1, Week = 3, Kind = Uta.MasterData.WeekKind.FinalExam, RivalBaseScore = 1 },
                });
            });
            return new WeekDtoFactory(db);
        }

        [Test]
        public void Create_ShowsHeaderStatusAndActions()
        {
            var state = TestProduce.StateResult(week: 1, weekActions: new[] { new ProduceWeekAction(0, WeekChoiceKind.Lesson, true) });

            var dto = Build().Create(state);

            Assert.AreEqual("週 1 / 3", dto.WeekText);
            Assert.AreEqual("最終試験まで 2 週", dto.NextExamText);
            CollectionAssert.AreEqual(new[] { "歌唱 100 / 1000", "律動 100 / 1000", "表現 100 / 1000", "体力 30 / 30", "再挑戦 残り 1" }, dto.StatusLines);
            Assert.AreEqual(1, dto.Actions.Count);
            Assert.AreEqual(0, dto.Actions[0].SlotIndex);
            Assert.AreEqual("レッスン", dto.Actions[0].Label);
            Assert.IsTrue(dto.Actions[0].Enabled);
        }

        [Test]
        public void Create_FinishingWeek_LabelsFinishingLesson()
        {
            var state = TestProduce.StateResult(week: 2, weekActions: new[] { new ProduceWeekAction(0, WeekChoiceKind.Lesson, true) });

            var dto = Build().Create(state);

            Assert.AreEqual("仕上げレッスン", dto.Actions[0].Label);
            Assert.AreEqual("最終試験まで 1 週", dto.NextExamText);
        }

        [Test]
        public void ChangeText_ReturnsJoinedOrEmpty()
        {
            var prev = TestProduce.StateResult(singing: 100, hp: 30);
            var cur = TestProduce.StateResult(singing: 140, hp: 22);
            var factory = Build();

            Assert.AreEqual("歌唱 +40\n体力 -8", factory.ChangeText(prev, cur));
            Assert.AreEqual("", factory.ChangeText(prev, prev));
        }

        [Test]
        public void Create_LabelsAllKinds()
        {
            var state = TestProduce.StateResult(weekActions: new[]
            {
                new ProduceWeekAction(0, WeekChoiceKind.Class, true),
                new ProduceWeekAction(1, WeekChoiceKind.Supply, true),
                new ProduceWeekAction(2, WeekChoiceKind.Rest, false),
            });

            var dto = Build().Create(state);

            Assert.AreEqual("授業", dto.Actions[0].Label);
            Assert.AreEqual("支給", dto.Actions[1].Label);
            Assert.AreEqual("休む", dto.Actions[2].Label);
            Assert.IsTrue(dto.Actions[0].Enabled);
            Assert.IsTrue(dto.Actions[1].Enabled);
            Assert.IsFalse(dto.Actions[2].Enabled);
        }
    }
}
