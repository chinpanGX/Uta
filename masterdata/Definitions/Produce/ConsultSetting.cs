using MasterMemory;
using MessagePack;

namespace Uta.MasterData
{
    [MemoryTable("consultSetting"), MessagePackObject(true)]
    public class ConsultSetting : IValidatable<ConsultSetting>
    {
        [PrimaryKey]
        public int Id { get; init; }

        public int CardPtN { get; init; }

        public int CardPtR { get; init; }

        public int CardPtSR { get; init; }

        public int CardPtSSR { get; init; }

        public int DrinkPtFree { get; init; }

        public int DrinkPtPlan { get; init; }

        public int DiscountPercent { get; init; }

        public int EnhancePt { get; init; }

        public int RemovePt { get; init; }

        public int CostStepPt { get; init; }

        void IValidatable<ConsultSetting>.Validate(IValidator<ConsultSetting> validator)
        {
            validator.Validate(x => x.Id == 1, "consultSetting: Id が 1 でない");
            validator.Validate(x => x.DiscountPercent >= 0 && x.DiscountPercent <= 100, "consultSetting: DiscountPercent が 0〜100 の外");
            validator.Validate(x => x.CardPtN >= 0, "consultSetting: CardPtN が負");
            validator.Validate(x => x.CardPtR >= 0, "consultSetting: CardPtR が負");
            validator.Validate(x => x.CardPtSR >= 0, "consultSetting: CardPtSR が負");
            validator.Validate(x => x.CardPtSSR >= 0, "consultSetting: CardPtSSR が負");
            validator.Validate(x => x.DrinkPtFree >= 0, "consultSetting: DrinkPtFree が負");
            validator.Validate(x => x.DrinkPtPlan >= 0, "consultSetting: DrinkPtPlan が負");
            validator.Validate(x => x.EnhancePt >= 0, "consultSetting: EnhancePt が負");
            validator.Validate(x => x.RemovePt >= 0, "consultSetting: RemovePt が負");
            validator.Validate(x => x.CostStepPt >= 0, "consultSetting: CostStepPt が負");
        }
    }
}
