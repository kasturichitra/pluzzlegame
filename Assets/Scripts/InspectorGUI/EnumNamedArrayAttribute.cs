using System;
using UnityEngine;

[AttributeUsage(AttributeTargets.Field)]
public class EnumNamedArrayAttribute : PropertyAttribute
{
    public Type EnumType;

    public EnumNamedArrayAttribute(Type targetEnum)
    {
        if (!targetEnum.IsEnum)
            throw new ArgumentException("Target type must be an enum");

        EnumType = targetEnum;
    }
}
