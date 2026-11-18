using NUnit.Framework;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Lesson;

namespace Uta.Client.Tests
{
    public sealed class ClassDtoFactoryTests
    {
        [Test]
        public void Create_BuildsHeaderAndLabels()
        {
            var state = TestProduce.StateResult(classOptions: new[]
            {
                new ProduceClassOption(0, 8, ParamKind.Singing, 40, true, true),
                new ProduceClassOption(1, 0, ParamKind.Expression, 15, false, false),
            });

            var dto = new ClassDtoFactory().Create(state);

            Assert.AreEqual("授業　体力 30 / 30", dto.Header);
            Assert.AreEqual(2, dto.Options.Count);
            Assert.AreEqual(0, dto.Options[0].Index);
            Assert.AreEqual("体力 8: 歌唱 +40 / スキルカード 1 枚", dto.Options[0].Label);
            Assert.IsTrue(dto.Options[0].Enabled);
            Assert.AreEqual(1, dto.Options[1].Index);
            Assert.AreEqual("コストなし: 表現 +15", dto.Options[1].Label);
            Assert.IsFalse(dto.Options[1].Enabled);
        }

        [Test]
        public void ConfirmText_AppendsQuestion()
        {
            var option = new ProduceClassOption(0, 8, ParamKind.Singing, 40, true, true);

            Assert.AreEqual("体力 8: 歌唱 +40 / スキルカード 1 枚 を選びます。よろしいですか？", new ClassDtoFactory().ConfirmText(option));
        }
    }
}
