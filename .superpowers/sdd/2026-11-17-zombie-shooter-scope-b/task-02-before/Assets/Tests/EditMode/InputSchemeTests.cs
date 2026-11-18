using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

public class InputSchemeTests
{
    [Test]
    public void KeyboardBindings_HaveKeyboardGroup()
    {
        var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/ZombieWar/Inputs/InputManager.inputactions");
        Assert.That(asset, Is.Not.Null);
        foreach (var action in asset.FindActionMap("Player").actions)
        {
            foreach (var binding in action.bindings)
            {
                if (binding.path.StartsWith("<Keyboard>"))
                {
                    Assert.That(binding.groups, Is.EqualTo("Keyboard"), binding.path);
                }
            }
        }
    }
}
