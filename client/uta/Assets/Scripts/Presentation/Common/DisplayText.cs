using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Uta.Client.Application.Produce;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Presentation.Common
{
    /// <summary>画面に出す名前の文字（状態を持たない）。メソッド名を型と同じにしない（クラスの中の単純名がメソッドに束縛されるため）。</summary>
    public static class DisplayText
    {
        public static string RarityName(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.N: return "N";
                case Rarity.R: return "R";
                case Rarity.SR: return "SR";
                case Rarity.SSR: return "SSR";
                default: return "-";
            }
        }

        public static string PlanName(Plan plan)
        {
            switch (plan)
            {
                case Plan.Free: return "共通";
                case Plan.Sense: return "感性";
                case Plan.Logic: return "理論";
                default: return "-";
            }
        }

        public static string SupportTypeName(SupportType type)
        {
            switch (type)
            {
                case SupportType.Singing: return "歌唱";
                case SupportType.Rhythm: return "律動";
                case SupportType.Expression: return "表現";
                case SupportType.Assist: return "アシスト";
                default: return "-";
            }
        }

        public static string ParamName(ParamKind param)
        {
            switch (param)
            {
                case ParamKind.Singing: return "歌唱";
                case ParamKind.Rhythm: return "律動";
                case ParamKind.Expression: return "表現";
                default: return "-";
            }
        }

        /// <summary>アビリティ（枠 1）の 1 行の文字。value は今のレベルの値。ParamBonus は千分率（float を使わない）。</summary>
        public static string Ability(SupportAbilityKind kind, ParamKind param, int value)
        {
            switch (kind)
            {
                case SupportAbilityKind.InitialParam:
                    return "初期" + ParamName(param) + " +" + value;
                case SupportAbilityKind.ParamBonus:
                    return ParamName(param) + "ボーナス +" + (value / 10) + "." + (value % 10) + "%";
                case SupportAbilityKind.MaxHp:
                    return "最大体力 +" + value;
                default:
                    return "-";
            }
        }

        public static string CardTypeName(CardType type)
        {
            switch (type)
            {
                case CardType.Active: return "アクティブ";
                case CardType.Mental: return "メンタル";
                case CardType.Trouble: return "不調";
                default: return "-";
            }
        }

        public static string CostKindName(CostKind kind)
        {
            switch (kind)
            {
                case CostKind.Consume: return "消費";
                case CostKind.HpDirect: return "体力消費";
                case CostKind.GoodConditionTurns: return "好調";
                case CostKind.ExcellentTurns: return "絶好調";
                case CostKind.Focus: return "集中";
                case CostKind.Impression: return "好印象";
                case CostKind.Motivation: return "やる気";
                default: return "-";
            }
        }

        /// <summary>name + (enhanced ? "+" : "") + " [" + RarityName(rarity) + "] " + CardTypeName(type)。</summary>
        public static string CardTitle(string name, bool enhanced, Rarity rarity, CardType type)
        {
            return name + (enhanced ? "+" : "") + " [" + RarityName(rarity) + "] " + CardTypeName(type);
        }

        /// <summary>コストを順に「種類 値」にして "、" でつなぐ。0 件なら "コストなし"。costs が null なら ArgumentNullException。</summary>
        public static string Costs(IReadOnlyList<CostDef> costs)
        {
            if (costs == null)
            {
                throw new ArgumentNullException(nameof(costs));
            }

            if (costs.Count == 0)
            {
                return "コストなし";
            }

            var builder = new StringBuilder();
            for (var i = 0; i < costs.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append("、");
                }

                builder.Append(CostKindName(costs[i].Kind)).Append(' ').Append(costs[i].Value);
            }

            return builder.ToString();
        }

        /// <summary>0 でないものだけを 歌唱・律動・表現・体力 の順に "名前 +値" / "名前 -値" にして改行でつなぐ。全部 0 なら ""。</summary>
        public static string Change(ProduceChange change)
        {
            var builder = new StringBuilder();
            AppendChange(builder, ParamName(ParamKind.Singing), change.Singing);
            AppendChange(builder, ParamName(ParamKind.Rhythm), change.Rhythm);
            AppendChange(builder, ParamName(ParamKind.Expression), change.Expression);
            AppendChange(builder, "体力", change.Hp);
            return builder.ToString();
        }

        public static string LessonKindName(LessonKind kind)
        {
            switch (kind)
            {
                case LessonKind.Normal: return "レッスン";
                case LessonKind.Special: return "特別レッスン";
                case LessonKind.Finishing: return "仕上げレッスン";
                case LessonKind.MidExam: return "中間試験";
                case LessonKind.FinalExam: return "最終試験";
                case LessonKind.Nothing: return "-";
                default: return kind.ToString();
            }
        }

        public static string Status(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.GoodCondition: return "好調";
                case StatusKind.Excellent: return "絶好調";
                case StatusKind.Focus: return "集中";
                case StatusKind.FocusBoost: return "集中強化";
                case StatusKind.Impression: return "好印象";
                case StatusKind.ImpressionBoost: return "好印象強化";
                case StatusKind.Motivation: return "やる気";
                case StatusKind.CostHalf: return "消費体力減少";
                case StatusKind.CostDouble: return "消費体力増加";
                case StatusKind.CostReduce: return "消費体力削減";
                case StatusKind.ShieldGainBlock: return "元気増加無効";
                case StatusKind.DebuffGuard: return "低下状態無効";
                case StatusKind.Nothing: return "-";
                default: return kind.ToString();
            }
        }

        public static string Rank(ProduceRank rank)
        {
            switch (rank)
            {
                case ProduceRank.F: return "F";
                case ProduceRank.E: return "E";
                case ProduceRank.D: return "D";
                case ProduceRank.C: return "C";
                case ProduceRank.CPlus: return "C+";
                case ProduceRank.B: return "B";
                case ProduceRank.BPlus: return "B+";
                case ProduceRank.A: return "A";
                case ProduceRank.APlus: return "A+";
                case ProduceRank.S: return "S";
                case ProduceRank.SPlus: return "S+";
                case ProduceRank.SS: return "SS";
                case ProduceRank.SSPlus: return "SS+";
                case ProduceRank.Nothing: return "-";
                default: return rank.ToString();
            }
        }

        public static string ExamResultText(ExamResultKind kind)
        {
            switch (kind)
            {
                case ExamResultKind.MidFailed: return "中間試験で不合格";
                case ExamResultKind.FinalFailed: return "最終試験で不合格";
                case ExamResultKind.FinalPassed: return "最終試験に合格";
                default: return "";
            }
        }

        public static string ExamKindName(ExamKind kind)
        {
            switch (kind)
            {
                case ExamKind.Mid: return "中間試験";
                case ExamKind.Final: return "最終試験";
                default: return "試験";
            }
        }

        /// <summary>3 桁区切り（1234 → "1,234"）。</summary>
        public static string Thousands(int value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        /// <summary>0 以上は "+" を付ける（3 → "+3"、0 → "+0"）。負はそのまま。3 桁区切りはしない。</summary>
        public static string Signed(int value)
        {
            return value >= 0 ? "+" + value.ToString(CultureInfo.InvariantCulture) : value.ToString(CultureInfo.InvariantCulture);
        }

        private static void AppendChange(StringBuilder builder, string name, int value)
        {
            if (value == 0)
            {
                return;
            }

            if (builder.Length > 0)
            {
                builder.Append('\n');
            }

            builder.Append(name).Append(' ').Append(value > 0 ? "+" : "-").Append(Math.Abs(value));
        }
    }
}
