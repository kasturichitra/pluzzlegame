using System;

public static class GenericTypeUtil
{
    public static bool IsGenericTypeOf(Type instanceType, Type openGenericType)
    {
        if (instanceType == null || openGenericType == null)
            return false;

        if (!instanceType.IsGenericType)
            return false;

        return instanceType.GetGenericTypeDefinition() == openGenericType;
    }

    public static bool IsGenericTypeOf<TGeneric>(object instance)
    {
        return instance != null &&
               instance.GetType().IsGenericType &&
               instance.GetType().GetGenericTypeDefinition() == typeof(TGeneric);
    }

    public static Type GetGenericArgument(object instance, int index = 0)
    {
        return instance?.GetType().IsGenericType == true
            ? instance.GetType().GetGenericArguments()[index]
            : null;
    }
}
