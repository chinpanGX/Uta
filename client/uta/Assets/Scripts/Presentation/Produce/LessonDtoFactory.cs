using System;
using System.Collections.Generic;
using System.Text;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>レッスン・試験のページの表示の値と文字を作る。状態を持たず、通信・遷移・View に触れない。</summary>
    public sealed class LessonDtoFactory
    {
        private readonly LessonCardDtoFactory lessonCardDtoFactory;

        public LessonDtoFactory(LessonCardDtoFactory lessonCardDtoFactory)
        {
            this.lessonCardDtoFactory = lessonCardDtoFactory;
        }

        /// <summary>state が null なら ArgumentNullException、state.Lesson が null なら ArgumentException。</summary>
        public LessonViewDto Create(ProduceStateResult state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var lesson = state.Lesson;
            if (lesson == null)
            {
                throw new ArgumentException("state.Lesson is null.", nameof(state));
            }

            var title = DisplayText.LessonKindName(lesson.Kind);
            if (!lesson.IsExam)
            {
                title += "（" + DisplayText.ParamName(lesson.TargetParam) + "）";
            }

            var remaining = lesson.Turn <= 0 ? lesson.MaxTurns : Math.Max(0, lesson.MaxTurns - lesson.Turn + 1);
            var turnText = $"残り {remaining} / {lesson.MaxTurns}";

            var progressLines = new List<string>();
            if (!lesson.IsExam)
            {
                progressLines.Add($"獲得 {lesson.ParamGained}　クリア目標 {lesson.ClearTarget}　パーフェクト {lesson.PerfectTarget}");
            }
            else
            {
                var turns = lesson.ExamTurns;
                var t = lesson.Turn;
                var n = turns.Count;
                progressLines.Add($"スコア {DisplayText.Thousands(lesson.ParamGained)}　順位 {ProduceFormulas.ExamRank(lesson.ParamGained, lesson.NpcScores)} 位");
                if (1 <= t && t <= n)
                {
                    var cur = turns[t - 1];
                    progressLines.Add($"このターン: {DisplayText.ParamName(cur.Param)}（ボーナス {cur.ScoreBonusPercent}%）");
                    if (t < n)
                    {
                        var builder = new StringBuilder();
                        for (var k = t; k < n; k++)
                        {
                            if (k > t)
                            {
                                builder.Append("→");
                            }

                            builder.Append(DisplayText.ParamName(turns[k].Param));
                        }

                        progressLines.Add("次: " + builder);
                    }
                }
            }

            var statusLines = new List<string>();
            statusLines.Add($"体力 {state.Hp} / {state.MaxHp}　元気 {lesson.Shield}");
            var statusBuilder = new StringBuilder();
            for (var i = 1; i < lesson.StatusValues.Count; i++)
            {
                var v = lesson.StatusValues[i];
                if (v == 0)
                {
                    continue;
                }

                if (statusBuilder.Length > 0)
                {
                    statusBuilder.Append("　");
                }

                var kind = (StatusKind)i;
                statusBuilder.Append(DisplayText.Status(kind)).Append(' ').Append(v);
                if (kind == StatusKind.FocusBoost || kind == StatusKind.ImpressionBoost)
                {
                    statusBuilder.Append('%');
                }
            }

            if (statusBuilder.Length > 0)
            {
                statusLines.Add(statusBuilder.ToString());
            }

            foreach (var b in lesson.ParamBonuses)
            {
                statusLines.Add($"パラメータ上昇量増加 {b.Percent}%（残り {b.RemainingTurns} ターン）");
            }

            statusLines.Add($"スキルカード使用 残り {lesson.UsesLeft}");

            var pilesLabel = $"山札 {lesson.DrawPile.Count}　捨札 {lesson.Discard.Count}　除外 {lesson.Exiled.Count}";

            var hand = new List<LessonHandRowViewDto>();
            for (var i = 0; i < lesson.Hand.Count; i++)
            {
                var id = lesson.Hand[i];
                var enabled = lesson.UsableHand.Count == 0 || i >= lesson.UsableHand.Count || lesson.UsableHand[i];
                hand.Add(new LessonHandRowViewDto(id, enabled, lessonCardDtoFactory.Create(state, id)));
            }

            return new LessonViewDto(title, turnText, progressLines, statusLines, pilesLabel, hand);
        }

        /// <summary>直前の 1 操作の差。before・after とも Lesson が null でないこと（null なら ArgumentException）。</summary>
        public string DiffText(ProduceStateResult before, ProduceStateResult after)
        {
            if (before == null || before.Lesson == null)
            {
                throw new ArgumentException("before.Lesson is null.", nameof(before));
            }

            if (after == null || after.Lesson == null)
            {
                throw new ArgumentException("after.Lesson is null.", nameof(after));
            }

            var parts = new List<string>();
            var dGain = after.Lesson.ParamGained - before.Lesson.ParamGained;
            if (dGain != 0)
            {
                parts.Add((after.Lesson.IsExam ? "スコア " : "獲得 ") + DisplayText.Signed(dGain));
            }

            var dHp = after.Hp - before.Hp;
            if (dHp != 0)
            {
                parts.Add("体力 " + DisplayText.Signed(dHp));
            }

            var dShield = after.Lesson.Shield - before.Lesson.Shield;
            if (dShield != 0)
            {
                parts.Add("元気 " + DisplayText.Signed(dShield));
            }

            return parts.Count == 0 ? "変化なし" : string.Join("　", parts);
        }

        /// <summary>
        /// レッスン全体の差のダイアログの文。体力だけはレッスン開始時の値 startHp と比べる（null なら体力の行を出さない）。
        /// after が null なら ArgumentNullException。
        /// </summary>
        public string LessonEndText(ProduceStateResult before, ProduceStateResult after, int? startHp)
        {
            if (after == null)
            {
                throw new ArgumentNullException(nameof(after));
            }

            var c = ProduceChange.Create(before, after);
            var change = new ProduceChange(c.Singing, c.Rhythm, c.Expression, startHp.HasValue ? after.Hp - startHp.Value : 0);
            var text = DisplayText.Change(change);
            return text == "" ? "レッスン終了" : "レッスン終了\n" + text;
        }

        /// <summary>カードの使用の確認文。row が null なら ArgumentNullException。</summary>
        public string UseConfirmText(LessonHandRowViewDto row)
        {
            if (row == null)
            {
                throw new ArgumentNullException(nameof(row));
            }

            return row.Card.Title + "\n" + row.Card.Costs + "\n" + row.Card.Description + "\n\n使用しますか？";
        }
    }
}
