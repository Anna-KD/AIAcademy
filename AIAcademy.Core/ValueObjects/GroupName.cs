using System;

namespace AIAcademy.Core.ValueObjects
{
    // Value object: a group has no ID of its own, it is defined only by its name.
    // Two GroupName objects with the same value are equal (record equality).
    public sealed record GroupName
    {
        public const int MaxLength = 50;

        public static readonly GroupName Default = new("Default");

        public string Value { get; }

        public GroupName(string? value)
        {
            if (!IsValid(value))
                throw new ArgumentException($"Group name must be 1-{MaxLength} characters long.");

            Value = value!.Trim();
        }

        // Lets the UI check the rule without copying it.
        public static bool IsValid(string? value)
        {
            string trimmed = value?.Trim() ?? "";
            return trimmed.Length > 0 && trimmed.Length <= MaxLength;
        }

        public override string ToString() => Value;
    }
}