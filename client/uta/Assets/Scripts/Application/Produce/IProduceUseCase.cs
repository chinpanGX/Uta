using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Uta.Shared.Domain.Lesson;

namespace Uta.Client.Application.Produce
{
    /// <summary>Contracts の IProduceService と同じ単位。メソッドは Presenter の操作の単位（ADR 0022）。</summary>
    public interface IProduceUseCase
    {
        UniTask<ProduceStartResultKind> StartAsync(int idolId, IReadOnlyList<string> supportCardUids, int scenarioId);

        UniTask<ProduceResumeResultKind> ResumeAsync();

        /// <summary>セッションが無くなったら true（放棄した、またはもう無かった）。残っていれば false。</summary>
        UniTask<bool> AbandonAsync();

        UniTask<ProduceStepResultKind> ChooseWeekActionAsync(int slotIndex, int optionIndex, ParamKind param);

        UniTask<ProduceStepResultKind> PickCardOfferAsync(int offerIndex);

        UniTask<ProduceStepResultKind> DeclineCardOfferAsync();

        UniTask<ProduceStepResultKind> DecideExamRetryAsync(bool retry);

        UniTask<ProduceStepResultKind> UseCardAsync(int cardInstanceId);

        UniTask<ProduceStepResultKind> UseDrinkAsync(int drinkSlotIndex);

        /// <summary>slotIndex は局面 DrinkOrganize では 0〜3（3 は 4 つ目）、ほかの局面では 0〜（持っている数 − 1）。</summary>
        UniTask<ProduceStepResultKind> DiscardDrinkAsync(int slotIndex);

        UniTask<ProduceStepResultKind> SkipLessonTurnAsync();

        /// <summary>試験結果の画面を出した印（session.ExamResultShown = true）。</summary>
        void MarkExamResultShown();

        /// <summary>進行中のプロデュースの状態を捨てる（session.Clear()。プロデュース結果の「ホームへ」と、再サインインの成功時）。通信しない。</summary>
        void ClearSession();
    }
}
