using System;
using System.Collections.Generic;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>週のページの表示の値と文字を作る。状態を持たず、通信・遷移・View に触れない。</summary>
    public sealed class WeekDtoFactory
    {
        private readonly Uta.MasterData.MemoryDatabase memoryDatabase;

        public WeekDtoFactory(Uta.MasterData.MemoryDatabase memoryDatabase)
        {
            this.memoryDatabase = memoryDatabase;
        }

        /// <summary>state が null なら ArgumentNullException。</summary>
        public WeekViewDto Create(ProduceStateResult state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var scenario = memoryDatabase.ScenarioTable.FindByScenarioId(state.ScenarioId);
            var weeks = new List<Uta.MasterData.ScenarioWeek>();
            Uta.MasterData.ScenarioWeek thisWeek = null;
            foreach (var row in memoryDatabase.ScenarioWeekTable.All)
            {
                if (row.ScenarioId != state.ScenarioId)
                {
                    continue;
                }

                weeks.Add(row);
                if (row.Week == state.Week)
                {
                    thisWeek = row;
                }
            }

            var weekText = $"週 {state.Week} / {scenario.WeekCount}";

            var (kind, weeksLeft) = WeekProgress.NextExam(weeks, state.Week);
            string nextExamText;
            if (kind == WeekKind.Nothing)
            {
                nextExamText = "";
            }
            else if (weeksLeft == 0)
            {
                nextExamText = "今週は試験";
            }
            else
            {
                nextExamText = (kind == WeekKind.MidExam ? "中間試験" : "最終試験") + $"まで {weeksLeft} 週";
            }

            var statusLines = new List<string>
            {
                $"{DisplayText.ParamName(ParamKind.Singing)} {state.Singing} / {scenario.ParamCap}",
                $"{DisplayText.ParamName(ParamKind.Rhythm)} {state.Rhythm} / {scenario.ParamCap}",
                $"{DisplayText.ParamName(ParamKind.Expression)} {state.Expression} / {scenario.ParamCap}",
                $"体力 {state.Hp} / {state.MaxHp}",
                $"再挑戦 残り {state.ExamRetryLeft}",
            };

            var actions = new List<WeekActionRowViewDto>();
            foreach (var a in state.WeekActions)
            {
                string label;
                switch (a.Kind)
                {
                    case WeekChoiceKind.Lesson:
                        label = thisWeek != null && thisWeek.Kind == Uta.MasterData.WeekKind.Finishing ? "仕上げレッスン" : "レッスン";
                        break;
                    case WeekChoiceKind.Class:
                        label = "授業";
                        break;
                    case WeekChoiceKind.Supply:
                        label = "支給";
                        break;
                    case WeekChoiceKind.Rest:
                        label = "休む";
                        break;
                    default:
                        label = "-";
                        break;
                }

                actions.Add(new WeekActionRowViewDto(a.SlotIndex, label, a.Selectable));
            }

            return new WeekViewDto(weekText, nextExamText, statusLines, actions);
        }

        /// <summary>差が無ければ ""。cur が null なら ArgumentNullException。</summary>
        public string ChangeText(ProduceStateResult prev, ProduceStateResult cur)
        {
            return DisplayText.Change(ProduceChange.Create(prev, cur));
        }
    }
}
