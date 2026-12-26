using MasterMemory;
using MessagePack;

namespace Uta.MasterData
{
    [MemoryTable("scenario"), MessagePackObject(true)]
    public class Scenario : IValidatable<Scenario>
    {
        [PrimaryKey]
        public int ScenarioId { get; init; }

        public string Name { get; init; } = "";

        public Difficulty Difficulty { get; init; }

        public int WeekCount { get; init; }

        public int ParamCap { get; init; }

        public int RetryCount { get; init; }

        public int RestStartWeek { get; init; }

        public int ClearDrinkRatePerTenThousand { get; init; }

        public int LessonClearPt { get; init; }

        public int FinishingClearPt { get; init; }

        void IValidatable<Scenario>.Validate(IValidator<Scenario> validator)
        {
            validator.Validate(x => x.Difficulty != Difficulty.Nothing, "scenario: Difficulty が Nothing");
            validator.Validate(x => x.WeekCount >= 1, "scenario: WeekCount が 1 未満");
            validator.Validate(x => x.ParamCap >= 1, "scenario: ParamCap が 1 未満");
            validator.Validate(x => x.RetryCount >= 0, "scenario: RetryCount が負");
            validator.Validate(x => x.RestStartWeek >= 1, "scenario: RestStartWeek が 1 未満");
            validator.Validate(
                x => x.ClearDrinkRatePerTenThousand >= 0 && x.ClearDrinkRatePerTenThousand <= 10000,
                "scenario: ClearDrinkRatePerTenThousand が 0〜10000 の外");
            validator.Validate(x => x.LessonClearPt >= 0, "scenario: LessonClearPt が負");
            validator.Validate(x => x.FinishingClearPt >= 0, "scenario: FinishingClearPt が負");
        }
    }
}
