using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoiledInspector.Samples
{
    public interface IShape
    {
    }

    [Serializable]
    public sealed class Circle : IShape
    {
        public float radius = 1f;
    }

    [Serializable]
    public sealed class Ellipse : IShape
    {
        public Vector2 radii = new Vector2(2f, 1f);
    }

    [Serializable]
    public sealed class Box : IShape
    {
        public Vector2 size = Vector2.one;
        public bool rounded;
        [ShowIf(nameof(rounded))] public float cornerRadius = 0.1f;
    }

    [TypeInfoBox("References. The asset fields are filled by Tools > BoiledInspector > Samples > Create Showcase Assets.")]
    public sealed class ReferencesPage : ShowcasePage
    {
        [Title("SerializeReference", "A type picker; TypeFilter and HideReferenceObjectPicker")]
        [SerializeReference] public IShape shape = new Circle();
        [SerializeReference] [TypeFilter(nameof(RoundShapes))] public IShape roundShapesOnly = new Ellipse();
        [InfoBox("HideReferenceObjectPicker: the two fields below belong to a Box. Its picker row is hidden while a value is assigned.")]
        [SerializeReference] [HideReferenceObjectPicker] public IShape pickerHiddenWhileAssigned = new Box();
        [SerializeReference] [ListDrawerSettings(Expanded = true)] public List<IShape> shapes = new List<IShape> { new Circle(), new Box { rounded = true } };

        [Title("Object fields", "PreviewField, AssetsOnly, SceneObjectsOnly")]
        [PreviewField(56)] public Texture2D icon;
        [PreviewField(56, ObjectFieldAlignment.Left)] public Texture2D iconOnTheLeft;
        [PreviewField(56, ObjectFieldAlignment.Center)] public Texture2D iconCentered;
        [PreviewField(56, ObjectFieldAlignment.Left, Below = true)] public Texture2D iconBelowLeft;
        [PreviewField(56, ObjectFieldAlignment.Right, Below = true)] public Texture2D iconBelowRight;
        [AssetsOnly] public GameObject prefabsOnly;
        [SceneObjectsOnly] public GameObject sceneObjectsOnly;

        [Title("Choosing among the project's assets", "AssetSelector, AssetList")]
        [AssetSelector] public ShowcasePage anyPage;
        [AssetList] public ShowcaseNote oneNote;
        [AssetList] public List<ShowcasePage> pagesAsAChecklist = new List<ShowcasePage>();

        [Title("InlineEditor", "The other object's inspector, in place")]
        [InlineEditor(Expanded = true)] public ShowcaseNote note;

        static IEnumerable<Type> RoundShapes() => new[] { typeof(Circle), typeof(Ellipse) };
    }
}
