namespace Uta.Shared.Domain.Produce
{
    /// <summary>おでかけの選択肢の表示用の値。</summary>
    public readonly struct OutingOption
    {
        public OutingOption(int index, int ptCost, int hpRecoverPercent, OutingEffect effect, bool selectable)
        {
            Index = index;
            PtCost = ptCost;
            HpRecoverPercent = hpRecoverPercent;
            Effect = effect;
            Selectable = selectable;
        }

        public int Index { get; }
        public int PtCost { get; }
        public int HpRecoverPercent { get; }
        public OutingEffect Effect { get; }
        public bool Selectable { get; }
    }

    /// <summary>相談の品の表示用の値。</summary>
    public readonly struct ConsultItem
    {
        public ConsultItem(int index, bool isDrink, int itemId, int price, bool discounted, bool sold, bool selectable)
        {
            Index = index;
            IsDrink = isDrink;
            ItemId = itemId;
            Price = price;
            Discounted = discounted;
            Sold = sold;
            Selectable = selectable;
        }

        public int Index { get; }
        public bool IsDrink { get; }
        public int ItemId { get; }
        public int Price { get; }
        public bool Discounted { get; }
        public bool Sold { get; }
        public bool Selectable { get; }
    }
}
