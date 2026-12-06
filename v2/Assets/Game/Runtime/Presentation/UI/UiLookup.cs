using System;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.UI
{
    public static class UiLookup
    {
        public static T Find<T>(Transform root, string objectName) where T : Component
        {
            var component = FindOptional<T>(root, objectName);
            if (component != null)
            {
                return component;
            }

            throw new InvalidOperationException(
                $"Required UI object '{objectName}' with component {typeof(T).Name} was not found under {root.name}.");
        }

        // Font of a named Text in the scene (the generator assigns the game fonts there), else Unity's built-in font.
        // Lets UI built at runtime match the generated UI without loading fonts from Resources.
        public static Font FontOf(Transform root, string objectName)
        {
            var text = FindOptional<Text>(root, objectName);
            return text != null && text.font != null ? text.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public static T FindOptional<T>(Transform root, string objectName) where T : Component
        {
            var transforms = root.GetComponentsInChildren<Transform>(true);
            for (var index = 0; index < transforms.Length; index++)
            {
                if (transforms[index].name == objectName)
                {
                    var component = transforms[index].GetComponent<T>();
                    if (component != null)
                    {
                        return component;
                    }
                }
            }

            return null;
        }

        public static GameObject FindObject(Transform root, string objectName)
        {
            return Find<RectTransform>(root, objectName).gameObject;
        }
    }
}

