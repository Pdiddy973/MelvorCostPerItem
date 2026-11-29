using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using GamesByMalcs.Melvor2.Components.CraftingAction;
using GamesByMalcs.Melvor2.Data.Items;
using GamesByMalcs.Melvor2.InfoTables;
using GamesByMalcs.Melvor2.Localization;
using Godot;
using MelvorModLoader;

namespace CostPerItem;

/// <summary>
/// Adds "Per Silver Bar: 39 XP · 96 GP" under the Input table of the item creation skills, one line per input
/// item: the XP and the sale value of one creation, divided by how many of that item one creation uses.
/// </summary>
public class CostPerItemMod : IMod
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    const string LineName = "CostPerItemLine";

    static readonly LocalizedString s_line = new("Per {0}: {1:#,0.#} XP · {2:#,0.#} {3}");

    ModContext _ctx = null!;
    int _frame;
    readonly List<(Control View, PropertyInfo Input, PropertyInfo Recipe)> _views = new();
    readonly Dictionary<Type, (PropertyInfo Input, PropertyInfo Recipe)?> _panelTypes = new();
    readonly HashSet<string> _told = new();

    public void OnLoad(ModContext ctx)
    {
        _ctx = ctx;
        ctx.Frame += Tick;
    }

    /// <summary>Every frame the lines; once a second a fresh search for the selected recipe panels.</summary>
    void Tick()
    {
        if (GameAccess.IsComputingOffline) return;
        try
        {
            if (++_frame % 60 == 1) FindViews();
            foreach (var (view, input, recipe) in _views)
                if (GodotObject.IsInstanceValid(view)) Update(view, input, recipe);
        }
        catch (Exception e) { Once("the cost per item could not be shown: " + e.Message); }
    }

    void FindViews()
    {
        _views.Clear();
        if (Engine.GetMainLoop() is SceneTree tree) Collect(tree.Root);
    }

    void Collect(Node node)
    {
        if (node is Control control && PanelType(control.GetType()) is { } props)
        {
            _views.Add((control, props.Input, props.Recipe));
            return;
        }
        foreach (Node child in node.GetChildren(includeInternal: true)) Collect(child);
    }

    /// <summary>
    /// The private Input table and selected recipe of a selected recipe panel (Smithing, Cooking, Herblore and
    /// the others), or null for any other node type.
    /// </summary>
    (PropertyInfo Input, PropertyInfo Recipe)? PanelType(Type type)
    {
        if (_panelTypes.TryGetValue(type, out var known)) return known;
        PropertyInfo? input = type.GetProperty("InputContainer", Private);
        PropertyInfo? recipe = type.GetProperty("LastSelectedRecipe", Private);
        (PropertyInfo, PropertyInfo)? props =
            input != null && recipe != null
            && typeof(InputsContainer).IsAssignableFrom(input.PropertyType)
            && typeof(IActiveCraftingRecipe).IsAssignableFrom(recipe.PropertyType)
                ? (input, recipe)
                : null;
        _panelTypes[type] = props;
        return props;
    }

    /// <summary>Writes the lines into a label kept as the last child of the Input table.</summary>
    static void Update(Control view, PropertyInfo inputProp, PropertyInfo recipeProp)
    {
        if (inputProp.GetValue(view) is not InputsContainer input || input.Items is not { } items) return;
        string text = Text(recipeProp.GetValue(view) as IActiveCraftingRecipe);

        Label? label = items.GetNodeOrNull<Label>(LineName);
        if (label == null)
        {
            if (text == "") return;
            label = new Label { Name = LineName, Modulate = new Color(1, 1, 1, 0.75f) };
            items.AddChild(label);
        }
        if (label.GetIndex() != items.GetChildCount() - 1) items.MoveChild(label, -1);
        if (label.Text != text) label.Text = text;
        bool visible = text != "";
        if (label.Visible != visible) label.Visible = visible;
    }

    /// <summary>One line per input item of the recipe, or "" when no recipe is selected.</summary>
    static string Text(IActiveCraftingRecipe? recipe)
    {
        ICraftingActionStats? stats = recipe?.Stats;
        if (stats == null) return "";

        double xp = stats.Experience.XpToAdd.Value;
        var (value, currency) = Value(stats);
        var text = new StringBuilder();
        foreach (var cost in stats.ItemCost.Values)
        {
            ItemQuantity used = cost.Value;
            if (used.Quantity <= 0) continue;
            if (text.Length > 0) text.Append('\n');
            text.Append(s_line.Format(used.Item.DisplayName.GetPluralText(1), xp / used.Quantity, value / used.Quantity, currency));
        }
        return text.ToString();
    }

    /// <summary>
    /// The sale value of what one creation makes, with each possible product weighed by its chance,
    /// and the short name of the currency it sells for.
    /// </summary>
    static (double Value, string Currency) Value(ICraftingActionStats stats)
    {
        var products = stats.Products?.Values.Select(p => (Product: (ItemQuantity)p.Value, p.Value.Chance)).ToList()
            ?? new List<(ItemQuantity Product, double Chance)>();
        if (products.Count == 0 && stats.Product?.Value is { } single) products.Add((single, 1));
        if (products.Count == 0) return (0, "");

        double chances = products.Sum(p => p.Chance);
        double value = products.Sum(p => p.Product.Item.SellsFor.Quantity * (double)p.Product.Quantity * p.Chance);
        if (chances > 0) value /= chances;
        return (value, products[0].Product.Item.SellsFor.Currency.DisplayNameShort.Format());
    }

    void Once(string message)
    {
        if (_told.Add(message)) _ctx.Log(message);
    }
}
