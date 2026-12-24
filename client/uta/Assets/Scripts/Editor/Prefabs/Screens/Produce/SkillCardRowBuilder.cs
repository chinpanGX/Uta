using TMPro;
using UnityEngine;
using Uta.Client.Presentation.Common;
using Uta.Client.Presentation.Produce;

namespace Uta.Client.Editor.Prefabs.Screens
{
    /// <summary>スキルカード 1 枚の行（Parts/SkillCardRow.prefab。手札・獲得の選択肢で共有）を作る。Addressables に登録しない。</summary>
    public sealed class SkillCardRowBuilder : IPrefabBuilder
    {
        private const string Name = "SkillCardRow";

        public int Order => 1010;

        public string AssetPath => PrefabBuildUtil.PartPath(Name);

        public void Build(PrefabBuildSession session)
        {
            var root = session.CreateRoot(Name);
            var image = PrefabBuildUtil.AddImage(root, UiTheme.Panel, true);
            var button = PrefabBuildUtil.AddButton(root, image);
            // 文字の枠が 1 行の高さ（フォントの大きさの約 1.45 倍）より低いと、Ellipsis の文字は全部消える
            // 高さ: 上下 24 + 58 + 48 + 94 + spacing 8 = 232
            PrefabBuildUtil.SetLayout(root, minHeight: 232f, preferredHeight: 232f);
            PrefabBuildUtil.AddVertical(root, new LayoutSpec(4f, 32, 32, 12, 12, TextAnchor.UpperLeft, true, true, true, false));
            var view = root.AddComponent<SkillCardRowView>();

            var title = PrefabBuildUtil.AddLabel(root.transform, "TitleText", "カード名 [R] アクティブ",
                ScreenLayout.Line);
            PrefabBuildUtil.SetLayout(title.gameObject, minHeight: 58f, preferredHeight: 58f);
            var costs = PrefabBuildUtil.AddLabel(root.transform, "CostsText", "消費 4",
                new TextSpec(UiTheme.FontSmall, UiTheme.Accent, TextAlignmentOptions.MidlineLeft, false, true));
            PrefabBuildUtil.SetLayout(costs.gameObject, minHeight: 48f, preferredHeight: 48f);
            var description = PrefabBuildUtil.AddLabel(root.transform, "DescriptionText", "説明文",
                new TextSpec(UiTheme.FontSmall, UiTheme.TextMuted, TextAlignmentOptions.TopLeft, true, true));
            PrefabBuildUtil.SetLayout(description.gameObject, minHeight: 94f, preferredHeight: 94f);

            PrefabBuildUtil.SetRef(view, "button", button);
            PrefabBuildUtil.SetRef(view, "background", image);
            PrefabBuildUtil.SetRef(view, "titleText", title);
            PrefabBuildUtil.SetRef(view, "costsText", costs);
            PrefabBuildUtil.SetRef(view, "descriptionText", description);
            PrefabBuildUtil.SavePrefab(root, AssetPath);
        }
    }
}
