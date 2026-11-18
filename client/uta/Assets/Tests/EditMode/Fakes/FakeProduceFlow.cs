using Cysharp.Threading.Tasks;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Produce;
using Uta.Client.Application.Produce;

namespace Uta.Client.Tests
{
    /// <summary>ProduceFlow の偽。どれも記録して同期で終わる（base を呼ばない）。PushForPhaseAsync は override しない。</summary>
    public class FakeProduceFlow : ProduceFlow
    {
        private readonly CallLog log;

        public FakeProduceFlow(CallLog log) : base(null, null, null, null, null)
        {
            this.log = log;
        }

        public override UniTask ShowCurrentAsync()
        {
            log.Add("Flow.ShowCurrent");
            return UniTask.CompletedTask;
        }

        public override UniTask ExitToHomeAsync()
        {
            log.Add("Flow.ExitToHome");
            return UniTask.CompletedTask;
        }

        public override UniTask HandleStepAsync(ProduceStepResultKind kind)
        {
            log.Add("Flow.HandleStep:" + kind);
            return UniTask.CompletedTask;
        }
    }
}
