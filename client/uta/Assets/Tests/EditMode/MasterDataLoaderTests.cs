using System;
using System.Collections;
using System.IO;
using System.Linq;
using ZLinq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Uta.Client.Infrastructure;
using UnityEngine.TestTools;
using Uta.MasterData;

namespace Uta.Client.Tests
{
    public class MasterDataLoaderTests
    {
        private static byte[] ReadBundled()
        {
            return File.ReadAllBytes(UnityEngine.Application.streamingAssetsPath + "/" + MasterDataLoader.RelativePath);
        }

        [Test]
        public void Load_Bundled_ReturnsDatabase()
        {
            var db = MasterDataLoader.Load(ReadBundled());

            Assert.AreEqual(36, db.CardTable.Count, "CardTable");
            Assert.AreEqual(72, db.CardFaceTable.Count, "CardFaceTable");
            Assert.AreEqual(72, db.CardCostTable.Count, "CardCostTable");
            Assert.AreEqual(155, db.EffectTable.Count, "EffectTable");
            Assert.AreEqual(22, db.ConditionTable.Count, "ConditionTable");
            Assert.AreEqual(4, db.ScenarioTable.Count, "ScenarioTable");
            Assert.AreEqual(50, db.ScenarioWeekTable.Count, "ScenarioWeekTable");
            Assert.AreEqual(52, db.WeekActionSlotTable.Count, "WeekActionSlotTable");
            Assert.AreEqual(35, db.ClassOptionTable.Count, "ClassOptionTable");
            Assert.AreEqual(4, db.ExamPatternTable.Count, "ExamPatternTable");
            Assert.AreEqual(6, db.ExamRankRewardTable.Count, "ExamRankRewardTable");
            Assert.AreEqual(1, db.ScoreBonusSettingTable.Count, "ScoreBonusSettingTable");
            Assert.AreEqual(7, db.EvaluationScoreBandTable.Count, "EvaluationScoreBandTable");
            Assert.AreEqual(13, db.EvaluationRankTable.Count, "EvaluationRankTable");
            Assert.AreEqual(4, db.OfferRarityWeightTable.Count, "OfferRarityWeightTable");
            Assert.AreEqual(100, db.PlayerLevelExpTable.Count, "PlayerLevelExpTable");
            Assert.AreEqual(12, db.DrinkTable.Count, "DrinkTable");
            Assert.AreEqual(10, db.ProduceItemTable.Count, "ProduceItemTable");
            Assert.AreEqual(4, db.IdolTable.Count, "IdolTable");
            Assert.AreEqual(12, db.IdolRecommendDeckTable.Count, "IdolRecommendDeckTable");
            Assert.AreEqual(5, db.CommonDeckCardTable.Count, "CommonDeckCardTable");
            Assert.AreEqual(10, db.SupportCardTable.Count, "SupportCardTable");
            Assert.AreEqual(16, db.SupportAbilityTable.Count, "SupportAbilityTable");
            Assert.AreEqual(147, db.SupportLevelCostTable.Count, "SupportLevelCostTable");
            Assert.AreEqual(15, db.SupportLevelCapTable.Count, "SupportLevelCapTable");
            Assert.AreEqual(5, db.InitialSupportCardTable.Count, "InitialSupportCardTable");
            Assert.AreEqual(1, db.InitialSettingTable.Count, "InitialSettingTable");
            Assert.AreEqual(1, db.GachaTable.Count, "GachaTable");
            Assert.AreEqual(2, db.GachaDetailTableTable.Count, "GachaDetailTableTable");
            Assert.AreEqual(21, db.GachaTableEntryTable.Count, "GachaTableEntryTable");
            Assert.AreEqual(2, db.GachaCeilingItemTable.Count, "GachaCeilingItemTable");
            Assert.AreEqual(6, db.DuplicateConversionTable.Count, "DuplicateConversionTable");
            Assert.AreEqual("中級（仮）", db.ScenarioTable.FindByScenarioId(3).Name, "ScenarioTable 3 の Name");
            Assert.AreEqual("上級（仮）", db.ScenarioTable.FindByScenarioId(4).Name, "ScenarioTable 4 の Name");
            Assert.AreEqual(6, db.ScenarioTable.FindByScenarioId(4).RestStartWeek, "ScenarioTable 4 の RestStartWeek");
        }

        [Test]
        public void Load_Bundled_CardTextsAreNotBlank()
        {
            var db = MasterDataLoader.Load(ReadBundled());

            var blankNames = db.CardTable.All.Where(x => string.IsNullOrWhiteSpace(x.Name)).Select(x => x.CardId).ToList();
            CollectionAssert.IsEmpty(blankNames, "Name が空の CardId");

            var blankDescriptions = db.CardFaceTable.All
                .Where(x => string.IsNullOrWhiteSpace(x.Description))
                .Select(x => x.CardId + ":" + x.Face)
                .ToList();
            CollectionAssert.IsEmpty(blankDescriptions, "Description が空の面");

            Assert.AreEqual("まっすぐ一声", db.CardTable.FindByCardId(1).Name);
        }

        [Test]
        public void Load_NotMasterData_ThrowsInvalidOperation()
        {
            var exception = Assert.Throws<InvalidOperationException>(() => MasterDataLoader.Load(new byte[] { 1, 2, 3 }));
            StringAssert.Contains("NotMasterData", exception.Message);
            StringAssert.DoesNotContain(MasterDataSchema.Hash, exception.Message);
        }

        [Test]
        public void Load_Null_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => MasterDataLoader.Load(null));
        }

        [Test]
        public void Load_TamperedPayload_ThrowsInvalidOperation()
        {
            var bytes = ReadBundled();
            bytes[bytes.Length - 1] ^= 0xFF;
            Assert.Throws<InvalidOperationException>(() => MasterDataLoader.Load(bytes));
        }

        [Test]
        public void Load_Truncated_ThrowsInvalidOperation()
        {
            var bytes = ReadBundled();
            Array.Resize(ref bytes, bytes.Length / 2);
            Assert.Throws<InvalidOperationException>(() => MasterDataLoader.Load(bytes));
        }

        [UnityTest]
        public IEnumerator LoadFromStreamingAssetsAsync_ReturnsDatabase()
        {
            return UniTask.ToCoroutine(async () =>
            {
                var db = await MasterDataLoader.LoadFromStreamingAssetsAsync();
                Assert.AreEqual(36, db.CardTable.Count);
            });
        }

        [UnityTest]
        public IEnumerator LoadFromStreamingAssetsAsync_Cancelled_Throws()
        {
            return UniTask.ToCoroutine(async () =>
            {
                try
                {
                    await MasterDataLoader.LoadFromStreamingAssetsAsync(new CancellationToken(true));
                    Assert.Fail("OperationCanceledException が投げられなかった");
                }
                catch (OperationCanceledException)
                {
                }
            });
        }
    }
}
