// Signatures of the game types the mod uses, so it can be built without the game installed.
using System;
using System.Collections.Generic;
using Godot;

namespace GamesByMalcs.Melvor2.Localization
{
    public class LocalizedString
    {
        public LocalizedString(string message) => throw null!;
        public string Format(params object?[] args) => throw null!;
    }

    public class PluralString
    {
        public string GetPluralText(int count) => throw null!;
    }
}

namespace GamesByMalcs.Melvor2.Data
{
    public class NamespacedObject
    {
    }
}

namespace GamesByMalcs.Melvor2.Data.Currencies
{
    public class Currency : NamespacedObject
    {
        public Localization.LocalizedString DisplayNameShort => throw null!;
    }

    public class CurrencyQuantity
    {
        public Currency Currency => throw null!;
        public long Quantity => throw null!;
    }
}

namespace GamesByMalcs.Melvor2.Data.Items
{
    public class Item : NamespacedObject
    {
        public Localization.PluralString DisplayName => throw null!;
        public Currencies.CurrencyQuantity SellsFor => throw null!;
    }

    public class ItemQuantity
    {
        public Item Item => throw null!;
        public int Quantity => throw null!;
    }

    public class ItemQuantityChance : ItemQuantity
    {
        public double Chance => throw null!;
    }
}

namespace GamesByMalcs.Melvor2.Stats.Nodes
{
    public abstract class StatNode
    {
    }

    public abstract class ValueStatNode<T> : StatNode
    {
        public T Value => throw null!;
    }

    public abstract class ValuesStatNode<T> : StatNode
    {
        public List<ValueStatNode<T>> Values => throw null!;
    }
}

namespace GamesByMalcs.Melvor2.Components.Experience
{
    public class ExperienceStats
    {
        public Stats.Nodes.ValueStatNode<double> XpToAdd => throw null!;
    }
}

namespace GamesByMalcs.Melvor2.Components.CraftingAction
{
    using GamesByMalcs.Melvor2.Data.Items;
    using GamesByMalcs.Melvor2.Stats.Nodes;

    public interface ICraftingActionStats
    {
        Experience.ExperienceStats Experience { get; }
        ValuesStatNode<ItemQuantity> ItemCost { get; }
        ValueStatNode<ItemQuantity>? Product { get; }
        ValuesStatNode<ItemQuantityChance>? Products { get; }
    }

    public interface IActiveCraftingRecipe
    {
        ICraftingActionStats Stats { get; }
    }
}

namespace GamesByMalcs.Melvor2.InfoTables
{
    public class RequiredItemsTable : VBoxContainer
    {
    }

    public class InputsContainer : PanelContainer
    {
        public RequiredItemsTable Items => throw null!;
    }
}

namespace GamesByMalcs.Melvor2
{
    public class Game
    {
    }
}
