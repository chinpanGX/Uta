using MessagePack;

namespace Uta.Shared.Contracts.Produce
{
    [MessagePackObject]
    public sealed class DiscardDrinkRequest
    {
        [SerializationConstructor]
        public DiscardDrinkRequest(int operationNumber, int slotIndex)
        {
            OperationNumber = operationNumber;
            SlotIndex = slotIndex;
        }

        [Key(0)]
        public int OperationNumber { get; }

        /// <summary>ドリンクの枠番号（0 から）。ProducePhase.DrinkOrganize の間は、3 が受け取ろうとしたドリンクを指す</summary>
        [Key(1)]
        public int SlotIndex { get; }
    }
}
