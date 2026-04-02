using A2UISampe.Models;

namespace A2UISampe.Services;

public class A2UISurfaceBuilder
{
    private readonly string _surfaceId;
    private readonly List<A2UIComponentEntry> _components = [];
    private readonly List<A2UIDataContent> _dataContents = [];

    public A2UISurfaceBuilder(string surfaceId = "main")
    {
        _surfaceId = surfaceId;
    }

    public A2UISurfaceBuilder AddText(string id, string text, string? usageHint = null)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["Text"] = new TextComponent(
                new BoundValue(LiteralString: text),
                UsageHint: usageHint)
        }));
        return this;
    }

    public A2UISurfaceBuilder AddTextField(string id, string label, string dataPath)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["TextField"] = new TextFieldComponent(
                new BoundValue(LiteralString: label),
                new BoundValue(Path: dataPath, LiteralString: ""))
        }));
        return this;
    }

    public A2UISurfaceBuilder AddButton(string id, string label, string actionName, bool primary = false)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["Button"] = new ButtonComponent(label, primary, new ActionRef(actionName))
        }));
        return this;
    }

    public A2UISurfaceBuilder AddColumn(string id, List<string> children)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["Column"] = new ColumnComponent(new ChildrenRef(ExplicitList: children))
        }));
        return this;
    }

    public A2UISurfaceBuilder AddRow(string id, List<string> children)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["Row"] = new RowComponent(new ChildrenRef(ExplicitList: children))
        }));
        return this;
    }

    public A2UISurfaceBuilder AddCard(string id, string childId)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["Card"] = new CardComponent(childId)
        }));
        return this;
    }

    public A2UISurfaceBuilder AddDateTimeInput(string id, string dataPath,
        bool enableDate = true, bool enableTime = false)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["DateTimeInput"] = new DateTimeInputComponent(
                new BoundValue(Path: dataPath), enableDate, enableTime)
        }));
        return this;
    }

    public A2UISurfaceBuilder AddCheckBox(string id, string label, string dataPath)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["CheckBox"] = new CheckBoxComponent(
                new BoundValue(LiteralString: label),
                new BoundValue(Path: dataPath))
        }));
        return this;
    }

    public A2UISurfaceBuilder AddImage(string id, string src, string? alt = null)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["Image"] = new ImageComponent(
                new BoundValue(LiteralString: src),
                alt != null ? new BoundValue(LiteralString: alt) : null)
        }));
        return this;
    }

    public A2UISurfaceBuilder AddDivider(string id)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["Divider"] = new DividerComponent()
        }));
        return this;
    }

    public A2UISurfaceBuilder SetData(string key, string value)
    {
        _dataContents.Add(new A2UIDataContent(key, ValueString: value));
        return this;
    }

    public A2UISurfaceBuilder SetDataMap(string key, List<A2UIDataContent> map)
    {
        _dataContents.Add(new A2UIDataContent(key, ValueMap: map));
        return this;
    }

    public List<A2UIMessage> Build(string rootId = "root")
    {
        var messages = new List<A2UIMessage>
        {
            new() { SurfaceUpdate = new A2UISurfaceUpdate(_surfaceId, _components) }
        };

        if (_dataContents.Count > 0)
        {
            messages.Add(new() { DataModelUpdate = new A2UIDataModelUpdate(_surfaceId, _dataContents) });
        }

        messages.Add(new() { BeginRendering = new A2UIBeginRendering(_surfaceId, rootId) });

        return messages;
    }
}
