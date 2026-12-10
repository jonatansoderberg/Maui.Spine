using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace Plugin.Maui.Spine.Core;

/// <summary>
/// The cascade of <see cref="SpineStyleOptions{TSelf}"/> for every kind of property: a size, a flag, a font
/// and a colour alike.
/// </summary>
internal static class StyleOptionsMerge
{
    /// <summary>
    /// Gives <paramref name="target"/> the value of <paramref name="inherited"/> for every public property that
    /// <paramref name="target"/> leaves at the type's own default, which is its value in <paramref name="pristine"/>.
    /// </summary>
    /// <remarks>
    /// A property has no "was set" of its own, so the type's default stands for "not set": an object that says
    /// nothing about a property takes it from the one it inherits from, and an object that sets it to anything
    /// else keeps it.
    /// </remarks>
    public static void Inherit<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(T target, T inherited, T pristine)
        where T : class
    {
        foreach (var property in Properties<T>.All)
        {
            if (Same(property.GetValue(target), property.GetValue(pristine)))
                property.SetValue(target, property.GetValue(inherited));
        }
    }

    // An array property's default is a new array in every object: compared by its elements.
    static bool Same(object? a, object? b)
        => a is Array && b is Array
            ? System.Collections.StructuralComparisons.StructuralEqualityComparer.Equals(a, b)
            : Equals(a, b);

    static class Properties<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>
    {
        public static readonly PropertyInfo[] All =
        [
            .. typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.GetMethod is { IsPublic: true } && p.SetMethod is { IsPublic: true } && p.GetIndexParameters().Length == 0),
        ];
    }
}
