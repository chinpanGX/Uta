using MessagePack;
using Uta.Shared.Domain.Produce;

namespace Uta.Shared.Contracts.Produce
{
    [MessagePackObject]
    public sealed class OutingOptionDto
    {
        [SerializationConstructor]
        public OutingOptionDto(int index, int ptCost, int hpRecoverPercent, OutingEffect effect, bool selectable)
        {
            Index = index;
            PtCost = ptCost;
            HpRecoverPercent = hpRecoverPercent;
            Effect = effect;
            Selectable = selectable;
        }

        [Key(0)]
        public int Index { get; }

        [Key(1)]
        public int PtCost { get; }

        [Key(2)]
        public int HpRecoverPercent { get; }

        [Key(3)]
        public OutingEffect Effect { get; }

        [Key(4)]
        public bool Selectable { get; }
    }
}
