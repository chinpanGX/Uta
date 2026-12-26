using MasterMemory;
using MasterMemory.Addons;
using MessagePack;

namespace Uta.MasterData
{
    [MemoryTable("outingOption"), MessagePackObject(true)]
    public class OutingOption : IValidatable<OutingOption>
    {
        [PrimaryKey(keyOrder: 0)]
        [Exists(typeof(OutingEvent), nameof(OutingEvent.OutingEventId))]
        public int OutingEventId { get; init; }

        [PrimaryKey(keyOrder: 1)]
        public int Order { get; init; }

        public int PtCost { get; init; }

        public int HpRecoverPercent { get; init; }

        public OutingEffect Effect { get; init; }

        void IValidatable<OutingOption>.Validate(IValidator<OutingOption> validator)
        {
            validator.Validate(x => x.Order >= 1, "outingOption: Order が 1 未満");
            validator.Validate(x => x.PtCost >= 0, "outingOption: PtCost が負");
            validator.Validate(x => x.HpRecoverPercent >= 0 && x.HpRecoverPercent <= 100, "outingOption: HpRecoverPercent が 0〜100 の外");
        }
    }
}
