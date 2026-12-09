namespace Uta.Client.Presentation.Produce
{
    /// <summary>試験結果の順位表の 1 行の表示の値。</summary>
    public sealed class ExamRankingRowViewDto
    {
        public ExamRankingRowViewDto(string text, bool isPlayer)
        {
            Text = text;
            IsPlayer = isPlayer;
        }

        public string Text { get; }
        public bool IsPlayer { get; }
    }
}
