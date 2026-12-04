namespace Uta.Client.Presentation.Produce
{
    /// <summary>授業・支給のページへ渡す、押された枠の番号（ProduceWeekAction.SlotIndex）。</summary>
    public sealed class WeekSlotArgs
    {
        public WeekSlotArgs(int slotIndex)
        {
            SlotIndex = slotIndex;
        }

        public int SlotIndex { get; }
    }
}
