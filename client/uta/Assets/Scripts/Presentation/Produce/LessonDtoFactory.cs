using System;
using System.Collections.Generic;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>レッスン・試験の画面の表示の値と文字を作る。状態を持たず、通信・遷移・View に触れない。</summary>
    public sealed class LessonDtoFactory
    {
        private const string NoChange = "変化なし";

        private readonly LessonCardDtoFactory lessonCardDtoFactory;
        private readonly DrinkDtoFactory drinkDtoFactory;
        private readonly ProduceItemDtoFactory produceItemDtoFactory;

        public LessonDtoFactory(LessonCardDtoFactory lessonCardDtoFactory, DrinkDtoFactory drinkDtoFactory, ProduceItemDtoFactory produceItemDtoFactory)
        {
            this.lessonCardDtoFactory = lessonCardDtoFactory;
            this.drinkDtoFactory = drinkDtoFactory;
            this.produceItemDtoFactory = produceItemDtoFactory;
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

            var progress = new List<string>();
            if (!lesson.IsExam)
            {
                progress.Add($"獲得 {lesson.ParamGained}　クリア目標 {lesson.ClearTarget}　パーフェクト {lesson.PerfectTarget}");
            }
            else
            {
                var turns = lesson.ExamTurns;
                var t = lesson.Turn;
                var n = turns.Count;
                progress.Add($"スコア {DisplayText.Thousands(lesson.ParamGained)}　順位 {ProduceFormulas.ExamRank(lesson.ParamGained, lesson.NpcScores)} 位");
                if (1 <= t && t <= n)
                {
                    var cur = turns[t - 1];
                    progress.Add($"このターン: {DisplayText.ParamName(cur.Param)}（ボーナス {cur.ScoreBonusPercent}%）");
                }

                if (1 <= t && t < n)
                {
                    var names = new List<string>();
                    for (var k = t; k < n; k++)
                    {
                        names.Add(DisplayText.ParamName(turns[k].Param));
                    }

                    progress.Add("次: " + string.Join("→", names));
                }
            }

            var status = new List<string>();
            status.Add($"体力 {state.Hp} / {state.MaxHp}　元気 {lesson.Shield}");
            var statusParts = new List<string>();
            for (var i = 1; i < lesson.StatusValues.Count; i++)
            {
                var v = lesson.StatusValues[i];
                if (v == 0)
                {
                    continue;
                }

                var kind = (StatusKind)i;
                var part = DisplayText.Status(kind) + " " + v;
                if (kind == StatusKind.FocusBoost || kind == StatusKind.ImpressionBoost)
                {
                    part += "%";
                }

                statusParts.Add(part);
            }

            if (statusParts.Count > 0)
            {
                status.Add(string.Join("　", statusParts));
            }

            foreach (var b in lesson.ParamBonuses)
            {
                status.Add($"パラメータ上昇量増加 {b.Percent}%（残り {b.RemainingTurns} ターン）");
            }

            status.Add($"スキルカード使用 残り {lesson.UsesLeft}");

            var pilesLabel = $"山札 {lesson.DrawPile.Count}　捨札 {lesson.Discard.Count}　除外 {lesson.Exiled.Count}";

            var hand = new List<LessonHandRowViewDto>();
            for (var i = 0; i < lesson.Hand.Count; i++)
            {
                var id = lesson.Hand[i];
                var enabled = lesson.UsableHand.Count == 0 || i >= lesson.UsableHand.Count || lesson.UsableHand[i];
                hand.Add(new LessonHandRowViewDto(id, enabled, lessonCardDtoFactory.Create(state, id)));
            }

            // 局面がレッスン・試験の間は、いつも自分の番。使えるかの確定はサーバー
            var drinksLabel = $"ドリンク {state.Drinks.Count} / {ProduceRules.DrinkLimit}";
            var drinksEnabled = state.Drinks.Count > 0 && (state.Phase == ProducePhase.Lesson || state.Phase == ProducePhase.Exam);
            return new LessonViewDto(title, turnText, progress, status, pilesLabel, drinksLabel, drinksEnabled, hand);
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

            return parts.Count == 0 ? NoChange : string.Join("　", parts);
        }

        /// <summary>「直前の結果」の行。action（ドリンクの使用など。無ければ ""）・差・発動した育成アイテムの順。何も無ければ「変化なし」。</summary>
        public string StepResultText(ProduceStateResult before, ProduceStateResult after, string action)
        {
            var parts = new List<string>();
            if (action != "")
            {
                parts.Add(action);
            }

            var diff = DiffText(before, after);
            if (diff != NoChange)
            {
                parts.Add(diff);
            }

            var triggered = produceItemDtoFactory.TriggeredText(before, after);
            if (triggered != "")
            {
                parts.Add("発動 " + triggered);
            }

            return parts.Count == 0 ? NoChange : string.Join("　", parts);
        }

        /// <summary>どのドリンクにするかを選ぶダイアログの文。</summary>
        public string ChooseDrinkText(ProduceStateResult state)
        {
            var lines = new List<string>();
            foreach (var id in state.Drinks)
            {
                var row = drinkDtoFactory.Create(id);
                lines.Add(row.Title + ": " + row.Description);
            }

            return "どのドリンクにしますか？\n" + string.Join("\n", lines);
        }

        /// <summary>選ぶダイアログのボタン。添字は枠番号。最後は「やめる」。</summary>
        public string[] ChooseDrinkLabels(ProduceStateResult state)
        {
            var labels = new string[state.Drinks.Count + 1];
            for (var i = 0; i < state.Drinks.Count; i++)
            {
                labels[i] = drinkDtoFactory.Create(state.Drinks[i]).Title;
            }

            labels[state.Drinks.Count] = "やめる";
            return labels;
        }

        /// <summary>レッスン全体の差のダイアログの文。after が null なら ArgumentNullException。</summary>
        public string LessonEndText(ProduceStateResult before, ProduceStateResult after, int? startHp, bool usedDrink = false)
        {
            if (after == null)
            {
                throw new ArgumentNullException(nameof(after));
            }

            var c = ProduceChange.Create(before, after);
            var change = new ProduceChange(c.Singing, c.Rhythm, c.Expression, startHp.HasValue ? after.Hp - startHp.Value : 0);
            var text = DisplayText.Change(change);
            var end = text == "" ? "レッスン終了" : "レッスン終了\n" + text;
            var gained = drinkDtoFactory.GainedText(before, after, usedDrink);
            return gained == "" ? end : end + "\n\n" + gained;
        }

        /// <summary>row が null なら ArgumentNullException。</summary>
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
