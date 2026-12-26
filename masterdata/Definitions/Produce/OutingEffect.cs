using MasterMemory.Addons;

namespace Uta.MasterData
{
    public enum OutingEffect
    {
        [InputName("Nothing")] Nothing = 0,
        [InputName("Drink")] Drink = 1,
        [InputName("CardOffer")] CardOffer = 2,
        [InputName("EnhanceCard")] EnhanceCard = 3,
        [InputName("RemoveCard")] RemoveCard = 4,
        [InputName("ChangeCard")] ChangeCard = 5,
    }
}
