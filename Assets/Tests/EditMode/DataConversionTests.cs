using System;
using System.Reflection;
using LastStand.Core.Combat;
using LastStand.Core.Content;
using LastStand.Game;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastStand.Tests.EditMode
{
    /// <summary>Supports AC-M1-02: tuning lives in data assets, so the asset → Core conversion must carry every stat.</summary>
    public class DataConversionTests
    {
        [Test]
        public void WeaponData_ToDefinition_CarriesEveryWeaponStat()
        {
            var data = ScriptableObject.CreateInstance<WeaponData>();
            try
            {
                data.id = "test-weapon";
                data.displayName = "Test Weapon";
                data.slotType = WeaponSlotType.Secondary;

                // Give every WeaponStats field a distinct non-default value through the matching WeaponData field.
                // A new Core stat without a WeaponData field fails here.
                FieldInfo[] statFields = typeof(WeaponStats).GetFields(BindingFlags.Public | BindingFlags.Instance);
                Assert.That(statFields.Length, Is.GreaterThan(0));
                var defaults = new WeaponStats();
                int n = 0;
                foreach (FieldInfo stat in statFields)
                {
                    FieldInfo dataField = typeof(WeaponData).GetField(char.ToLowerInvariant(stat.Name[0]) + stat.Name.Substring(1),
                        BindingFlags.Public | BindingFlags.Instance);
                    Assert.IsNotNull(dataField, $"WeaponData has no field for WeaponStats.{stat.Name}");
                    Assert.AreEqual(stat.FieldType, dataField.FieldType, $"Type mismatch for {stat.Name}");
                    n++;
                    object value = DistinctValue(stat.FieldType, n, stat.GetValue(defaults));
                    dataField.SetValue(data, value);
                }

                WeaponDefinition def = data.ToDefinition();
                Assert.AreEqual("test-weapon", def.Id);
                Assert.AreEqual("Test Weapon", def.DisplayName);
                Assert.AreEqual(WeaponSlotType.Secondary, def.SlotType);
                foreach (FieldInfo stat in statFields)
                {
                    FieldInfo dataField = typeof(WeaponData).GetField(char.ToLowerInvariant(stat.Name[0]) + stat.Name.Substring(1));
                    Assert.AreEqual(dataField.GetValue(data), stat.GetValue(def.Stats), $"WeaponStats.{stat.Name} not carried over");
                }
            }
            finally
            {
                Object.DestroyImmediate(data);
            }
        }

        [Test]
        public void WeaponData_CopyFrom_RoundTripsPrototypeWeapons()
        {
            foreach (WeaponDefinition original in new[] { PrototypeContent.Pistol(), PrototypeContent.Rifle(), PrototypeContent.Shotgun() })
            {
                var data = ScriptableObject.CreateInstance<WeaponData>();
                data.CopyFrom(original);
                WeaponDefinition back = data.ToDefinition();
                foreach (FieldInfo f in typeof(WeaponStats).GetFields(BindingFlags.Public | BindingFlags.Instance))
                    Assert.AreEqual(f.GetValue(original.Stats), f.GetValue(back.Stats), $"{original.Id}.{f.Name}");
                Object.DestroyImmediate(data);
            }
        }

        private static object DistinctValue(Type type, int n, object defaultValue)
        {
            if (type == typeof(float)) return 1.25f + n;           // stays valid for every float stat (spread <= 360)
            if (type == typeof(int)) return 2 + n;
            if (type == typeof(bool)) return !(bool)defaultValue;
            if (type.IsEnum)
            {
                Array values = Enum.GetValues(type);
                foreach (object v in values)
                    if (!v.Equals(defaultValue)) return v;
            }
            throw new NotSupportedException($"No test value for {type}");
        }
    }
}
