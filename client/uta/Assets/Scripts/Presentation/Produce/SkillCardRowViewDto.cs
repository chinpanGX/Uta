namespace Uta.Client.Presentation.Produce
{
    /// <summary>スキルカードの 1 行の表示の値。</summary>
    public sealed class SkillCardRowViewDto
    {
        public SkillCardRowViewDto(string title, string costs, string description)
        {
            Title = title;
            Costs = costs;
            Description = description;
        }

        public string Title { get; }
        public string Costs { get; }
        public string Description { get; }
    }
}
