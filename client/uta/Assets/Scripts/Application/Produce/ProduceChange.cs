using System;

namespace Uta.Client.Application.Produce
{
    /// <summary>操作の前後の状態の差（歌唱・律動・表現・体力）。</summary>
    public readonly struct ProduceChange
    {
        public ProduceChange(int singing, int rhythm, int expression, int hp)
        {
            Singing = singing;
            Rhythm = rhythm;
            Expression = expression;
            Hp = hp;
        }

        public int Singing { get; }
        public int Rhythm { get; }
        public int Expression { get; }
        public int Hp { get; }

        /// <summary>4 つとも 0。</summary>
        public bool IsEmpty
        {
            get { return Singing == 0 && Rhythm == 0 && Expression == 0 && Hp == 0; }
        }

        /// <summary>cur - prev。prev が null なら全部 0。cur が null なら ArgumentNullException。</summary>
        public static ProduceChange Create(ProduceStateResult prev, ProduceStateResult cur)
        {
            if (cur == null)
            {
                throw new ArgumentNullException(nameof(cur));
            }

            if (prev == null)
            {
                return new ProduceChange(0, 0, 0, 0);
            }

            return new ProduceChange(cur.Singing - prev.Singing, cur.Rhythm - prev.Rhythm, cur.Expression - prev.Expression, cur.Hp - prev.Hp);
        }
    }
}
