using System.ComponentModel;
using A2UISampe.Models;
using A2UISampe.Services;

namespace A2UISampe.Tools;

public static class A2UITools
{
    [Description("Generate a form UI with labeled input fields and a submit button. Use when the user needs to fill in information.")]
    public static List<A2UIMessage> GenerateForm(
        [Description("Title displayed at the top of the form")] string title,
        [Description("Comma-separated field names (e.g. 'Name, Email, Phone')")] string fields,
        [Description("Action name triggered when the form is submitted")] string submitAction,
        [Description("Surface ID for the UI (default: main)")] string surfaceId = "main")
    {
        var builder = new A2UISurfaceBuilder(surfaceId);
        var fieldNames = fields.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var childIds = new List<string> { "title" };

        builder.AddText("title", title, usageHint: "h2");

        foreach (var field in fieldNames)
        {
            var trimmed = field.Trim();
            var fieldId = trimmed.ToLowerInvariant().Replace(" ", "-");
            childIds.Add(fieldId);
            builder.AddTextField(fieldId, trimmed, $"/form/{fieldId}");
        }

        childIds.Add("submit-btn");
        builder.AddButton("submit-btn", "Submit", submitAction, primary: true);
        builder.AddColumn("root", childIds);

        return builder.Build();
    }

    [Description("Generate a card UI with a title, body text, and optional action buttons. Use for information display with actions.")]
    public static List<A2UIMessage> GenerateCard(
        [Description("Card title")] string title,
        [Description("Card body text content")] string content,
        [Description("Comma-separated button labels (e.g. 'Confirm, Cancel')")] string buttons,
        [Description("Comma-separated action names corresponding to buttons")] string actions,
        [Description("Surface ID for the UI (default: main)")] string surfaceId = "main")
    {
        var builder = new A2UISurfaceBuilder(surfaceId);
        var buttonLabels = buttons.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var actionNames = actions.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        var rootChildren = new List<string> { "title", "message" };
        builder.AddText("title", title, usageHint: "h3");
        builder.AddText("message", content);

        for (int i = 0; i < buttonLabels.Length; i++)
        {
            var btnId = $"btn-{i}";
            var actionName = i < actionNames.Length ? actionNames[i].Trim() : buttonLabels[i].Trim().ToLowerInvariant();
            builder.AddButton(btnId, buttonLabels[i].Trim(), actionName, primary: i == 0);
            rootChildren.Add(btnId);
        }

        builder.AddColumn("root", rootChildren);

        return builder.Build();
    }

    [Description("Generate a list UI showing items with titles and descriptions. Use for displaying collections of data.")]
    public static List<A2UIMessage> GenerateList(
        [Description("Title of the list")] string title,
        [Description("Semicolon-separated items in format 'ItemTitle: ItemDescription' (e.g. 'Task 1: Do something; Task 2: Do another')")] string items,
        [Description("Surface ID for the UI (default: main)")] string surfaceId = "main")
    {
        var builder = new A2UISurfaceBuilder(surfaceId);
        var itemEntries = items.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var itemCardIds = new List<string>();

        builder.AddText("list-title", title, usageHint: "h2");

        for (int i = 0; i < itemEntries.Length; i++)
        {
            var parts = itemEntries[i].Split(':', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var itemTitle = parts.Length > 0 ? parts[0].Trim() : $"Item {i + 1}";
            var itemDesc = parts.Length > 1 ? parts[1].Trim() : "";

            var titleId = $"item-{i}-title";
            var descId = $"item-{i}-desc";
            var colId = $"item-{i}-col";
            var cardId = $"item-{i}";

            builder.AddText(titleId, itemTitle, usageHint: "subtitle1");
            if (!string.IsNullOrEmpty(itemDesc))
            {
                builder.AddText(descId, itemDesc);
                builder.AddColumn(colId, [titleId, descId]);
            }
            else
            {
                builder.AddColumn(colId, [titleId]);
            }
            builder.AddCard(cardId, colId);
            itemCardIds.Add(cardId);
        }

        builder.AddColumn("list-items", itemCardIds);
        builder.AddColumn("root", ["list-title", "list-items"]);

        return builder.Build();
    }
}
