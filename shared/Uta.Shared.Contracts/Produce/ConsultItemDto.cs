using MessagePack;

namespace Uta.Shared.Contracts.Produce
{
    [MessagePackObject]
    public sealed class ConsultItemDto
    {
        [SerializationConstructor]
        public ConsultItemDto(int index, bool isDrink, int masterId, int price, bool discounted, bool sold, bool selectable)
        {
            Index = index;
            IsDrink = isDrink;
            MasterId = masterId;
            Price = price;
            Discounted = discounted;
            Sold = sold;
            Selectable = selectable;
        }

        [Key(0)]
        public int Index { get; }

        [Key(1)]
        public bool IsDrink { get; }

        [Key(2)]
        public int MasterId { get; }

        [Key(3)]
        public int Price { get; }

        [Key(4)]
        public bool Discounted { get; }

        [Key(5)]
        public bool Sold { get; }

        [Key(6)]
        public bool Selectable { get; }
    }
}
