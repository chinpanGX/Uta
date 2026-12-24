using System.Collections.Generic;
using Uta.Client.Application.Produce;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>育成アイテムの一覧の区分と、入手・発動の文を作る。状態を持たない。</summary>
    public sealed class ProduceItemDtoFactory
    {
        private readonly Uta.MasterData.MemoryDatabase memoryDatabase;

        public ProduceItemDtoFactory(Uta.MasterData.MemoryDatabase memoryDatabase)
        {
            this.memoryDatabase = memoryDatabase;
        }

        /// <summary>1 つも持っていなければ null。</summary>
        public DeckSectionHeaderRowViewDto CreateSection(ProduceStateResult state)
        {
            if (state.ProduceItems.Count == 0)
            {
                return null;
            }

            var rows = new List<string>();
            for (var i = 0; i < state.ProduceItems.Count; i++)
            {
                var item = memoryDatabase.ProduceItemTable.FindByProduceItemId(state.ProduceItems[i]);
                rows.Add(item.Name + Remaining(state.Lesson, i) + "\n" + item.Description);
            }

            return new DeckSectionHeaderRowViewDto("育成アイテム " + rows.Count + " 個", rows);
        }

        /// <summary>前の状態より増えていれば、最後の 1 つの入手の文。無ければ ""。</summary>
        public string GainedText(ProduceStateResult before, ProduceStateResult after)
        {
            if (before == null || after == null || after.ProduceItems.Count <= before.ProduceItems.Count)
            {
                return "";
            }

            var item = memoryDatabase.ProduceItemTable.FindByProduceItemId(after.ProduceItems[after.ProduceItems.Count - 1]);
            return "育成アイテム「" + item.Name + "」を獲得\n" + item.Description;
        }

        /// <summary>
        /// 残り回数が減った育成アイテムの名前を「、」でつなぐ。無ければ ""。同じレッスンの中の 2 つの状態を渡す。
        /// 応答に発動の記録が無いので、回数制限なしのものは分からない。
        /// </summary>
        public string TriggeredText(ProduceStateResult before, ProduceStateResult after)
        {
            if (before == null || before.Lesson == null || after == null || after.Lesson == null)
            {
                return "";
            }

            var names = new List<string>();
            var oldCounts = before.Lesson.ProduceItemRemainingCounts;
            var newCounts = after.Lesson.ProduceItemRemainingCounts;
            for (var i = 0; i < after.ProduceItems.Count && i < oldCounts.Count && i < newCounts.Count; i++)
            {
                if (newCounts[i] < oldCounts[i])
                {
                    names.Add(memoryDatabase.ProduceItemTable.FindByProduceItemId(after.ProduceItems[i]).Name);
                }
            }

            return string.Join("、", names);
        }

        private static string Remaining(ProduceLesson lesson, int index)
        {
            if (lesson == null || index >= lesson.ProduceItemRemainingCounts.Count)
            {
                return "";
            }

            var count = lesson.ProduceItemRemainingCounts[index];
            return count < 0 ? "　回数制限なし" : "　残り " + count + " 回";
        }
    }
}
