namespace CRPG.MISCA
{
    public interface IManaUser
    {
        bool SpendMana(int amount);
        void RestoreMana(int amount);
        int CurrentMP { get; }
        int MaxMP { get; }
    }
}