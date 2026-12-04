using System;
using System.Collections.Generic;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>授業のページの表示の値と文字を作る。状態を持たず、通信・遷移・View に触れない。</summary>
    public sealed class ClassDtoFactory
    {
        /// <summary>state が null なら ArgumentNullException。</summary>
        public ClassViewDto Create(ProduceStateResult state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var options = new List<ClassOptionRowViewDto>();
            foreach (var o in state.ClassOptions)
            {
                options.Add(new ClassOptionRowViewDto(o.Index, OptionLabel(o), o.Selectable));
            }

            return new ClassViewDto($"授業　体力 {state.Hp} / {state.MaxHp}", options);
        }

        /// <summary>o が null なら ArgumentNullException。</summary>
        public string OptionLabel(ProduceClassOption o)
        {
            if (o == null)
            {
                throw new ArgumentNullException(nameof(o));
            }

            return (o.HpCost == 0 ? "コストなし" : $"体力 {o.HpCost}") + ": " + DisplayText.ParamName(o.Param) + $" +{o.ParamGain}" + (o.GivesCard ? " / スキルカード 1 枚" : "");
        }

        public string ConfirmText(ProduceClassOption o)
        {
            return OptionLabel(o) + " を選びます。よろしいですか？";
        }

        /// <summary>差が無ければ ""。cur が null なら ArgumentNullException。</summary>
        public string ChangeText(ProduceStateResult prev, ProduceStateResult cur)
        {
            return DisplayText.Change(ProduceChange.Create(prev, cur));
        }
    }
}
