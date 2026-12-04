using System;
using System.Collections.Generic;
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
