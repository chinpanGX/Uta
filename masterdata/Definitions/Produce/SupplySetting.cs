using MasterMemory;
using MasterMemory.Addons;
using MessagePack;

namespace Uta.MasterData
{
    [MemoryTable("supplySetting"), MessagePackObject(true)]
    public class SupplySetting : IValidatable<SupplySetting>
    {
        [PrimaryKey(keyOrder: 0)]
        [Exists(typeof(Scenario), nameof(Scenario.ScenarioId))]
        public int ScenarioId { get; init; }

        [PrimaryKey(keyOrder: 1)]
        public int Week { get; init; }

        public int MinPt { get; init; }

        public int MaxPt { get; init; }

        void IValidatable<SupplySetting>.Validate(IValidator<SupplySetting> validator)
        {
            validator.Validate(x => x.Week >= 1, "supplySetting: Week が 1 未満");
            validator.Validate(x => x.MinPt >= 0, "supplySetting: MinPt が負");
            validator.Validate(x => x.MaxPt >= x.MinPt, "supplySetting: MaxPt が MinPt 未満");
        }
    }
}
