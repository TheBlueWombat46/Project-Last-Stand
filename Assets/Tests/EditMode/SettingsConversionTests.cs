using System;
using System.Reflection;
using LastStand.Core.Movement;
using LastStand.Core.Run;
using LastStand.Core.Spawning;
using LastStand.Game;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastStand.Tests.EditMode
{
    /// <summary>
    /// Every Core settings field must be authorable in its data asset (AC-M1-02). Each Core field gets a
    /// distinct value through the data field with the same name (camelCase) and must come back after conversion.
    /// </summary>
    public class SettingsConversionTests
    {
        [Test]
        public void RoundData_ToSettings_CarriesEveryField()
        {
            var data = ScriptableObject.CreateInstance<RoundData>();
            try { AssertCarries<RoundSettings>(data, () => data.ToSettings()); }
            finally { Object.DestroyImmediate(data); }
        }

        [Test]
        public void SpawnData_ToTimerSettings_CarriesEveryField()
        {
            var data = ScriptableObject.CreateInstance<SpawnData>();
            try { AssertCarries<SpawnTimerSettings>(data, () => data.ToTimerSettings()); }
            finally { Object.DestroyImmediate(data); }
        }

        [Test]
        public void SpawnData_ToStallSettings_CarriesEveryField()
        {
            var data = ScriptableObject.CreateInstance<SpawnData>();
            try { AssertCarries<StallMonitorSettings>(data.antiStall, () => data.ToStallSettings()); }
            finally { Object.DestroyImmediate(data); }
        }

        [Test]
        public void PlayerData_ToMovementSettings_CarriesEveryField()
        {
            var data = ScriptableObject.CreateInstance<PlayerData>();
            try { AssertCarries<MovementSettings>(data, () => data.ToMovementSettings()); }
            finally { Object.DestroyImmediate(data); }
        }

        [Test]
        public void SprintIsOffByDefault()
        {
            var data = ScriptableObject.CreateInstance<PlayerData>();
            Assert.IsFalse(data.sprintEnabled);
            Assert.IsFalse(new MovementSettings().SprintEnabled);
            Object.DestroyImmediate(data);
        }

        private static void AssertCarries<TCore>(object holder, Func<TCore> convert)
        {
            FieldInfo[] coreFields = typeof(TCore).GetFields(BindingFlags.Public | BindingFlags.Instance);
            Assert.That(coreFields.Length, Is.GreaterThan(0));
            object defaults = Activator.CreateInstance(typeof(TCore));
            int n = 0;
            foreach (FieldInfo core in coreFields)
            {
                FieldInfo field = DataField(holder, core);
                Assert.IsNotNull(field, $"{holder.GetType().Name} has no field for {typeof(TCore).Name}.{core.Name}");
                Assert.AreEqual(core.FieldType, field.FieldType, $"Type mismatch for {core.Name}");
                field.SetValue(holder, DistinctValue(core.FieldType, ++n, core.GetValue(defaults)));
            }

            TCore result = convert();
            foreach (FieldInfo core in coreFields)
                Assert.AreEqual(DataField(holder, core).GetValue(holder), core.GetValue(result), $"{typeof(TCore).Name}.{core.Name} not carried over");
        }

        private static FieldInfo DataField(object holder, FieldInfo core) =>
            holder.GetType().GetField(char.ToLowerInvariant(core.Name[0]) + core.Name.Substring(1), BindingFlags.Public | BindingFlags.Instance);

        private static object DistinctValue(Type type, int n, object defaultValue)
        {
            if (type == typeof(float)) return 1.25f + n;
            if (type == typeof(int)) return 2 + n;
            if (type == typeof(bool)) return !(bool)defaultValue;
            if (type.IsEnum)
            {
                foreach (object v in Enum.GetValues(type))
                    if (!v.Equals(defaultValue)) return v;
            }
            throw new NotSupportedException($"No test value for {type}");
        }
    }
}
