using System;
using System.Collections.Generic;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Rng;

namespace Uta.Shared.Domain.Produce
{
    /// <summary>週の選択の枠。</summary>
    public readonly struct WeekChoice
    {
        public WeekChoice(int slotIndex, WeekChoiceKind kind, bool selectable)
        {
            SlotIndex = slotIndex;
            Kind = kind;
            Selectable = selectable;
        }

        public int SlotIndex { get; }
        public WeekChoiceKind Kind { get; }
        public bool Selectable { get; }
    }

    /// <summary>授業の選択肢の表示用の値。</summary>
    public readonly struct ClassOption
    {
        public ClassOption(int index, int hpCost, ParamKind param, int paramGain, bool givesCard, bool selectable)
        {
            Index = index;
            HpCost = hpCost;
            Param = param;
            ParamGain = paramGain;
            GivesCard = givesCard;
            Selectable = selectable;
        }

        public int Index { get; }
        public int HpCost { get; }
        public ParamKind Param { get; }
        public int ParamGain { get; }
        public bool GivesCard { get; }
        public bool Selectable { get; }
    }

    /// <summary>育成の進行（produce.md・produce-domain.md）。乱数は IRandomStreamSource から引く。</summary>
    public sealed class ProduceEngine
    {
        private readonly ProduceCatalog catalog;
        private readonly LessonEngine lessonEngine;

        public ProduceEngine(ProduceCatalog catalog)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            lessonEngine = new LessonEngine(catalog.Cards);
        }

        /// <summary>プロデュースを始め、週 1 の入力待ちまで進める。</summary>
        public ProduceState Start(ProduceStartInput input, IRandomStreamSource streams)
        {
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            if (streams == null)
            {
                throw new ArgumentNullException(nameof(streams));
            }

            var scenario = catalog.GetScenario(input.ScenarioId);
            var idol = catalog.GetIdol(input.IdolId);
            var supports = new SupportCardDefinition[input.SupportCards.Count];
            var supportIds = new int[supports.Length];
            for (var i = 0; i < supports.Length; i++)
            {
                supports[i] = catalog.GetSupportCard(input.SupportCards[i].CardId);
                supportIds[i] = supports[i].SupportCardId;
            }

            for (var i = 0; i < supports.Length; i++)
            {
                var level = input.SupportCards[i].Level;
                var maxLevel = catalog.GetMaxLevel(supports[i].Rarity, input.SupportCards[i].LimitBreak);
                if (level < 1 || level > maxLevel)
                {
                    throw new ArgumentException("サポートカードのレベルが範囲外です。", nameof(input));
                }
            }

            if (FormationValidator.Validate(catalog, idol.IdolId, supportIds) != FormationCheck.Ok)
            {
                throw new ArgumentException("編成が正しくありません。", nameof(input));
            }

            var maxHp = idol.MaxHp;
            var bonus = new int[ProduceRules.ParamCount];
            for (var p = 0; p < bonus.Length; p++)
            {
                bonus[p] = idol.GetBonusPerThousand(ProduceParams.FromIndex(p));
            }

            for (var i = 0; i < supports.Length; i++)
            {
                var card = supports[i];
                var level = input.SupportCards[i].Level;
                for (var a = 0; a < card.Abilities.Count; a++)
                {
                    var ability = card.Abilities[a];
                    var value = ProduceFormulas.AbilityValue(ability.ValueAtLv1, ability.ValueAtMax, level, card.MaxLevelAtFullLimitBreak);
                    if (ability.Kind == SupportAbilityKind.MaxHp)
                    {
                        maxHp += value;
                    }
                    else if (ability.Kind == SupportAbilityKind.ParamBonus)
                    {
                        bonus[ProduceParams.ToIndex(ability.Param)] += value;
                    }
                }
            }

            var parameters = new int[ProduceRules.ParamCount];
            for (var p = 0; p < parameters.Length; p++)
            {
                parameters[p] = ProduceFormulas.AddParam(0, idol.GetInitialParam(ProduceParams.FromIndex(p)), scenario.ParamCap);
            }

            for (var i = 0; i < supports.Length; i++)
            {
                var card = supports[i];
                var level = input.SupportCards[i].Level;
                for (var a = 0; a < card.Abilities.Count; a++)
                {
                    var ability = card.Abilities[a];
                    if (ability.Kind != SupportAbilityKind.InitialParam)
                    {
                        continue;
                    }

                    var value = ProduceFormulas.AbilityValue(ability.ValueAtLv1, ability.ValueAtMax, level, card.MaxLevelAtFullLimitBreak);
                    var index = ProduceParams.ToIndex(ability.Param);
                    parameters[index] = ProduceFormulas.AddParam(parameters[index], value, scenario.ParamCap);
                }
            }

            var cardIds = new List<int>();
            var common = new List<int>(catalog.CommonDeckCardIds);
            common.Sort();
            cardIds.AddRange(common);
            cardIds.Add(idol.UniqueCardId);
            var recommend = new List<int>(idol.RecommendCardIds);
            recommend.Sort();
            cardIds.AddRange(recommend);

            var deck = new List<CardInstance>();
            for (var i = 0; i < cardIds.Count; i++)
            {
                deck.Add(new CardInstance(i + 1, cardIds[i], false));
            }

            var state = new ProduceState(input, maxHp, parameters, bonus, deck, scenario.RetryCount);
            state.AddProduceItem(idol.UniqueItemId);
            BeginWeek(state, streams);
            return state;
        }

        /// <summary>1 回の操作を受け、次の入力待ちまで進める。Accepted 以外のときは状態も記録も変えない。</summary>
        public ProduceApplyResultKind Apply(ProduceState state, ProduceCommand command, IRandomStreamSource streams)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (streams == null)
            {
                throw new ArgumentNullException(nameof(streams));
            }

            // 1. 種類の判定。MVP で受けない種類と、定義のない数値は InvalidArgument
            switch (command.Kind)
            {
                case OperationKind.ChooseWeekAction:
                    if (state.Phase != ProducePhase.WeekSelect)
                    {
                        return ProduceApplyResultKind.UnexpectedPhase;
                    }

                    break;
                case OperationKind.OfferPick:
                case OperationKind.OfferReroll:
                case OperationKind.OfferRemove:
                case OperationKind.OfferDecline:
                    if (state.Phase != ProducePhase.CardOffer)
                    {
                        return ProduceApplyResultKind.UnexpectedPhase;
                    }

                    break;
                case OperationKind.ExamRetry:
                case OperationKind.ExamNoRetry:
                    if (state.Phase != ProducePhase.ExamResult)
                    {
                        return ProduceApplyResultKind.UnexpectedPhase;
                    }

                    break;
                case OperationKind.UseCard:
                case OperationKind.UseDrink:
                case OperationKind.Skip:
                    if (state.Phase != ProducePhase.Lesson && state.Phase != ProducePhase.Exam)
                    {
                        return ProduceApplyResultKind.UnexpectedPhase;
                    }

                    break;
                case OperationKind.ConsultExchange:
                case OperationKind.ConsultEnhance:
                case OperationKind.ConsultRemove:
                case OperationKind.ConsultFinish:
                    if (state.Phase != ProducePhase.Consult)
                    {
                        return ProduceApplyResultKind.UnexpectedPhase;
                    }

                    break;
                case OperationKind.CardSelectPick:
                case OperationKind.CardSelectDecline:
                    if (state.Phase != ProducePhase.CardSelect)
                    {
                        return ProduceApplyResultKind.UnexpectedPhase;
                    }

                    break;
                case OperationKind.DiscardDrink:
                    if (state.Phase == ProducePhase.Finished)
                    {
                        return ProduceApplyResultKind.UnexpectedPhase;
                    }

                    break;
                default:
                    return ProduceApplyResultKind.InvalidArgument;
            }

            // 2. 受け付ける前の値を控える
            var weekBefore = state.Week;
            var attemptBefore = state.Attempt;
            var turnBefore = state.Lesson == null ? 0 : state.Lesson.Turn;

            // 3. 局面ごとの処理。拒否するときは状態を変える前に返る。
            // 処理の途中で例外が出たときの state は不定（呼び出し側は保存済みの状態から取り直す）
            ProduceApplyResultKind result;
            if (command.Kind == OperationKind.DiscardDrink)
            {
                // 捨てる操作は、終了以外のどの局面でも受ける（produce.md 3.6）
                result = ApplyDiscardDrink(state, command.Arg1, streams);
            }
            else
            {
                switch (state.Phase)
                {
                    case ProducePhase.WeekSelect:
                        result = ApplyWeekSelect(state, command, streams);
                        break;
                    case ProducePhase.CardOffer:
                        result = ApplyCardOffer(state, command, streams);
                        break;
                    case ProducePhase.ExamResult:
                        result = ApplyExamResult(state, command, streams);
                        break;
                    case ProducePhase.Consult:
                        result = ApplyConsult(state, command, streams);
                        break;
                    case ProducePhase.CardSelect:
                        result = ApplyCardSelect(state, command, streams);
                        break;
                    default:
                        result = ApplyLesson(state, command, streams);
                        break;
                }
            }

            if (result != ProduceApplyResultKind.Accepted)
            {
                return result;
            }

            state.AddOperation(new OperationRecord(state.NextOperationNumber, command, weekBefore, attemptBefore, turnBefore));
            state.NextOperationNumber++;
            return ProduceApplyResultKind.Accepted;
        }

        /// <summary>週の選択の枠（クライアントの表示にも使う）。Phase が WeekSelect でなければ InvalidOperationException。</summary>
        public IReadOnlyList<WeekChoice> GetWeekChoices(ProduceState state)
        {
            RequirePhase(state, ProducePhase.WeekSelect);
            var scenario = catalog.GetScenario(state.Input.ScenarioId);
            var week = scenario.GetWeek(state.Week);
            var choices = new List<WeekChoice>();
            if (week.Kind == WeekKind.Finishing)
            {
                choices.Add(new WeekChoice(0, WeekChoiceKind.Lesson, true));
                return choices;
            }

            for (var i = 0; i < week.Actions.Count; i++)
            {
                WeekChoiceKind kind;
                switch (week.Actions[i])
                {
                    case ActionKind.Lesson:
                        kind = WeekChoiceKind.Lesson;
                        break;
                    case ActionKind.Class:
                        kind = WeekChoiceKind.Class;
                        break;
                    case ActionKind.Supply:
                        kind = WeekChoiceKind.Supply;
                        break;
                    case ActionKind.Outing:
                        kind = WeekChoiceKind.Outing;
                        break;
                    case ActionKind.Consult:
                        kind = WeekChoiceKind.Consult;
                        break;
                    default:
                        throw new InvalidOperationException("扱わない行動の枠です: " + week.Actions[i]);
                }

                choices.Add(new WeekChoice(i, kind, true));
            }

            choices.Add(new WeekChoice(week.Actions.Count, WeekChoiceKind.Rest, state.Week >= scenario.RestStartWeek && state.Hp < state.MaxHp));
            return choices;
        }

        /// <summary>授業の選択肢。Phase が WeekSelect でなければ InvalidOperationException。授業の枠が無い週は空。</summary>
        public IReadOnlyList<ClassOption> GetClassOptions(ProduceState state)
        {
            RequirePhase(state, ProducePhase.WeekSelect);
            var scenario = catalog.GetScenario(state.Input.ScenarioId);
            var week = scenario.GetWeek(state.Week);
            var options = new List<ClassOption>();
            for (var i = 0; i < week.ClassOptions.Count; i++)
            {
                var option = week.ClassOptions[i];
                var selectable = option.HpCost == 0 || state.Hp > option.HpCost;
                options.Add(new ClassOption(i, option.HpCost, (ParamKind)state.ClassOptionParams[i], option.ParamGain, option.GivesCard, selectable));
            }

            return options;
        }

        /// <summary>レッスン・試験中のカードの使用可否。Lesson が null なら NotPlayerPhase。</summary>
        public UseCheckResultKind CanUse(ProduceState state, int instanceId)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (state.Lesson == null)
            {
                return UseCheckResultKind.NotPlayerPhase;
            }

            return lessonEngine.CanUse(state.Lesson, instanceId);
        }

        /// <summary>その週のおでかけの選択肢。Phase が WeekSelect でなければ InvalidOperationException。おでかけの無い週は空。</summary>
        public IReadOnlyList<OutingOption> GetOutingOptions(ProduceState state)
        {
            RequirePhase(state, ProducePhase.WeekSelect);
            var options = new List<OutingOption>();
            if (state.OutingEventId == 0)
            {
                return options;
            }

            var definitions = catalog.GetOutingEvent(state.OutingEventId).Options;
            for (var i = 0; i < definitions.Count; i++)
            {
                var option = definitions[i];
                var selectable = option.PtCost <= state.ProducePt
                    && (!NeedsCardSelect(option.Effect) || GetTargetCards(state, option.Effect).Count > 0);
                options.Add(new OutingOption(i, option.PtCost, option.HpRecoverPercent, option.Effect, selectable));
            }

            return options;
        }

        /// <summary>相談の品（カード、ドリンクの順）。Phase が Consult でなければ InvalidOperationException。</summary>
        public IReadOnlyList<ConsultItem> GetConsultItems(ProduceState state)
        {
            RequirePhase(state, ProducePhase.Consult);
            var items = new List<ConsultItem>();
            var count = state.ConsultCards.Count + state.ConsultDrinks.Count;
            for (var i = 0; i < count; i++)
            {
                var isDrink = i >= state.ConsultCards.Count;
                var itemId = isDrink ? state.ConsultDrinks[i - state.ConsultCards.Count] : state.ConsultCards[i];
                var price = isDrink
                    ? catalog.Consult.GetDrinkPt(catalog.GetDrink(itemId).Plan)
                    : catalog.Consult.GetCardPt(catalog.Cards.Get(itemId).Rarity);
                var discounted = i == state.ConsultDiscountIndex;
                if (discounted)
                {
                    price = price * (100 - catalog.Consult.DiscountPercent) / 100;
                }

                var sold = Contains(state.ConsultSoldIndexes, i);
                items.Add(new ConsultItem(i, isDrink, itemId, price, discounted, sold, !sold && price <= state.ProducePt));
            }

            return items;
        }

        /// <summary>相談の強化の費用。</summary>
        public int GetConsultEnhanceCost(ProduceState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            return catalog.Consult.EnhancePt + catalog.Consult.CostStepPt * state.ConsultEnhanceCount;
        }

        /// <summary>相談の削除の費用。</summary>
        public int GetConsultRemoveCost(ProduceState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            return catalog.Consult.RemovePt + catalog.Consult.CostStepPt * state.ConsultRemoveCount;
        }

        /// <summary>強化できるカードのインスタンス ID。昇順</summary>
        public IReadOnlyList<int> GetEnhanceableCards(ProduceState state)
        {
            return GetTargetCards(state, OutingEffect.EnhanceCard);
        }

        /// <summary>削除できるカードのインスタンス ID。昇順</summary>
        public IReadOnlyList<int> GetRemovableCards(ProduceState state)
        {
            return GetTargetCards(state, OutingEffect.RemoveCard);
        }

        /// <summary>チェンジできるカードのインスタンス ID。昇順</summary>
        public IReadOnlyList<int> GetChangeableCards(ProduceState state)
        {
            return GetTargetCards(state, OutingEffect.ChangeCard);
        }

        /// <summary>選んだおでかけの選択肢で選べるカード。Phase が CardSelect でなければ InvalidOperationException。</summary>
        public IReadOnlyList<int> GetSelectableCards(ProduceState state)
        {
            RequirePhase(state, ProducePhase.CardSelect);
            return GetTargetCards(state, GetSelectedEffect(state));
        }

        private OutingEffect GetSelectedEffect(ProduceState state)
        {
            return catalog.GetOutingEvent(state.OutingEventId).Options[state.OutingOptionIndex].Effect;
        }

        private static bool NeedsCardSelect(OutingEffect effect)
        {
            return effect == OutingEffect.EnhanceCard || effect == OutingEffect.RemoveCard || effect == OutingEffect.ChangeCard;
        }

        private IReadOnlyList<int> GetTargetCards(ProduceState state, OutingEffect effect)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            // 固有スキルカードの 1 枚は、同じカードのうちインスタンス ID が最も小さいもの
            var uniqueCardId = catalog.GetIdol(state.Input.IdolId).UniqueCardId;
            var uniqueInstanceId = int.MaxValue;
            foreach (var card in state.Deck)
            {
                if (card.CardId == uniqueCardId && card.InstanceId < uniqueInstanceId)
                {
                    uniqueInstanceId = card.InstanceId;
                }
            }

            var result = new List<int>();
            foreach (var card in state.Deck)
            {
                bool target;
                switch (effect)
                {
                    case OutingEffect.EnhanceCard:
                        target = !card.Enhanced && catalog.Cards.Get(card.CardId).Enhanced != null;
                        break;
                    case OutingEffect.RemoveCard:
                        target = card.InstanceId != uniqueInstanceId;
                        break;
                    case OutingEffect.ChangeCard:
                        target = card.InstanceId != uniqueInstanceId
                            && catalog.Cards.Get(card.CardId).Type != CardType.Trouble
                            && GetChangeCandidates(state, card.CardId).Count > 0;
                        break;
                    default:
                        target = false;
                        break;
                }

                if (target)
                {
                    result.Add(card.InstanceId);
                }
            }

            result.Sort();
            return result;
        }

        private static bool Contains(IReadOnlyList<int> values, int value)
        {
            for (var i = 0; i < values.Count; i++)
            {
                if (values[i] == value)
                {
                    return true;
                }
            }

            return false;
        }

        private static void RequirePhase(ProduceState state, ProducePhase phase)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (state.Phase != phase)
            {
                throw new InvalidOperationException("局面が違います: " + state.Phase);
            }
        }

        /// <summary>週の始まり。state.Week の週。</summary>
        private void BeginWeek(ProduceState state, IRandomStreamSource streams)
        {
            var scenario = catalog.GetScenario(state.Input.ScenarioId);
            var week = scenario.GetWeek(state.Week);
            switch (week.Kind)
            {
                case WeekKind.Action:
                    if (week.ClassOptions.Count > 0)
                    {
                        var random = streams.Get(new RandomStreamKey(RandomStreamKind.Week, state.Week, 0));
                        var picked = new int[week.ClassOptions.Count];
                        for (var i = 0; i < picked.Length; i++)
                        {
                            picked[i] = (int)ProduceParams.FromIndex(RandomOps.NextInt(random, ProduceRules.ParamCount));
                        }

                        state.SetClassOptionParams(picked);
                    }
                    else
                    {
                        state.ClearClassOptionParams();
                    }

                    if (Contains(week.Actions, ActionKind.Outing))
                    {
                        DrawOutingEvent(state, scenario, streams);
                    }

                    if (Contains(week.Actions, ActionKind.Consult))
                    {
                        DrawConsultItems(state, streams);
                    }

                    state.Phase = ProducePhase.WeekSelect;
                    break;
                case WeekKind.Finishing:
                    state.ClearClassOptionParams();
                    state.Phase = ProducePhase.WeekSelect;
                    break;
                default:
                    // MidExam・FinalExam
                    state.Attempt = 0;
                    state.ClearClassOptionParams();
                    state.ExamBackup = new ExamBackup(state.CopyParams(), state.Hp, state.Deck, state.NextInstanceId, state.Drinks);
                    StartExam(state, streams);
                    break;
            }
        }

        private static bool Contains(IReadOnlyList<ActionKind> actions, ActionKind kind)
        {
            for (var i = 0; i < actions.Count; i++)
            {
                if (actions[i] == kind)
                {
                    return true;
                }
            }

            return false;
        }

        private void DrawOutingEvent(ProduceState state, ScenarioDefinition scenario, IRandomStreamSource streams)
        {
            var group = OutingGroup.AfterMidExam;
            foreach (var week in scenario.Weeks)
            {
                if (week.Kind == WeekKind.MidExam && state.Week < week.Week)
                {
                    group = OutingGroup.BeforeMidExam;
                }
            }

            var ids = catalog.GetOutingEventIds(group);
            var random = streams.Get(new RandomStreamKey(RandomStreamKind.Week, state.Week, 0));
            state.OutingEventId = ids[RandomOps.NextInt(random, ids.Count)];
        }

        private void DrawConsultItems(ProduceState state, IRandomStreamSource streams)
        {
            var random = streams.Get(new RandomStreamKey(RandomStreamKind.Week, state.Week, 0));
            var cards = OfferPool.Draw(catalog, GetOfferCandidates(state), random, ProduceRules.ConsultCardCount);
            var candidates = GetDrinkCandidates(state);
            var drinks = new List<int>();
            while (drinks.Count < ProduceRules.ConsultDrinkCount && candidates.Count > 0)
            {
                var index = RandomOps.NextInt(random, candidates.Count);
                drinks.Add(candidates[index]);
                candidates.RemoveAt(index);
            }

            var count = cards.Count + drinks.Count;
            state.SetConsultItems(cards, drinks, count > 0 ? RandomOps.NextInt(random, count) : -1);
        }

        private ProduceApplyResultKind ApplyWeekSelect(ProduceState state, ProduceCommand command, IRandomStreamSource streams)
        {
            var choices = GetWeekChoices(state);
            if (command.Arg1 < 0 || command.Arg1 >= choices.Count || !choices[command.Arg1].Selectable)
            {
                return ProduceApplyResultKind.InvalidArgument;
            }

            var scenario = catalog.GetScenario(state.Input.ScenarioId);
            var week = scenario.GetWeek(state.Week);
            switch (choices[command.Arg1].Kind)
            {
                case WeekChoiceKind.Lesson:
                {
                    var param = (ParamKind)command.Arg3;
                    if (!ProduceParams.IsValid(param))
                    {
                        return ProduceApplyResultKind.InvalidArgument;
                    }

                    var kind = week.Kind == WeekKind.Finishing ? LessonKind.Finishing : LessonKind.Normal;
                    StartLesson(state, streams, kind, param);
                    return ProduceApplyResultKind.Accepted;
                }

                case WeekChoiceKind.Class:
                {
                    if (command.Arg2 < 0 || command.Arg2 >= week.ClassOptions.Count)
                    {
                        return ProduceApplyResultKind.InvalidArgument;
                    }

                    var options = GetClassOptions(state);
                    if (!options[command.Arg2].Selectable)
                    {
                        return ProduceApplyResultKind.InvalidArgument;
                    }

                    var option = week.ClassOptions[command.Arg2];
                    var param = (ParamKind)state.ClassOptionParams[command.Arg2];
                    state.Hp -= option.HpCost;

                    // 授業ではパラメータボーナスを掛けない（produce.md 3.4）
                    state.SetParam(param, ProduceFormulas.AddParam(state.GetParam(param), option.ParamGain, scenario.ParamCap));
                    state.ClearClassOptionParams();
                    FinishAction(state, option.GivesCard, streams);
                    return ProduceApplyResultKind.Accepted;
                }

                case WeekChoiceKind.Supply:
                {
                    state.ClearClassOptionParams();
                    var random = streams.Get(new RandomStreamKey(RandomStreamKind.Week, state.Week, 0));
                    state.ProducePt += week.SupplyMinPt + RandomOps.NextInt(random, week.SupplyMaxPt - week.SupplyMinPt + 1);
                    GainDrink(state, streams);
                    FinishAction(state, true, streams);
                    return ProduceApplyResultKind.Accepted;
                }

                case WeekChoiceKind.Outing:
                    return ApplyOuting(state, command.Arg2, streams);
                case WeekChoiceKind.Consult:
                    state.ClearClassOptionParams();
                    state.InConsult = true;
                    ProceedAfterRewards(state, streams);
                    return ProduceApplyResultKind.Accepted;
                case WeekChoiceKind.Rest:
                    state.Hp = ProduceFormulas.Heal(state.Hp, ProduceFormulas.RestAmount(state.MaxHp), state.MaxHp);
                    state.ClearClassOptionParams();
                    FinishAction(state, false, streams);
                    return ProduceApplyResultKind.Accepted;
                default:
                    return ProduceApplyResultKind.InvalidArgument;
            }
        }

        private ProduceApplyResultKind ApplyOuting(ProduceState state, int optionIndex, IRandomStreamSource streams)
        {
            var options = GetOutingOptions(state);
            if (optionIndex < 0 || optionIndex >= options.Count || !options[optionIndex].Selectable)
            {
                return ProduceApplyResultKind.InvalidArgument;
            }

            var option = options[optionIndex];
            state.ClearClassOptionParams();
            state.ProducePt -= option.PtCost;
            state.Hp = ProduceFormulas.Heal(state.Hp, state.MaxHp * option.HpRecoverPercent / 100, state.MaxHp);
            if (NeedsCardSelect(option.Effect))
            {
                state.OutingOptionIndex = optionIndex;
                state.Phase = ProducePhase.CardSelect;
                return ProduceApplyResultKind.Accepted;
            }

            if (option.Effect == OutingEffect.Drink)
            {
                GainDrink(state, streams);
            }

            FinishAction(state, option.Effect == OutingEffect.CardOffer, streams);
            return ProduceApplyResultKind.Accepted;
        }

        private ProduceApplyResultKind ApplyCardSelect(ProduceState state, ProduceCommand command, IRandomStreamSource streams)
        {
            if (command.Kind == OperationKind.CardSelectPick)
            {
                if (!Contains(GetSelectableCards(state), command.Arg1))
                {
                    return ProduceApplyResultKind.InvalidArgument;
                }

                switch (GetSelectedEffect(state))
                {
                    case OutingEffect.EnhanceCard:
                        state.EnhanceCard(command.Arg1);
                        break;
                    case OutingEffect.RemoveCard:
                        state.RemoveCard(command.Arg1);
                        break;
                    default:
                        ChangeCard(state, command.Arg1, streams);
                        break;
                }
            }

            state.OutingOptionIndex = -1;
            FinishAction(state, false, streams);
            return ProduceApplyResultKind.Accepted;
        }

        private void ChangeCard(ProduceState state, int instanceId, IRandomStreamSource streams)
        {
            CardInstance source = null;
            foreach (var card in state.Deck)
            {
                if (card.InstanceId == instanceId)
                {
                    source = card;
                }
            }

            var candidates = GetChangeCandidates(state, source.CardId);
            var random = streams.Get(new RandomStreamKey(RandomStreamKind.Week, state.Week, 0));
            var cardId = candidates[RandomOps.NextInt(random, candidates.Count)];
            state.RemoveCard(instanceId);
            state.AddCard(new CardInstance(state.NextInstanceId, cardId, source.Enhanced));
            state.NextInstanceId++;
        }

        /// <summary>チェンジの後のカードの候補。元のカードが入ったままのデッキで求める。</summary>
        private List<int> GetChangeCandidates(ProduceState state, int cardId)
        {
            var rarity = catalog.Cards.Get(cardId).Rarity;
            var result = new List<int>();
            foreach (var id in GetOfferCandidates(state))
            {
                if (id != cardId && catalog.Cards.Get(id).Rarity == rarity)
                {
                    result.Add(id);
                }
            }

            return result;
        }

        private ProduceApplyResultKind ApplyConsult(ProduceState state, ProduceCommand command, IRandomStreamSource streams)
        {
            switch (command.Kind)
            {
                case OperationKind.ConsultExchange:
                {
                    var items = GetConsultItems(state);
                    if (command.Arg1 < 0 || command.Arg1 >= items.Count || !items[command.Arg1].Selectable)
                    {
                        return ProduceApplyResultKind.InvalidArgument;
                    }

                    var item = items[command.Arg1];
                    state.ProducePt -= item.Price;
                    state.AddConsultSold(item.Index);
                    if (item.IsDrink)
                    {
                        AddDrinkOrPending(state, item.ItemId);
                    }
                    else
                    {
                        state.AddCard(new CardInstance(state.NextInstanceId, item.ItemId, false));
                        state.NextInstanceId++;
                    }

                    ProceedAfterRewards(state, streams);
                    return ProduceApplyResultKind.Accepted;
                }

                case OperationKind.ConsultEnhance:
                {
                    var cost = GetConsultEnhanceCost(state);
                    if (state.ConsultEnhanced || cost > state.ProducePt || !Contains(GetEnhanceableCards(state), command.Arg1))
                    {
                        return ProduceApplyResultKind.InvalidArgument;
                    }

                    state.ProducePt -= cost;
                    state.EnhanceCard(command.Arg1);
                    state.ConsultEnhanced = true;
                    state.ConsultEnhanceCount++;
                    return ProduceApplyResultKind.Accepted;
                }

                case OperationKind.ConsultRemove:
                {
                    var cost = GetConsultRemoveCost(state);
                    if (state.ConsultRemoved || cost > state.ProducePt || !Contains(GetRemovableCards(state), command.Arg1))
                    {
                        return ProduceApplyResultKind.InvalidArgument;
                    }

                    state.ProducePt -= cost;
                    state.RemoveCard(command.Arg1);
                    state.ConsultRemoved = true;
                    state.ConsultRemoveCount++;
                    return ProduceApplyResultKind.Accepted;
                }

                default:
                    // ConsultFinish
                    state.InConsult = false;
                    FinishAction(state, false, streams);
                    return ProduceApplyResultKind.Accepted;
            }
        }

        private void StartLesson(ProduceState state, IRandomStreamSource streams, LessonKind kind, ParamKind param)
        {
            var scenario = catalog.GetScenario(state.Input.ScenarioId);
            var week = scenario.GetWeek(state.Week);
            var idol = catalog.GetIdol(state.Input.IdolId);
            state.ClearClassOptionParams();

            var setup = new LessonSetup(kind, param, week.GetTurns(idol.Plan), week.ClearTarget, week.PerfectTarget);
            var lesson = new LessonState(setup, state.Deck, state.Hp, state.MaxHp, CreateLessonItems(state));
            var random = streams.Get(new RandomStreamKey(RandomStreamKind.Lesson, state.Week, 0));
            lessonEngine.Start(lesson, random);
            state.Lesson = lesson;
            state.Phase = ProducePhase.Lesson;
            if (lesson.IsFinished)
            {
                FinishLesson(state, streams);
            }
        }

        /// <summary>持っている育成アイテム（入手順）。残り回数は、レッスン・試験を始めるたびに上限に戻る。</summary>
        private List<LessonItem> CreateLessonItems(ProduceState state)
        {
            var items = new List<LessonItem>();
            for (var i = 0; i < state.ProduceItems.Count; i++)
            {
                var item = catalog.GetProduceItem(state.ProduceItems[i]);

                // マスタの 0 は制限なし。LessonItem の 0 は「使い切った」なので、そのまま渡すと発動しない
                items.Add(LessonSnapshot.CreateItem(item, item.LimitPerLesson == 0 ? PersistentEffect.Unlimited : item.LimitPerLesson));
            }

            return items;
        }

        private ProduceApplyResultKind ApplyLesson(ProduceState state, ProduceCommand command, IRandomStreamSource streams)
        {
            var useDrink = command.Kind == OperationKind.UseDrink;
            if (useDrink && (command.Arg1 < 0 || command.Arg1 >= state.Drinks.Count))
            {
                return ProduceApplyResultKind.InvalidArgument;
            }

            var random = streams.Get(new RandomStreamKey(RandomStreamKind.Lesson, state.Week, state.Phase == ProducePhase.Exam ? state.Attempt : 0));
            LessonApplyResultKind applied;
            if (useDrink)
            {
                applied = lessonEngine.UseDrink(state.Lesson, catalog.GetDrink(state.Drinks[command.Arg1]).Effects, random);
            }
            else
            {
                applied = lessonEngine.Apply(
                    state.Lesson,
                    command.Kind == OperationKind.UseCard ? LessonCommand.UseCard(command.Arg1) : LessonCommand.Skip(),
                    random);
            }

            if (applied != LessonApplyResultKind.Accepted)
            {
                return ProduceApplyResultKind.InvalidArgument;
            }

            if (useDrink)
            {
                state.RemoveDrinkAt(command.Arg1);
            }

            if (state.Lesson.IsFinished)
            {
                if (state.Phase == ProducePhase.Lesson)
                {
                    FinishLesson(state, streams);
                }
                else
                {
                    FinishExam(state, streams);
                }
            }

            return ProduceApplyResultKind.Accepted;
        }

        private void FinishLesson(ProduceState state, IRandomStreamSource streams)
        {
            var lesson = state.Lesson;
            var result = LessonEngine.GetResult(lesson);
            var setup = lesson.Setup;
            var idol = catalog.GetIdol(state.Input.IdolId);
            var scenario = catalog.GetScenario(state.Input.ScenarioId);

            var alloc = ProduceFormulas.DistributeGain(
                setup.Kind == LessonKind.Finishing, setup.TargetParam, result.Gained, setup.ClearTarget, idol.FirstParam);
            for (var i = 0; i < alloc.Length; i++)
            {
                var param = ProduceParams.FromIndex(i);
                var add = alloc[i] + ProduceFormulas.BonusAmount(alloc[i], state.GetBonusPerThousand(param));
                state.SetParam(param, ProduceFormulas.AddParam(state.GetParam(param), add, scenario.ParamCap));
            }

            var hp = result.Hp;
            if (result.Reason == LessonEndReason.Perfect)
            {
                hp = ProduceFormulas.Heal(hp, ProduceFormulas.PerfectRecover(setup.MaxTurns, result.LastTurn), state.MaxHp);
            }

            if (setup.Kind == LessonKind.Finishing)
            {
                hp = ProduceFormulas.Heal(hp, ProduceFormulas.RestAmount(state.MaxHp), state.MaxHp);
            }

            state.Hp = hp;
            state.Lesson = null;
            var cleared = result.Gained >= setup.ClearTarget;
            if (cleared)
            {
                state.ProducePt += setup.Kind == LessonKind.Finishing ? scenario.FinishingClearPt : scenario.LessonClearPt;

                // 率が 0 や 100% でも 1 回引く（率を変えても、後の抽選の引く順番が変わらないようにするため）
                var random = streams.Get(new RandomStreamKey(RandomStreamKind.Week, state.Week, 0));
                if (RandomOps.NextInt(random, 10000) < scenario.ClearDrinkRatePerTenThousand)
                {
                    GainDrink(state, streams);
                }
            }

            FinishAction(state, cleared, streams);
        }

        /// <summary>ドリンクを 1 つ引いて得る。3 つ持っていれば「受け取ろうとした 4 つ目」に置く。候補が無ければ、乱数を引かずに得ない。</summary>
        private void GainDrink(ProduceState state, IRandomStreamSource streams)
        {
            var candidates = GetDrinkCandidates(state);
            if (candidates.Count == 0)
            {
                return;
            }

            var random = streams.Get(new RandomStreamKey(RandomStreamKind.Week, state.Week, 0));
            AddDrinkOrPending(state, candidates[RandomOps.NextInt(random, candidates.Count)]);
        }

        private List<int> GetDrinkCandidates(ProduceState state)
        {
            var plan = catalog.GetIdol(state.Input.IdolId).Plan;
            var candidates = new List<int>();
            foreach (var id in catalog.DrinkIds)
            {
                var drinkPlan = catalog.GetDrink(id).Plan;
                if (drinkPlan == plan || drinkPlan == Plan.Free)
                {
                    candidates.Add(id);
                }
            }

            return candidates;
        }

        private static void AddDrinkOrPending(ProduceState state, int drinkId)
        {
            if (state.Drinks.Count < ProduceRules.DrinkLimit)
            {
                state.AddDrink(drinkId);
            }
            else
            {
                state.PendingDrinkId = drinkId;
            }
        }

        private ProduceApplyResultKind ApplyDiscardDrink(ProduceState state, int slotIndex, IRandomStreamSource streams)
        {
            var organizing = state.Phase == ProducePhase.DrinkOrganize;
            if (slotIndex < 0 || slotIndex >= state.Drinks.Count + (organizing ? 1 : 0))
            {
                return ProduceApplyResultKind.InvalidArgument;
            }

            if (!organizing)
            {
                state.RemoveDrinkAt(slotIndex);
                return ProduceApplyResultKind.Accepted;
            }

            if (slotIndex < state.Drinks.Count)
            {
                state.RemoveDrinkAt(slotIndex);
                state.AddDrink(state.PendingDrinkId);
            }

            state.PendingDrinkId = 0;
            ProceedAfterRewards(state, streams);
            return ProduceApplyResultKind.Accepted;
        }

        /// <summary>ドリンクとスキルカードの選択肢を引き終えた後の、次の局面を決める。</summary>
        private void ProceedAfterRewards(ProduceState state, IRandomStreamSource streams)
        {
            if (state.PendingDrinkId != 0)
            {
                state.Phase = ProducePhase.DrinkOrganize;
            }
            else if (state.InConsult)
            {
                state.Phase = ProducePhase.Consult;
            }
            else if (state.OfferCards.Count > 0)
            {
                state.Phase = ProducePhase.CardOffer;
            }
            else
            {
                EndWeek(state, streams);
            }
        }

        /// <summary>選択肢を引いて状態に置く（0 枚のこともある）。局面は変えない。</summary>
        private void DrawOffer(ProduceState state, IRandomStreamSource streams)
        {
            var candidates = GetOfferCandidates(state);
            var random = streams.Get(new RandomStreamKey(RandomStreamKind.Offer, state.Week, 0));
            state.SetOfferCards(OfferPool.Draw(catalog, candidates, random));
        }

        private IReadOnlyList<int> GetOfferCandidates(ProduceState state)
        {
            var idol = catalog.GetIdol(state.Input.IdolId);
            var deckCardIds = new List<int>();
            for (var i = 0; i < state.Deck.Count; i++)
            {
                deckCardIds.Add(state.Deck[i].CardId);
            }

            return OfferPool.GetCandidates(catalog, idol, state.Input.PlayerLevel, deckCardIds);
        }

        private ProduceApplyResultKind ApplyCardOffer(ProduceState state, ProduceCommand command, IRandomStreamSource streams)
        {
            switch (command.Kind)
            {
                case OperationKind.OfferPick:
                    if (command.Arg1 < 0 || command.Arg1 >= state.OfferCards.Count)
                    {
                        return ProduceApplyResultKind.InvalidArgument;
                    }

                    state.AddCard(new CardInstance(state.NextInstanceId, state.OfferCards[command.Arg1], false));
                    state.NextInstanceId++;
                    state.ClearOfferCards();
                    EndWeek(state, streams);
                    return ProduceApplyResultKind.Accepted;
                case OperationKind.OfferDecline:
                    state.ClearOfferCards();
                    EndWeek(state, streams);
                    return ProduceApplyResultKind.Accepted;
                default:
                    // 再抽選・除去の残り回数は MVP では 0（produce.md 3.5）
                    return ProduceApplyResultKind.InvalidArgument;
            }
        }

        /// <summary>行動の終わり。すべての行動がこれを呼ぶ（produce-domain.md 5.2）。</summary>
        private void FinishAction(ProduceState state, bool givesOffer, IRandomStreamSource streams)
        {
            if (givesOffer)
            {
                DrawOffer(state, streams);
            }

            ProceedAfterRewards(state, streams);
        }

        /// <summary>入力待ちではない。次の週の始まりまで進める。</summary>
        private void EndWeek(ProduceState state, IRandomStreamSource streams)
        {
            var scenario = catalog.GetScenario(state.Input.ScenarioId);
            if (state.Week >= scenario.WeekCount)
            {
                throw new InvalidOperationException("最終週は試験で終わります。");
            }

            state.ClearOfferCards();
            state.ClearClassOptionParams();
            state.ClearWeekEvents();
            state.Week++;
            BeginWeek(state, streams);
        }

        private ProduceApplyResultKind ApplyExamResult(ProduceState state, ProduceCommand command, IRandomStreamSource streams)
        {
            if (command.Kind == OperationKind.ExamNoRetry)
            {
                ConcludeExam(state, streams);
                return ProduceApplyResultKind.Accepted;
            }

            // ExamRetry: 試験の開始直前の育成の区分に戻す
            var backup = state.ExamBackup;
            for (var i = 0; i < backup.Parameters.Count; i++)
            {
                state.SetParam(ProduceParams.FromIndex(i), backup.Parameters[i]);
            }

            state.Hp = backup.Hp;
            state.ReplaceDeck(backup.Deck);
            state.NextInstanceId = backup.NextInstanceId;
            state.ReplaceDrinks(backup.Drinks);
            state.ExamRetryLeft--;
            state.Attempt++;
            StartExam(state, streams);
            return ProduceApplyResultKind.Accepted;
        }

        private static ExamKind GetExamKind(WeekDefinition week)
        {
            return week.Kind == WeekKind.MidExam ? ExamKind.Mid : ExamKind.Final;
        }

        private void StartExam(ProduceState state, IRandomStreamSource streams)
        {
            var scenario = catalog.GetScenario(state.Input.ScenarioId);
            var week = scenario.GetWeek(state.Week);
            var idol = catalog.GetIdol(state.Input.IdolId);
            var random = streams.Get(new RandomStreamKey(RandomStreamKind.Lesson, state.Week, state.Attempt));
            var turns = ExamTurnFactory.Create(catalog, idol, GetExamKind(week), state.CopyParams(), random);
            var setup = new LessonSetup(
                week.Kind == WeekKind.MidExam ? LessonKind.MidExam : LessonKind.FinalExam,
                ParamKind.Nothing,
                turns.Count,
                0,
                0,
                new ExamSetup(turns, week.ExamEarlyEndScore));
            var lesson = new LessonState(setup, state.Deck, state.Hp, state.MaxHp, CreateLessonItems(state));
            lessonEngine.Start(lesson, random);
            state.Lesson = lesson;
            state.Phase = ProducePhase.Exam;
            if (lesson.IsFinished)
            {
                FinishExam(state, streams);
            }
        }

        private void FinishExam(ProduceState state, IRandomStreamSource streams)
        {
            var scenario = catalog.GetScenario(state.Input.ScenarioId);
            var week = scenario.GetWeek(state.Week);
            var examKind = GetExamKind(week);
            var result = LessonEngine.GetResult(state.Lesson);
            var npc = ProduceFormulas.NpcScores(week.RivalBaseScore);
            var rank = ProduceFormulas.ExamRank(result.Gained, npc);
            var passed = rank <= ProduceRules.PassRank;
            state.LastExam = new ExamReport(examKind, state.Attempt, result.Gained, rank, npc, passed);
            state.Hp = result.Hp;
            state.Lesson = null;
            if (state.ExamRetryLeft > 0)
            {
                // 合否にかかわらず再挑戦を選べる（produce.md 5.1.1）
                state.Phase = ProducePhase.ExamResult;
                return;
            }

            ConcludeExam(state, streams);
        }

        private void ConcludeExam(ProduceState state, IRandomStreamSource streams)
        {
            var scenario = catalog.GetScenario(state.Input.ScenarioId);
            var report = state.LastExam;
            state.Attempt = 0;
            if (report.Kind == ExamKind.Mid)
            {
                state.MidExam = report;
                if (!report.Passed)
                {
                    FinishProduce(state, ExamResultKind.MidFailed);
                    return;
                }

                AddRankReward(state, scenario, report);
                GainProduceItem(state, streams);
                state.ExamBackup = null;
                EndWeek(state, streams);
                return;
            }

            if (report.Passed)
            {
                AddRankReward(state, scenario, report);
                FinishProduce(state, ExamResultKind.FinalPassed);
                return;
            }

            FinishProduce(state, ExamResultKind.FinalFailed);
        }

        private void AddRankReward(ProduceState state, ScenarioDefinition scenario, ExamReport report)
        {
            state.ProducePt += catalog.GetExamRankPt(report.Kind, report.Rank);
            var reward = catalog.GetExamRankParamAll(report.Kind, report.Rank);
            for (var i = 0; i < ProduceRules.ParamCount; i++)
            {
                var param = ProduceParams.FromIndex(i);
                state.SetParam(param, ProduceFormulas.AddParam(state.GetParam(param), reward, scenario.ParamCap));
            }
        }

        /// <summary>中間試験の合格で育成アイテムを 1 つ得る。候補が無ければ、乱数を引かずに得ない（produce.md 3.7）。</summary>
        private void GainProduceItem(ProduceState state, IRandomStreamSource streams)
        {
            var plan = catalog.GetIdol(state.Input.IdolId).Plan;
            var owned = new HashSet<int>(state.ProduceItems);
            var candidates = new List<int>();
            foreach (var id in catalog.ProduceItemIds)
            {
                var item = catalog.GetProduceItem(id);
                if (item.InExamPool && (item.Plan == plan || item.Plan == Plan.Free) && !owned.Contains(id))
                {
                    candidates.Add(id);
                }
            }

            if (candidates.Count == 0)
            {
                return;
            }

            var random = streams.Get(new RandomStreamKey(RandomStreamKind.Week, state.Week, 0));
            state.AddProduceItem(candidates[RandomOps.NextInt(random, candidates.Count)]);
        }

        private void FinishProduce(ProduceState state, ExamResultKind resultKind)
        {
            var finalTaken = resultKind != ExamResultKind.MidFailed;
            var finalRank = finalTaken ? state.LastExam.Rank : 0;
            var finalScore = finalTaken ? state.LastExam.Score : 0;
            var paramSum = state.GetParam(ParamKind.Singing) + state.GetParam(ParamKind.Rhythm) + state.GetParam(ParamKind.Expression);
            var eval = ProduceFormulas.Evaluate(catalog, paramSum, finalRank, finalScore);
            state.Result = new ProduceResult(resultKind, eval.Value, eval.Rank, finalScore, finalRank);
            state.ExamBackup = null;
            state.Phase = ProducePhase.Finished;
        }
    }
}
