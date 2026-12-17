using System;
using System.Reflection;

namespace Wasteland2AccessibilityMod.Helpers
{
    /// <summary>
    /// A method the game keeps to itself, named once like a <see cref="PrivateField{TOwner,TValue}"/>.
    /// The parameter types pick one of several with the same name.
    /// </summary>
    public class PrivateMethod<TOwner>
    {
        private readonly MethodInfo method;

        public PrivateMethod(string name, params Type[] parameters)
        {
            method = typeof(TOwner).GetMethod(name,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, parameters, null);
            if (method == null) throw new MissingMethodException(typeof(TOwner).Name, name);
        }

        /// <summary>What the method gives back. Its out parameters end up in the array that was passed.</summary>
        public object Invoke(TOwner owner, params object[] arguments)
        {
            return method.Invoke(owner, arguments);
        }
    }
}
