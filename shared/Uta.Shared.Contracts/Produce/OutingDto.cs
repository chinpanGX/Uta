using MessagePack;

namespace Uta.Shared.Contracts.Produce
{
    [MessagePackObject]
    public sealed class OutingDto
    {
        [SerializationConstructor]
        public OutingDto(int outingEventMasterId, OutingOptionDto[] options)
        {
            OutingEventMasterId = outingEventMasterId;
            Options = options;
        }

        [Key(0)]
        public int OutingEventMasterId { get; }

        [Key(1)]
        public OutingOptionDto[] Options { get; }
    }
}
