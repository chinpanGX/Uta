using MasterMemory;
using MasterMemory.Addons;
using MessagePack;

namespace Uta.MasterData
{
    [MemoryTable("idol"), MessagePackObject(true)]
    public class Idol : IValidatable<Idol>
    {
        [PrimaryKey]
        public int IdolId { get; init; }

        public string Name { get; init; } = "";

        public Rarity Rarity { get; init; }

        public Plan Plan { get; init; }

        public RecommendKind Recommend { get; init; }

        public int MaxHp { get; init; }

        public int InitialSinging { get; init; }

        public int InitialRhythm { get; init; }

        public int InitialExpression { get; init; }

        public int BonusSingingPerThousand { get; init; }

        public int BonusRhythmPerThousand { get; init; }

        public int BonusExpressionPerThousand { get; init; }

        [Exists(typeof(ExamPattern), nameof(ExamPattern.ExamPatternId))]
        public int ExamPatternId { get; init; }

        public ParamKind FirstParam { get; init; }

        public ParamKind SecondParam { get; init; }

        public ParamKind ThirdParam { get; init; }

        [Exists(typeof(Card), nameof(Card.CardId))]
        public int UniqueCardId { get; init; }

        [Exists(typeof(ProduceItem), nameof(ProduceItem.ProduceItemId))]
        public int UniqueItemId { get; init; }

        void IValidatable<Idol>.Validate(IValidator<Idol> validator)
        {
            validator.Validate(
                x => x.Rarity == Rarity.R || x.Rarity == Rarity.SR || x.Rarity == Rarity.SSR,
                "idol: Rarity が R・SR・SSR でない");
            validator.Validate(x => x.Plan == Plan.Sense || x.Plan == Plan.Logic, "idol: Plan が Sense でも Logic でもない");
            validator.Validate(
                x => (x.Plan == Plan.Sense && (x.Recommend == RecommendKind.GoodCondition || x.Recommend == RecommendKind.Focus))
                    || (x.Plan == Plan.Logic && (x.Recommend == RecommendKind.Impression || x.Recommend == RecommendKind.Motivation)),
                "idol: Recommend が Nothing か、Plan と合わない");
            validator.Validate(x => x.MaxHp >= 1, "idol: MaxHp が 1 未満");
            validator.Validate(x => x.UniqueItemId != 0, "idol: UniqueItemId が 0");
            validator.Validate(
                x => x.InitialSinging >= 0 && x.InitialRhythm >= 0 && x.InitialExpression >= 0
                    && x.BonusSingingPerThousand >= 0 && x.BonusRhythmPerThousand >= 0 && x.BonusExpressionPerThousand >= 0,
                "idol: 初期パラメータかボーナスが負");
            validator.Validate(
                x => x.FirstParam != ParamKind.Nothing && x.SecondParam != ParamKind.Nothing && x.ThirdParam != ParamKind.Nothing
                    && x.FirstParam != x.SecondParam && x.FirstParam != x.ThirdParam && x.SecondParam != x.ThirdParam,
                "idol: FirstParam・SecondParam・ThirdParam が Nothing か、互いに異ならない");
        }
    }
}
