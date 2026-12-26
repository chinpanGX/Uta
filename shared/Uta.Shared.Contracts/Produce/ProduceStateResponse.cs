using MessagePack;
using Uta.Shared.Contracts.Common;
using Uta.Shared.Domain.Produce;
using VolTech.Server.Abstractions;

namespace Uta.Shared.Contracts.Produce
{
    [MessagePackObject]
    public sealed class ProduceStateResponse : IApiResponse<AppCommonDto>
    {
        [SerializationConstructor]
        public ProduceStateResponse(int operationNumber, ProducePhase phase, int scenarioMasterId, int idolMasterId, int week, int singing, int rhythm, int expression, int hp, int maxHp, int examRetryLeft, DeckCardDto[] deck, WeekActionDto[] weekActions, ClassOptionDto[] classOptions, int[] cardChoiceMasterIds, LessonDto lesson, ExamResultDto examResult, ProduceResultResponse result, int[] drinkMasterIds, int pendingDrinkMasterId, int[] produceItemMasterIds, int producePt, OutingDto outing, ConsultDto consult, CardSelectDto cardSelect)
        {
            OperationNumber = operationNumber;
            Phase = phase;
            ScenarioMasterId = scenarioMasterId;
            IdolMasterId = idolMasterId;
            Week = week;
            Singing = singing;
            Rhythm = rhythm;
            Expression = expression;
            Hp = hp;
            MaxHp = maxHp;
            ExamRetryLeft = examRetryLeft;
            Deck = deck;
            WeekActions = weekActions;
            ClassOptions = classOptions;
            CardChoiceMasterIds = cardChoiceMasterIds;
            Lesson = lesson;
            ExamResult = examResult;
            Result = result;
            DrinkMasterIds = drinkMasterIds;
            PendingDrinkMasterId = pendingDrinkMasterId;
            ProduceItemMasterIds = produceItemMasterIds;
            ProducePt = producePt;
            Outing = outing;
            Consult = consult;
            CardSelect = cardSelect;
        }

        [Key(0)]
        public int OperationNumber { get; }

        [Key(1)]
        public ProducePhase Phase { get; }

        [Key(2)]
        public int ScenarioMasterId { get; }

        [Key(3)]
        public int IdolMasterId { get; }

        [Key(4)]
        public int Week { get; }

        [Key(5)]
        public int Singing { get; }

        [Key(6)]
        public int Rhythm { get; }

        [Key(7)]
        public int Expression { get; }

        [Key(8)]
        public int Hp { get; }

        [Key(9)]
        public int MaxHp { get; }

        [Key(10)]
        public int ExamRetryLeft { get; }

        [Key(11)]
        public DeckCardDto[] Deck { get; }

        [Key(12)]
        public WeekActionDto[] WeekActions { get; }

        [Key(13)]
        public ClassOptionDto[] ClassOptions { get; }

        /// <summary>Phase が CardOffer のときだけ値あり</summary>
        [Key(14)]
        public int[] CardChoiceMasterIds { get; }

        [Key(15)]
        public LessonDto Lesson { get; }

        [Key(16)]
        public ExamResultDto ExamResult { get; }

        [Key(17)]
        public ProduceResultResponse Result { get; }

        /// <summary>持っているドリンク。添字が枠番号</summary>
        [Key(18)]
        public int[] DrinkMasterIds { get; }

        /// <summary>受け取ろうとした 4 つ目のドリンク。無ければ 0</summary>
        [Key(19)]
        public int PendingDrinkMasterId { get; }

        /// <summary>持っている育成アイテム（入手順）</summary>
        [Key(20)]
        public int[] ProduceItemMasterIds { get; }

        [Key(21)]
        public int ProducePt { get; }

        /// <summary>Phase が WeekSelect で、おでかけがある週だけ値あり</summary>
        [Key(22)]
        public OutingDto Outing { get; }

        /// <summary>Phase が Consult のときだけ値あり</summary>
        [Key(23)]
        public ConsultDto Consult { get; }

        /// <summary>Phase が CardSelect のときだけ値あり</summary>
        [Key(24)]
        public CardSelectDto CardSelect { get; }

        /// <summary>共通レスポンス項目。基盤が入れる。</summary>
        [Key(25)]
        public AppCommonDto Common { get; set; }
    }
}
