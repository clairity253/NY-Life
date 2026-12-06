using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Assigns private [SerializeField] values on components the builders create.</summary>
    public static class SerializedTools
    {
        public static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) throw new System.ArgumentException($"{target.GetType().Name} has no serialized field '{field}'");
            Assign(prop, value);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Assign(SerializedProperty prop, object value)
        {
            switch (value)
            {
                case Object o: prop.objectReferenceValue = o; break;
                case bool b: prop.boolValue = b; break;
                case float f: prop.floatValue = f; break;
                case string s: prop.stringValue = s; break;
                case System.Enum e: prop.intValue = System.Convert.ToInt32(e); break;
                case int i: prop.intValue = i; break;
                case Vector3 v: prop.vector3Value = v; break;
                case System.Collections.IList list:
                    prop.arraySize = list.Count;
                    for (int k = 0; k < list.Count; k++) Assign(prop.GetArrayElementAtIndex(k), list[k]);
                    break;
                case null: prop.objectReferenceValue = null; break;
                default: throw new System.ArgumentException($"Unsupported value type {value.GetType()}");
            }
        }
    }
}
