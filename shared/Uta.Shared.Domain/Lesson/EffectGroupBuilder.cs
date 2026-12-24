using System;
using System.Collections.Generic;
using System.Linq;

namespace Uta.Shared.Domain.Lesson
{
    /// <summary>
    /// マスタの効果・条件の行を、グループ ID ごとに定義へ組み立てる。
    /// カードとプロデュース（ドリンク・育成アイテム）で同じ組み立て方にするために共用する。
    /// </summary>
    internal sealed class EffectGroupBuilder
    {
        // 効果のグループをたどる深さの上限（最初のグループを 1 と数え、これに入ろうとしたらエラー）
        private const int MaxEffectDepth = 5;

        private readonly Dictionary<int, List<EffectRow>> effectsByGroup = new Dictionary<int, List<EffectRow>>();
        private readonly Dictionary<int, List<ConditionRow>> conditionsByGroup = new Dictionary<int, List<ConditionRow>>();
        private readonly Action<string> addError;

        public EffectGroupBuilder(IReadOnlyList<EffectRow> effects, IReadOnlyList<ConditionRow> conditions, Action<string> addError)
        {
            this.addError = addError;
            foreach (var row in effects)
            {
                Add(effectsByGroup, row.EffectGroupId, row);
            }

            foreach (var row in conditions)
            {
                Add(conditionsByGroup, row.ConditionGroupId, row);
            }
        }

        /// <summary>作れなければ（エラーを足して）null。</summary>
        public IReadOnlyList<ConditionDef> BuildConditions(int groupId)
        {
            if (!conditionsByGroup.TryGetValue(groupId, out var rows))
            {
                addError("条件グループ " + groupId + " がない");
                return null;
            }

            var result = new List<ConditionDef>();
            foreach (var row in rows.OrderBy(x => x.Order))
            {
                result.Add(new ConditionDef(row.Subject, row.Comparator, row.Value));
            }

            return result;
        }

        /// <summary>作れなければ（エラーを足して）null。</summary>
        public IReadOnlyList<EffectDef> BuildEffects(int groupId)
        {
            return BuildEffects(groupId, 1);
        }

        private IReadOnlyList<EffectDef> BuildEffects(int groupId, int depth)
        {
            if (depth >= MaxEffectDepth)
            {
                addError("効果グループ " + groupId + ": 入れ子が深すぎる（循環の疑い）");
                return null;
            }

            if (!effectsByGroup.TryGetValue(groupId, out var rows))
            {
                addError("効果グループ " + groupId + " がない");
                return null;
            }

            var result = new List<EffectDef>();
            var failed = false;
            foreach (var row in rows.OrderBy(x => x.Order))
            {
                var conditions = row.RefConditionGroupId == 0 ? null : BuildConditions(row.RefConditionGroupId);
                var children = row.RefEffectGroupId == 0 ? null : BuildEffects(row.RefEffectGroupId, depth + 1);
                if ((row.RefConditionGroupId != 0 && conditions == null) || (row.RefEffectGroupId != 0 && children == null))
                {
                    failed = true;
                    continue;
                }

                result.Add(new EffectDef(
                    row.Op,
                    row.Status,
                    row.Trigger,
                    row.Value,
                    row.Arg1,
                    row.Arg2,
                    row.Arg3,
                    row.RefCardId,
                    conditions,
                    children));
            }

            return failed ? null : result;
        }

        private static void Add<TRow>(Dictionary<int, List<TRow>> map, int key, TRow row)
        {
            if (!map.TryGetValue(key, out var list))
            {
                list = new List<TRow>();
                map.Add(key, list);
            }

            list.Add(row);
        }
    }
}
