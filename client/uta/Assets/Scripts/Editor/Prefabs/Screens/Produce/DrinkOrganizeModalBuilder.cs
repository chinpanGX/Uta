using TMPro;
using Uta.Client.Presentation.Common;
using Uta.Client.Presentation.Produce;

namespace Uta.Client.Editor.Prefabs.Screens
{
    /// <summary>ドリンクの整理のモーダル（Screens/Produce/DrinkOrganizeModal.prefab）を作る。Addressables の Screens に登録する。</summary>
    public sealed class DrinkOrganizeModalBuilder : IPrefabBuilder
    {
        public int Order => 2000;

        public string AssetPath => PrefabBuildUtil.ScreenPath("Produce", "DrinkOrganizeModal");

        public void Build(PrefabBuildSession session)
        {
            var modal = PrefabBuildUtil.CreateModal<DrinkOrganizeModal>(session, "DrinkOrganizeModal", out var panel);

            // 固定の文言（View のフィールドにしない）
            ScreenLayout.AddLabel(panel, "TitleText", "ドリンクを1つ捨てる", ScreenLayout.Title, 84f);
            ScreenLayout.AddLabel(panel, "NoteText", "持てるのは 3 つまでです",
                new TextSpec(UiTheme.FontSmall, UiTheme.TextMuted, TextAlignmentOptions.MidlineLeft, false, true), 50f);
            var drinkList = ProduceLayout.AddRuntimeList(panel, "DrinkList", 24f);

            PrefabBuildUtil.SetRef(modal, "drinkList", drinkList);
            PrefabBuildUtil.SetRef(modal, "drinkRowPrefab", ScreenLayout.LoadPart<SkillCardRowView>("SkillCardRow"));

            PrefabBuildUtil.SavePrefab(modal.gameObject, AssetPath);
            PrefabBuildUtil.RegisterScreen(AssetPath);
        }
    }
}
