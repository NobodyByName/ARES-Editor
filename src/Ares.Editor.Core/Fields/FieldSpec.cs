namespace Ares.Editor.Core.Fields;

/// <summary>What kind of control a field gets.</summary>
public enum FieldKind
{
    /// <summary>A number with a unit.</summary>
    Number,

    /// <summary>A share, shown in percent with a slider.</summary>
    Percent,

    /// <summary>On or off.</summary>
    Toggle,

    /// <summary>One of a few named values.</summary>
    Choice,

    /// <summary>An item, by asset id or technical name.</summary>
    Item,

    /// <summary>Any text.</summary>
    Text,
}

/// <summary>One value of a <see cref="FieldKind.Choice"/>.</summary>
/// <param name="Value">The value in the file.</param>
/// <param name="Label">What it is called.</param>
/// <param name="Icon">An emoji for it.</param>
public sealed record FieldOption(string Value, string Label, string Icon);

/// <summary>How the editor shows one field of a content file.</summary>
/// <param name="Label">Its name in words.</param>
/// <param name="Kind">Its control.</param>
public sealed record FieldSpec(string Label, FieldKind Kind)
{
    /// <summary>The unit shown behind the value, or null.</summary>
    public string? Unit { get; init; }

    /// <summary>What a value of the file is multiplied by to show it: 0.01 for centimetres shown in metres.</summary>
    public decimal Scale { get; init; } = 1;

    /// <summary>What it means, or null.</summary>
    public string? Help { get; init; }

    /// <summary>The values to choose from.</summary>
    public IReadOnlyList<FieldOption> Options { get; init; } = [];

    /// <summary>The lowest value shown on a slider, in shown units.</summary>
    public decimal Min { get; init; }

    /// <summary>The highest value shown on a slider, in shown units.</summary>
    public decimal Max { get; init; } = 100;
}

/// <summary>How the editor shows a group of fields.</summary>
/// <param name="Title">Its name in words.</param>
/// <param name="Icon">An emoji for it.</param>
/// <param name="Help">What it is about, or null.</param>
/// <param name="Advanced">Whether it holds technical values most operators never need, so it starts folded.</param>
public sealed record GroupSpec(string Title, string Icon, string? Help, bool Advanced);
