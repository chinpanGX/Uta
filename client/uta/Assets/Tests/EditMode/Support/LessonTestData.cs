using System;
using System.Collections.Generic;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    internal static class LessonTestData
    {
        public static Uta.MasterData.MemoryDatabase Db()
        {
            return TestMasterData.Build(b =>
            {
                b.Append(new[]
                {
                    new Uta.MasterData.Card { CardId = 1, Name = "テストカード", Plan = Uta.MasterData.Plan.Free, Type = Uta.MasterData.CardType.Active, Rarity = Uta.MasterData.Rarity.SR, UnlockLv = 1 },
                    new Uta.MasterData.Card { CardId = 2, Name = "不調カード", Plan = Uta.MasterData.Plan.Free, Type = Uta.MasterData.CardType.Trouble, Rarity = Uta.MasterData.Rarity.N, UnlockLv = 1 },
                });
                b.Append(new[]
                {
                    new Uta.MasterData.CardFace { CardId = 1, Face = Uta.MasterData.CardFaceKind.Normal, EffectGroupId = 10, Description = "通常の説明" },
                    new Uta.MasterData.CardFace { CardId = 1, Face = Uta.MasterData.CardFaceKind.Enhanced, EffectGroupId = 11, Description = "強化の説明" },
                    new Uta.MasterData.CardFace { CardId = 2, Face = Uta.MasterData.CardFaceKind.Normal, EffectGroupId = 12, Description = "不調の説明" },
                });
                b.Append(new[]
                {
                    new Uta.MasterData.Drink { DrinkId = 1, Name = "テストドリンク", Plan = Uta.MasterData.Plan.Free, EffectGroupId = 10, Description = "ドリンクの説明" },
                    new Uta.MasterData.Drink { DrinkId = 2, Name = "理論ドリンク", Plan = Uta.MasterData.Plan.Logic, EffectGroupId = 10, Description = "理論の説明" },
                });
                b.Append(new[]
                {
                    new Uta.MasterData.ProduceItem { ProduceItemId = 1, Name = "テストアイテム", Plan = Uta.MasterData.Plan.Free, Trigger = Uta.MasterData.PersistentTrigger.TurnEnd, EffectGroupId = 10, LimitPerLesson = 2, Description = "アイテムの説明" },
                    new Uta.MasterData.ProduceItem { ProduceItemId = 2, Name = "常駐アイテム", Plan = Uta.MasterData.Plan.Free, Trigger = Uta.MasterData.PersistentTrigger.LessonStart, EffectGroupId = 10, Description = "常駐の説明" },
                });
            });
        }

        public static ICardCatalog Catalog()
        {
            var cards = new[]
            {
                new CardRow(1, Plan.Free, CardType.Active, Rarity.SR, 1, false, false, false),
                new CardRow(2, Plan.Free, CardType.Trouble, Rarity.N, 1, false, false, false),
            };
            var faces = new[]
            {
                new CardFaceRow(1, CardFaceKind.Normal, 10, 0),
                new CardFaceRow(1, CardFaceKind.Enhanced, 11, 0),
                new CardFaceRow(2, CardFaceKind.Normal, 12, 0),
            };
            var costs = new[]
            {
                new CardCostRow(1, CardFaceKind.Normal, 1, CostKind.Consume, 4),
                new CardCostRow(1, CardFaceKind.Enhanced, 1, CostKind.Consume, 3),
            };
            var effects = new[]
            {
                new EffectRow(10, 1, EffectOp.GainParam, StatusKind.Nothing, PersistentTrigger.Nothing, 9, 0, 0, 0, 0, 0, 0),
                new EffectRow(11, 1, EffectOp.GainParam, StatusKind.Nothing, PersistentTrigger.Nothing, 14, 0, 0, 0, 0, 0, 0),
                new EffectRow(12, 1, EffectOp.GainParam, StatusKind.Nothing, PersistentTrigger.Nothing, 0, 0, 0, 0, 0, 0, 0),
            };
            return CardCatalog.Create(cards, faces, costs, effects, new ConditionRow[0]);
        }

        public static LessonCardDtoFactory Cards()
        {
            return new LessonCardDtoFactory(new SkillCardRowDtoFactory(Catalog(), Db()));
        }

        public static DrinkDtoFactory Drinks()
        {
            return new DrinkDtoFactory(Db());
        }

        public static ProduceItemDtoFactory Items()
        {
            return new ProduceItemDtoFactory(Db());
        }

        public static ProduceLesson Lesson(LessonKind kind = LessonKind.Normal, ParamKind target = ParamKind.Rhythm, int maxTurns = 6, int turn = 1,
            int paramGained = 0, int shield = 0, int usesLeft = 1, int[] hand = null, bool[] usableHand = null, int[] drawPile = null,
            int[] discard = null, int[] exiled = null, int[] statusValues = null, ProduceParamBonus[] paramBonuses = null, int[] lessonEnhanced = null,
            ProduceExamTurn[] examTurns = null, int[] npcScores = null, int[] produceItemRemainingCounts = null)
        {
            return new ProduceLesson(kind, target, maxTurns, 85, 170,
                examTurns ?? Array.Empty<ProduceExamTurn>(), turn, shield, usesLeft, paramGained,
                hand ?? Array.Empty<int>(), usableHand ?? Array.Empty<bool>(), drawPile ?? Array.Empty<int>(), discard ?? Array.Empty<int>(),
                exiled ?? Array.Empty<int>(), statusValues ?? Array.Empty<int>(), paramBonuses ?? Array.Empty<ProduceParamBonus>(),
                Array.Empty<ProducePersistent>(), lessonEnhanced ?? Array.Empty<int>(), npcScores ?? Array.Empty<int>(),
                produceItemRemainingCounts ?? Array.Empty<int>());
        }

        public static ProduceStateResult State(ProducePhase phase = ProducePhase.Lesson, ProduceLesson lesson = null, ProduceExamResult examResult = null,
            ProduceEndResult result = null, int operationNumber = 1, int hp = 18, int maxHp = 30, int examRetryLeft = 1, int singing = 100,
            int rhythm = 200, int expression = 300, ProduceDeckCard[] deck = null, int[] drinks = null, int pendingDrinkId = 0, int[] produceItems = null)
        {
            return new ProduceStateResult(operationNumber, phase, 1, 1, 1, singing, rhythm, expression, hp, maxHp, examRetryLeft,
                deck ?? new[] { new ProduceDeckCard(1, 1, false), new ProduceDeckCard(2, 2, false), new ProduceDeckCard(3, 1, true) },
                new List<ProduceWeekAction>(), new List<ProduceClassOption>(), new List<int>(), lesson, examResult, result,
                drinks ?? new int[0], pendingDrinkId, produceItems ?? new int[0]);
        }
    }
}
