using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ZombieAI : MonoBehaviour, IDamageable
{

    [Header("Movement")]
    [SerializeField] protected float moveSpeed = 2.5f; //new protected so subclass can see
    [SerializeField] float repathInterval = 0.25f; // how often to re-check target & path
    [SerializeField, Min(0f)] float wanderRadius = 5f;

    [Header("Attack")]
    [SerializeField] protected float attackRange = 1.5f; //new protected
    [SerializeField] float attackCooldown = 1.0f;
    [SerializeField] int attackDamage = 10;

    //new
    [Header("Health")]
    [SerializeField] protected float maxHealth = 50f;

    [Header("Audio")]
    [SerializeField] private AudioClip attackSound;
    [SerializeField] private AudioClip deathSound;

    //new: lets a future wave manager know how many zombies are alive and when one dies
    public static int AliveCount { get; private set; }
    public static event System.Action<ZombieAI> ZombieDied;

    protected NavMeshAgent agent; //new protected
    protected Transform target; //new protected
    float repathTimer;
    float attackTimer;
    NavMeshPath wanderPath;
    bool wasChasing;
    bool wandering;
    float nextWanderTime;

    //new
    protected float health;
    protected bool isDead;

    public bool IsDead => isDead;
    public void TakeDamage(float amount, GameObject source) => TakeDamage(amount);

    protected virtual void Awake() //new protected virtual
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = moveSpeed;
        agent.stoppingDistance = attackRange * 0.8f; // stop just inside attack range
        wanderPath = new NavMeshPath();

        //new
        health = maxHealth;
        AliveCount++;
    }

    //new
    protected virtual void OnDestroy()
    {
        AliveCount--;
    }

    protected virtual void Update() //new protected virtual
    {
        if (isDead || !agent.isOnNavMesh) return;

        repathTimer -= Time.deltaTime;
        attackTimer -= Time.deltaTime;

        bool targetDied = target != null &&
            target.TryGetComponent<IDamageable>(out var damageable) && damageable.IsDead;
        if (repathTimer <= 0f || targetDied || (wasChasing && target == null))
        {
            repathTimer = repathInterval;
            target = FindTarget(); //changed bc some zombies chase food

            if (target != null)
            {
                wasChasing = true;
                wandering = false;
                agent.SetDestination(SnapToNavMesh(target.position));
            }
            else if (wasChasing)
            {
                wasChasing = false;
                agent.ResetPath();
                nextWanderTime = Time.time;
            }
        }

        if (target == null)
        {
            if (!wasChasing) Wander();
            return;
        }

        if (FlatDistance(transform.position, target.position) <= attackRange)
        {
            FaceTarget();
            if (attackTimer <= 0f)
            {
                Attack();
                attackTimer = attackCooldown;
            }
        }
    }

    private void Wander()
    {
        if (wanderRadius <= 0f || agent.pathPending) return;

        if (wandering)
        {
            if (agent.hasPath && !agent.isPathStale &&
                agent.remainingDistance > agent.stoppingDistance + 0.1f) return;

            wandering = false;
            agent.ResetPath();
            nextWanderTime = Time.time + Random.Range(0.75f, 2f);
        }

        if (Time.time < nextWanderTime) return;

        // An invalid sample is retried after a pause instead of every frame.
        nextWanderTime = Time.time + Random.Range(0.75f, 2f);
        Vector2 offset = Random.insideUnitCircle * wanderRadius;
        Vector3 point = transform.position + new Vector3(offset.x, 0f, offset.y);
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (!NavMesh.SamplePosition(point, out var hit, 1f, filter) ||
            FlatDistance(transform.position, hit.position) <= agent.stoppingDistance + 0.5f ||
            !agent.CalculatePath(hit.position, wanderPath) ||
            wanderPath.status != NavMeshPathStatus.PathComplete) return;

        wandering = agent.SetPath(wanderPath);
    }

    protected virtual Transform FindTarget()
    {
        return FindNearestPlayer();
    }

    protected virtual Transform FindNearestPlayer() //new protected virtual
    {
        // TEMP: uses the "Player" tag. Swap to the team's player registry once it exists.
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        Transform nearest = null;
        float best = float.MaxValue;

        foreach (GameObject p in players)
        {
            if (p.TryGetComponent<IDamageable>(out var damageable) && damageable.IsDead) continue;
            float d = FlatDistance(transform.position, p.transform.position);
            if (d < best)
            {
                best = d;
                nearest = p.transform;
            }
        }
        return nearest;
    }

    protected virtual void FaceTarget() //new protected virtual
    {
        // The agent stops rotating once it's stopped, so turn toward the player manually
        Vector3 dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;
        Quaternion look = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, 10f * Time.deltaTime);
    }

    protected virtual void Attack() //new protected virtual
    {
        if (target.TryGetComponent<IDamageable>(out var damageable))
        {
            damageable.TakeDamage(attackDamage, gameObject);
            WorldAudio.Play(attackSound, transform.position, 0.45f);
        }
    }

    //new: the ONE place zombies hurt a player. Zombie types call this too, so when the
    // weapons person finishes the shared health system, only this method needs to change.
    protected virtual void DamageTarget(Transform victim, int amount)
    {
        // TODO: replace with shared IDamageable/Health once weapons person sets it up
        if (victim.TryGetComponent<IDamageable>(out var damageable))
            damageable.TakeDamage(amount, gameObject);
        Debug.Log($"{name} attacks {victim.name} for {amount} damage");
    }

    public virtual void TakeDamage(float amount)
    {
        if (isDead) return;

        health -= amount;
        if (health <= 0f)
        {
            Die();
        }
    }

    //new
    protected virtual void Die()
    {
        if (isDead) return;

        isDead = true;
        WorldAudio.Play(deathSound, transform.position, 0.4f);
        ZombieDied?.Invoke(this);
        Destroy(gameObject);
    }

    //new: tables and counters aren't walkable, so aim for the closest walkable spot
    protected Vector3 SnapToNavMesh(Vector3 point)
    {
        NavMeshHit hit;
        if (NavMesh.SamplePosition(point, out hit, 3f, NavMesh.AllAreas))
        {
            return hit.position;
        }
        return point;
    }

    protected static float FlatDistance(Vector3 a, Vector3 b) //new protected
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
