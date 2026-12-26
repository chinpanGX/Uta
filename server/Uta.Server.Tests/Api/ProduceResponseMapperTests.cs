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

    private static ProduceStateResponse MapPhase(ProducePhase phase) => Map(x => SetPhase(x, phase));

    private static void SetPhase(ProduceSnapshot x, ProducePhase phase)
    {
        x.Lesson = null;
        x.Phase = phase;
        x.ProducePt = 200;
        x.OutingEventId = 3;
        x.OutingOptionIndex = phase == ProducePhase.CardSelect ? 1 : -1;
        x.ConsultCards = [1, 2];
        x.ConsultDiscountIndex = 0;
        x.ConsultEnhanced = true;
    }

    [Fact]
    public void ToStateResponse_Outing_OnlyInWeekSelect()
    {
        var response = MapPhase(ProducePhase.WeekSelect);

        Assert.Equal(200, response.ProducePt);
        Assert.Equal(3, response.Outing.OutingEventMasterId);
        Assert.NotEmpty(response.Outing.Options);
        Assert.Null(MapPhase(ProducePhase.Consult).Outing);
        Assert.Null(MapPhase(ProducePhase.CardSelect).Outing);
    }

    [Fact]
    public void ToStateResponse_Consult_OnlyInConsult()
    {
        var uniqueInstanceId = 0;
        var enhancedInstanceId = 0;
        var consult = Map(x =>
        {
            SetPhase(x, ProducePhase.Consult);
            x.ConsultEnhanceCount = 1;
            x.ConsultRemoveCount = 2;
            // 固有カードは強化だけ、強化済みのカードは削除だけができるので、対象の並びが違う中身になる
            var uniqueCardId = Catalog.GetIdol(1).UniqueCardId;
            uniqueInstanceId = x.Deck.Where(c => c.CardId == uniqueCardId).Min(c => c.InstanceId);
            var other = x.Deck.First(c => c.CardId != uniqueCardId);
            other.Enhanced = true;
            enhancedInstanceId = other.InstanceId;
        }).Consult;

        Assert.Equal([1, 2], consult.Items.Select(x => x.MasterId));
        Assert.True(consult.Items[0].Discounted);
        Assert.True(consult.EnhanceUsed);
        Assert.False(consult.RemoveUsed);
        Assert.Equal(125, consult.EnhanceCost);
        Assert.Equal(150, consult.RemoveCost);
        Assert.Contains(uniqueInstanceId, consult.EnhanceableInstanceIds);
        Assert.DoesNotContain(enhancedInstanceId, consult.EnhanceableInstanceIds);
        Assert.Contains(enhancedInstanceId, consult.RemovableInstanceIds);
        Assert.DoesNotContain(uniqueInstanceId, consult.RemovableInstanceIds);
        Assert.Null(MapPhase(ProducePhase.CardSelect).Consult);
    }

    [Fact]
    public void ToStateResponse_CardSelect_OnlyInCardSelect()
    {
        var cardSelect = MapPhase(ProducePhase.CardSelect).CardSelect;

        Assert.Equal(OutingEffect.RemoveCard, cardSelect.Effect);
        Assert.NotEmpty(cardSelect.InstanceIds);
        Assert.Equal(cardSelect.InstanceIds.Order(), cardSelect.InstanceIds);
        Assert.Null(MapPhase(ProducePhase.WeekSelect).CardSelect);
        Assert.Null(MapPhase(ProducePhase.Consult).CardSelect);
    }

    [Fact]
    public void ToStateResponse_WeekSelect_HidesConsultItems()
    {
        Assert.Null(MapPhase(ProducePhase.WeekSelect).Consult);
    }

    [Fact]
    public void ToStateResponse_NoSession_EmptyArrays()
    {
        var response = ProduceResponseMapper.ToStateResponse(new ProduceStateResult(null, [], [], [], null, null, [], [], null, [], OutingEffect.Nothing));

        Assert.Empty(response.DrinkMasterIds);
        Assert.Equal(0, response.PendingDrinkMasterId);
        Assert.Empty(response.ProduceItemMasterIds);
    }
}
