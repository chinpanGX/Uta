using MasterMemory;
using MasterMemory.Addons;
using MessagePack;

namespace Uta.MasterData
{
    [MemoryTable("produceItem"), MessagePackObject(true)]
    public class ProduceItem : IValidatable<ProduceItem>
    {
        [PrimaryKey]
        public int ProduceItemId { get; init; }

        [Unique]
        public string Name { get; init; } = "";

        public Plan Plan { get; init; }

        public PersistentTrigger Trigger { get; init; }

        [Exists(typeof(Condition), nameof(Condition.ConditionGroupId), AllowEmpty = true)]
        public int ConditionGroupId { get; init; }

        [Exists(typeof(Effect), nameof(Effect.EffectGroupId))]
        public int EffectGroupId { get; init; }

        public int LimitPerLesson { get; init; }

        public bool InExamPool { get; init; }

        public string Description { get; init; } = "";

        void IValidatable<ProduceItem>.Validate(IValidator<ProduceItem> validator)
        {
            validator.Validate(x => !string.IsNullOrWhiteSpace(x.Name), "produceItem: Name が空");
            validator.Validate(x => x.Plan != Plan.Nothing, "produceItem: Plan が Nothing");
            validator.Validate(
                x => x.Trigger != PersistentTrigger.Nothing && x.Trigger != PersistentTrigger.EveryNTurns,
                "produceItem: Trigger が Nothing か EveryNTurns");
            validator.Validate(x => x.EffectGroupId != 0, "produceItem: EffectGroupId が 0");
            validator.Validate(x => x.LimitPerLesson >= 0, "produceItem: LimitPerLesson が負");
            validator.Validate(x => !string.IsNullOrWhiteSpace(x.Description), "produceItem: Description が空");
        }
    }
}
