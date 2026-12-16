using System;
using System.Reflection;
using System.Runtime.ExceptionServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{
    internal static class MethodElements
    {
        public static VisualElement Create(MemberContext context)
        {
            var method = (MethodInfo)context.Layout.Member;
            if (context.Layout.Has<OnInspectorInitAttribute>())
            {
                RunLifecycle(context, method, InspectorLifecycle.Phase.Initialize);
            }

            if (context.Layout.Has<OnInspectorDisposeAttribute>())
            {
                context.Tree.Root.RegisterCallback<DetachFromPanelEvent>(_ => RunLifecycle(context, method, InspectorLifecycle.Phase.Detach));
            }

            var button = context.Layout.Get<ButtonAttribute>();
            if (button != null) return CreateButton(context, method, button);
            if (context.Layout.Has<OnInspectorGUIAttribute>()) return ImguiHost.Create(context.Tree, () => TryInvoke(context, method, 0, false, out _));
            return null;
        }

        static void RunLifecycle(MemberContext context, MethodInfo method, InspectorLifecycle.Phase phase)
        {
            for (var i = 0; i < context.Tree.Targets.Length; i++)
            {
                using var lifecycle = new InspectorLifecycle(context.Tree.Targets[i], phase);
                if (lifecycle.Entered) TryInvoke(context, method, i, true, out _);
            }
        }

        static VisualElement CreateButton(MemberContext context, MethodInfo method, ButtonAttribute attribute)
        {
            var text = attribute.Name != null ? context.ResolveText(attribute.Name) : ObjectNames.NicifyVariableName(method.Name);
            var parameters = context.Layout.ButtonParameters;
            var arguments = parameters.Length == 0 ? Array.Empty<object>() : new object[parameters.Length];

            var button = new Button { text = text, tooltip = context.Tooltip };
            button.AddToClassList("ki-button");
            if (attribute.ButtonHeight > 0) button.style.height = attribute.ButtonHeight;

            var results = attribute.DrawResult && method.ReturnType != typeof(void) ? new VisualElement() : null;
            button.clicked += () =>
            {
                if (!Decorators.CanInvokeButton(button, context)) return;
                var tree = context.Tree;
                results?.Clear();
                tree.BeginDirectChange(button.text, attribute.DirtyOnClick);
                try
                {
                    var count = tree.Targets.Length > 0 ? tree.Targets.Length : 1;
                    for (var i = 0; i < count; i++)
                    {
                        if (!TryInvoke(context, method, i, true, out var result, arguments) || results == null) continue;
                        var title = count == 1 ? "Result" : tree.Targets[i] != null ? tree.Targets[i].name : $"Target {i + 1}";
                        ShowResult(results, title, result);
                    }
                }
                finally
                {
                    tree.EndDirectChange(attribute.DirtyOnClick);
                }
            };

            if (attribute.Name != null && Expressions.Resolver.IsDynamicText(attribute.Name))
            {
                context.Tree.AddUpdater(button, () => button.text = context.ResolveText(attribute.Name));
            }

            if (parameters.Length == 0 && results == null) return button;

            var box = new VisualElement();
            box.AddToClassList("ki-box");
            box.AddToClassList("ki-button-box");
            button.AddToClassList("ki-button-box__invoke");
            box.Add(button);
            var content = new VisualElement();
            content.AddToClassList("ki-box__content");
            box.Add(content);
            for (var i = 0; i < parameters.Length; i++)
            {
                var parameter = parameters[i];
                arguments[i] = parameter.CreateValue(out var error);
                if (parameter.ValueType.IsReflected)
                {
                    var scope = context.Scope;
                    scope.Parent = null;
                    scope.IsReflected = true;
                    scope.IsButtonArgument = true;
                    var type = parameter.ValueType.Type;
                    var layout = new MemberLayout(method, MemberKind.Field, type, Array.Empty<Attribute>());
                    var argument = new MemberContext(layout, scope, null, new ArgumentValueNode(type, arguments, i)) { Label = parameter.Label };
                    var element = ReflectedField.Create(argument, !context.Scope.IsButtonArgument);
                    content.Add(element);
                    if (error != null) content.Add(new InspectorMessageBox(error, HelpBoxMessageType.Warning));
                    continue;
                }

                var index = i;
                var field = ValueFields.Create(parameter.ValueType.Type, parameter.Label, value => arguments[index] = value);
                field.Show(arguments[i]);
                field.Element.AddToClassList(BaseField<int>.alignedFieldUssClassName);
                content.Add(field.Element);
                if (error != null) content.Add(new InspectorMessageBox(error, HelpBoxMessageType.Warning));
            }

            if (results != null) content.Add(results);
            return box;
        }

        static void ShowResult(VisualElement results, string title, object value)
        {
            string text;
            try
            {
                text = DropdownChoices.Describe(value);
            }
            catch (Exception exception) when (!(exception is ExitGUIException))
            {

                text = $"Cannot display result: {exception.Message}";
            }

            var label = new Label($"{title}: {text}") { enableRichText = false };
            label.AddToClassList("ki-button-result");
            label.AddToClassList("ki-display-text");
            label.style.whiteSpace = WhiteSpace.Normal;
            results.Add(label);
        }

        static object[] DefaultArguments(ParameterInfo[] parameters)
        {
            if (parameters.Length == 0) return Array.Empty<object>();
            var arguments = new object[parameters.Length];
            for (var i = 0; i < parameters.Length; i++)
            {
                var type = parameters[i].ParameterType;
                arguments[i] = parameters[i].HasDefaultValue ? parameters[i].DefaultValue
                    : type.IsValueType ? Activator.CreateInstance(type)
                    : type == typeof(string) ? string.Empty : null;
            }

            return arguments;
        }

        static bool TryInvoke(MemberContext context, MethodInfo method, int targetIndex, bool logExceptions, out object result, object[] arguments = null)
        {
            result = null;
            var owner = context.Scope.Owner;
            var instance = method.IsStatic ? null : owner.Get(targetIndex);
            if (instance == null && !method.IsStatic) return false;

            arguments ??= DefaultArguments(method.GetParameters());
            var succeeded = false;
            try
            {
                result = method.Invoke(instance, arguments);
                succeeded = true;
            }
            catch (TargetInvocationException e)
            {

                if (!logExceptions || e.InnerException is ExitGUIException) ExceptionDispatchInfo.Capture(e.InnerException ?? e).Throw();
                Debug.LogException(e.InnerException ?? e);
            }

            if (!method.IsStatic && owner.Type.IsValueType) owner.Set(targetIndex, instance);
            return succeeded;
        }
    }

    internal static class ImguiHost
    {
        public static IMGUIContainer Create(InspectorTree tree, Action onGui)
        {
            IMGUIContainer container = null;
            container = new IMGUIContainer(() =>
            {
                var previousLabelWidth = EditorGUIUtility.labelWidth;
                var previousWideMode = EditorGUIUtility.wideMode;
                var previousHierarchyMode = EditorGUIUtility.hierarchyMode;
                try
                {

                    var rootWidth = tree.Root.resolvedStyle.width;
                    if (!float.IsNaN(rootWidth) && rootWidth > 0f)
                    {
                        var offset = container.worldBound.x - tree.Root.worldBound.x;
                        EditorGUIUtility.labelWidth = Mathf.Max(rootWidth * 0.45f - 40f, 120f) - offset;
                        EditorGUIUtility.wideMode = rootWidth > 330f;
                    }

                    EditorGUIUtility.hierarchyMode = false;
                    onGui();
                }
                finally
                {
                    EditorGUIUtility.labelWidth = previousLabelWidth;
                    EditorGUIUtility.wideMode = previousWideMode;
                    EditorGUIUtility.hierarchyMode = previousHierarchyMode;
                }
            });
            container.cullingEnabled = true;
            container.AddToClassList("ki-imgui");
            return container;
        }
    }
}
