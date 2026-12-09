using System;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>レッスンの手札の 1 行の表示の値。</summary>
    public sealed class LessonHandRowViewDto
    {
        public LessonHandRowViewDto(int instanceId, bool enabled, SkillCardRowViewDto card)
        {
            InstanceId = instanceId;
            Enabled = enabled;
            Card = card ?? throw new ArgumentNullException(nameof(card));
        }

        public int InstanceId { get; }
        public bool Enabled { get; }
        public SkillCardRowViewDto Card { get; }
    }
}
