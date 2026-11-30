using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using GamesByMalcs.Melvor2.Components.CraftingAction;
using GamesByMalcs.Melvor2.Data.Items;
using GamesByMalcs.Melvor2.InfoTables;
using GamesByMalcs.Melvor2.Localization;
using GamesByMalcs.Melvor2.Stats.Nodes;
using Godot;
using MelvorModLoader;

namespace CostPerItem;

/// <summary>
/// Adds "Per Silver Bar: 39 XP · 96 gold" under the Input table of the item creation skills, one line per input
/// item: the XP and the sale value of one creation, divided by how many of that item one creation uses.
/// A last line gives the time one creation takes when it takes more than one action.
/// </summary>
public class CostPerItemMod : IMod
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    const string LineName = "CostPerItemLine";

    static readonly LocalizedString s_line = new(Lang.T("Per {0}: {1:#,0.#} XP · {2:#,0.#} gold"));
    static readonly LocalizedString s_time = new(Lang.T("Craft time: {0}"));
    static readonly LocalizedString s_seconds = new(Lang.T("{0:0.##}s"));
    static readonly LocalizedString s_minutes = new(Lang.T("{0}m {1}s"));
    static readonly LocalizedString s_hours = new(Lang.T("{0}h {1}m"));
    static readonly Dictionary<Type, (PropertyInfo? Steps, bool Stages)> s_actions = new();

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
        double value = Value(stats);
        var text = new StringBuilder();
        foreach (var cost in stats.ItemCost.Values)
        {
            ItemQuantity used = cost.Value;
            if (used.Quantity <= 0) continue;
            if (text.Length > 0) text.Append('\n');
            text.Append(s_line.Format(used.Item.DisplayName.GetPluralText(1), xp / used.Quantity, value / used.Quantity));
        }
        var (steps, multiple) = Actions(stats);
        double seconds = stats.Interval.Value / 1000.0 * steps;
        if (text.Length > 0 && multiple && seconds > 0) text.Append('\n').Append(s_time.Format(Time(seconds)));
        return text.ToString();
    }

    /// <summary>
    /// The sale value of what one creation makes, with each possible product weighed by its chance.
    /// </summary>
    static double Value(ICraftingActionStats stats)
    {
        var products = stats.Products?.Values.Select(p => (Product: (ItemQuantity)p.Value, p.Value.Chance)).ToList()
            ?? new List<(ItemQuantity Product, double Chance)>();
        if (products.Count == 0 && stats.Product?.Value is { } single) products.Add((single, 1));
        if (products.Count == 0) return 0;

        double chances = products.Sum(p => p.Chance);
        double value = products.Sum(p => p.Product.Item.SellsFor.Quantity * (double)p.Product.Quantity * p.Chance);
        return chances > 0 ? value / chances : value;
    }

    /// <summary>
    /// How many actions one creation takes and whether that is more than one: Smithing, Crafting and the
    /// other artisan skills hit a recipe several times (the hammer number in the panel), and Herblore goes
    /// through preparing, heating, stirring and bottling, whose times its Interval already adds up.
    /// </summary>
    static (int Steps, bool Multiple) Actions(ICraftingActionStats stats)
    {
        Type type = stats.GetType();
        if (!s_actions.TryGetValue(type, out var known))
        {
            PropertyInfo? steps = type.GetProperty("Steps", BindingFlags.Instance | BindingFlags.Public);
            if (steps != null && !typeof(ValueStatNode<int>).IsAssignableFrom(steps.PropertyType)) steps = null;
            bool stages = type.GetProperty("BottlingInterval", BindingFlags.Instance | BindingFlags.Public) != null;
            s_actions[type] = known = (steps, stages);
        }
        int count = known.Steps?.GetValue(stats) is ValueStatNode<int> node ? Math.Max(1, node.Value) : 1;
        return (count, count > 1 || known.Stages);
    }

    static string Time(double seconds)
    {
        if (seconds < 60) return s_seconds.Format(seconds);
        long whole = (long)Math.Round(seconds);
        if (whole < 3600) return s_minutes.Format(whole / 60, whole % 60);
        return s_hours.Format(whole / 3600, whole / 60 % 60);
    }

    void Once(string message)
    {
        if (_told.Add(message)) _ctx.Log(message);
    }
}
