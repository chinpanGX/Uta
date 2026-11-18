using NUnit.Framework;
using Uta.Client.Application.Produce;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class WeekProgressTests
    {
        private static Uta.MasterData.ScenarioWeek Week(int week, Uta.MasterData.WeekKind kind)
        {
            return new Uta.MasterData.ScenarioWeek { ScenarioId = 1, Week = week, Kind = kind };
        }

        private static Uta.MasterData.ScenarioWeek[] DefaultWeeks()
        {
            return new[]
            {
                Week(1, Uta.MasterData.WeekKind.Action),
                Week(2, Uta.MasterData.WeekKind.Finishing),
                Week(3, Uta.MasterData.WeekKind.FinalExam),
            };
        }

        [Test]
        public void NextExam_BeforeExam_ReturnsKindAndWeeks()
        {
            Assert.AreEqual((WeekKind.FinalExam, 2), WeekProgress.NextExam(DefaultWeeks(), 1));
        }

        [Test]
        public void NextExam_OnExamWeek_ReturnsZero()
        {
            Assert.AreEqual((WeekKind.FinalExam, 0), WeekProgress.NextExam(DefaultWeeks(), 3));
        }

        [Test]
        public void NextExam_AfterAll_ReturnsNothing()
        {
            Assert.AreEqual((WeekKind.Nothing, 0), WeekProgress.NextExam(DefaultWeeks(), 4));
        }

        [Test]
        public void NextExam_PicksEarliestExam()
        {
            var weeks = new[]
            {
                Week(3, Uta.MasterData.WeekKind.FinalExam),
                Week(2, Uta.MasterData.WeekKind.MidExam),
                Week(1, Uta.MasterData.WeekKind.Action),
            };

            Assert.AreEqual((WeekKind.MidExam, 1), WeekProgress.NextExam(weeks, 1));
        }
    }
}
