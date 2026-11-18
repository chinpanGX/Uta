using System;
using NUnit.Framework;
using Uta.Client.Application.Produce;

namespace Uta.Client.Tests
{
    public sealed class ProduceChangeTests
    {
        [Test]
        public void Create_ComputesDifferences()
        {
            var prev = TestProduce.StateResult(singing: 100, hp: 30);
            var cur = TestProduce.StateResult(singing: 140, hp: 22);

            var change = ProduceChange.Create(prev, cur);

            Assert.AreEqual(40, change.Singing);
            Assert.AreEqual(0, change.Rhythm);
            Assert.AreEqual(0, change.Expression);
            Assert.AreEqual(-8, change.Hp);
        }

        [Test]
        public void Create_PrevNull_AllZero()
        {
            var change = ProduceChange.Create(null, TestProduce.StateResult());

            Assert.IsTrue(change.IsEmpty);
        }

        [Test]
        public void Create_CurNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ProduceChange.Create(TestProduce.StateResult(), null));
        }

        [Test]
        public void IsEmpty_OneNonZero_False()
        {
            Assert.IsFalse(new ProduceChange(0, 0, 1, 0).IsEmpty);
            Assert.IsTrue(new ProduceChange(0, 0, 0, 0).IsEmpty);
        }
    }
}
