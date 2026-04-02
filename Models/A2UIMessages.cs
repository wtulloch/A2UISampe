using System.Text.Json;
using System.Text.Json.Serialization;

namespace A2UISampe.Models;

// --- Server-to-client message envelope ---

// Surface update — defines or updates the component tree
public record A2UISurfaceUpdate(string SurfaceId, List<A2UIComponentEntry> Components);
public record A2UIComponentEntry(string Id, Dictionary<string, object> Component);

// Data model update — sets data values for bound components
public record A2UIDataModelUpdate(string SurfaceId, List<A2UIDataContent> Contents);
public record A2UIDataContent(string Key, string? ValueString = null, double? ValueNumber = null,
    bool? ValueBool = null, List<A2UIDataContent>? ValueMap = null, List<A2UIDataContent>? ValueList = null);

// Begin rendering — signals that the surface is ready to render
public record A2UIBeginRendering(string SurfaceId, string Root);

// Delete surface — removes a surface
public record A2UIDeleteSurface(string SurfaceId);

// --- Message envelope ---
public record A2UIMessage
{
    public A2UISurfaceUpdate? SurfaceUpdate { get; init; }
    public A2UIDataModelUpdate? DataModelUpdate { get; init; }
    public A2UIBeginRendering? BeginRendering { get; init; }
    public A2UIDeleteSurface? DeleteSurface { get; init; }
}

// --- BoundValue for data binding ---
[JsonConverter(typeof(BoundValueConverter))]
public record BoundValue(
    string? LiteralString = null,
    double? LiteralNumber = null,
    bool? LiteralBoolean = null,
    string? Path = null);

public class BoundValueConverter : JsonConverter<BoundValue>
{
    public override BoundValue? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            return new BoundValue(LiteralString: reader.GetString());
        }

        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;
        return new BoundValue(
            LiteralString: root.TryGetProperty("literalString", out var ls) ? ls.GetString() : null,
            LiteralNumber: root.TryGetProperty("literalNumber", out var ln) ? ln.GetDouble() : null,
            LiteralBoolean: root.TryGetProperty("literalBoolean", out var lb) ? lb.GetBoolean() : null,
            Path: root.TryGetProperty("path", out var p) ? p.GetString() : null);
    }

    public override void Write(Utf8JsonWriter writer, BoundValue value, JsonSerializerOptions options)
    {
        // Plain string shorthand when only LiteralString is set
        if (value.LiteralString is not null && value.Path is null &&
            value.LiteralNumber is null && value.LiteralBoolean is null)
        {
            writer.WriteStringValue(value.LiteralString);
            return;
        }

        writer.WriteStartObject();
        if (value.LiteralString is not null)
            writer.WriteString("literalString", value.LiteralString);
        if (value.LiteralNumber is not null)
            writer.WriteNumber("literalNumber", value.LiteralNumber.Value);
        if (value.LiteralBoolean is not null)
            writer.WriteBoolean("literalBoolean", value.LiteralBoolean.Value);
        if (value.Path is not null)
            writer.WriteString("path", value.Path);
        writer.WriteEndObject();
    }
}

// --- Component-specific types ---
public record ColumnComponent(ChildrenRef Children);
public record RowComponent(ChildrenRef Children);
public record TextComponent(BoundValue Text, string? UsageHint = null);
public record ButtonComponent(string Text, bool Primary = false, ActionRef? Action = null);
public record TextFieldComponent(BoundValue Label, BoundValue Text);
public record DateTimeInputComponent(BoundValue Value, bool EnableDate = false, bool EnableTime = false);
public record CardComponent(string Child);
public record ImageComponent(BoundValue Src, BoundValue? Alt = null);
public record CheckBoxComponent(BoundValue Label, BoundValue Value);
public record SliderComponent(BoundValue Value, double? Min = null, double? Max = null);
public record ListComponent(ChildrenRef Children);
public record ModalComponent(string Child, BoundValue? Title = null);
public record DividerComponent();

// --- Structural types ---
public record ChildrenRef(List<string>? ExplicitList = null, string? Path = null);
public record ActionRef(string Event);

// --- Serializer options ---
public static class A2UISerializer
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}
