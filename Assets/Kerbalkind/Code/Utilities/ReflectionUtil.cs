using System;
using System.Collections.Generic;
using System.Reflection;

namespace Kerbalkind
{
    /// <summary>
    /// Helpers for reaching private/internal game members. The shipped Assembly-CSharp keeps its
    /// original access modifiers and the publicizer is not used (see CLAUDE.md), so members the
    /// legacy mod touched directly must now go through reflection.
    /// </summary>
    internal static class ReflectionUtil
    {
        private const BindingFlags Flags =
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private static readonly Dictionary<(Type, string), FieldInfo> _fieldCache = new();

        private static FieldInfo Field(Type type, string name)
        {
            var key = (type, name);
            if (!_fieldCache.TryGetValue(key, out var field))
            {
                field = type.GetField(name, Flags);
                _fieldCache[key] = field;
            }
            return field;
        }

        public static T GetPrivateField<T>(object target, string name)
        {
            var field = Field(target.GetType(), name);
            return field == null ? default : (T)field.GetValue(target);
        }

        public static void SetPrivateField(object target, string name, object value)
        {
            Field(target.GetType(), name)?.SetValue(target, value);
        }

        /// <summary>
        /// Sets a field on a struct that is itself stored in a (possibly private) field of a
        /// reference-type owner, writing the modified struct back so the change persists.
        /// </summary>
        public static void SetNestedStructField(object owner, string structFieldName, string innerFieldName, object value)
        {
            var structField = Field(owner.GetType(), structFieldName);
            if (structField == null)
                return;

            object boxed = structField.GetValue(owner); // boxed copy of the struct
            Field(boxed.GetType(), innerFieldName)?.SetValue(boxed, value);
            structField.SetValue(owner, boxed);          // write the modified struct back
        }
    }
}
