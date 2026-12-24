using MasterMemory;
using MasterMemory.Addons;
using MessagePack;

namespace Uta.MasterData
{
    [MemoryTable("drink"), MessagePackObject(true)]
    public class Drink : IValidatable<Drink>
    {
        [PrimaryKey]
        public int DrinkId { get; init; }

        [Unique]
        public string Name { get; init; } = "";

        public Plan Plan { get; init; }

        [Exists(typeof(Effect), nameof(Effect.EffectGroupId))]
        public int EffectGroupId { get; init; }

        public string Description { get; init; } = "";

        void IValidatable<Drink>.Validate(IValidator<Drink> validator)
        {
            validator.Validate(x => !string.IsNullOrWhiteSpace(x.Name), "drink: Name が空");
            validator.Validate(x => x.Plan != Plan.Nothing, "drink: Plan が Nothing");
            validator.Validate(x => x.EffectGroupId != 0, "drink: EffectGroupId が 0");
            validator.Validate(x => !string.IsNullOrWhiteSpace(x.Description), "drink: Description が空");
        }
    }
}
