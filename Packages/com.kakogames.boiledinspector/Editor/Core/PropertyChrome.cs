using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class PropertyChrome
    {
        const string OverrideClass = "ki-override";

        static readonly MethodInfo FillPropertyContextMenu = FindFillMethod();
        static readonly ParameterInfo[] FillParameters = FillPropertyContextMenu?.GetParameters();
        static readonly bool UsesLegacyMenu = FillParameters is { Length: 4 } &&
            FillParameters[1].ParameterType == typeof(SerializedProperty) &&
            FillParameters[2].ParameterType == typeof(GenericMenu) &&
            FillParameters[3].ParameterType == typeof(VisualElement);

        static MethodInfo FindFillMethod()
        {

            MethodInfo fallback = null;
            foreach (var method in typeof(EditorGUI).GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
            {
                if (method.Name != "FillPropertyContextMenu" || method.ReturnType != typeof(GenericMenu)) continue;
                var parameters = method.GetParameters();
                if (parameters.Length == 0 || parameters[0].ParameterType != typeof(SerializedProperty)) continue;
                foreach (var parameter in parameters)
                    if (parameter.ParameterType == typeof(bool)) return method;
                fallback = method;
            }

            return fallback;
        }

        public static void Attach(MemberContext context, VisualElement element, bool labelOnly = false,
            Func<SerializedProperty, bool> matchesDisplay = null)
        {
            if (context.Property == null) return;
            var source = context.Property.serializedObject;
            var path = context.Property.propertyPath;
            var type = context.Property.propertyType;

            if (!context.Layout.Has<DisableContextMenuAttribute>())
            {
                element.RegisterCallback<ContextClickEvent>(evt =>
                {
                    if (labelOnly && !(evt.target == element && element is TextElement || evt.target is Label label && label.parent == element)) return;
                    if (element.panel != null) ShowMenu(source, path, type, matchesDisplay, element);
                    evt.StopPropagation();
                });
            }

            if (!IsPrefabInstance(context.Tree)) return;

            var property = context.Property.Copy();
            VisualElement bar = null;
            context.Tree.AddUpdater(element, () =>
            {
                var overridden = property.prefabOverride;
                if (overridden == element.ClassListContains(OverrideClass)) return;
                element.EnableInClassList(OverrideClass, overridden);
                if (overridden && bar == null)
                {
                    bar = new VisualElement { pickingMode = PickingMode.Ignore };
                    bar.AddToClassList("ki-override__bar");
                    element.Add(bar);
                }

                if (bar != null) bar.style.display = overridden ? DisplayStyle.Flex : DisplayStyle.None;
            });
        }

        static bool IsPrefabInstance(InspectorTree tree)
        {
            foreach (var target in tree.Targets)
                if (target != null && PrefabUtility.IsPartOfPrefabInstance(target)) return true;
            return false;
        }

        static void ShowMenu(SerializedObject source, string path, SerializedPropertyType type,
            Func<SerializedProperty, bool> matchesDisplay, VisualElement input)
        {

            if (!PropertyMenuTarget.Ready(source)) return;
            source.Update();

            var property = source.FindProperty(path);
            if (property == null || property.propertyType != type ||
                matchesDisplay != null && !matchesDisplay(property)) return;
            var menu = BuildUnityMenu(property);
            if (menu == null) menu = BuildFallbackMenu(property);
            else
            {
                CustomContextMenus.WithDisplay(menu, input);
                GuardOwnedOverrides(menu, property, input);
            }
            if (menu.GetItemCount() > 0) menu.ShowAsContext();
        }

        static readonly Type TargetChoiceHandler = typeof(EditorGUI).Assembly.GetType("UnityEditor.TargetChoiceHandler");
        static readonly FieldInfo MenuItems = typeof(GenericMenu).GetField("m_MenuItems", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo MenuAction = typeof(GenericMenu).GetNestedType("MenuItem", BindingFlags.NonPublic)?.GetField("func2");

        internal static void GuardOwnedOverrides(GenericMenu menu, SerializedProperty property, VisualElement input)
        {
            if (property.propertyType != SerializedPropertyType.ObjectReference || property.serializedObject.isEditingMultipleObjects ||
                !property.prefabOverride || TargetChoiceHandler == null || MenuAction?.FieldType != typeof(GenericMenu.MenuFunction2) ||
                MenuAction.IsInitOnly || MenuAction.DeclaringType == null || MenuAction.DeclaringType.IsValueType ||
                !(MenuItems?.GetValue(menu) is System.Collections.IList items)) return;
            var target = property.serializedObject.targetObject;

            var ancestors = new List<(UnityEngine.Object parent, string asset, int revision, Hash128 version)>();
            var seen = new HashSet<UnityEngine.Object> { target };
            for (var parent = PrefabUtility.GetCorrespondingObjectFromSource(target); parent != null;
                 parent = PrefabUtility.GetCorrespondingObjectFromSource(parent))
            {
                var asset = AssetDatabase.GetAssetPath(parent);
                if (string.IsNullOrEmpty(asset) || !seen.Add(parent)) return;
                ancestors.Add((parent, asset, EditorUtility.GetDirtyCount(parent), AssetDatabase.GetAssetDependencyHash(asset)));
            }
            if (ancestors.Count == 0) return;
            var selection = PropertyMenuTarget.Capture(property);
            if (selection == null) return;

            bool SameAncestors()
            {
                var child = target;
                foreach (var entry in ancestors)
                {
                    if (entry.parent == null || PrefabUtility.GetCorrespondingObjectFromSource(child) != entry.parent ||
                        AssetDatabase.GetAssetPath(entry.parent) != entry.asset ||
                        EditorUtility.GetDirtyCount(entry.parent) != entry.revision ||
                        AssetDatabase.GetAssetDependencyHash(entry.asset) != entry.version) return false;
                    child = entry.parent;
                }
                return PrefabUtility.GetCorrespondingObjectFromSource(child) == null;
            }

            bool Ready() => target != null && input.panel != null && ChoiceField.CanShowPicker(input);
            foreach (var entry in items)
            {
                if (!MenuAction.DeclaringType.IsInstanceOfType(entry) ||
                    !(MenuAction.GetValue(entry) is GenericMenu.MenuFunction2 action) ||
                    action.Method.DeclaringType != TargetChoiceHandler ||
                    action.Method.Name != "ApplyPrefabPropertyOverride" && action.Method.Name != "RevertPrefabPropertyOverride")
                    continue;
                MenuAction.SetValue(entry, new GenericMenu.MenuFunction2(data =>
                {
                    if (!Ready() || !Decorators.AllowsPickerCommit(input) || !Ready()) return;
                    using var current = selection.Reopen();
                    if (current == null || !current.prefabOverride || !Ready() || !SameAncestors()) return;
                    action(data);
                }));
            }
        }

        static readonly FieldInfo ContextualPropertyMenu = typeof(EditorApplication).GetField(
            "contextualPropertyMenu", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        static bool CanRecoverOutsideOnGui(TargetInvocationException exception) =>
            Event.current == null && exception.InnerException is NullReferenceException failure &&
            failure.TargetSite == FillPropertyContextMenu;

        internal static GenericMenu BuildUnityMenu(SerializedProperty property)
        {
            if (FillPropertyContextMenu == null) return null;
            GenericMenu outsideImGuiMenu = null;
            try
            {
                var arguments = new object[FillParameters.Length];
                arguments[0] = property;
                for (var i = 1; i < FillParameters.Length; i++)
                {
                    var parameter = FillParameters[i];
                    if (i == 2 && UsesLegacyMenu && Event.current == null)
                    {
                        arguments[i] = outsideImGuiMenu = new GenericMenu();
                        continue;
                    }
                    arguments[i] = parameter.HasDefaultValue ? parameter.DefaultValue
                        : parameter.ParameterType == typeof(bool) ? parameter.Name == "isEnabled"
                        : null;
                }

                return FillPropertyContextMenu.Invoke(null, arguments) as GenericMenu;
            }

            catch (TargetInvocationException e) when (outsideImGuiMenu != null && CanRecoverOutsideOnGui(e))
            {
                if (GUI.enabled && ContextualPropertyMenu?.GetValue(null) is EditorApplication.SerializedPropertyCallbackFunction callbacks)
                {
                    if (outsideImGuiMenu.GetItemCount() != 0) outsideImGuiMenu.AddSeparator("");
                    try { callbacks.DynamicInvoke(outsideImGuiMenu, property); }
                    catch (TargetInvocationException) { return null; }
                }
                return outsideImGuiMenu.GetItemCount() != 0 ? outsideImGuiMenu : null;
            }
            catch (Exception e) when (e is TargetInvocationException || e is ArgumentException || e is TargetParameterCountException)
            {
                return null;
            }
        }

        internal static GenericMenu BuildFallbackMenu(SerializedProperty property)
        {
            var menu = new GenericMenu();
            var path = property.propertyPath;
            menu.AddItem(new GUIContent("Copy Property Path"), false, () => EditorGUIUtility.systemCopyBuffer = path);
            if (property.prefabOverride)
            {
                var selection = PropertyMenuTarget.Capture(property);
                if (selection == null) menu.AddDisabledItem(new GUIContent("Revert"));
                else menu.AddItem(new GUIContent("Revert"), false, () =>
                {
                    using var current = selection.Reopen();
                    if (current != null && current.prefabOverride)
                        PrefabUtility.RevertPropertyOverride(current, InteractionMode.UserAction);
                });
            }

            return menu;
        }
    }
}
