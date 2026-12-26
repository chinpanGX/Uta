using MessagePack;

namespace Uta.Shared.Contracts.Produce
{
    [MessagePackObject]
    public sealed class ConsultDto
    {
        [SerializationConstructor]
        public ConsultDto(ConsultItemDto[] items, int enhanceCost, int removeCost, bool enhanceUsed, bool removeUsed, int[] enhanceableInstanceIds, int[] removableInstanceIds)
        {
            Items = items;
            EnhanceCost = enhanceCost;
            RemoveCost = removeCost;
            EnhanceUsed = enhanceUsed;
            RemoveUsed = removeUsed;
            EnhanceableInstanceIds = enhanceableInstanceIds;
            RemovableInstanceIds = removableInstanceIds;
        }

        [Key(0)]
        public ConsultItemDto[] Items { get; }

        [Key(1)]
        public int EnhanceCost { get; }

        [Key(2)]
        public int RemoveCost { get; }

        [Key(3)]
        public bool EnhanceUsed { get; }

        [Key(4)]
        public bool RemoveUsed { get; }

        [Key(5)]
        public int[] EnhanceableInstanceIds { get; }

        [Key(6)]
        public int[] RemovableInstanceIds { get; }
    }
}
