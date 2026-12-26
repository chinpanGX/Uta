using MessagePack;
using Uta.Shared.Domain.Produce;

namespace Uta.Shared.Contracts.Produce
{
    [MessagePackObject]
    public sealed class CardSelectDto
    {
        [SerializationConstructor]
        public CardSelectDto(OutingEffect effect, int[] instanceIds)
        {
            Effect = effect;
            InstanceIds = instanceIds;
        }

        [Key(0)]
        public OutingEffect Effect { get; }

        [Key(1)]
        public int[] InstanceIds { get; }
    }
}
