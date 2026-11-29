using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyNoiseSensor : MonoBehaviour, INoiseListener
{
    private NavMeshAgent agent;
    private AlertState alertState;

    [Header("Memory Settings")]
    [SerializeField] private float memoryDuration = 5f;

    [Header("Noise Response Settings")]
    [SerializeField] private NoiseSetting walkingSetting = new NoiseSetting(1, 1f);
    [SerializeField] private NoiseSetting sprintingSetting = new NoiseSetting(3, 4f);
    [SerializeField] private NoiseSetting shootingSetting = new NoiseSetting(4, 6f);
    [SerializeField] private NoiseSetting whistlingSetting = new NoiseSetting(2, 2f);
    [SerializeField] private NoiseSetting throwingSetting = new NoiseSetting(2, 2f);
    [SerializeField] private NoiseSetting bulletHitWallSetting = new NoiseSetting(2, 4f);
    [Tooltip("กระจกแตก: Priority สูงกว่าเสียงกระสุนกระทบผนัง (เสียงกระทบที่ตามมาเฟรมเดียวกันจะไม่ทับ) และบังคับขึ้น Suspicious")]
    [SerializeField] private NoiseSetting glassBreakSetting = new NoiseSetting(5, 0f, true);

    private float memoryTimer = 0f;
    private bool isInvestigating = false;
    private NoiseType currentTargetNoiseType;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        alertState = GetComponent<AlertState>();
    }

    private void OnEnable() => NoiseEmitterSystem.Register(this);

    private void OnDisable() => NoiseEmitterSystem.Unregister(this);

    private void Update()
    {
        if (isInvestigating)
        {
            memoryTimer -= Time.deltaTime;

            if (memoryTimer <= 0f || (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance))
            {
                isInvestigating = false;
            }
        }
    }

    public void OnNoiseHeard(in NoiseData noise)
    {
        if (!isActiveAndEnabled || agent == null || !agent.isOnNavMesh)
            return;

        // ตรวจสอบความสำคัญของเสียง
        if (isInvestigating && GetNoisePriority(noise.NoiseType) < GetNoisePriority(currentTargetNoiseType))
        {
            return;
        }

        // ใหั AI เดินไปตามเสียง
        if (NavMesh.SamplePosition(noise.Position, out NavMeshHit hit, 3.0f, NavMesh.AllAreas))
        {
            currentTargetNoiseType = noise.NoiseType;
            isInvestigating = true;
            memoryTimer = memoryDuration;

            if (alertState != null)
            {
                NoiseSetting setting = GetSetting(noise.NoiseType);
                if (setting.forceSuspicious)
                    alertState.RaiseToSuspicious(hit.position); // ขึ้น Suspicious ทันที ไม่ข้ามไป Alert
                else
                    alertState.AddSuspiciousPoint(hit.position, setting.alertPoints);
            }
            else
            {
                agent.SetDestination(hit.position);
            }
        }
    }

    [System.Serializable]
    public struct NoiseSetting
    {
        public int priority;
        public float alertPoints;
        [Tooltip("ได้ยินแล้วขึ้น Suspicious ทันที (ไม่ใช้แต้ม ไม่ข้ามไป Alert) — ศัตรูที่ Alert อยู่แล้วไม่ลดระดับ")]
        public bool forceSuspicious;

        public NoiseSetting(int priority, float alertPoints, bool forceSuspicious = false)
        {
            this.priority = priority;
            this.alertPoints = alertPoints;
            this.forceSuspicious = forceSuspicious;
        }
    }
    private NoiseSetting GetSetting(NoiseType type)
    {
        return type switch
        {
            NoiseType.Shooting => shootingSetting,
            NoiseType.Sprinting => sprintingSetting,
            NoiseType.BulletHitWall => bulletHitWallSetting,
            NoiseType.Whistling => whistlingSetting,
            NoiseType.Throwing => throwingSetting,
            NoiseType.Walking => walkingSetting,
            NoiseType.GlassBreak => glassBreakSetting,
            _ => default
        };
    }

    private float GetAlertPoints(NoiseType type) => GetSetting(type).alertPoints;
    private int GetNoisePriority(NoiseType type) => GetSetting(type).priority;

    private void OnDrawGizmosSelected()
    {
        if (isInvestigating && agent != null)
        {
            Gizmos.color = (currentTargetNoiseType == NoiseType.Shooting) ? Color.red : Color.yellow;
            Gizmos.DrawWireSphere(agent.destination, 0.6f);
            Gizmos.DrawLine(transform.position, agent.destination);
        }
    }
}
