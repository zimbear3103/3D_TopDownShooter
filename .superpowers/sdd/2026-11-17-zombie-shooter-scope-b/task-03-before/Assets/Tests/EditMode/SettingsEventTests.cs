using Christina.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class SettingsEventTests
{
    [Test]
    public void ToggleEvents_Prefab_PreserveTargetsAndVoidArguments()
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ZombieWar/Prefabs/UI/UIPopup/UISetting.prefab");
        Assert.That(root, Is.Not.Null);
        var toggles = root.GetComponentsInChildren<ToggleSwitch>(true);
        Assert.That(toggles.Length, Is.EqualTo(3));
        foreach (var toggle in toggles)
        {
            var serialized = new SerializedObject(toggle);
            foreach (string eventName in new[] { "onToggleOn", "onToggleOff" })
            {
                var calls = serialized.FindProperty(eventName).FindPropertyRelative("m_PersistentCalls.m_Calls");
                Assert.That(calls.arraySize, Is.EqualTo(1));
                var call = calls.GetArrayElementAtIndex(0);
                Assert.That(call.FindPropertyRelative("m_Target").objectReferenceValue, Is.InstanceOf<ToggleSwitchButton>());
                Assert.That(call.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue, Is.EqualTo("ToggleSwitchButton, ZombieWar.PlayerCore"));
                Assert.That(call.FindPropertyRelative("m_MethodName").stringValue, Is.EqualTo(eventName == "onToggleOn" ? "ToggleOnPressed" : "ToggleOffPressed"));
                Assert.That(call.FindPropertyRelative("m_Mode").intValue, Is.EqualTo(1));
                Assert.That(call.FindPropertyRelative("m_Arguments.m_ObjectArgumentAssemblyTypeName").stringValue, Is.EqualTo("UnityEngine.Object, UnityEngine"));
            }
        }
    }
}
