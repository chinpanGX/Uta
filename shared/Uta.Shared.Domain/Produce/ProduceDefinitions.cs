using System;
using System.Collections.Generic;
using Uta.Shared.Domain.Lesson;

namespace Uta.Shared.Domain.Produce
{
    /// <summary>授業の選択肢 1 つ（produce.md 3.2）。</summary>
    public sealed class ClassOptionDefinition
    {
        internal ClassOptionDefinition(int hpCost, int paramGain, bool givesCard)
        {
            HpCost = hpCost;
            ParamGain = paramGain;
            GivesCard = givesCard;
        }

        public int HpCost { get; }
        public int ParamGain { get; }
        public bool GivesCard { get; }
    }

    /// <summary>おでかけの選択肢 1 つ。</summary>
    public sealed class OutingOptionDefinition
    {
        public OutingOptionDefinition(int ptCost, int hpRecoverPercent, OutingEffect effect)
        {
            PtCost = ptCost;
            HpRecoverPercent = hpRecoverPercent;
            Effect = effect;
        }

        public int PtCost { get; }
        public int HpRecoverPercent { get; }
        public OutingEffect Effect { get; }
    }

    /// <summary>おでかけのイベント。</summary>
    public sealed class OutingEventDefinition
    {
        public OutingEventDefinition(int outingEventId, OutingGroup group, IReadOnlyList<OutingOptionDefinition> options)
        {
            OutingEventId = outingEventId;
            Group = group;
            Options = options;
        }

        public int OutingEventId { get; }
        public OutingGroup Group { get; }

        /// <summary>Order の昇順</summary>
        public IReadOnlyList<OutingOptionDefinition> Options { get; }
    }

    /// <summary>相談の値段と費用。</summary>
    public sealed class ConsultDefinition
    {
        private readonly int cardPtN;
        private readonly int cardPtR;
        private readonly int cardPtSR;
        private readonly int cardPtSSR;
        private readonly int drinkPtFree;
        private readonly int drinkPtPlan;

        public ConsultDefinition(int cardPtN, int cardPtR, int cardPtSR, int cardPtSSR, int drinkPtFree, int drinkPtPlan, int discountPercent, int enhancePt, int removePt, int costStepPt)
        {
            this.cardPtN = cardPtN;
            this.cardPtR = cardPtR;
            this.cardPtSR = cardPtSR;
            this.cardPtSSR = cardPtSSR;
            this.drinkPtFree = drinkPtFree;
            this.drinkPtPlan = drinkPtPlan;
            DiscountPercent = discountPercent;
            EnhancePt = enhancePt;
            RemovePt = removePt;
            CostStepPt = costStepPt;
        }

        public int DiscountPercent { get; }
        public int EnhancePt { get; }
        public int RemovePt { get; }
        public int CostStepPt { get; }

        /// <summary>N・R・SR・SSR のほかは ArgumentOutOfRangeException</summary>
        public int GetCardPt(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.N: return cardPtN;
                case Rarity.R: return cardPtR;
                case Rarity.SR: return cardPtSR;
                case Rarity.SSR: return cardPtSSR;
                default: throw new ArgumentOutOfRangeException(nameof(rarity));
            }
        }

        /// <summary>Free なら DrinkPtFree、ほかは DrinkPtPlan</summary>
        public int GetDrinkPt(Plan plan)
        {
            return plan == Plan.Free ? drinkPtFree : drinkPtPlan;
        }
    }

    /// <summary>シナリオの 1 週。</summary>
    public sealed class WeekDefinition
    {
        internal WeekDefinition(
            int week,
            WeekKind kind,
            int turnsSense,
            int turnsLogic,
            int clearTarget,
            int perfectTarget,
            int examEarlyEndScore,
            int rivalBaseScore,
            IReadOnlyList<ActionKind> actions,
            IReadOnlyList<ClassOptionDefinition> classOptions,
            int supplyMinPt,
            int supplyMaxPt)
        {
            Week = week;
            Kind = kind;
            TurnsSense = turnsSense;
            TurnsLogic = turnsLogic;
            ClearTarget = clearTarget;
            PerfectTarget = perfectTarget;
            ExamEarlyEndScore = examEarlyEndScore;
            RivalBaseScore = rivalBaseScore;
            Actions = actions;
            ClassOptions = classOptions;
            SupplyMinPt = supplyMinPt;
            SupplyMaxPt = supplyMaxPt;
        }

        public int Week { get; }
        public WeekKind Kind { get; }
        public int TurnsSense { get; }
        public int TurnsLogic { get; }
        public int ClearTarget { get; }
        public int PerfectTarget { get; }
        public int ExamEarlyEndScore { get; }
        public int RivalBaseScore { get; }

        /// <summary>行動の枠。Order の昇順</summary>
        public IReadOnlyList<ActionKind> Actions { get; }

        /// <summary>授業の選択肢。Order の昇順</summary>
        public IReadOnlyList<ClassOptionDefinition> ClassOptions { get; }

        /// <summary>支給の育成pt の範囲（両端を含む）。SupplySetting の行が無ければ 0</summary>
        public int SupplyMinPt { get; }

        public int SupplyMaxPt { get; }

        /// <summary>レッスンのターン数。Sense なら TurnsSense、それ以外は TurnsLogic</summary>
        public int GetTurns(Plan plan)
        {
            return plan == Plan.Sense ? TurnsSense : TurnsLogic;
        }
    }

    /// <summary>シナリオ（週構成を含む）。</summary>
    public sealed class ScenarioDefinition
    {
        internal ScenarioDefinition(
            int scenarioId,
            string name,
            Difficulty difficulty,
            int weekCount,
            int paramCap,
            int retryCount,
            int restStartWeek,
            int clearDrinkRatePerTenThousand,
            int lessonClearPt,
            int finishingClearPt,
            IReadOnlyList<WeekDefinition> weeks)
        {
            ScenarioId = scenarioId;
            Name = name;
            Difficulty = difficulty;
            WeekCount = weekCount;
            ParamCap = paramCap;
            RetryCount = retryCount;
            RestStartWeek = restStartWeek;
            ClearDrinkRatePerTenThousand = clearDrinkRatePerTenThousand;
            LessonClearPt = lessonClearPt;
            FinishingClearPt = finishingClearPt;
            Weeks = weeks;
        }

        public int ScenarioId { get; }
        public string Name { get; }
        public Difficulty Difficulty { get; }
        public int WeekCount { get; }
        public int ParamCap { get; }
        public int RetryCount { get; }

        /// <summary>休むを選べる最初の週。1 なら制限なし（produce.md 3.2.2）</summary>
        public int RestStartWeek { get; }

        /// <summary>レッスンのクリア報酬でドリンクが出る率（万分率。produce.md 3.6）</summary>
        public int ClearDrinkRatePerTenThousand { get; }

        /// <summary>レッスンのクリア報酬の育成pt</summary>
        public int LessonClearPt { get; }

        /// <summary>追い込みのクリア報酬の育成pt</summary>
        public int FinishingClearPt { get; }

        /// <summary>週 1 から</summary>
        public IReadOnlyList<WeekDefinition> Weeks { get; }

        /// <summary>1 以上 WeekCount 以下。範囲外は ArgumentOutOfRangeException</summary>
        public WeekDefinition GetWeek(int week)
        {
            if (week < 1 || week > WeekCount || week > Weeks.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(week));
            }

            return Weeks[week - 1];
        }
    }

    /// <summary>審査の順と審査ターン数のパターン（produce.md 5.1）。</summary>
    public sealed class ExamPatternDefinition
    {
        private readonly int[] mid;
        private readonly int[] finalSense;
        private readonly int[] finalLogic;

        internal ExamPatternDefinition(int examPatternId, int firstTurnSecondRatePerTenThousand, int[] mid, int[] finalSense, int[] finalLogic)
        {
            ExamPatternId = examPatternId;
            FirstTurnSecondRatePerTenThousand = firstTurnSecondRatePerTenThousand;
            this.mid = mid;
            this.finalSense = finalSense;
            this.finalLogic = finalLogic;
        }

        public int ExamPatternId { get; }
        public int FirstTurnSecondRatePerTenThousand { get; }

        /// <summary>新しい長さ 3 の配列 {1番, 2番, 3番}。kind が Nothing なら ArgumentOutOfRangeException</summary>
        public int[] GetTurnCounts(ExamKind kind, Plan plan)
        {
            switch (kind)
            {
                case ExamKind.Mid:
                    return (int[])mid.Clone();
                case ExamKind.Final:
                    return (int[])(plan == Plan.Sense ? finalSense : finalLogic).Clone();
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }

    /// <summary>育成アイドル。</summary>
    public sealed class IdolDefinition
    {
        private readonly int[] initialParams;
        private readonly int[] bonusPerThousand;

        internal IdolDefinition(
            int idolId,
            string name,
            Rarity rarity,
            Plan plan,
            RecommendKind recommend,
            int maxHp,
            int examPatternId,
            ParamKind firstParam,
            ParamKind secondParam,
            ParamKind thirdParam,
            int uniqueCardId,
            int uniqueItemId,
            IReadOnlyList<int> recommendCardIds,
            int[] initialParams,
            int[] bonusPerThousand)
        {
            IdolId = idolId;
            Name = name;
            Rarity = rarity;
            Plan = plan;
            Recommend = recommend;
            MaxHp = maxHp;
            ExamPatternId = examPatternId;
            FirstParam = firstParam;
            SecondParam = secondParam;
            ThirdParam = thirdParam;
            UniqueCardId = uniqueCardId;
            UniqueItemId = uniqueItemId;
            RecommendCardIds = recommendCardIds;
            this.initialParams = initialParams;
            this.bonusPerThousand = bonusPerThousand;
        }

        public int IdolId { get; }
        public string Name { get; }
        public Rarity Rarity { get; }
        public Plan Plan { get; }
        public RecommendKind Recommend { get; }
        public int MaxHp { get; }
        public int ExamPatternId { get; }
        public ParamKind FirstParam { get; }
        public ParamKind SecondParam { get; }
        public ParamKind ThirdParam { get; }
        public int UniqueCardId { get; }

        /// <summary>固有育成アイテム</summary>
        public int UniqueItemId { get; }

        /// <summary>おすすめデッキ。Order の昇順</summary>
        public IReadOnlyList<int> RecommendCardIds { get; }

        /// <summary>Nothing は ArgumentOutOfRangeException</summary>
        public int GetInitialParam(ParamKind kind)
        {
            return initialParams[ProduceParams.ToIndex(kind)];
        }

        /// <summary>Nothing は ArgumentOutOfRangeException</summary>
        public int GetBonusPerThousand(ParamKind kind)
        {
            return bonusPerThousand[ProduceParams.ToIndex(kind)];
        }

        /// <summary>審査の順。1 → FirstParam、2 → SecondParam、3 → ThirdParam。それ以外は ArgumentOutOfRangeException</summary>
        public ParamKind GetExamParam(int rank)
        {
            switch (rank)
            {
                case 1:
                    return FirstParam;
                case 2:
                    return SecondParam;
                case 3:
                    return ThirdParam;
                default:
                    throw new ArgumentOutOfRangeException(nameof(rank));
            }
        }
    }

    /// <summary>サポートカードの特技 1 つ（idol-support.md 2.3）。</summary>
    public sealed class SupportAbilityDefinition
    {
        internal SupportAbilityDefinition(SupportAbilityKind kind, ParamKind param, int valueAtLv1, int valueAtMax)
        {
            Kind = kind;
            Param = param;
            ValueAtLv1 = valueAtLv1;
            ValueAtMax = valueAtMax;
        }

        public SupportAbilityKind Kind { get; }
        public ParamKind Param { get; }
        public int ValueAtLv1 { get; }
        public int ValueAtMax { get; }
    }

    /// <summary>サポートカード。</summary>
    public sealed class SupportCardDefinition
    {
        internal SupportCardDefinition(
            int supportCardId,
            string name,
            Rarity rarity,
            SupportType type,
            Plan plan,
            IReadOnlyList<SupportAbilityDefinition> abilities,
            int maxLevelAtFullLimitBreak)
        {
            SupportCardId = supportCardId;
            Name = name;
            Rarity = rarity;
            Type = type;
            Plan = plan;
            Abilities = abilities;
            MaxLevelAtFullLimitBreak = maxLevelAtFullLimitBreak;
        }

        public int SupportCardId { get; }
        public string Name { get; }
        public Rarity Rarity { get; }
        public SupportType Type { get; }
        public Plan Plan { get; }

        /// <summary>特技。Order の昇順</summary>
        public IReadOnlyList<SupportAbilityDefinition> Abilities { get; }

        /// <summary>同じレアの SupportLevelCap の LimitBreak = 4 の MaxLevel</summary>
        public int MaxLevelAtFullLimitBreak { get; }
    }

    /// <summary>ドリンク（produce.md 3.6）。</summary>
    public sealed class DrinkDefinition
    {
        internal DrinkDefinition(int drinkId, Plan plan, IReadOnlyList<EffectDef> effects)
        {
            DrinkId = drinkId;
            Plan = plan;
            Effects = effects;
        }

        public int DrinkId { get; }

        /// <summary>Free は全プラン共通</summary>
        public Plan Plan { get; }

        public IReadOnlyList<EffectDef> Effects { get; }
    }

    /// <summary>育成アイテム（produce.md 3.7）。</summary>
    public sealed class ProduceItemDefinition
    {
        internal ProduceItemDefinition(
            int produceItemId,
            Plan plan,
            PersistentTrigger trigger,
            IReadOnlyList<ConditionDef> conditions,
            IReadOnlyList<EffectDef> effects,
            int limitPerLesson,
            bool inExamPool)
        {
            ProduceItemId = produceItemId;
            Plan = plan;
            Trigger = trigger;
            Conditions = conditions;
            Effects = effects;
            LimitPerLesson = limitPerLesson;
            InExamPool = inExamPool;
        }

        public int ProduceItemId { get; }

        /// <summary>Free は全プラン共通</summary>
        public Plan Plan { get; }

        public PersistentTrigger Trigger { get; }

        /// <summary>発動条件。空なら条件なし</summary>
        public IReadOnlyList<ConditionDef> Conditions { get; }

        public IReadOnlyList<EffectDef> Effects { get; }

        /// <summary>レッスン内で発動できる回数。0 は制限なし</summary>
        public int LimitPerLesson { get; }

        /// <summary>中間試験の合格の抽選に入るか。固有育成アイテムは偽</summary>
        public bool InExamPool { get; }
    }
}
