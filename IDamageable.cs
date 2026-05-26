/// <summary>
/// Interface for any object that can receive damage.
/// Implement this on the player (or any target) so the
/// EnemyAI attack can deal damage through a common contract.
/// </summary>
public interface IDamageable
{
	void TakeDamage(int amount);
}
