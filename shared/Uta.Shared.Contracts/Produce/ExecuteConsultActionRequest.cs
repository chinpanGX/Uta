using MessagePack;

namespace Uta.Shared.Contracts.Produce
{
    [MessagePackObject]
    public sealed class ExecuteConsultActionRequest
    {
        [SerializationConstructor]
        public ExecuteConsultActionRequest(int operationNumber, ConsultActionKind kind, int itemIndex, int cardInstanceId)
        {
            OperationNumber = operationNumber;
            Kind = kind;
            ItemIndex = itemIndex;
            CardInstanceId = cardInstanceId;
        }

        [Key(0)]
        public int OperationNumber { get; }

        [Key(1)]
        public ConsultActionKind Kind { get; }

        [Key(2)]
        public int ItemIndex { get; }

        [Key(3)]
        public int CardInstanceId { get; }
    }
}
