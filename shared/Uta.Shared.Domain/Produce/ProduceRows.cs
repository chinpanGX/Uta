using Uta.Shared.Domain.Lesson;

namespace Uta.Shared.Domain.Produce
{
    // マスタの行と同じ列を持つ、Domain の行の型。各側の Infrastructure がマスタの値をそのまま詰めて ProduceCatalog.Create に渡す。
    // コンストラクタの引数は CSV の列の順。コンストラクタでは検査しない（検査は ProduceCatalog.Create）。

    /// <summary>scenario テーブルの 1 行。</summary>
    public readonly struct ScenarioRow
    {
        public ScenarioRow(int scenarioId, string name, Difficulty difficulty, int weekCount, int paramCap, int retryCount, int restStartWeek, int clearDrinkRatePerTenThousand, int lessonClearPt, int finishingClearPt)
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
        }

        public int ScenarioId { get; }
        public string Name { get; }
        public Difficulty Difficulty { get; }
        public int WeekCount { get; }
        public int ParamCap { get; }
        public int RetryCount { get; }
        public int RestStartWeek { get; }
        public int ClearDrinkRatePerTenThousand { get; }
        public int LessonClearPt { get; }
        public int FinishingClearPt { get; }
    }

    /// <summary>scenarioWeek テーブルの 1 行。</summary>
    public readonly struct ScenarioWeekRow
    {
        public ScenarioWeekRow(int scenarioId, int week, WeekKind kind, int turnsSense, int turnsLogic, int clearTarget, int perfectTarget, int examEarlyEndScore, int rivalBaseScore)
        {
            ScenarioId = scenarioId;
            Week = week;
            Kind = kind;
            TurnsSense = turnsSense;
            TurnsLogic = turnsLogic;
            ClearTarget = clearTarget;
            PerfectTarget = perfectTarget;
            ExamEarlyEndScore = examEarlyEndScore;
            RivalBaseScore = rivalBaseScore;
        }

        public int ScenarioId { get; }
        public int Week { get; }
        public WeekKind Kind { get; }
        public int TurnsSense { get; }
        public int TurnsLogic { get; }
        public int ClearTarget { get; }
        public int PerfectTarget { get; }
        public int ExamEarlyEndScore { get; }
        public int RivalBaseScore { get; }
    }

    /// <summary>weekActionSlot テーブルの 1 行。</summary>
    public readonly struct WeekActionSlotRow
    {
        public WeekActionSlotRow(int scenarioId, int week, int order, ActionKind kind)
        {
            ScenarioId = scenarioId;
            Week = week;
            Order = order;
            Kind = kind;
        }

        public int ScenarioId { get; }
        public int Week { get; }
        public int Order { get; }
        public ActionKind Kind { get; }
    }

    /// <summary>classOption テーブルの 1 行。</summary>
    public readonly struct ClassOptionRow
    {
        public ClassOptionRow(int scenarioId, int week, int order, int hpCost, int paramGain, bool givesCard)
        {
            ScenarioId = scenarioId;
            Week = week;
            Order = order;
            HpCost = hpCost;
            ParamGain = paramGain;
            GivesCard = givesCard;
        }

        public int ScenarioId { get; }
        public int Week { get; }
        public int Order { get; }
        public int HpCost { get; }
        public int ParamGain { get; }
        public bool GivesCard { get; }
    }

    /// <summary>examPattern テーブルの 1 行。</summary>
    public readonly struct ExamPatternRow
    {
        public ExamPatternRow(int examPatternId, int firstPercent, int secondPercent, int thirdPercent, int midFirstTurns, int midSecondTurns, int midThirdTurns, int finalSenseFirstTurns, int finalSenseSecondTurns, int finalSenseThirdTurns, int finalLogicFirstTurns, int finalLogicSecondTurns, int finalLogicThirdTurns, int firstTurnSecondRatePerTenThousand)
        {
            ExamPatternId = examPatternId;
            FirstPercent = firstPercent;
            SecondPercent = secondPercent;
            ThirdPercent = thirdPercent;
            MidFirstTurns = midFirstTurns;
            MidSecondTurns = midSecondTurns;
            MidThirdTurns = midThirdTurns;
            FinalSenseFirstTurns = finalSenseFirstTurns;
            FinalSenseSecondTurns = finalSenseSecondTurns;
            FinalSenseThirdTurns = finalSenseThirdTurns;
            FinalLogicFirstTurns = finalLogicFirstTurns;
            FinalLogicSecondTurns = finalLogicSecondTurns;
            FinalLogicThirdTurns = finalLogicThirdTurns;
            FirstTurnSecondRatePerTenThousand = firstTurnSecondRatePerTenThousand;
        }

        public int ExamPatternId { get; }
        public int FirstPercent { get; }
        public int SecondPercent { get; }
        public int ThirdPercent { get; }
        public int MidFirstTurns { get; }
        public int MidSecondTurns { get; }
        public int MidThirdTurns { get; }
        public int FinalSenseFirstTurns { get; }
        public int FinalSenseSecondTurns { get; }
        public int FinalSenseThirdTurns { get; }
        public int FinalLogicFirstTurns { get; }
        public int FinalLogicSecondTurns { get; }
        public int FinalLogicThirdTurns { get; }
        public int FirstTurnSecondRatePerTenThousand { get; }
    }

    /// <summary>examRankReward テーブルの 1 行。</summary>
    public readonly struct ExamRankRewardRow
    {
        public ExamRankRewardRow(ExamKind examKind, int rank, int paramAll, int pt)
        {
            ExamKind = examKind;
            Rank = rank;
            ParamAll = paramAll;
            Pt = pt;
        }

        public ExamKind ExamKind { get; }
        public int Rank { get; }
        public int ParamAll { get; }
        public int Pt { get; }
    }

    /// <summary>scoreBonusSetting テーブルの 1 行。</summary>
    public readonly struct ScoreBonusSettingRow
    {
        public ScoreBonusSettingRow(int id, int aPerThousand, int bFirst, int bSecond, int bThird)
        {
            Id = id;
            APerThousand = aPerThousand;
            BFirst = bFirst;
            BSecond = bSecond;
            BThird = bThird;
        }

        public int Id { get; }
        public int APerThousand { get; }
        public int BFirst { get; }
        public int BSecond { get; }
        public int BThird { get; }
    }

    /// <summary>evaluationScoreBand テーブルの 1 行。</summary>
    public readonly struct EvaluationScoreBandRow
    {
        public EvaluationScoreBandRow(int order, int minScore, int scalePerThousand, int @fixed)
        {
            Order = order;
            MinScore = minScore;
            ScalePerThousand = scalePerThousand;
            Fixed = @fixed;
        }

        public int Order { get; }
        public int MinScore { get; }
        public int ScalePerThousand { get; }
        public int Fixed { get; }
    }

    /// <summary>evaluationRank テーブルの 1 行。</summary>
    public readonly struct EvaluationRankRow
    {
        public EvaluationRankRow(ProduceRank rank, int minValue)
        {
            Rank = rank;
            MinValue = minValue;
        }

        public ProduceRank Rank { get; }
        public int MinValue { get; }
    }

    /// <summary>offerRarityWeight テーブルの 1 行。</summary>
    public readonly struct OfferRarityWeightRow
    {
        public OfferRarityWeightRow(Rarity rarity, int weight)
        {
            Rarity = rarity;
            Weight = weight;
        }

        public Rarity Rarity { get; }
        public int Weight { get; }
    }

    /// <summary>idol テーブルの 1 行。</summary>
    public readonly struct IdolRow
    {
        public IdolRow(int idolId, string name, Rarity rarity, Plan plan, RecommendKind recommend, int maxHp, int initialSinging, int initialRhythm, int initialExpression, int bonusSingingPerThousand, int bonusRhythmPerThousand, int bonusExpressionPerThousand, int examPatternId, ParamKind firstParam, ParamKind secondParam, ParamKind thirdParam, int uniqueCardId, int uniqueItemId)
        {
            IdolId = idolId;
            Name = name;
            Rarity = rarity;
            Plan = plan;
            Recommend = recommend;
            MaxHp = maxHp;
            InitialSinging = initialSinging;
            InitialRhythm = initialRhythm;
            InitialExpression = initialExpression;
            BonusSingingPerThousand = bonusSingingPerThousand;
            BonusRhythmPerThousand = bonusRhythmPerThousand;
            BonusExpressionPerThousand = bonusExpressionPerThousand;
            ExamPatternId = examPatternId;
            FirstParam = firstParam;
            SecondParam = secondParam;
            ThirdParam = thirdParam;
            UniqueCardId = uniqueCardId;
            UniqueItemId = uniqueItemId;
        }

        public int IdolId { get; }
        public string Name { get; }
        public Rarity Rarity { get; }
        public Plan Plan { get; }
        public RecommendKind Recommend { get; }
        public int MaxHp { get; }
        public int InitialSinging { get; }
        public int InitialRhythm { get; }
        public int InitialExpression { get; }
        public int BonusSingingPerThousand { get; }
        public int BonusRhythmPerThousand { get; }
        public int BonusExpressionPerThousand { get; }
        public int ExamPatternId { get; }
        public ParamKind FirstParam { get; }
        public ParamKind SecondParam { get; }
        public ParamKind ThirdParam { get; }
        public int UniqueCardId { get; }
        public int UniqueItemId { get; }
    }

    /// <summary>idolRecommendDeck テーブルの 1 行。</summary>
    public readonly struct IdolRecommendDeckRow
    {
        public IdolRecommendDeckRow(RecommendKind recommend, int order, int cardId)
        {
            Recommend = recommend;
            Order = order;
            CardId = cardId;
        }

        public RecommendKind Recommend { get; }
        public int Order { get; }
        public int CardId { get; }
    }

    /// <summary>supportCard テーブルの 1 行。</summary>
    public readonly struct SupportCardRow
    {
        public SupportCardRow(int supportCardId, string name, Rarity rarity, SupportType type, Plan plan)
        {
            SupportCardId = supportCardId;
            Name = name;
            Rarity = rarity;
            Type = type;
            Plan = plan;
        }

        public int SupportCardId { get; }
        public string Name { get; }
        public Rarity Rarity { get; }
        public SupportType Type { get; }
        public Plan Plan { get; }
    }

    /// <summary>supportAbility テーブルの 1 行。</summary>
    public readonly struct SupportAbilityRow
    {
        public SupportAbilityRow(int supportCardId, int order, SupportAbilityKind kind, ParamKind param, int valueAtLv1, int valueAtMax)
        {
            SupportCardId = supportCardId;
            Order = order;
            Kind = kind;
            Param = param;
            ValueAtLv1 = valueAtLv1;
            ValueAtMax = valueAtMax;
        }

        public int SupportCardId { get; }
        public int Order { get; }
        public SupportAbilityKind Kind { get; }
        public ParamKind Param { get; }
        public int ValueAtLv1 { get; }
        public int ValueAtMax { get; }
    }

    /// <summary>supportLevelCap テーブルの 1 行。</summary>
    public readonly struct SupportLevelCapRow
    {
        public SupportLevelCapRow(Rarity rarity, int limitBreak, int maxLevel)
        {
            Rarity = rarity;
            LimitBreak = limitBreak;
            MaxLevel = maxLevel;
        }

        public Rarity Rarity { get; }
        public int LimitBreak { get; }
        public int MaxLevel { get; }
    }

    /// <summary>commonDeckCard テーブルの 1 行。</summary>
    public readonly struct CommonDeckCardRow
    {
        public CommonDeckCardRow(int order, int cardId)
        {
            Order = order;
            CardId = cardId;
        }

        public int Order { get; }
        public int CardId { get; }
    }

    /// <summary>drink テーブルの 1 行。名前と説明文は計算に使わないので持たない。</summary>
    public readonly struct DrinkRow
    {
        public DrinkRow(int drinkId, Plan plan, int effectGroupId)
        {
            DrinkId = drinkId;
            Plan = plan;
            EffectGroupId = effectGroupId;
        }

        public int DrinkId { get; }
        public Plan Plan { get; }
        public int EffectGroupId { get; }
    }

    /// <summary>produceItem テーブルの 1 行。名前と説明文は計算に使わないので持たない。</summary>
    public readonly struct ProduceItemRow
    {
        /// <param name="conditionGroupId">0 は発動条件なし</param>
        /// <param name="limitPerLesson">0 は制限なし</param>
        public ProduceItemRow(int produceItemId, Plan plan, PersistentTrigger trigger, int conditionGroupId, int effectGroupId, int limitPerLesson, bool inExamPool)
        {
            ProduceItemId = produceItemId;
            Plan = plan;
            Trigger = trigger;
            ConditionGroupId = conditionGroupId;
            EffectGroupId = effectGroupId;
            LimitPerLesson = limitPerLesson;
            InExamPool = inExamPool;
        }

        public int ProduceItemId { get; }
        public Plan Plan { get; }
        public PersistentTrigger Trigger { get; }
        public int ConditionGroupId { get; }
        public int EffectGroupId { get; }
        public int LimitPerLesson { get; }
        public bool InExamPool { get; }
    }

    /// <summary>supplySetting テーブルの 1 行。</summary>
    public readonly struct SupplySettingRow
    {
        public SupplySettingRow(int scenarioId, int week, int minPt, int maxPt)
        {
            ScenarioId = scenarioId;
            Week = week;
            MinPt = minPt;
            MaxPt = maxPt;
        }

        public int ScenarioId { get; }
        public int Week { get; }
        public int MinPt { get; }
        public int MaxPt { get; }
    }

    /// <summary>consultSetting テーブルの 1 行。</summary>
    public readonly struct ConsultSettingRow
    {
        public ConsultSettingRow(int id, int cardPtN, int cardPtR, int cardPtSR, int cardPtSSR, int drinkPtFree, int drinkPtPlan, int discountPercent, int enhancePt, int removePt, int costStepPt)
        {
            Id = id;
            CardPtN = cardPtN;
            CardPtR = cardPtR;
            CardPtSR = cardPtSR;
            CardPtSSR = cardPtSSR;
            DrinkPtFree = drinkPtFree;
            DrinkPtPlan = drinkPtPlan;
            DiscountPercent = discountPercent;
            EnhancePt = enhancePt;
            RemovePt = removePt;
            CostStepPt = costStepPt;
        }

        public int Id { get; }
        public int CardPtN { get; }
        public int CardPtR { get; }
        public int CardPtSR { get; }
        public int CardPtSSR { get; }
        public int DrinkPtFree { get; }
        public int DrinkPtPlan { get; }
        public int DiscountPercent { get; }
        public int EnhancePt { get; }
        public int RemovePt { get; }
        public int CostStepPt { get; }
    }

    /// <summary>outingEvent テーブルの 1 行。名前は計算に使わないので持たない。</summary>
    public readonly struct OutingEventRow
    {
        public OutingEventRow(int outingEventId, OutingGroup group)
        {
            OutingEventId = outingEventId;
            Group = group;
        }

        public int OutingEventId { get; }
        public OutingGroup Group { get; }
    }

    /// <summary>outingOption テーブルの 1 行。</summary>
    public readonly struct OutingOptionRow
    {
        public OutingOptionRow(int outingEventId, int order, int ptCost, int hpRecoverPercent, OutingEffect effect)
        {
            OutingEventId = outingEventId;
            Order = order;
            PtCost = ptCost;
            HpRecoverPercent = hpRecoverPercent;
            Effect = effect;
        }

        public int OutingEventId { get; }
        public int Order { get; }
        public int PtCost { get; }
        public int HpRecoverPercent { get; }
        public OutingEffect Effect { get; }
    }
}
