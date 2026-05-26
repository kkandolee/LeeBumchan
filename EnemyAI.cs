using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Basic enemy AI that follows the player and attacks when in range.
/// Attach this MonoBehaviour to an enemy GameObject.
/// Requires a NavMeshAgent component on the same GameObject for pathfinding.
/// The target player is located automatically via the "Player" tag.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
	public enum State
	{
		Idle,
		Chase,
		Attack
	}

	[Header("Detection")]
	[Tooltip("Maximum distance at which the enemy detects the player.")]
	[SerializeField] float _detectionRange = 15f;

	[Header("Attack")]
	[Tooltip("Distance at which the enemy can attack the player.")]
	[SerializeField] float _attackRange = 2f;
	[Tooltip("Damage dealt per attack.")]
	[SerializeField] int _attackDamage = 10;
	[Tooltip("Seconds between consecutive attacks.")]
	[SerializeField] float _attackCooldown = 1.5f;

	[Header("Movement")]
	[Tooltip("Movement speed while chasing.")]
	[SerializeField] float _chaseSpeed = 4f;
	[Tooltip("Rotation speed (degrees per second) when facing the player.")]
	[SerializeField] float _rotationSpeed = 360f;

	[Header("Return")]
	[Tooltip("If true the enemy returns to its spawn point after losing the player.")]
	[SerializeField] bool _returnToSpawn = true;

	NavMeshAgent _agent;
	Transform _player;
	State _currentState = State.Idle;
	float _lastAttackTime = -Mathf.Infinity;
	Vector3 _spawnPosition;
	Animator _animator;

	// Animator parameter hashes (optional – used only when an Animator is present).
	static readonly int AnimIsMoving = Animator.StringToHash("IsMoving");
	static readonly int AnimAttack   = Animator.StringToHash("Attack");

	void Awake()
	{
		_agent = GetComponent<NavMeshAgent>();
		_animator = GetComponent<Animator>();
		_spawnPosition = transform.position;
	}

	void Start()
	{
		_agent.speed = _chaseSpeed;

		GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
		if (null != playerObj)
		{
			_player = playerObj.transform;
		}
		else
		{
			Debug.LogWarning("EnemyAI: No GameObject with tag 'Player' found. Enemy will stay idle.");
		}
	}

	void Update()
	{
		if (null == _player)
			return;

		float distToPlayer = Vector3.Distance(transform.position, _player.position);

		switch (_currentState)
		{
			case State.Idle:
				UpdateIdle(distToPlayer);
				break;
			case State.Chase:
				UpdateChase(distToPlayer);
				break;
			case State.Attack:
				UpdateAttack(distToPlayer);
				break;
		}

		UpdateAnimator();
	}

	void UpdateIdle(float distToPlayer)
	{
		if (distToPlayer <= _detectionRange)
		{
			TransitionTo(State.Chase);
		}
	}

	void UpdateChase(float distToPlayer)
	{
		if (distToPlayer <= _attackRange)
		{
			TransitionTo(State.Attack);
			return;
		}

		if (distToPlayer > _detectionRange)
		{
			TransitionTo(State.Idle);
			return;
		}

		_agent.isStopped = false;
		_agent.SetDestination(_player.position);
	}

	void UpdateAttack(float distToPlayer)
	{
		if (distToPlayer > _attackRange)
		{
			TransitionTo(State.Chase);
			return;
		}

		_agent.isStopped = true;
		FaceTarget(_player.position);

		if (Time.time - _lastAttackTime >= _attackCooldown)
		{
			PerformAttack();
		}
	}

	void TransitionTo(State newState)
	{
		if (_currentState == newState)
			return;

		OnExitState(_currentState);
		_currentState = newState;
		OnEnterState(newState);
	}

	void OnEnterState(State state)
	{
		switch (state)
		{
			case State.Idle:
				_agent.isStopped = true;
				if (_returnToSpawn)
				{
					_agent.isStopped = false;
					_agent.SetDestination(_spawnPosition);
				}
				break;
			case State.Chase:
				_agent.isStopped = false;
				break;
			case State.Attack:
				_agent.isStopped = true;
				break;
		}
	}

	void OnExitState(State state)
	{
		// Reserved for future per-state cleanup.
	}

	void PerformAttack()
	{
		_lastAttackTime = Time.time;

		if (null != _animator)
			_animator.SetTrigger(AnimAttack);

		IDamageable damageable = _player.GetComponent<IDamageable>();
		if (null != damageable)
		{
			damageable.TakeDamage(_attackDamage);
		}
	}

	void FaceTarget(Vector3 target)
	{
		Vector3 direction = (target - transform.position).normalized;
		direction.y = 0f;

		if (direction.sqrMagnitude < 0.001f)
			return;

		Quaternion lookRotation = Quaternion.LookRotation(direction);
		transform.rotation = Quaternion.RotateTowards(transform.rotation, lookRotation, _rotationSpeed * Time.deltaTime);
	}

	void UpdateAnimator()
	{
		if (null == _animator)
			return;

		bool isMoving = _currentState == State.Chase && _agent.velocity.sqrMagnitude > 0.01f;
		_animator.SetBool(AnimIsMoving, isMoving);
	}

	public State GetCurrentState()
	{
		return _currentState;
	}

	public float GetDetectionRange()
	{
		return _detectionRange;
	}

	public float GetAttackRange()
	{
		return _attackRange;
	}

	void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.yellow;
		Gizmos.DrawWireSphere(transform.position, _detectionRange);

		Gizmos.color = Color.red;
		Gizmos.DrawWireSphere(transform.position, _attackRange);
	}
}
