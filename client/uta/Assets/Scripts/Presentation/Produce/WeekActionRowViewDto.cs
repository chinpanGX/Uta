namespace Uta.Client.Presentation.Produce
{
    public sealed class WeekActionRowViewDto
    {
        public WeekActionRowViewDto(int slotIndex, string label, bool enabled)
        {
            SlotIndex = slotIndex;
            Label = label;
            Enabled = enabled;
        }

        public int SlotIndex { get; }
        public string Label { get; }
        public bool Enabled { get; }
    }
}
