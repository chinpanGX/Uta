using MasterMemory;
using MessagePack;

namespace Uta.MasterData
{
    [MemoryTable("examRankReward"), MessagePackObject(true)]
    public class ExamRankReward : IValidatable<ExamRankReward>
    {
        [PrimaryKey(keyOrder: 0)]
        public ExamKind ExamKind { get; init; }

        [PrimaryKey(keyOrder: 1)]
        public int Rank { get; init; }

        public int ParamAll { get; init; }

        public int Pt { get; init; }

        void IValidatable<ExamRankReward>.Validate(IValidator<ExamRankReward> validator)
        {
            validator.Validate(x => x.ExamKind != ExamKind.Nothing, "examRankReward: ExamKind が Nothing");
            validator.Validate(x => x.Rank >= 1 && x.Rank <= 3, "examRankReward: Rank が 1〜3 の外");
            validator.Validate(x => x.ParamAll >= 0, "examRankReward: ParamAll が負");
            validator.Validate(x => x.Pt >= 0, "examRankReward: Pt が負");
        }
    }
}
