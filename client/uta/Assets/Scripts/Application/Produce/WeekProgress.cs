using System;
using System.Collections.Generic;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Application.Produce
{
    /// <summary>週の進み具合（状態を持たない）。</summary>
    public static class WeekProgress
    {
        /// <summary>
        /// Week >= week で Kind が MidExam か FinalExam の行のうち Week が最小のものの (種類, その Week - week)。無ければ (Nothing, 0)。
        /// scenarioWeeks が null なら ArgumentNullException。
        /// </summary>
        public static (WeekKind kind, int weeksLeft) NextExam(IReadOnlyList<Uta.MasterData.ScenarioWeek> scenarioWeeks, int week)
        {
            if (scenarioWeeks == null)
            {
                throw new ArgumentNullException(nameof(scenarioWeeks));
            }

            Uta.MasterData.ScenarioWeek best = null;
            foreach (var row in scenarioWeeks)
            {
                if (row.Week < week)
                {
                    continue;
                }

                if (row.Kind != Uta.MasterData.WeekKind.MidExam && row.Kind != Uta.MasterData.WeekKind.FinalExam)
                {
                    continue;
                }

                if (best == null || row.Week < best.Week)
                {
                    best = row;
                }
            }

            if (best == null)
            {
                return (WeekKind.Nothing, 0);
            }

            return ((WeekKind)(int)best.Kind, best.Week - week);
        }
    }
}
