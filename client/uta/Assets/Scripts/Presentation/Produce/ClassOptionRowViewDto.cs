namespace Uta.Client.Presentation.Produce
{
    public sealed class ClassOptionRowViewDto
    {
        public ClassOptionRowViewDto(int index, string label, bool enabled)
        {
            Index = index;
            Label = label;
            Enabled = enabled;
        }

        public int Index { get; }
        public string Label { get; }
        public bool Enabled { get; }
    }
}
