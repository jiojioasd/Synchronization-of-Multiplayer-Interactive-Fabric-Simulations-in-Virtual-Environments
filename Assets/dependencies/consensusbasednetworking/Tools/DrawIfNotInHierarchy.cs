using UnityEngine;
using System;

/// <summary>
/// Draws the field/property ONLY if the compared property compared by the comparison type with the value of comparedValue returns true.
/// Based on: https://forum.unity.com/threads/draw-a-field-only-if-a-condition-is-met.448855/
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true)]
public class DrawIfNotInHierarchyAttribute : PropertyAttribute
{
    public Type expectedParent;
    public ShowType disablingType { get; private set; }

    /// <summary>
    /// Only draws the field only if the expected parent is NOT in the hierarchy.
    /// </summary>
    /// <param name="inHierarchy">A type that should be in the hierarchy above the object..</param>
    /// <param name="disablingType">The type of disabling that should happen if the condition is NOT met. Defaulted to DisablingType.DontDraw.</param>
    public DrawIfNotInHierarchyAttribute(Type expected, ShowType disablingType = ShowType.DontDraw)
    {
        this.expectedParent = expected;
        this.disablingType = disablingType;
    }
}