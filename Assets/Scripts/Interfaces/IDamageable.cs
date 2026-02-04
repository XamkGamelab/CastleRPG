namespace CRPG.MISCA
{
    public interface IDamageable
    {
        void TakeDamage(int amount);
        void Heal(int amount);
        bool IsDead { get; }
    }
}
