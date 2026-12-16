using System;
using UnityEditor;
using Object = UnityEngine.Object;

namespace BoiledInspector.Editor
{

    internal sealed class PositionalTableIntegerDraft : IDisposable
    {
        internal enum Result { Success, Unchanged, Conflict, Pending, InvalidInput }
        readonly Object target;
        readonly SerializedObject owner, snapshot;
        readonly string rowPath, fieldPath;
        readonly int stamp, capturedValue;
        readonly Func<bool> leaseIsCurrent;
        bool closed, invalidated;
        internal static int ActiveAuthorities { get; private set; }

        PositionalTableIntegerDraft(SerializedObject owner, SerializedObject snapshot, string rowPath,
            string fieldPath, int stamp, Func<bool> leaseIsCurrent, int value)
        {
            this.owner = owner;
            this.snapshot = snapshot;
            target = snapshot.targetObject;
            this.rowPath = rowPath;
            this.fieldPath = fieldPath;
            this.stamp = stamp;
            capturedValue = value;
            this.leaseIsCurrent = leaseIsCurrent;
            DraftText = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            ActiveAuthorities++;
            Undo.undoRedoPerformed += Invalidate;
            AssemblyReloadEvents.beforeAssemblyReload += Invalidate;
        }

        void Invalidate() => invalidated = true;
        public string DraftText { get; set; }

        public static PositionalTableIntegerDraft Open(SerializedObject owner, string listPath, int index,
            string valueField, int displayedValue, int displayStamp, Func<bool> leaseIsCurrent)
        {
            if (owner == null || owner.isEditingMultipleObjects || owner.targetObject == null ||
                string.IsNullOrEmpty(valueField) || valueField.Contains(".") ||
                leaseIsCurrent == null || !leaseIsCurrent() ||
                displayStamp != EditorUtility.GetDirtyCount(owner.targetObject)) return null;

            var read = new SerializedObject(owner.targetObject);
            var keep = false;
            try
            {
                using var list = read.FindProperty(listPath);
                if (list == null || !list.isArray || index < 0 || index >= list.arraySize) return null;
                using var row = list.GetArrayElementAtIndex(index);
                if (row.propertyType != SerializedPropertyType.Generic) return null;
                using var shown = owner.FindProperty(row.propertyPath);
                if (shown == null || !SerializedProperty.DataEquals(shown, row)) return null;
                using var field = row.FindPropertyRelative(valueField);
                if (!IsInteger(field) || !field.editable || field.intValue != displayedValue ||
                    displayStamp != EditorUtility.GetDirtyCount(owner.targetObject) || !leaseIsCurrent()) return null;
                var draft = new PositionalTableIntegerDraft(owner, read, row.propertyPath, field.propertyPath,
                    displayStamp, leaseIsCurrent, displayedValue);
                keep = true;
                return draft;
            }
            finally { if (!keep) read.Dispose(); }
        }

        static bool IsInteger(SerializedProperty field) => field != null &&
            field.propertyType == SerializedPropertyType.Integer && field.numericType == SerializedPropertyNumericType.Int32;

        Result CheckOwner()
        {
            if (closed || invalidated || !target || !leaseIsCurrent() ||
                stamp != EditorUtility.GetDirtyCount(target)) return Result.Conflict;
            try
            {
                if (owner.targetObject != target) return Result.Conflict;
                return owner.hasModifiedProperties ? Result.Pending : Result.Success;
            }
            catch (Exception e) when (e is ObjectDisposedException || e is ArgumentNullException || e is NullReferenceException)
            {
                return Result.Conflict;
            }
        }

        internal static bool TryEvaluate(string text, int startingValue, out int proposed)
        {
            proposed = startingValue;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var expression = text.Trim();
            if (expression.Length >= 3 && expression[1] == '=' &&
                (expression[0] == '+' || expression[0] == '-' || expression[0] == '*' || expression[0] == '/'))
            {
                var operand = expression.Substring(2);
                if (expression[0] == '/' &&
                    (!UnityEngine.ExpressionEvaluator.Evaluate<double>(operand, out var divisor) || divisor == 0))
                    return false;
                var start = startingValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
                expression = "(" + start + ")" + expression[0] + "(" + operand + ")";
            }
            if (!UnityEngine.ExpressionEvaluator.Evaluate<double>(expression, out var finite) ||
                double.IsInfinity(finite) || double.IsNaN(finite) ||
                !UnityEngine.ExpressionEvaluator.Evaluate<long>(expression, out var result) ||
                result < int.MinValue || result > int.MaxValue) return false;
            proposed = (int)result;
            return true;
        }

        public Result TryApply()
        {
            var state = CheckOwner();
            if (state != Result.Success) return state;
            if (!TryEvaluate(DraftText, capturedValue, out var proposed)) return Result.InvalidInput;
            using var current = new SerializedObject(target);
            using var row = current.FindProperty(rowPath);
            using var originalRow = snapshot.FindProperty(rowPath);
            using var field = current.FindProperty(fieldPath);
            if (row == null || originalRow == null || !IsInteger(field) || !field.editable ||
                !SerializedProperty.DataEquals(originalRow, row)) return Result.Conflict;
            state = CheckOwner();
            if (state != Result.Success) return state;
            if (field.intValue == proposed) return Result.Unchanged;
            field.intValue = proposed;
            return current.ApplyModifiedProperties() ? Result.Success : Result.Conflict;
        }

        public void Dispose()
        {
            if (closed) return;
            closed = true;
            ActiveAuthorities--;
            Undo.undoRedoPerformed -= Invalidate;
            AssemblyReloadEvents.beforeAssemblyReload -= Invalidate;
            snapshot.Dispose();
        }
    }
}
