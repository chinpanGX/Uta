using Uta.Server.Api;
using Uta.Server.Application.Produce;
using Uta.Shared.Contracts.Produce;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Uta.Shared.Domain.Tests.Produce;

namespace Uta.Server.Tests.Api;

public class ProduceResponseMapperTests
{
    private static readonly ProduceCatalog Catalog = TestProduceMaster.Create();

    private static ProduceStateResponse Map(Action<ProduceSnapshot> edit)
    {
        var engine = new ProduceEngine(Catalog);
        var streams = new TestRandomStreamSource(1);
        var state = engine.Start(new ProduceStartInput(1, 1, 1, []), streams);
        Assert.Equal(ProduceApplyResultKind.Accepted, engine.Apply(state, ProduceCommand.ChooseLesson(0, ParamKind.Singing), streams));
        var snapshot = ProduceSnapshot.From(state, Catalog);
        edit(snapshot);
        return ProduceResponseMapper.ToStateResponse(new ProduceStateResultFactory(engine, Catalog).Create(snapshot.ToState(Catalog), null, null));
    }

    [Theory]
    [InlineData(ProducePhase.CardOffer, new[] { 101, 102 })]
    [InlineData(ProducePhase.DrinkOrganize, new int[0])]
    public void ToStateResponse_CardChoices_OnlyInCardOffer(ProducePhase phase, int[] expected)
    {
        var response = Map(x =>
        {
            x.Lesson = null;
            x.Phase = phase;
            x.OfferCards = [101, 102];
        });

        Assert.Equal(expected, response.CardChoiceMasterIds);
    }

    [Fact]
    public void ToStateResponse_DrinksAndItems_Mapped()
    {
        var response = Map(x =>
        {
            x.Drinks = [1, 104, 104];
            x.PendingDrinkId = 2;
            x.ProduceItems = [301, 1];
            x.Lesson.Items = [new LessonItemSnapshot { ItemId = 301, RemainingCount = 1 }, new LessonItemSnapshot { ItemId = 1, RemainingCount = -1 }];
        });

        Assert.Equal([1, 104, 104], response.DrinkMasterIds);
        Assert.Equal(2, response.PendingDrinkMasterId);
        Assert.Equal([301, 1], response.ProduceItemMasterIds);
        Assert.Equal([1, -1], response.Lesson.ProduceItemRemainingCounts);
    }

    [Fact]
    public void ToStateResponse_NoSession_EmptyArrays()
    {
        var response = ProduceResponseMapper.ToStateResponse(new ProduceStateResult(null, [], [], [], null, null, []));

        Assert.Empty(response.DrinkMasterIds);
        Assert.Equal(0, response.PendingDrinkMasterId);
        Assert.Empty(response.ProduceItemMasterIds);
    }
}
