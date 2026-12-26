using MasterMemory;
using MasterMemory.Addons;
using MessagePack;

namespace Uta.MasterData
{
    [MemoryTable("outingEvent"), MessagePackObject(true)]
    public class OutingEvent : IValidatable<OutingEvent>
    {
        [PrimaryKey]
        public int OutingEventId { get; init; }

        [Unique]
        public string Name { get; init; } = "";

        public OutingGroup Group { get; init; }

        void IValidatable<OutingEvent>.Validate(IValidator<OutingEvent> validator)
        {
            validator.Validate(x => !string.IsNullOrWhiteSpace(x.Name), "outingEvent: Name が空");
            validator.Validate(x => x.Group != OutingGroup.Nothing, "outingEvent: Group が Nothing");
        }
    }
}
