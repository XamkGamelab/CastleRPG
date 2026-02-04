using System;

namespace CRPG.MISCA
{
    /// <summary>
    /// M.I.S.C.A. block for a character.
    /// </summary>
    [Serializable]
    public class MiscaBlock
    {
        public Stat Magic = new Stat();       // MAG
        public Stat Intelligence = new Stat();// INT
        public Stat Strength = new Stat();    // STR
        public Stat Charisma = new Stat();    // CHA
        public Stat Agility = new Stat();     // AGI

        public void ResetAllModifiers()
        {
            Magic.ResetModifiers();
            Intelligence.ResetModifiers();
            Strength.ResetModifiers();
            Charisma.ResetModifiers();
            Agility.ResetModifiers();
        }

        public MiscaBlock Clone()
        {
            return new MiscaBlock
            {
                Magic = Magic.Clone(),
                Intelligence = Intelligence.Clone(),
                Strength = Strength.Clone(),
                Charisma = Charisma.Clone(),
                Agility = Agility.Clone()
            };
        }
    }
}