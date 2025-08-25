using UnityEditor;
using UnityEngine;
using System;

[CustomPropertyDrawer(typeof(EnumNamedArrayAttribute))]
public class EnumNamedArrayDrawer : PropertyDrawer
{
    const float ExtraHeight = 8;
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EnumNamedArrayAttribute enumArray = (EnumNamedArrayAttribute)attribute;

        if (!enumArray.EnumType.IsEnum)
        {
            EditorGUI.LabelField(position, label.text, "Use EnumNamedArray with enum only.");
            return;
        }

        int index = GetIndexFromPropertyPath(property.propertyPath);
        string[] enumNames = Enum.GetNames(enumArray.EnumType);

        if (index >= 0 && index < enumNames.Length)
            label.text = enumNames[index];

        EditorGUI.PropertyField(position, property, label, true);
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float height = EditorGUI.GetPropertyHeight(property, label, true);
        if (property.isExpanded)
            return height + ExtraHeight;
        else
            return height;
    }

    private int GetIndexFromPropertyPath(string path)
    {
        int start = path.LastIndexOf("[") + 1;
        int end = path.LastIndexOf("]");
        if (start >= 0 && end > start)
        {
            string number = path.Substring(start, end - start);
            if (int.TryParse(number, out int index))
                return index;
        }
        return -1;
    }
}
