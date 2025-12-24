using System;

namespace BattleMages.Shared
{
    public enum SpellType
    {
        Attack,
        Parry,
        Utility
    }

    public class Spell
    {
        public string Name;
        public int Cost;
        public int Damage;
        public Element ElementType;
        public Element Counters;
        public SpellType Type;
        public Element ParriesElement;
        public int ManaReward;
        
        // Constructor for attack spells
        public Spell(string name, int cost, int damage, Element element, Element counters)
        {
            Name = name;
            Cost = cost;
            Damage = damage;
            ElementType = element;
            Counters = counters;
            Type = SpellType.Attack;
            ParriesElement = Element.None;
            ManaReward = 0;
        }
        
        // Constructor for parry spells
        public Spell(string name, int cost, Element parriesElement, int manaReward)
        {
            Name = name;
            Cost = cost;
            Damage = 0;
            ElementType = Element.None;
            Counters = Element.None;
            Type = SpellType.Parry;
            ParriesElement = parriesElement;
            ManaReward = manaReward;
        }
        
        // Constructor for utility spells
        public Spell(string name, int cost, int damage, Element element, Element counters, SpellType type)
        {
            Name = name;
            Cost = cost;
            Damage = damage;
            ElementType = element;
            Counters = counters;
            Type = type;
            ParriesElement = Element.None;
            ManaReward = 0;
        }
    }

}