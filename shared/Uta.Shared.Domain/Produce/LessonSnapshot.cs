using System;
using System.Collections.Generic;
using Uta.Shared.Domain.Lesson;

namespace Uta.Shared.Domain.Produce
{
    /// <summary>カードのインスタンスの保存用の写し。</summary>
    public sealed class CardInstanceSnapshot
    {
        public int InstanceId { get; set; }
        public int CardId { get; set; }
        public bool Enhanced { get; set; }
    }

    /// <summary>パラメータ上昇量増加の保存用の写し。</summary>
    public sealed class ParamBonusSnapshot
    {
        public int Percent { get; set; }
        public int RemainingTurns { get; set; }
        public bool SkipNextDecrement { get; set; }
    }

    /// <summary>育成アイテムの保存用の写し。中身は育成アイテムの定義から復元する。</summary>
    public sealed class LessonItemSnapshot
    {
        public int ItemId { get; set; }

        /// <summary>残り回数。-1 は無制限</summary>
        public int RemainingCount { get; set; }
    }

    /// <summary>持続効果の保存用の写し。中身は由来の定義の Effects[EffectIndex] から復元する。</summary>
    public sealed class PersistentSnapshot
    {
        public PersistentOriginKind OriginKind { get; set; }

        /// <summary>由来がカードならカード ID、ドリンクならドリンク ID</summary>
        public int OriginId { get; set; }

        /// <summary>強化版の面か。ドリンクでは偽</summary>
        public bool Enhanced { get; set; }

        /// <summary>由来の Effects の中の位置</summary>
        public int EffectIndex { get; set; }

        public int RemainingTurns { get; set; }
        public int RemainingCount { get; set; }
        public long GrantOrder { get; set; }
        public bool SkipNextDecrement { get; set; }
    }

    /// <summary>LessonState の保存用の平らな写し（produce-domain.md 6.1）。</summary>
    public sealed class LessonSnapshot
    {
        public LessonKind Kind { get; set; }
        public ParamKind TargetParam { get; set; }
        public int MaxTurns { get; set; }
        public int ClearTarget { get; set; }
        public int PerfectTarget { get; set; }
        public ParamKind[] ExamTurnParams { get; set; } = new ParamKind[0];
        public int[] ExamTurnScoreBonusPercents { get; set; } = new int[0];
        public int ExamEarlyEndScore { get; set; }
        public CardInstanceSnapshot[] Deck { get; set; } = new CardInstanceSnapshot[0];
        public int[] DrawPile { get; set; } = new int[0];
        public int[] Hand { get; set; } = new int[0];
        public int[] Discard { get; set; } = new int[0];
        public int[] Exiled { get; set; } = new int[0];
        public int[] StatusValues { get; set; } = new int[0];
        public bool[] StatusSkipNextDecrement { get; set; } = new bool[0];
        public ParamBonusSnapshot[] ParamBonuses { get; set; } = new ParamBonusSnapshot[0];
        public PersistentSnapshot[] Persistents { get; set; } = new PersistentSnapshot[0];
        public int[] LessonEnhanced { get; set; } = new int[0];
        public LessonItemSnapshot[] Items { get; set; } = new LessonItemSnapshot[0];
        public int Turn { get; set; }
        public LessonPhase Phase { get; set; }
        public int Hp { get; set; }
        public int MaxHp { get; set; }
        public int Shield { get; set; }
        public int UsesLeft { get; set; }
        public int ParamGained { get; set; }
        public long NextGrantOrder { get; set; }

        /// <summary>
        /// 状態から写しを作る。持続効果の由来は catalog から見つける（catalog は状態を動かしたエンジンのカタログと同じインスタンスであること）。
        /// </summary>
        public static LessonSnapshot From(LessonState state, ProduceCatalog catalog)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            if (state.Scheduled.Count > 0)
            {
                throw new NotSupportedException("発動予約は保存できません。");
            }

            var setup = state.Setup;
            var snapshot = new LessonSnapshot
            {
                Kind = setup.Kind,
                TargetParam = setup.TargetParam,
                MaxTurns = setup.MaxTurns,
                ClearTarget = setup.ClearTarget,
                PerfectTarget = setup.PerfectTarget,
                Turn = state.Turn,
                Phase = state.Phase,
                Hp = state.Hp,
                MaxHp = state.MaxHp,
                Shield = state.Shield,
                UsesLeft = state.UsesLeft,
                ParamGained = state.ParamGained,
                NextGrantOrder = state.NextGrantOrder,
            };

            if (setup.Exam != null)
            {
                var turnCount = setup.Exam.Turns.Count;
                snapshot.ExamTurnParams = new ParamKind[turnCount];
                snapshot.ExamTurnScoreBonusPercents = new int[turnCount];
                for (var i = 0; i < turnCount; i++)
                {
                    snapshot.ExamTurnParams[i] = setup.Exam.Turns[i].Param;
                    snapshot.ExamTurnScoreBonusPercents[i] = setup.Exam.Turns[i].ScoreBonusPercent;
                }

                snapshot.ExamEarlyEndScore = setup.Exam.EarlyEndScore;
            }

            snapshot.Deck = CopyCards(state.Deck);
            snapshot.DrawPile = CopyInts(state.Zones.DrawPile);
            snapshot.Hand = CopyInts(state.Zones.Hand);
            snapshot.Discard = CopyInts(state.Zones.Discard);
            snapshot.Exiled = CopyInts(state.Zones.Exiled);

            snapshot.StatusValues = new int[StatusSet.KindCount];
            snapshot.StatusSkipNextDecrement = new bool[StatusSet.KindCount];
            for (var i = 0; i < StatusSet.KindCount; i++)
            {
                snapshot.StatusValues[i] = state.Statuses.Get((StatusKind)i);
                snapshot.StatusSkipNextDecrement[i] = state.Statuses.IsSkipNextDecrement((StatusKind)i);
            }

            snapshot.ParamBonuses = new ParamBonusSnapshot[state.ParamBonuses.Count];
            for (var i = 0; i < snapshot.ParamBonuses.Length; i++)
            {
                var bonus = state.ParamBonuses[i];
                snapshot.ParamBonuses[i] = new ParamBonusSnapshot
                {
                    Percent = bonus.Percent,
                    RemainingTurns = bonus.RemainingTurns,
                    SkipNextDecrement = bonus.SkipNextDecrement,
                };
            }

            snapshot.Persistents = new PersistentSnapshot[state.Persistents.Count];
            for (var i = 0; i < snapshot.Persistents.Length; i++)
            {
                var persistent = state.Persistents[i];
                var snap = FindOrigin(catalog, persistent);
                snap.RemainingTurns = persistent.RemainingTurns;
                snap.RemainingCount = persistent.RemainingCount;
                snap.GrantOrder = persistent.GrantOrder;
                snap.SkipNextDecrement = persistent.SkipNextDecrement;
                snapshot.Persistents[i] = snap;
            }

            snapshot.LessonEnhanced = CopyInts(state.LessonEnhanced);
            snapshot.Items = new LessonItemSnapshot[state.Items.Count];
            for (var i = 0; i < snapshot.Items.Length; i++)
            {
                snapshot.Items[i] = new LessonItemSnapshot { ItemId = state.Items[i].ItemId, RemainingCount = state.Items[i].RemainingCount };
            }

            return snapshot;
        }

        /// <summary>写しから状態を作り直す。復元できない値は ArgumentException。</summary>
        public LessonState ToState(ProduceCatalog catalog)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            RequireNotNull(ExamTurnParams, nameof(ExamTurnParams));
            RequireNotNull(ExamTurnScoreBonusPercents, nameof(ExamTurnScoreBonusPercents));
            RequireNotNull(Deck, nameof(Deck));
            RequireNotNull(DrawPile, nameof(DrawPile));
            RequireNotNull(Hand, nameof(Hand));
            RequireNotNull(Discard, nameof(Discard));
            RequireNotNull(Exiled, nameof(Exiled));
            RequireNotNull(StatusValues, nameof(StatusValues));
            RequireNotNull(StatusSkipNextDecrement, nameof(StatusSkipNextDecrement));
            RequireNotNull(ParamBonuses, nameof(ParamBonuses));
            RequireNotNull(Persistents, nameof(Persistents));
            RequireNotNull(LessonEnhanced, nameof(LessonEnhanced));
            RequireNotNull(Items, nameof(Items));
            RequireNoNullElement(Deck, nameof(Deck));
            RequireNoNullElement(ParamBonuses, nameof(ParamBonuses));
            RequireNoNullElement(Persistents, nameof(Persistents));
            RequireNoNullElement(Items, nameof(Items));

            if (StatusValues.Length != StatusSet.KindCount)
            {
                throw new ArgumentException(nameof(StatusValues) + ": 長さが " + StatusSet.KindCount + " ではありません。");
            }

            if (StatusSkipNextDecrement.Length != StatusSet.KindCount)
            {
                throw new ArgumentException(nameof(StatusSkipNextDecrement) + ": 長さが " + StatusSet.KindCount + " ではありません。");
            }

            if (ExamTurnParams.Length != ExamTurnScoreBonusPercents.Length)
            {
                throw new ArgumentException(nameof(ExamTurnScoreBonusPercents) + ": ExamTurnParams と長さが違います。");
            }

            ExamSetup exam = null;
            if (Kind == LessonKind.MidExam || Kind == LessonKind.FinalExam)
            {
                var turns = new ExamTurn[ExamTurnParams.Length];
                for (var i = 0; i < turns.Length; i++)
                {
                    turns[i] = new ExamTurn(ExamTurnParams[i], ExamTurnScoreBonusPercents[i]);
                }

                exam = new ExamSetup(turns, ExamEarlyEndScore);
            }

            var setup = new LessonSetup(Kind, TargetParam, MaxTurns, ClearTarget, PerfectTarget, exam);

            var persistentEffects = new PersistentEffect[Persistents.Length];
            for (var i = 0; i < persistentEffects.Length; i++)
            {
                var p = Persistents[i];
                var effects = OriginEffects(catalog, p);
                if (p.EffectIndex < 0 || p.EffectIndex >= effects.Count)
                {
                    throw new ArgumentException(nameof(Persistents) + ": EffectIndex が範囲外です。");
                }

                var effect = effects[p.EffectIndex];
                if (effect.Op != EffectOp.AddPersistent)
                {
                    throw new ArgumentException(nameof(Persistents) + ": EffectIndex の効果が持続効果ではありません。");
                }

                persistentEffects[i] = new PersistentEffect(effect.Trigger, effect.Children, p.RemainingTurns, p.RemainingCount, p.GrantOrder, p.SkipNextDecrement);
            }

            var bonusEntries = new ParamBonusEntry[ParamBonuses.Length];
            for (var i = 0; i < bonusEntries.Length; i++)
            {
                var b = ParamBonuses[i];
                bonusEntries[i] = new ParamBonusEntry(b.Percent, b.RemainingTurns, b.SkipNextDecrement);
            }

            var items = new LessonItem[Items.Length];
            for (var i = 0; i < items.Length; i++)
            {
                RequireId(catalog.ProduceItemIds, Items[i].ItemId, nameof(Items));
                items[i] = CreateItem(catalog.GetProduceItem(Items[i].ItemId), Items[i].RemainingCount);
            }

            return new LessonState(
                setup,
                ToInstances(Deck),
                new Zones(DrawPile, Hand, Discard, Exiled),
                new StatusSet(StatusValues, StatusSkipNextDecrement),
                bonusEntries,
                new ScheduledEffect[0],
                persistentEffects,
                LessonEnhanced,
                Turn,
                Phase,
                Hp,
                MaxHp,
                Shield,
                UsesLeft,
                ParamGained,
                NextGrantOrder,
                items);
        }

        internal static LessonItem CreateItem(ProduceItemDefinition item, int remainingCount)
        {
            return new LessonItem(item.ProduceItemId, item.Trigger, item.Conditions, item.Effects, remainingCount);
        }

        /// <summary>昇順の ids に id が無ければ ArgumentException。</summary>
        internal static void RequireId(IReadOnlyList<int> ids, int id, string name)
        {
            if (!ContainsId(ids, id))
            {
                throw new ArgumentException(name + ": 未知の ID " + id + " です。");
            }
        }

        private static IReadOnlyList<EffectDef> OriginEffects(ProduceCatalog catalog, PersistentSnapshot persistent)
        {
            switch (persistent.OriginKind)
            {
                case PersistentOriginKind.Card:
                    RequireId(catalog.Cards.CardIds, persistent.OriginId, nameof(Persistents));
                    var card = catalog.Cards.Get(persistent.OriginId);
                    if (persistent.Enhanced && card.Enhanced == null)
                    {
                        throw new ArgumentException(nameof(Persistents) + ": カード " + persistent.OriginId + " に強化版の面がありません。");
                    }

                    return (persistent.Enhanced ? card.Enhanced : card.Base).Effects;
                case PersistentOriginKind.Drink:
                    RequireId(catalog.DrinkIds, persistent.OriginId, nameof(Persistents));
                    return catalog.GetDrink(persistent.OriginId).Effects;
                default:
                    throw new ArgumentException(nameof(Persistents) + ": 由来の種類が不正です。");
            }
        }

        private static bool ContainsId(IReadOnlyList<int> ids, int id)
        {
            var low = 0;
            var high = ids.Count - 1;
            while (low <= high)
            {
                var mid = low + (high - low) / 2;
                if (ids[mid] == id)
                {
                    return true;
                }

                if (ids[mid] < id)
                {
                    low = mid + 1;
                }
                else
                {
                    high = mid - 1;
                }
            }

            return false;
        }

        internal static CardInstanceSnapshot[] CopyCards(IReadOnlyList<CardInstance> cards)
        {
            var result = new CardInstanceSnapshot[cards.Count];
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = new CardInstanceSnapshot
                {
                    InstanceId = cards[i].InstanceId,
                    CardId = cards[i].CardId,
                    Enhanced = cards[i].Enhanced,
                };
            }

            return result;
        }

        internal static CardInstance[] ToInstances(CardInstanceSnapshot[] cards)
        {
            var result = new CardInstance[cards.Length];
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = new CardInstance(cards[i].InstanceId, cards[i].CardId, cards[i].Enhanced);
            }

            return result;
        }

        internal static int[] CopyInts(IEnumerable<int> values)
        {
            return new List<int>(values).ToArray();
        }

        internal static void RequireNotNull(object value, string name)
        {
            if (value == null)
            {
                throw new ArgumentException(name + ": null です。");
            }
        }

        internal static void RequireNoNullElement<T>(T[] values, string name)
            where T : class
        {
            for (var i = 0; i < values.Length; i++)
            {
                if (values[i] == null)
                {
                    throw new ArgumentException(name + ": " + i + " 番目の要素が null です。");
                }
            }
        }

        /// <summary>由来と効果の位置だけを埋めた PersistentSnapshot を返す。</summary>
        private static PersistentSnapshot FindOrigin(ProduceCatalog catalog, PersistentEffect persistent)
        {
            foreach (var id in catalog.Cards.CardIds)
            {
                var card = catalog.Cards.Get(id);
                for (var face = 0; face < 2; face++)
                {
                    var enhanced = face == 1;
                    var cardFace = enhanced ? card.Enhanced : card.Base;
                    var index = cardFace == null ? -1 : FindEffectIndex(cardFace.Effects, persistent);
                    if (index >= 0)
                    {
                        return new PersistentSnapshot { OriginKind = PersistentOriginKind.Card, OriginId = id, Enhanced = enhanced, EffectIndex = index };
                    }
                }
            }

            foreach (var id in catalog.DrinkIds)
            {
                var index = FindEffectIndex(catalog.GetDrink(id).Effects, persistent);
                if (index >= 0)
                {
                    return new PersistentSnapshot { OriginKind = PersistentOriginKind.Drink, OriginId = id, EffectIndex = index };
                }
            }

            throw new InvalidOperationException("持続効果の由来が見つかりません。");
        }

        /// <summary>無ければ -1。</summary>
        private static int FindEffectIndex(IReadOnlyList<EffectDef> effects, PersistentEffect persistent)
        {
            for (var i = 0; i < effects.Count; i++)
            {
                if (effects[i].Op == EffectOp.AddPersistent && ReferenceEquals(effects[i].Children, persistent.Effects))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
