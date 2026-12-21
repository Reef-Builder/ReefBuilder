using System;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;

namespace ReefBuilder
{
    /// <summary>
    /// Lets BinaryFormatter read saves written before the code moved out of
    /// Assembly-CSharp (and before the save types gained a namespace).
    /// Old saves name types like "GameData, Assembly-CSharp" or
    /// "List`1[[CoralData, Assembly-CSharp, ...]]"; this maps them to the
    /// save types' current assembly and full names.
    /// </summary>
    public sealed class LegacySaveBinder : SerializationBinder
    {
        static readonly Regex LegacyAssembly =
            new Regex(@"Assembly-CSharp(, Version=[^,\]]*, Culture=[^,\]]*, PublicKeyToken=[^,\]]*)?");

        // Bare save-type names not already preceded by a namespace or identifier.
        static readonly Regex BareSaveType =
            new Regex(@"(?<![\w.])(GameData|CoralData|RockData|FishData)\b");

        public override Type BindToType(string assemblyName, string typeName)
        {
            var target = typeof(GameData).Assembly;
            var ns = typeof(GameData).Namespace;

            if (assemblyName.StartsWith("Assembly-CSharp", StringComparison.Ordinal))
                assemblyName = target.FullName;

            typeName = LegacyAssembly.Replace(typeName, target.FullName);
            if (!string.IsNullOrEmpty(ns))
                typeName = BareSaveType.Replace(typeName, ns + ".$1");

            return Type.GetType($"{typeName}, {assemblyName}", throwOnError: true);
        }
    }
}
