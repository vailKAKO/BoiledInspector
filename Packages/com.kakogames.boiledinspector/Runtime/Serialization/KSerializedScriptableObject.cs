using UnityEngine;

namespace BoiledInspector
{

    public abstract class KSerializedScriptableObject : ScriptableObject, ISerializationCallbackReceiver, IKSerializedOwner
    {
        [SerializeField, HideInInspector] KSerializedData kSerializedData;

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            OnBeforeKSerialize();
            KSerialization.Save(this, ref kSerializedData);
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            KSerialization.Load(this, in kSerializedData);
            OnAfterKDeserialize();
        }

        protected virtual void OnBeforeKSerialize()
        {
        }

        protected virtual void OnAfterKDeserialize()
        {
        }
    }
}
