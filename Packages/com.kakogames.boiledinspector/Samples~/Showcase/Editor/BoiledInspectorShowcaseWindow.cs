using System.Collections.Generic;
using BoiledInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace BoiledInspector.Samples.Editor
{

    public sealed class BoiledInspectorShowcaseWindow : KMenuEditorWindow
    {
        readonly OverviewPage overview = new OverviewPage();
        readonly List<Object> temporaries = new List<Object>();

        [MenuItem("Tools/BoiledInspector/Samples/Showcase Window")]
        static void Open()
        {
            var window = GetWindow<BoiledInspectorShowcaseWindow>();
            window.titleContent = new GUIContent("BoiledInspector Showcase");
            window.minSize = new Vector2(760f, 480f);
            window.Show();
        }

        protected override KMenuTree BuildMenuTree()
        {
            var tree = new KMenuTree();
            tree.Add("Overview", overview);
            foreach (var (type, title) in ShowcaseCatalog.Pages) tree.Add("Attributes/" + title, AssetOrTemporary(type, title));
            tree.Add("Examples/Game config", AssetOrTemporary(typeof(BoiledInspectorShowcase), "Example - Game Config"));
            tree.Add("Examples/Note", AssetOrTemporary(typeof(ShowcaseNote), "Note"));
            return tree;
        }

        Object AssetOrTemporary(System.Type type, string title)
        {
            var asset = AssetDatabase.LoadAssetAtPath(ShowcaseAssets.DataFolder() + "/" + title + ".asset", type);
            if (asset != null)
            {
                ShowcaseAssets.ExpandEverything(asset);
                return asset;
            }

            var temporary = CreateInstance(type);
            temporary.name = title;
            temporary.hideFlags = HideFlags.HideAndDontSave;
            temporaries.Add(temporary);
            ShowcaseAssets.ExpandEverything(temporary);
            return temporary;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (var temporary in temporaries)
            {
                if (temporary != null) DestroyImmediate(temporary);
            }

            temporaries.Clear();
        }

        sealed class OverviewPage
        {
            [Title("BoiledInspector Showcase", "Every attribute, on twelve pages")]
            [Blockquote("Pick a page on the left. Each heading on a page names the attributes used under it, and the page's source is the example to copy from.")]
            [InfoBox("The pages are assets when Tools > BoiledInspector > Samples > Create Showcase Assets has been run, so what you change is kept. Otherwise they live as long as this window.")]
            [ShowInInspector] [DisplayAsString] string Pages => ShowcaseCatalog.Pages.Length + " attribute pages, plus two examples";

            [Title("This window", "KMenuEditorWindow hosts assets and plain C# objects alike")]
            [ShowInInspector] public string aPlainCSharpObject = "This page is not an asset: it is an ordinary object added to the tree.";

            [Button("Create Showcase Assets")]
            void CreateAssets() => ShowcaseAssets.Create();
        }
    }
}
