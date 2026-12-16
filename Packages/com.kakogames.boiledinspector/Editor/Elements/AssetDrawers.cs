using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace BoiledInspector.Editor
{

    internal static class AssetDrawers
    {

        public static List<UnityEngine.Object> Find(Type type, string[] folders, string extraFilter)
        {
            var isComponent = typeof(Component).IsAssignableFrom(type);
            var filter = isComponent ? "t:Prefab" : "t:" + type.Name;
            if (!string.IsNullOrEmpty(extraFilter)) filter += " " + extraFilter;
            var guids = folders != null && folders.Length > 0 ? AssetDatabase.FindAssets(filter, folders) : AssetDatabase.FindAssets(filter);

            var result = new List<UnityEngine.Object>(guids.Length);
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                UnityEngine.Object asset;
                if (isComponent)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    asset = prefab != null ? prefab.GetComponent(type) : null;
                }
                else asset = AssetDatabase.LoadAssetAtPath(path, type);

                if (asset != null) result.Add(asset);
            }

            return result;
        }

        static Type ObjectTypeOf(MemberContext context)
        {
            var type = context.Layout.ValueType;
            type = TypeLayout.GetElementType(type) ?? type;
            return typeof(UnityEngine.Object).IsAssignableFrom(type) ? type : typeof(UnityEngine.Object);
        }

        static List<UnityEngine.Object> FindFor(MemberContext context, AssetListAttribute attribute)
        {
            var folders = string.IsNullOrEmpty(attribute.Path) ? null : new[] { attribute.Path.TrimEnd('/') };
            var assets = Find(ObjectTypeOf(context), folders, null);

            if (!string.IsNullOrEmpty(attribute.AssetNamePrefix))
            {
                assets.RemoveAll(asset => !asset.name.StartsWith(attribute.AssetNamePrefix, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrEmpty(attribute.Tags))
            {
                var wanted = attribute.Tags.Split(',');
                assets.RemoveAll(asset =>
                {
                    var labels = AssetDatabase.GetLabels(asset is Component component ? component.gameObject : asset);
                    foreach (var tag in wanted)
                        if (Array.IndexOf(labels, tag.Trim()) < 0) return true;
                    return false;
                });
            }

            if (!string.IsNullOrEmpty(attribute.CustomFilterMethod))
            {
                var method = FindFilter(context.Scope.OwnerType, attribute.CustomFilterMethod, ObjectTypeOf(context));
                if (method == null)
                {
                    assets.Clear();
                    return assets;
                }

                for (var i = 0; i < context.Tree.Targets.Length; i++)
                {
                    var owner = method.IsStatic ? null : context.Scope.Owner.Get(i);
                    try
                    {
                        assets.RemoveAll(asset => !(bool)method.Invoke(owner, new object[] { asset }));
                    }
                    catch (Exception error)
                    {
                        context.ReportOnce(context.Resolve(attribute.CustomFilterMethod), error.GetBaseException());
                        assets.Clear();
                        break;
                    }
                    if (method.IsStatic) break;
                }
            }

            return assets;
        }

        static MethodInfo FindFilter(Type type, string name, Type assetType)
        {
            for (var current = type; current != null; current = current.BaseType)
            {
                foreach (var method in current.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (method.Name != name || method.ReturnType != typeof(bool) || method.ContainsGenericParameters) continue;
                    var parameters = method.GetParameters();
                    if (parameters.Length == 1 && parameters[0].ParameterType.IsAssignableFrom(assetType)) return method;
                }
            }

            return null;
        }

        internal sealed class AssetEdit
        {
            readonly MemberContext context;
            readonly VisualElement anchor;
            readonly string path;
            readonly string guardPath;
            readonly uint[] hashes;

            AssetEdit(MemberContext context, VisualElement anchor)
            {
                this.context = context;
                this.anchor = anchor;
                path = context.Property.propertyPath;

                var row = path.IndexOf(".Array.data[", StringComparison.Ordinal);
                guardPath = row < 0 ? path : path.Substring(0, row);
                hashes = new uint[context.Tree.Targets.Length];
            }

            public static AssetEdit Begin(MemberContext context, VisualElement anchor)
            {
                if (!CanEdit(context, anchor)) return null;
                var edit = new AssetEdit(context, anchor);
                return edit.Matches(true) ? edit : null;
            }

            static bool CanEdit(MemberContext context, VisualElement anchor)
            {
                if (anchor.panel == null || !anchor.enabledInHierarchy || !context.Content.enabledInHierarchy ||
                    context.Layout.Has<ReadOnlyAttribute>() || context.Layout.Get<ListDrawerSettingsAttribute>()?.IsReadOnly == true) return false;
                for (var node = anchor; node != null; node = node.parent)
                    if (node.style.display == DisplayStyle.None) return false;
                var targets = context.Tree.Targets;
                return targets.Length != 0 && !Array.Exists(targets, target => target == null) &&
                    !context.Tree.SerializedObject.hasModifiedProperties;
            }

            bool Matches(bool opening)
            {
                var data = context.Tree.SerializedObject;
                var targets = data.targetObjects;
                if (targets.Length != hashes.Length) return false;
                for (var i = 0; i < targets.Length; i++)
                {
                    if (targets[i] != context.Tree.Targets[i]) return false;
                    using var view = new SerializedObject(targets[i]);
                    using var field = view.FindProperty(path);
                    using var guard = view.FindProperty(guardPath);
                    if (field == null || !field.editable || guard == null) return false;
                    if (opening) hashes[i] = guard.contentHash;
                    else if (hashes[i] != guard.contentHash) return false;
                }

                return true;
            }

            public bool Apply(Object asset, Func<List<Object>> available, bool? include = null)
            {
                if (!CanEdit(context, anchor) || !Matches(false)) return false;
                var type = ObjectTypeOf(context);
                if (!ReferenceEquals(asset, null))
                {
                    if (asset == null || !EditorUtility.IsPersistent(asset) || !type.IsInstanceOfType(asset)) return false;
                    foreach (var target in context.Tree.Targets)
                        if (!RestrictedObjectFields.AllowsChoice(context, target, type, asset)) return false;

                    if (!available().Contains(asset) || asset == null || !CanEdit(context, anchor) || !Matches(false)) return false;
                }

                var data = context.Tree.SerializedObject;
                using var edit = new SerializedObject(context.Tree.Targets);
                using var field = edit.FindProperty(path);
                if (field == null || !field.editable) return false;
                if (include.HasValue)
                {
                    if (asset == null || hashes.Length != 1 || !field.isArray) return false;
                    var index = IndexOf(field, asset);
                    if (include.Value == (index >= 0)) return false;
                    if (include.Value)
                    {
                        var last = field.arraySize;
                        field.InsertArrayElementAtIndex(last);
                        field.GetArrayElementAtIndex(last).objectReferenceValue = asset;
                    }
                    else
                    {

                        var size = field.arraySize;
                        field.DeleteArrayElementAtIndex(index);
                        if (field.arraySize == size)
                        {
                            using var item = field.GetArrayElementAtIndex(index);
                            if (item.propertyType != SerializedPropertyType.ObjectReference || item.objectReferenceValue != null ||
                                SerializedReferenceIdentity.Get(item) != default) return false;
                            field.DeleteArrayElementAtIndex(index);
                        }
                        if (field.arraySize != size - 1) return false;
                    }
                }
                else
                {
                    if (field.propertyType != SerializedPropertyType.ObjectReference) return false;
                    field.objectReferenceValue = asset;
                }
                if (!edit.ApplyModifiedProperties()) return false;
                if (!data.hasModifiedProperties) data.Update();
                return true;
            }
        }

        static VisualElement InvalidFilter(MemberContext context, AssetListAttribute attribute)
        {
            var name = attribute.CustomFilterMethod;
            if (string.IsNullOrEmpty(name) || FindFilter(context.Scope.OwnerType, name, ObjectTypeOf(context)) != null) return null;
            return new InspectorMessageBox($"AssetList: {context.DisplayName} needs a bool {name}({ObjectTypeOf(context).Name}) filter.", HelpBoxMessageType.Error);
        }

        public static VisualElement CreateAssetDropdown(MemberContext context, AssetListAttribute attribute)
        {
            var error = InvalidFilter(context, attribute);
            if (error != null) return error;
            var property = context.Property.Copy();
            var row = new InlineRow(context.Label) { tooltip = context.Tooltip };
            FieldLabels.Apply(row, context.Scope, context.Label == null, context.ExplicitLabelWidth);
            PropertyChrome.Attach(context, row);
            row.AddToClassList("unity-base-popup-field");

            var picker = new VisualElement();
            picker.AddToClassList("unity-base-field__input");
            picker.AddToClassList("unity-base-popup-field__input");
            picker.AddToClassList("ki-reference__picker");
            var text = new TextElement { pickingMode = PickingMode.Ignore };
            text.AddToClassList("unity-base-popup-field__text");
            picker.Add(text);
            var arrow = new VisualElement { pickingMode = PickingMode.Ignore };
            arrow.AddToClassList("unity-base-popup-field__arrow");
            picker.Add(arrow);
            row.Body.Add(picker);

            ChoiceField.RegisterPopupPicker(row, picker, () =>
            {
                var edit = AssetEdit.Begin(context, picker);
                if (edit == null) return;
                List<Object> Available() => FindFor(context, attribute);
                var choices = new List<DropdownChoice> { new DropdownChoice("None", null) };
                foreach (var asset in Available()) choices.Add(new DropdownChoice(asset.name, asset));
                ChoiceMenu.Show(picker, choices, context.DisplayName, true, choice =>
                {
                    edit.Apply((Object)choice.Value, Available);
                });
            });

            context.Tree.AddUpdater(row, () =>
            {
                var shown = property.hasMultipleDifferentValues ? "—" : DropdownChoices.Describe(property.objectReferenceValue);
                if (text.text != shown) text.text = shown;
            });
            return row;
        }

        public static VisualElement CreateAssetChecklist(MemberContext context, AssetListAttribute attribute)
        {
            var property = context.Property.Copy();
            var box = new VisualElement();
            box.AddToClassList("ki-collection");
            var header = new Label(context.Label ?? context.DisplayName);
            header.AddToClassList("ki-box__header");
            box.Add(header);
            PropertyChrome.Attach(context, header);
            var body = new VisualElement();
            body.AddToClassList("ki-box__content");
            box.Add(body);

            if (context.Tree.Targets.Length != 1)
            {
                body.Add(new InspectorMessageBox("Select one object to edit its asset checklist.", HelpBoxMessageType.Info));
                return box;
            }
            var error = InvalidFilter(context, attribute);
            if (error != null)
            {
                body.Add(error);
                return box;
            }

            if (context.Layout.Get<ListDrawerSettingsAttribute>()?.IsReadOnly == true) body.SetEnabled(false);
            List<Object> Available() => FindFor(context, attribute);
            var assets = Available();
            var toggles = new List<Toggle>(assets.Count);
            foreach (var asset in assets)
            {
                var captured = asset;
                var toggle = new Toggle { text = asset.name };
                toggle.AddToClassList("ki-toggle-left");
                toggle.RegisterValueChangedCallback(evt =>
                {
                    if (evt.target != toggle) return;
                    var edit = AssetEdit.Begin(context, toggle);
                    if (edit == null || !edit.Apply(captured, Available, evt.newValue))
                        toggle.SetValueWithoutNotify(evt.previousValue);
                });
                toggles.Add(toggle);
                body.Add(toggle);
            }

            if (assets.Count == 0) body.Add(new Label("No matching assets") { style = { opacity = 0.6f } });

            context.Tree.AddUpdater(box, () =>
            {
                for (var i = 0; i < toggles.Count; i++) toggles[i].SetValueWithoutNotify(IndexOf(property, assets[i]) >= 0);
            });
            return box;
        }

        static int IndexOf(SerializedProperty array, UnityEngine.Object asset)
        {
            for (var i = 0; i < array.arraySize; i++)
                if (array.GetArrayElementAtIndex(i).objectReferenceValue == asset) return i;
            return -1;
        }

        public static Button CreateSelectorButton(MemberContext context, AssetSelectorAttribute attribute)
        {
            var button = new Button { text = "▾", tooltip = "Choose an asset" };
            button.AddToClassList("ki-inline-button");
            button.clicked += () =>
            {
                var edit = AssetEdit.Begin(context, button);
                if (edit == null) return;
                var folders = string.IsNullOrEmpty(attribute.Paths) ? null : attribute.Paths.Split('|');
                var choices = new List<DropdownChoice> { new DropdownChoice("None", null) };
                List<Object> Available() => Find(ObjectTypeOf(context), folders, attribute.Filter);
                foreach (var asset in Available())
                {
                    var path = AssetDatabase.GetAssetPath(asset);
                    var text = attribute.FlattenTreeView ? asset.name : System.IO.Path.ChangeExtension(path, null);
                    choices.Add(new DropdownChoice(text, asset));
                }

                ChoiceMenu.Show(button, choices, attribute.DropdownTitle ?? context.DisplayName, attribute.FlattenTreeView, choice =>
                {
                    edit.Apply((Object)choice.Value, Available);
                });
            };
            return button;
        }
    }
}
