using System;

namespace BattleMages.Shared
{
        public enum CharacterClass
    {
        Mage,
        Sorcerer,
        Warlock
    }
    public class Mage
    {
        public string Name;
        public int HP;
        public int MP;
        public int MaxHP;
        public int MaxMP;
        public CharacterClass Class;
        public int UltimateCharge;
        
        public Mage(string name, int hp, int mp, CharacterClass charClass)
        {
            Name = name;
            HP = hp;
            MP = mp;
            MaxHP = hp;
            MaxMP = mp;
            Class = charClass;
            UltimateCharge = 0;
        }
        
        // Get damage modifier based on class
        public int GetDamageModifier()
        {
            return Class == CharacterClass.Sorcerer ? 2 : 0;
        }
        
        // Get mana recovery modifier based on class
        public int GetManaRecoveryModifier()
        {
            return Class == CharacterClass.Warlock ? -1 : 0;
        }
        
        // Get ultimate cost based on class
        public int GetUltimateCost()
        {
            switch (Class)
            {
                case CharacterClass.Sorcerer:
                    return 3;
                case CharacterClass.Mage:
                    return 4;
                case CharacterClass.Warlock:
                    return 5;
                default:
                    return 5;
            }
        }
    }

}