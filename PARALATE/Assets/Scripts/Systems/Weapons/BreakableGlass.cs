using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// กระจกที่ยิงแตกได้ (ต่อกับระบบเดิมทั้งหมด ไม่มีระบบใหม่แยก)
///   ยิง      : GunAction เรียกผ่าน IShootable เหมือนกล้องวงจรปิด / ลูกบิดประตู
///   เสียง    : SfxLibrary.Play(breakSound) ไฟล์ใน Resources/Audio/SFX (ชื่อ glass_break_1.._n สุ่มเอง)
///   ศัตรู    : NoiseEmitterSystem.Emit(NoiseType.GlassBreak) → EnemyNoiseSensor ให้ขึ้น Suspicious (ไม่ข้ามไป Alert)
///
/// วิธีวาง (มองทะลุได้ เดินผ่านไม่ได้):
///   - Collider แบบทึบ (ไม่ใช่ Trigger) → ผู้เล่นและศัตรูเดินผ่านไม่ได้ กระสุนชน
///   - Layer ต้อง "ไม่ใช่ Obstacle" (เช่น Default) → FieldOfView / SecurityCamera มองทะลุได้
///   - แตกแล้ว: ปิด Collider / Renderer / NavMeshObstacle ของกระจก (เดินผ่านได้) และสร้าง Shards Prefab ถ้าใส่ไว้
/// Prefab พร้อมใช้: Assets/Prefabs/GameInteract/GlassPane.prefab
/// </summary>
public class BreakableGlass : MonoBehaviour, IShootable
{
    [Header("แตก")]
    [Tooltip("ยิงกี่นัดถึงแตก")]
    [Min(1)] public int shotsToBreak = 1;
    [Tooltip("ชื่อเสียงใน SfxLibrary (ไฟล์ glass_break_1, glass_break_2 ... สุ่มเอง)")]
    public string breakSound = "glass_break";
    [Tooltip("ความดังของเสียงแตก")]
    [Range(0f, 1f)] public float breakVolume = 1f;

    [Header("ศัตรูได้ยิน")]
    [Tooltip("รัศมีที่ศัตรูได้ยินกระจกแตก (เมตร) — ศัตรูในรัศมีขึ้น Suspicious แล้วเดินมาตรวจ")]
    public float noiseRadius = 12f;

    [Header("ภาพ")]
    [Tooltip("ไม่บังคับ: เศษกระจก / Particle ที่สร้างตอนแตก (วางที่ตำแหน่งกระจก)")]
    public GameObject shardsPrefab;
    [Tooltip("ทำลายเศษที่สร้างหลังกี่วินาที (0 = ไม่ทำลาย)")]
    public float shardsLifetime = 6f;
    [Tooltip("วัตถุที่ปิดตอนแตก (ว่าง = ปิด Renderer / Collider / NavMeshObstacle ทั้งหมดใต้วัตถุนี้)")]
    public GameObject[] hideOnBreak;

    [Header("Event")]
    [Tooltip("เรียกตอนแตก (เช่น เปิดทางลัด, เล่นแอนิเมชัน, ปลดล็อก Log)")]
    public UnityEvent onBroken;

    private int hits;

    public bool IsBroken { get; private set; }

    public void TakeShot(float damage, Vector3 hitPoint)
    {
        if (IsBroken)
            return;

        hits++;
        if (hits >= shotsToBreak)
            Break(hitPoint);
    }

    /// <summary>ทำให้แตกจากระบบอื่นได้ด้วย (ระเบิด, มีด, Event ฉาก)</summary>
    public void Break(Vector3 point)
    {
        if (IsBroken)
            return;

        IsBroken = true;

        SfxLibrary.Play(breakSound, point, breakVolume);
        NoiseEmitterSystem.Emit(gameObject, point, noiseRadius, NoiseType.GlassBreak);

        if (shardsPrefab != null)
        {
            GameObject shards = Instantiate(shardsPrefab, transform.position, transform.rotation);
            if (shardsLifetime > 0f)
                Destroy(shards, shardsLifetime);
        }

        if (hideOnBreak != null && hideOnBreak.Length > 0)
        {
            foreach (GameObject target in hideOnBreak)
                if (target != null)
                    target.SetActive(false);
        }
        else
        {
            foreach (Collider c in GetComponentsInChildren<Collider>())
                c.enabled = false;
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                r.enabled = false;
            foreach (NavMeshObstacle o in GetComponentsInChildren<NavMeshObstacle>())
                o.enabled = false;
        }

        onBroken?.Invoke();
    }

    public void Break() => Break(transform.position);

#if UNITY_EDITOR
    private void OnValidate()
    {
        // กระจกต้องมองทะลุได้: อยู่เลเยอร์ Obstacle = ศัตรูมองไม่ทะลุ
        int obstacle = LayerMask.NameToLayer("Obstacle");
        if (obstacle >= 0 && gameObject.layer == obstacle)
            Debug.LogWarning($"[BreakableGlass] '{name}' อยู่เลเยอร์ Obstacle ศัตรูจะมองไม่ทะลุกระจก — เปลี่ยนเป็น Default", this);
    }
#endif
}
