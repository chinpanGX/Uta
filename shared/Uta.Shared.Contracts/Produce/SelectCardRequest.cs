using MessagePack;

namespace Uta.Shared.Contracts.Produce
{
    [MessagePackObject]
    public sealed class SelectCardRequest
    {
        [SerializationConstructor]
        public SelectCardRequest(int operationNumber, int cardInstanceId)
        {
            OperationNumber = operationNumber;
            CardInstanceId = cardInstanceId;
        }

        [Key(0)]
        public int OperationNumber { get; }

        /// <summary>0 は「選ばない」</summary>
        [Key(1)]
        public int CardInstanceId { get; }
    }
}
