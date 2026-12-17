using System;
using System.Reflection;

namespace Wasteland2AccessibilityMod.Helpers
{
    /// <summary>
    /// A field the game keeps to itself. Name it once, as a static of the class that needs it: a game
    /// that no longer has it then fails there, by name, and not somewhere later with an empty value.
    /// A static field has no owner: pass null.
    /// </summary>
    public class PrivateField<TOwner, TValue>
    {
        private readonly FieldInfo field;

        public PrivateField(string name)
        {
            field = typeof(TOwner).GetField(name,
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null) throw new MissingFieldException(typeof(TOwner).Name, name);
        }

        public TValue Get(TOwner owner)
        {
            return (TValue)field.GetValue(owner);
        }

        public void Set(TOwner owner, TValue value)
        {
            field.SetValue(owner, value);
        }
    }
}
