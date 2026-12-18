using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(CharacterController))]
public class ShadowEnemy : MonoBehaviour
{
    [Header("Ідентифікація та стати")]
    public string enemyId = "";
    public string enemyTitle = "Вартовий Тіні";
    public int maxHealth = 75;
    public float patrolSpeed = 1.6f;
    public float chaseSpeed = 3.1f;
    public float detectRange = 10.5f;
    public float attackRange = 2.0f;
    public int attackDamage = 18;
    public float attackCooldown = 1.4f;

    [Header("Межі кімнати (захист від виходу крізь стіни)")]
    public bool useRoomBounds = true;
    public Vector2 roomBoundsX = new Vector2(-2.2f, 9.0f);
    public Vector2 roomBoundsZ = new Vector2(3.3f, 12.1f);

    [Header("Патрулювання (ЛР №14)")]
    public Vector3[] patrolOffsets = new Vector3[]
    {
        new Vector3(0f, 0f, 0f),
        new Vector3(2.4f, 0f, 0f),
        new Vector3(2.4f, 0f, 1.8f),
        new Vector3(0f, 0f, 1.8f)
    };
    public float waypointWaitTime = 1.6f;

    public bool IsDead => isDead;

    private int currentHealth;
    private float nextAttackTime = 0f;
    private bool isDead = false;
    private PlayerCombat player;
    private CharacterController controller;
    private NavMeshAgent navAgent;
    private Animator animator;
    private EnemyPoseAnimator poseAnimator;
    private Renderer[] renderers;
    private Color[] originalColors;
    private float hitFlashTimer = 0f;
    private Vector3 spawnPosition;
    private int currentWaypointIndex = 0;
    private float waitTimer = 0f;
    private Vector3 knockbackVel = Vector3.zero;
    private float verticalVel = 0f;

    void Awake()
    {
        if (string.IsNullOrEmpty(enemyId))
            enemyId = gameObject.name;
    }

    void Start()
    {
        currentHealth = maxHealth;
        spawnPosition = transform.position;
        controller = GetComponent<CharacterController>();
        navAgent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        poseAnimator = GetComponent<EnemyPoseAnimator>();
        player = FindAnyObjectByType<PlayerCombat>();

        if (navAgent != null && !navAgent.isOnNavMesh)
            navAgent.enabled = false;

        renderers = GetComponentsInChildren<Renderer>();
        originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i].material.HasProperty("_Color"))
                originalColors[i] = renderers[i].material.color;
        }
    }

    void Update()
    {
        if (isDead)
        {
            poseAnimator?.SetState(0f, true);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, Quaternion.Euler(-82f, transform.eulerAngles.y, 0f), Time.deltaTime * 6f);
            return;
        }

        if (hitFlashTimer > 0f)
        {
            hitFlashTimer -= Time.deltaTime;
            if (hitFlashTimer <= 0f) SetTint(false);
        }

        if (player == null || Time.timeScale == 0f) return;

        if (knockbackVel.sqrMagnitude > 0.02f)
        {
            MoveWithWallSafety(knockbackVel * Time.deltaTime);
            knockbackVel = Vector3.Lerp(knockbackVel, Vector3.zero, Time.deltaTime * 7f);
        }

        if (controller.isGrounded && verticalVel < 0f)
            verticalVel = -2f;
        else
            verticalVel -= 14f * Time.deltaTime;

        bool sameFloor = Mathf.Abs(player.transform.position.y - spawnPosition.y) <= 1.8f;
        Vector3 toPlayer = player.transform.position - transform.position;
        toPlayer.y = 0f;
        float distToPlayer = toPlayer.magnitude;

        bool canSeePlayer = sameFloor && distToPlayer <= detectRange && HasLineOfSightToPlayer();
        float currentSpeedForAnim = 0f;

        if (canSeePlayer)
        {
            if (toPlayer.sqrMagnitude > 0.01f)
            {
                Quaternion lookRot = Quaternion.LookRotation(toPlayer);
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.deltaTime * 9f);
            }

            float meleeRange = Mathf.Min(attackRange, 1.5f);
            if (distToPlayer > meleeRange)
            {
                MoveTowardsDir(toPlayer.normalized, chaseSpeed);
                currentSpeedForAnim = chaseSpeed;
            }
            else
            {
                StopNavAgent();
                if (Time.time >= nextAttackTime)
                {
                    nextAttackTime = Time.time + attackCooldown;
                    TriggerAnimator("Attack");
                    poseAnimator?.TriggerAttack();
                    player.TakePlayerDamage(attackDamage);
                }
            }
        }
        else
        {
            if (patrolOffsets != null && patrolOffsets.Length > 1)
            {
                Vector3 wp = spawnPosition + patrolOffsets[currentWaypointIndex];
                if (useRoomBounds)
                {
                    wp.x = Mathf.Clamp(wp.x, roomBoundsX.x, roomBoundsX.y);
                    wp.z = Mathf.Clamp(wp.z, roomBoundsZ.x, roomBoundsZ.y);
                }

                Vector3 toWp = wp - transform.position;
                toWp.y = 0f;

                if (toWp.magnitude <= 0.55f)
                {
                    StopNavAgent();
                    waitTimer += Time.deltaTime;
                    if (waitTimer >= waypointWaitTime)
                    {
                        waitTimer = 0f;
                        currentWaypointIndex = (currentWaypointIndex + 1) % patrolOffsets.Length;
                    }
                }
                else
                {
                    Vector3 moveDir = GetSteeredDirection(toWp.normalized);
                    if (moveDir.sqrMagnitude > 0.01f)
                    {
                        Quaternion lookRot = Quaternion.LookRotation(moveDir);
                        transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.deltaTime * 5f);
                        MoveTowardsDir(moveDir, patrolSpeed);
                        currentSpeedForAnim = patrolSpeed;
                    }
                    else
                    {
                        currentWaypointIndex = (currentWaypointIndex + 1) % patrolOffsets.Length;
                    }
                }
            }
            else
            {
                controller.Move(Vector3.up * verticalVel * Time.deltaTime);
            }
        }

        UpdateAnimatorSpeed(currentSpeedForAnim);
        poseAnimator?.SetState(currentSpeedForAnim, false);
    }

    private bool HasLineOfSightToPlayer()
    {
        Vector3 eyeFrom = transform.position + Vector3.up * 1.35f;
        Vector3 eyeTo = player.transform.position + Vector3.up * 1.15f;
        Vector3 dir = eyeTo - eyeFrom;
        float dist = dir.magnitude;
        if (dist < 0.5f) return true;

        RaycastHit[] hits = Physics.RaycastAll(eyeFrom, dir.normalized, dist, ~0, QueryTriggerInteraction.Ignore);
        foreach (var h in hits)
        {
            if (h.collider == null) continue;
            if (h.collider.transform.IsChildOf(transform) || h.collider.gameObject == gameObject) continue;
            if (h.collider.transform.IsChildOf(player.transform) || h.collider.gameObject == player.gameObject) continue;
            return false;
        }
        return true;
    }

    private Vector3 GetSteeredDirection(Vector3 desiredDir)
    {
        if (IsDirectionClear(desiredDir, 0.95f)) return desiredDir;

        float[] testAngles = { 35f, -35f, 70f, -70f, 110f, -110f };
        foreach (float ang in testAngles)
        {
            Vector3 candidate = Quaternion.Euler(0f, ang, 0f) * desiredDir;
            if (IsDirectionClear(candidate, 0.95f))
                return candidate;
        }
        return Vector3.zero;
    }

    private bool IsDirectionClear(Vector3 dir, float checkDist)
    {
        Vector3 origin = transform.position + Vector3.up * 0.95f;
        RaycastHit[] hits = Physics.SphereCastAll(origin, 0.32f, dir, checkDist, ~0, QueryTriggerInteraction.Ignore);
        foreach (var h in hits)
        {
            if (h.collider == null) continue;
            if (h.collider.transform.IsChildOf(transform) || h.collider.gameObject == gameObject) continue;
            if (player != null && (h.collider.transform.IsChildOf(player.transform) || h.collider.gameObject == player.gameObject)) continue;
            return false;
        }
        return true;
    }

    private void MoveTowardsDir(Vector3 dir, float speed)
    {
        if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = false;
            navAgent.speed = speed;
            navAgent.SetDestination(transform.position + dir * 1.5f);
            return;
        }

        Vector3 delta = dir * (speed * Time.deltaTime);
        delta.y = verticalVel * Time.deltaTime;
        MoveWithWallSafety(delta);
    }

    private void MoveWithWallSafety(Vector3 delta)
    {
        if (useRoomBounds)
        {
            Vector3 next = transform.position + delta;
            if (next.x < roomBoundsX.x && delta.x < 0f) delta.x = 0f;
            if (next.x > roomBoundsX.y && delta.x > 0f) delta.x = 0f;
            if (next.z < roomBoundsZ.x && delta.z < 0f) delta.z = 0f;
            if (next.z > roomBoundsZ.y && delta.z > 0f) delta.z = 0f;
        }
        controller.Move(delta);

        // Тримаємо ворога строго на рівні підлоги свого поверху (щоб не злітав у повітря на сходах/перешкодах)
        if (Mathf.Abs(transform.position.y - spawnPosition.y) > 0.05f)
        {
            controller.enabled = false;
            Vector3 p = transform.position;
            p.y = spawnPosition.y;
            transform.position = p;
            controller.enabled = true;
            verticalVel = 0f;
        }
    }

    private void StopNavAgent()
    {
        if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
            navAgent.isStopped = true;
        else
            controller.Move(Vector3.up * verticalVel * Time.deltaTime);
    }

    public void TakeDamage(int dmg, Vector3 knockbackDir = default)
    {
        if (isDead) return;

        currentHealth -= dmg;
        hitFlashTimer = 0.16f;
        SetTint(true);

        if (knockbackDir.sqrMagnitude > 0.01f)
        {
            knockbackDir.y = 0f;
            knockbackVel = knockbackDir.normalized * 4.2f;
        }

        if (currentHealth <= 0)
            Die();
        else
            GameManager3D.Instance?.ShowNotification($"{enemyTitle}: {currentHealth} / {maxHealth} HP", 1.5f);
    }

    private void Die()
    {
        isDead = true;
        poseAnimator?.SetState(0f, true);
        StopNavAgent();
        if (navAgent != null) navAgent.enabled = false;
        if (controller != null) controller.enabled = false;

        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false;

        if (animator != null && HasParam(animator, "IsDead"))
            animator.SetBool("IsDead", true);

        GameManager3D.Instance?.ShowNotification($"{enemyTitle} знищено!", 2.5f);
        Invoke(nameof(HideDeadEnemy), 1.6f);
    }

    public void SetDeadInstant()
    {
        isDead = true;
        if (navAgent != null) navAgent.enabled = false;
        if (controller != null) controller.enabled = false;
        gameObject.SetActive(false);
    }

    private void HideDeadEnemy()
    {
        gameObject.SetActive(false);
    }

    private void SetTint(bool red)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null && renderers[i].material.HasProperty("_Color"))
                renderers[i].material.color = red ? Color.red : originalColors[i];
        }
    }

    private void UpdateAnimatorSpeed(float speed)
    {
        if (animator != null && HasParam(animator, "Speed"))
            animator.SetFloat("Speed", speed);
    }

    private void TriggerAnimator(string param)
    {
        if (animator != null && HasParam(animator, param))
            animator.SetTrigger(param);
    }

    private bool HasParam(Animator anim, string paramName)
    {
        if (anim.runtimeAnimatorController == null) return false;
        foreach (var p in anim.parameters)
            if (p.name == paramName) return true;
        return false;
    }
}
