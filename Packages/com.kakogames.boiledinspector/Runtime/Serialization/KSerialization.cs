using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using UnityEngine;

namespace BoiledInspector
{

    public static class KSerialization
    {
        static readonly Dictionary<Type, SavedMembers> Roots = new Dictionary<Type, SavedMembers>();
        static readonly Dictionary<Type, bool> PrefabFieldOptIns = new Dictionary<Type, bool>();
        static readonly HashSet<string> Warned = new HashSet<string>();
        static readonly ConditionalWeakTable<object, OwnerState> States = new ConditionalWeakTable<object, OwnerState>();
        static readonly ConditionalWeakTable<object, OwnerState>.CreateValueCallback CreateState = static _ => new OwnerState();

        [ThreadStatic] static Session idle;

        [ThreadStatic] static List<object> activeValues;

        public static void Save(object owner, ref KSerializedData data)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (!TryEnterThreadSerializationPath(owner)) return;
            try
            {
                SaveFields(owner, ref data);
            }
            finally
            {
                LeaveThreadSerializationPath();
            }
        }

        static void SaveFields(object owner, ref KSerializedData data)
        {
            var type = owner.GetType();
            var root = RootOf(type);
            if (data.UsesPrefabFields || !data.HasLegacyFields && root.Members.Length != 0 && OptsIntoPrefabFields(owner))
            {
                SavePrefabFields(owner, root, ref data);
                return;
            }

            States.TryGetValue(owner, out var state);
#if UNITY_EDITOR
            if (state != null && state.IsCurrent(owner, root, data.RawJson)) return;
#endif


            var oldReferences = data.References;
            for (var i = 0; i < oldReferences.Count; i++)
            {
                if (!(oldReferences[i] is null)) continue;
                state ??= States.GetValue(owner, CreateState);
                if (state.FirstMissingLegacyReference())
                    Debug.LogWarning($"BoiledInspector: the legacy [KSerializeField] data of {type.Name} contains a missing Unity object reference. Changes are not saved until the missing reference is restored. The existing data is preserved.");
                return;
            }

            var session = Rent();
            try
            {
                var json = Write(owner, root, session);
                state ??= States.GetValue(owner, CreateState);
                if (session.Context.CycleDetected || session.Context.DepthExceeded)
                {
                    var alreadySaved = data.Json.Length != 0;
                    if (!state.DepthWarned)
                    {
                        state.DepthWarned = true;
                        var reason = session.Context.CycleDetected ? "contains a cycle" : $"exceeds {SerializationContext.MaxDepth} levels of nesting";
                        var result = alreadySaved ? "The previous data is kept." : "The first save uses null at the cutoff.";
                        Debug.LogWarning($"BoiledInspector: a [KSerializeField] value of {type.Name} {reason}. {result} Fix the value before saving further changes.");
                    }

                    if (alreadySaved) return;
                }

                if (!state.ShouldPreserveDamagedDataWhileUnchanged(json, session.Context.WrittenReferences)) data.Assign(json, session.Context.WrittenReferences);
#if UNITY_EDITOR
                state.Remember(owner, root, data.RawJson);
#endif
            }
            catch (Exception e)
            {

                state ??= States.GetValue(owner, CreateState);
                if (!state.SaveWarned)
                {
                    state.SaveWarned = true;
                    Debug.LogWarning($"BoiledInspector: could not save the [KSerializeField] fields of {type.Name}: {e.GetType().Name}: {e.Message}. The data saved before is kept.");
                }
            }
            finally
            {
                Return(session);
            }
        }

        public static void Load(object owner, in KSerializedData data)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (!TryEnterThreadSerializationPath(owner)) return;
            try
            {
                LoadFields(owner, in data);
            }
            finally
            {
                LeaveThreadSerializationPath();
            }
        }

        static HashSet<object> FindAliasedLegacyListsBeforeLoad(object owner, SavedMembers root)
        {

            object first = null;
            HashSet<object> seen = null;
            HashSet<object> shared = null;
            foreach (var member in root.Members)
            {
                if (!(member.Converter is ListConverter)) continue;
                var list = member.Field.GetValue(owner);
                if (list == null || list.GetType() != member.Field.FieldType) continue;

                if (first == null) { first = list; continue; }
                seen ??= new HashSet<object> { first };
                if (!seen.Add(list)) (shared ??= new HashSet<object>()).Add(list);
            }
            return shared;
        }

        static void LoadFields(object owner, in KSerializedData data)
        {
            if (data.UsesPrefabFields)
            {
                LoadPrefabFields(owner, in data);
                return;
            }

            var json = data.Json;
            if (json.Length == 0) return;

            var type = owner.GetType();
            var root = RootOf(type);
            var session = Rent();
            try
            {
                var reader = session.Reader;
                reader.Reset(json);
                session.Context.ReadReferences = data.References;
                var sharedLists = FindAliasedLegacyListsBeforeLoad(owner, root);
                reader.BeginObject();
                while (reader.NextProperty(out var name))
                {
                    if (!root.TryFind(name, out var index))
                    {
                        reader.Skip();
                        continue;
                    }

                    var member = root.Members[index];
                    var existing = member.Field.GetValue(owner);
                    if (member.Converter is ListConverter && sharedLists != null && sharedLists.Contains(existing))
                        existing = null;
                    if (member.Converter.TryRead(reader, existing, session.Context, out var value)) member.Field.SetValue(owner, value);
                }

                reader.RequireEnd();
                if (States.TryGetValue(owner, out var state)) state.Loaded();
            }
            catch (Exception e)
            {

                var readable = TryCapturePostLoadBaseline(owner, root, out var readableJson, out var readableReferences);
                if (States.GetValue(owner, CreateState).Damaged(json, readable ? readableJson : null, readableReferences))
                {
                    Debug.LogWarning($"BoiledInspector: the saved [KSerializeField] data of {type.Name} is damaged ({e.GetType().Name}: {e.Message}). " +
                                     "Fields read completely before that point were loaded; the others keep the values they had. " +
                                     "The saved data is kept as it is until one of the fields changes.");
                }
            }
            finally
            {
                Return(session);
            }
        }

        static bool OptsIntoPrefabFields(object owner)
        {
            if (!(owner is MonoBehaviour)) return false;
            var type = owner.GetType();
            lock (PrefabFieldOptIns)
            {
                if (!PrefabFieldOptIns.TryGetValue(type, out var optedIn))
                    PrefabFieldOptIns[type] = optedIn = type.IsDefined(typeof(ExperimentalPrefabSerializationAttribute), false);
                return optedIn;
            }
        }

        internal static string PrefabFieldWriteBlock(object owner, in KSerializedData data)
        {
            if (!data.UsesPrefabFields) return null;
            var format = PrefabFormatError(RootOf(owner.GetType()), in data);
            if (format != null) return format;
            if (States.TryGetValue(owner, out var state) && (state.LoadingPrefabFields || state.PrefabDataDamaged ||
                state.PendingPrefabFields != null || state.HasStalePrefabProtection(data.PrefabFields)))
                return "The saved prefab data couldn't be read completely and is protected from edits.";
            return null;
        }

        internal static string PrefabMemberWriteBlock(object owner, in KSerializedData data, FieldInfo field)
        {
            var members = data.PrefabFields;
            if (!data.UsesPrefabFields || members == null || field == null) return null;
            var root = RootOf(owner.GetType());
            if ((!root.TryFind(field.Name, out var index) || !root.Members[index].Field.Equals(field)) &&
                (!root.TryFind(field.DeclaringType.Name + "." + field.Name, out index) || !root.Members[index].Field.Equals(field)))
                return null;
            if (index >= members.Count) return null;
            var wasMissing = States.TryGetValue(owner, out var state) && state.ProtectedPrefabField(index) != null;
            return wasMissing || members[index]?.HasMissingReferences() == true
                ? "This field contains a missing Unity object reference. The stored value and its reference slots are preserved; other fields can still be edited."
                : null;
        }

        static void SavePrefabFields(object owner, SavedMembers root, ref KSerializedData data)
        {
            var usesPrefabFields = data.UsesPrefabFields;
            var format = usesPrefabFields ? PrefabFormatError(root, in data) : null;
            if (format != null)
            {
                WarnOnce(owner.GetType().FullName + "/prefabFormat/" + format, "BoiledInspector: " + format);
                return;
            }

            var members = root.Members;
            var previousFields = data.PrefabFields;
            var original = usesPrefabFields ? previousFields : null;
            var oldVersion = data.PrefabFieldVersion;
            var originalListMutationProbe = original?.GetEnumerator();
            var readRevision = 0;
            var session = Rent();
            try
            {
                if (States.TryGetValue(owner, out var state))
                {
                    readRevision = state.PrefabReadRevision;
#if UNITY_EDITOR
                    if (EditorChangeTracking.IsMainThread)
                        ResolvePendingPrefabFields(owner, root, in data, state);
#endif
                    if (state.LoadingPrefabFields || state.PrefabDataDamaged || state.PendingPrefabFields != null ||
                        state.HasStalePrefabProtection(original)) return;
                }

                List<PrefabSerializedMember> replacement = null;
                for (var i = 0; i < members.Length; i++)
                {
                    var member = members[i];
                    if (original != null && (state?.ProtectedPrefabField(i) != null || original[i].HasMissingReferences()))
                    {

                        state ??= States.GetValue(owner, CreateState);
                        state.ProtectPrefabField(i, original[i], false);

                        session.Reader.Reset(original[i].Json ?? string.Empty);
                        session.Reader.Skip();
                        session.Reader.RequireEnd();
                        continue;
                    }
                    var schema = PrefabSchema.For(member.Field.FieldType);
                    if (schema.Length == 0)
                    {
                        WarnOnce(owner.GetType().FullName + "/prefabSchema/" + member.Name,
                            $"BoiledInspector: the experimental prefab schema of {owner.GetType().Name}.{member.Name} could not be verified. The existing data is preserved.");
                        return;
                    }

                    session.Writer.Clear();
                    session.Context.Reset();
                    member.Converter.Write(session.Writer, member.Field.GetValue(owner), session.Context);
                    if (session.Context.CycleDetected || session.Context.DepthExceeded)
                    {
                        WarnOnce(owner.GetType().FullName + "/prefabDepth",
                            $"BoiledInspector: {owner.GetType().Name}.{member.Name} could not be saved because a value is recursive or too deeply nested. The existing data is preserved.");
                        return;
                    }

                    var json = session.Writer.ToString();
                    var objects = session.Context.WrittenReferences;
                    if (original != null && original[i].Matches(json, objects)) continue;
                    replacement ??= original != null
                        ? new List<PrefabSerializedMember>(original)
                        : new List<PrefabSerializedMember>(members.Length);
                    var node = new PrefabSerializedMember(member.Name, schema, json, objects);
                    if (original != null) replacement[i] = node;
                    else replacement.Add(node);
                }

                if (replacement == null || oldVersion != data.PrefabFieldVersion || !ReferenceEquals(previousFields, data.PrefabFields) || data.HasLegacyFields)
                    return;

                if (originalListMutationProbe is List<PrefabSerializedMember>.Enumerator sequence) sequence.MoveNext();
                if (States.TryGetValue(owner, out var latest) && !latest.CanPublishPrefabFields(readRevision, original, replacement)) return;
                data.SetPrefabFields(replacement);
            }
            catch (Exception e)
            {
                WarnOnce(owner.GetType().FullName + "/prefabSave",
                    $"BoiledInspector: could not save the experimental prefab fields of {owner.GetType().Name}: {e.GetType().Name}: {e.Message}. The existing data is preserved.");
            }
            finally
            {
                Return(session);
            }
        }

        static string PrefabFormatError(SavedMembers root, in KSerializedData data)
        {
            if (data.HasLegacyFields)
                return "The object contains both legacy and experimental prefab data. Neither format was changed.";
            if (data.PrefabFieldVersion != KSerializedData.CurrentPrefabFieldVersion)
                return "The prefab data uses an unsupported version. Its saved values are preserved.";
            if (!MatchesPrefabFieldSchema(root.Members, data.PrefabFields))
                return "The saved prefab fields no longer match this type. Its saved values are preserved.";
            return null;
        }

        static bool MatchesPrefabFieldSchema(SavedMember[] members, List<PrefabSerializedMember> data)
        {
            if (data == null || data.Count != members.Length) return false;
            for (var i = 0; i < members.Length; i++)
                if (data[i] == null || !data[i].MatchesField(members[i])) return false;
            return true;
        }

        static void LoadPrefabFields(object owner, in KSerializedData data)
        {
            var root = RootOf(owner.GetType());
            var format = PrefabFormatError(root, in data);
            if (format != null)
            {
                WarnOnce(owner.GetType().FullName + "/prefabFormat/" + format, "BoiledInspector: " + format);
                return;
            }

            var fields = data.PrefabFields;
            var state = States.GetValue(owner, CreateState);
            state.BeginPrefabLoad();
            state.PrefabDataDamaged = false;
            List<PendingPrefabField> pending = null;
            var session = Rent();
            try
            {
                for (var index = 0; index < fields.Count; index++)
                {
                    var field = fields[index];
                    var member = root.Members[index];
                    try
                    {
                        member.Field.SetValue(owner, ReadPrefabField(field, member, session));
                        var unsettled = session.Context.PendingPrefabReferences;
                        if (unsettled != null && unsettled.Count != 0)
                            (pending ??= new List<PendingPrefabField>()).Add(new PendingPrefabField(index, field, unsettled.ToArray()));
                        else if (field.HasMissingReferences())
                        {
                            state.ProtectPrefabField(index, field, true);
                            WarnMissingReference(owner, member);
                        }
#if UNITY_EDITOR
                        else if (EditorChangeTracking.IsMainThread)
                            state.ProtectPrefabField(index, null, true);
#endif
                    }
                    catch (Exception e)
                    {
                        state.PrefabDataDamaged = true;
                        WarnOnce(owner.GetType().FullName + "/prefabLoad/" + member.Name,
                            $"BoiledInspector: could not load {owner.GetType().Name}.{member.Name}: {e.GetType().Name}: {e.Message}. The other fields are still loaded and the saved data is preserved.");
                    }
                }
            }
            finally
            {
                state.PendingPrefabFields = pending?.ToArray();
                state.EndPrefabLoad();
                Return(session);
            }
        }

        static object ReadPrefabField(PrefabSerializedMember field, SavedMember member, Session session)
        {
            var reader = session.Reader;
            reader.Reset(field.Json ?? string.Empty);
            session.Context.Reset();
            session.Context.ReadReferences = field.References;
            session.Context.ValidateObjectReferenceIndices = true;

            if (!member.Converter.TryRead(reader, null, session.Context, out var value))
                throw new FormatException("The field does not contain one valid value.");
            reader.RequireEnd();
            return value;
        }

        static void WarnMissingReference(object owner, SavedMember member) =>
            WarnOnce(owner.GetType().FullName + "/prefabMissingReference/" + member.Name,
                $"BoiledInspector: {owner.GetType().Name}.{member.Name} contains a missing Unity object reference. That field's saved data is preserved; other fields can still be edited.");

        readonly struct PendingPrefabField
        {
            internal readonly int Index;
            internal readonly PrefabSerializedMember Node;
            internal readonly string Json;
            internal readonly int ReferenceCount;
            internal readonly PendingPrefabReference[] Slots;

            internal PendingPrefabField(int index, PrefabSerializedMember node, PendingPrefabReference[] slots)
            {
                Index = index;
                Node = node;
                Json = node.Json;
                ReferenceCount = node.References.Count;
                Slots = slots;
            }
        }

#if UNITY_EDITOR
        internal static void ResolvePendingPrefabFields(object owner, in KSerializedData data)
        {
            if (!data.UsesPrefabFields || !EditorChangeTracking.IsMainThread || !States.TryGetValue(owner, out var state) ||
                state.PendingPrefabFields == null || !TryEnterThreadSerializationPath(owner)) return;
            try
            {
                var root = RootOf(owner.GetType());
                if (PrefabFormatError(root, in data) == null)
                    ResolvePendingPrefabFields(owner, root, in data, state);
            }
            finally
            {
                LeaveThreadSerializationPath();
            }
        }

        static void ResolvePendingPrefabFields(object owner, SavedMembers root, in KSerializedData data, OwnerState state)
        {
            var pending = state.PendingPrefabFields;
            if (pending == null || state.LoadingPrefabFields || state.PrefabDataDamaged) return;
            try
            {
                foreach (var field in pending)
                {
                    var stored = data.PrefabFields;
                    if (stored == null || field.Index >= stored.Count || !ReferenceEquals(stored[field.Index], field.Node) ||
                        field.Json != field.Node.Json || field.ReferenceCount != field.Node.References.Count)
                        throw new FormatException("The prefab data changed while its references were loading.");

                    foreach (var slot in field.Slots)
                    {
                        var reference = field.Node.References[slot.Index];
                        if (PrefabSerializedMember.IsMissingReference(reference)) continue;
                        if (!slot.ExpectedType.IsInstanceOfType(reference))
                            throw new FormatException("The field contains a Unity object reference of an incompatible type.");

                        return;
                    }

                    state.ProtectPrefabField(field.Index, field.Node, false);
                    WarnMissingReference(owner, root.Members[field.Index]);
                }

                state.PendingPrefabFields = null;
            }
            catch (Exception exception)
            {
                state.PrefabDataDamaged = true;
                state.PendingPrefabFields = null;
                WarnOnce(owner.GetType().FullName + "/prefabPendingReference",
                    $"BoiledInspector: could not verify a reference of {owner.GetType().Name}: {exception.Message} The existing data is preserved.");
            }
        }
#endif

        static bool TryCapturePostLoadBaseline(object owner, SavedMembers root, out string json, out UnityEngine.Object[] references)
        {
            var session = Rent();
            try
            {
                json = Write(owner, root, session);
                references = session.Context.WrittenReferences.ToArray();
                return true;
            }
            catch (Exception)
            {

                json = null;
                references = null;
                return false;
            }
            finally
            {
                Return(session);
            }
        }

        static string Write(object owner, SavedMembers root, Session session)
        {
            if (root.Members.Length == 0) return string.Empty;
            var writer = session.Writer;
            writer.BeginObject();
            foreach (var member in root.Members)
            {
                writer.Name(member.Name);
                member.Converter.Write(writer, member.Field.GetValue(owner), session.Context);
            }

            writer.EndObject();
            return writer.ToString();
        }

        static SavedMembers RootOf(Type type)
        {
            List<FieldInfo> unsupported;
            SavedMembers root;
            lock (Roots)
            {
                if (Roots.TryGetValue(type, out root)) return root;
                root = BuildUncachedRoot(type, out unsupported);
                Roots[type] = root;
            }

            if (unsupported != null)
            {
                foreach (var field in unsupported)
                    WarnOnce(field.DeclaringType.FullName + "/" + field.Name,
                        $"BoiledInspector: {field.DeclaringType.Name}.{field.Name} is marked [KSerializeField], but a {field.FieldType.Name} cannot be saved. " +
                        "Supported are primitives, strings, enums, Unity objects and value types, AnimationCurve, Gradient, arrays, List, HashSet, Dictionary, " +
                        "ValueTuple, Nullable and [Serializable] classes and structs made of these.");
            }

            return root;
        }

        static SavedMembers BuildUncachedRoot(Type type, out List<FieldInfo> unsupported)
        {

            List<FieldInfo> fields = null;
            var root = new SavedMembers(type, static field => !field.IsStatic && field.IsDefined(typeof(KSerializeFieldAttribute), false),
                field => (fields ??= new List<FieldInfo>()).Add(field));
            unsupported = fields;
            return root;
        }

        static void WarnOnce(string key, string message)
        {
            lock (Warned)
            {
                if (!Warned.Add(key)) return;
            }

            Debug.LogWarning(message);
        }

        internal static void RunCallback(ISerializationCallbackReceiver value, bool beforeSerialize)
        {
            if (!TryEnterThreadSerializationPath(value)) return;
            try
            {
                if (beforeSerialize) value.OnBeforeSerialize();
                else value.OnAfterDeserialize();
            }
            finally
            {
                LeaveThreadSerializationPath();
            }
        }

        static bool TryEnterThreadSerializationPath(object value)
        {

            var values = activeValues ??= new List<object>();
            for (var i = values.Count - 1; i >= 0; i--)
                if (ReferenceEquals(values[i], value)) return false;
            values.Add(value);
            return true;
        }

        static void LeaveThreadSerializationPath() => activeValues.RemoveAt(activeValues.Count - 1);

        static Session Rent()
        {
            var session = idle ?? new Session();
            idle = null;
            return session;
        }

        static void Return(Session session)
        {
            session.Writer.Clear();
            session.Reader.Reset(string.Empty);
            session.Context.Reset();
            idle = session;
        }

        sealed class Session
        {
            public readonly JsonWriter Writer = new JsonWriter();
            public readonly JsonReader Reader = new JsonReader();
            public readonly SerializationContext Context = new SerializationContext();
        }

        sealed class MissingPrefabField
        {
            readonly PrefabSerializedMember node;
            readonly string json;
            readonly UnityEngine.Object[] references;

            internal MissingPrefabField(PrefabSerializedMember node)
            {
                this.node = node;
                json = node.Json;
                var slots = node.References;
                references = new UnityEngine.Object[slots.Count];
                for (var i = 0; i < slots.Count; i++) references[i] = slots[i];
            }

            internal bool Matches(PrefabSerializedMember current)
            {
                if (!ReferenceEquals(node, current) || json != current.Json) return false;
                var slots = current.References;
                if (slots.Count != references.Length) return false;
                for (var i = 0; i < slots.Count; i++)
                    if (!ReferenceEquals(slots[i], references[i])) return false;
                return true;
            }
        }

        sealed class OwnerState
        {
            public bool DepthWarned;
            public bool SaveWarned;
            int missingLegacyReferenceWarned;

            public bool FirstMissingLegacyReference() =>
                System.Threading.Interlocked.Exchange(ref missingLegacyReferenceWarned, 1) == 0;
            int activePrefabLoads;
            int prefabReadRevision;
            public bool LoadingPrefabFields => Volatile.Read(ref activePrefabLoads) != 0;
            public int PrefabReadRevision => Volatile.Read(ref prefabReadRevision);
            public volatile bool PrefabDataDamaged;
            public volatile PendingPrefabField[] PendingPrefabFields;

            internal void BeginPrefabLoad()
            {
                Interlocked.Increment(ref activePrefabLoads);
                Interlocked.Increment(ref prefabReadRevision);
            }

            internal void EndPrefabLoad()
            {
                Interlocked.Increment(ref prefabReadRevision);
                Interlocked.Decrement(ref activePrefabLoads);
            }

            internal bool CanPublishPrefabFields(int readRevision, List<PrefabSerializedMember> current, List<PrefabSerializedMember> replacement)
            {
                if (LoadingPrefabFields || PrefabDataDamaged || PendingPrefabFields != null || readRevision != PrefabReadRevision) return false;
                var snapshot = Volatile.Read(ref protectedPrefabFields);
                if (snapshot == null) return true;
                for (var i = 0; i < snapshot.Length; i++)
                    if (snapshot[i] != null && (current == null || i >= current.Count || i >= replacement.Count ||
                        !snapshot[i].Matches(current[i]) || !ReferenceEquals(current[i], replacement[i]))) return false;
                return true;
            }

            MissingPrefabField[] protectedPrefabFields;

            internal MissingPrefabField ProtectedPrefabField(int index)
            {
                var snapshot = Volatile.Read(ref protectedPrefabFields);
                return snapshot != null && index < snapshot.Length ? snapshot[index] : null;
            }

            internal bool HasStalePrefabProtection(List<PrefabSerializedMember> current)
            {
                var snapshot = Volatile.Read(ref protectedPrefabFields);
                if (snapshot == null) return false;
                for (var i = 0; i < snapshot.Length; i++)
                    if (snapshot[i] != null && (current == null || i >= current.Count || !snapshot[i].Matches(current[i])))
                        return true;
                return false;
            }

            internal void ProtectPrefabField(int index, PrefabSerializedMember node, bool replace)
            {
                MissingPrefabField protection = null;
                while (true)
                {
                    var before = Volatile.Read(ref protectedPrefabFields);
                    var previous = before != null && index < before.Length ? before[index] : null;
                    if (node == null && previous == null || previous != null && !replace) return;
                    if (node != null) protection ??= new MissingPrefabField(node);
                    var after = new MissingPrefabField[Math.Max(before?.Length ?? 0, index + 1)];
                    if (before != null) Array.Copy(before, after, before.Length);
                    after[index] = protection;

                    if (ReferenceEquals(Interlocked.CompareExchange(ref protectedPrefabFields, after, before), before)) return;
                }
            }

            string damagedJson;

            string readableJson;

            UnityEngine.Object[] readableReferences;

            public bool Damaged(string json, string readable, UnityEngine.Object[] references)
            {
                var isNew = !string.Equals(damagedJson, json);
                damagedJson = json;
                readableJson = readable;
                readableReferences = references;
                Forget();
                return isNew;
            }

            public void Loaded()
            {
                damagedJson = null;
                readableJson = null;
                readableReferences = null;
                Forget();
            }

            public bool ShouldPreserveDamagedDataWhileUnchanged(string json, List<UnityEngine.Object> references)
            {
                if (damagedJson == null) return false;
                if (readableJson == null)
                {
                    readableJson = json;
                    readableReferences = references.ToArray();
                }

                if (string.Equals(readableJson, json) && SameReferences(readableReferences, references)) return true;
                damagedJson = null;
                readableJson = null;
                readableReferences = null;
                return false;
            }

            static bool SameReferences(UnityEngine.Object[] kept, List<UnityEngine.Object> current)
            {
                if (kept.Length != current.Count) return false;
                for (var i = 0; i < kept.Length; i++)
                    if (!ReferenceEquals(kept[i], current[i])) return false;
                return true;
            }

#if UNITY_EDITOR
            string savedJson;
            int dirtyCount;
            int epoch;
            object[] collections;
            int[] counts;

            public bool IsCurrent(object owner, SavedMembers root, string json)
            {
                if (savedJson == null || !ReferenceEquals(savedJson, json) || !EditorChangeTracking.CanReuse || epoch != EditorChangeTracking.Epoch) return false;
                if (UnityEditor.EditorUtility.GetDirtyCount((UnityEngine.Object)owner) != dirtyCount) return false;

                var members = root.Members;
                for (var i = 0; i < members.Length; i++)
                {
                    if (!members[i].HoldsReference) continue;
                    var value = members[i].Field.GetValue(owner);
                    if (!ReferenceEquals(value, collections[i]) || EditorChangeTracking.CountOf(value) != counts[i]) return false;
                }

                return true;
            }

            public void Remember(object owner, SavedMembers root, string json)
            {
                if (!(owner is UnityEngine.Object unityObject) || !EditorChangeTracking.CanReuse)
                {
                    savedJson = null;
                    return;
                }

                var members = root.Members;
                collections ??= new object[members.Length];
                counts ??= new int[members.Length];
                for (var i = 0; i < members.Length; i++)
                {
                    if (!members[i].HoldsReference) continue;
                    var value = members[i].Field.GetValue(owner);
                    collections[i] = value;
                    counts[i] = EditorChangeTracking.CountOf(value);
                }

                savedJson = json;
                epoch = EditorChangeTracking.Epoch;
                dirtyCount = UnityEditor.EditorUtility.GetDirtyCount(unityObject);
            }

            void Forget() => savedJson = null;
#else
            void Forget()
            {
            }
#endif
        }
    }
}
