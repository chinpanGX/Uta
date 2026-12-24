using Uta.Server.Infrastructure;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Uta.Shared.Domain.Tests.Produce;

namespace Uta.Server.Tests.MasterData;

public class ProduceCatalogFactoryTests
{
    private static readonly ProduceCatalog Catalog = ProduceCatalogFactory.Create(MasterDataLoader.Load(), CardCatalogFactory.Create(MasterDataLoader.Load()));

    [Fact]
    public void Create_FromMaster_Succeeds()
    {
        Assert.Equal(3, Catalog.GetScenario(1).WeekCount);
        Assert.Equal(13, Catalog.GetScenario(2).WeekCount);
        Assert.Equal(16, Catalog.GetScenario(3).WeekCount);
        Assert.Equal(18, Catalog.GetScenario(4).WeekCount);
        Assert.Equal(6, Catalog.GetScenario(4).RestStartWeek);
        Assert.NotNull(Catalog.GetIdol(1));
        Assert.Equal(12, Catalog.DrinkIds.Count);
        Assert.Equal(10, Catalog.ProduceItemIds.Count);
        Assert.Equal(301, Catalog.GetIdol(1).UniqueItemId);
        Assert.Equal(5000, Catalog.GetScenario(1).ClearDrinkRatePerTenThousand);
        Assert.Equal(PersistentTrigger.TurnStart, Catalog.GetProduceItem(2).Trigger);
        Assert.Equal(2, Catalog.GetProduceItem(2).LimitPerLesson);
        Assert.True(Catalog.GetProduceItem(2).InExamPool);
    }

    [Fact]
    public void Create_FromMaster_DrinkAndItemContents()
    {
        var drink = Catalog.GetDrink(103).Effects;
        Assert.Equal([EffectOp.AddStatus, EffectOp.AddShield], drink.Select(x => x.Op));
        Assert.Equal([1, 9], drink.Select(x => x.Value));

        var item = Catalog.GetProduceItem(303);
        var condition = Assert.Single(item.Conditions);
        Assert.Equal(3, condition.Value);
        var effect = Assert.Single(item.Effects);
        Assert.Equal(EffectOp.AddStatus, effect.Op);
        Assert.Equal(StatusKind.Focus, effect.Status);
        Assert.Equal(2, effect.Value);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    [InlineData(2, 2)]
    [InlineData(2, 3)]
    [InlineData(2, 4)]
    [InlineData(3, 1)]
    [InlineData(3, 2)]
    [InlineData(3, 3)]
    [InlineData(3, 4)]
    [InlineData(4, 1)]
    [InlineData(4, 2)]
    [InlineData(4, 3)]
    [InlineData(4, 4)]
    public void BotPlay_FromMaster_ReachesFinished(int scenarioId, int idolId)
    {
        var engine = new ProduceEngine(Catalog);
        var streams = new TestRandomStreamSource(1);
        var state = engine.Start(new ProduceStartInput(scenarioId, idolId, 1, new SupportCardInput[0]), streams);

        ProduceBot.Run(engine, Catalog, state, streams);

        Assert.Equal(ProducePhase.Finished, state.Phase);
    }
}
