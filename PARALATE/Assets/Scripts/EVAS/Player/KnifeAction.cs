using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// ท่าฟัน 1 จังหวะของคอมโบมีด (ปรับทุกค่าใน Inspector ของ Knife.prefab > Combo Steps)
/// </summary>
[Serializable]
public class KnifeComboStep
{
    [Tooltip("ชื่อ State ใน Base Layer ของ Animator ผู้เล่น (PlayerAnim.controller) — ไม่มี State นี้ = ข้ามแอนิเมชัน ฟันได้ตามปกติ")]
    public string animatorState = "KnifeSlash1";
    [Tooltip("ความแรง")]
    public float damage = 25f;
    [Tooltip("ความยาวท่า (วินาที) ระหว่างนี้ผู้เล่นหยุดเดิน — ควรเท่ากับความยาวคลิป ÷ Speed ของ State")]
    public float duration = 0.45f;
    [Tooltip("ฟันไปแล้วกี่วินาทีถึงนับว่าโดน (จังหวะใบมีดผ่านหน้า)")]
    public float hitDelay = 0.15f;
    [Tooltip("กดฟันต่อได้ตั้งแต่วินาทีที่เท่าไรของท่านี้ (ก่อนหน้านั้นไม่นับ กันกดรัวแล้วคอมโบไหลเอง)")]
    public float inputWindowStart = 0.12f;
    [Tooltip("คูณระยะ/ความกว้างของมีด (ท่าสุดท้ายฟันกว้างขึ้นได้)")]
    public float reachMultiplier = 1f;
    [Tooltip("เวลา Blend เข้าท่านี้ (วินาที)")]
    public float crossFade = 0.05f;
    [Tooltip("ชื่อเสียงใน SfxLibrary ตอนเหวี่ยง")]
    public string swingSound = "knife_swing";

    public KnifeComboStep() { }

    public KnifeComboStep(string state, float damage, float duration, float hitDelay, float reach)
    {
        animatorState = state;
        this.damage = damage;
        this.duration = duration;
        this.hitDelay = hitDelay;
        reachMultiplier = reach;
    }
}

/// <summary>
/// มีด (ช่อง Knife ของ WeaponWheel ติดตัวตั้งแต่เริ่ม): คลิกซ้ายฟัน "ด้านหน้าตัวละคร" ต่อเป็นคอมโบได้ (ค่าเริ่ม 3 ท่า)
///   กดครั้งแรก = ท่า 1 → ระหว่างท่ากดอีกครั้ง (หลัง Input Window Start) = จองท่าถัดไป → จบท่าแล้วต่อทันที
///   ไม่กดต่อ / ครบทุกท่า = จบคอมโบ ปลดล็อกการเดิน แล้วพัก Attack Rate ก่อนเริ่มคอมโบใหม่
/// ระหว่างคอมโบผู้เล่นหยุดอยู่กับที่ (ระบบล็อกแบบมีเจ้าของของ TopDownPlayerController)
/// แอนิเมชัน: CrossFade ไป State ตามชื่อใน Combo Steps (สร้าง State ได้ที่ Tools > Paralate > Animation > Setup Knife Combo States)
///   ใส่คลิปจริงทีหลัง = เปลี่ยน Motion ของ State นั้นใน Animator แล้วปรับ Duration / Hit Delay ให้ตรงคลิป ไม่ต้องแก้โค้ด
/// </summary>
public class KnifeAction : MonoBehaviour
{
    [Header("Knife Settings")]
    [Tooltip("ระยะมีดพื้นฐาน (เมตร) คูณด้วย Reach Multiplier ของแต่ละท่า")]
    public float attackRange = 2f;
    [Tooltip("ความกว้างของการฟันพื้นฐาน (รัศมี SphereCast)")]
    public float hitRadius = 0.35f;
    [Tooltip("พักหลังจบคอมโบก่อนเริ่มคอมโบใหม่ (วินาที)")]
    public float attackRate = 0.25f;

    [Header("Combo")]
    [Tooltip("ท่าฟันเรียงตามลำดับคอมโบ (เพิ่ม/ลดจำนวนท่าได้)")]
    public List<KnifeComboStep> comboSteps = new List<KnifeComboStep>
    {
        new KnifeComboStep("KnifeSlash1", 25f, 0.45f, 0.15f, 1f),
        new KnifeComboStep("KnifeSlash2", 25f, 0.45f, 0.15f, 1f),
        new KnifeComboStep("KnifeSlash3", 40f, 0.6f, 0.25f, 1.25f),
    };

    [Header("Raycast Settings")]
    public Vector3 raycastOffset = new Vector3(0f, 1f, 0f); // X=ซ้ายขวา, Y=ขึ้นลง, Z=หน้าหลัง

    [Header("State")]
    public bool isHeld = false;

    [Header("Input Actions")]
    [Tooltip("ไม่บังคับ: ถ้าเว้นว่างจะใช้ action \"Fire\" จาก PlayerInput ของผู้ถือ")]
    public InputActionReference attackAction;

    [Header("Player Reference")]
    public Transform playerTransform;

    /// <summary>เริ่มท่าที่ index (0 = ท่าแรก) — จุดต่อสำหรับ VFX/เสียงพิเศษ/กล้องสั่น ในอนาคต</summary>
    public event Action<int> OnComboStep;
    /// <summary>ท่าที่ index ฟันโดนศัตรู</summary>
    public event Action<int, EnemyHealth> OnComboHit;

    private float nextAttackTime;
    private TopDownPlayerController ownerController;
    private InputAction resolvedAttackAction;
    private Transform resolvedFor;
    private Coroutine comboRoutine;
    private bool queuedNext;

    public bool IsSlashing => comboRoutine != null;
    /// <summary>ท่าที่กำลังเล่น (-1 = ไม่ได้ฟัน)</summary>
    public int CurrentStep { get; private set; } = -1;

    private void OnDisable()
    {
        // ถูกเก็บกลางคอมโบ: ปลดล็อกการเดินคืน
        if (comboRoutine != null)
        {
            StopCoroutine(comboRoutine);
            EndCombo();
        }
    }

    private void Update()
    {
        if (!isHeld)
            return;

        InputAction action = ResolveAttackAction();
        if (action == null || !action.WasPressedThisFrame())
            return;

        if (Time.timeScale <= 0f || CommandLineUI.IsTyping)
            return;

        // กลางคอมโบ: จองท่าถัดไป (รอบตรวจเวลาอยู่ใน ComboRoutine)
        if (comboRoutine != null)
        {
            if (stepElapsed >= CurrentStepData.inputWindowStart)
                queuedNext = true;
            return;
        }

        if (Time.time < nextAttackTime || IsOwnerLocked() || comboSteps == null || comboSteps.Count == 0)
            return;

        comboRoutine = StartCoroutine(ComboRoutine());
    }

    private float stepElapsed;
    private KnifeComboStep CurrentStepData => comboSteps[Mathf.Clamp(CurrentStep, 0, comboSteps.Count - 1)];

    private IEnumerator ComboRoutine()
    {
        TopDownPlayerController owner = ResolveOwner();
        owner?.SetMovementLocked(this, true);
        Transform attackTransform = playerTransform != null ? playerTransform : transform;

        for (int i = 0; i < comboSteps.Count; i++)
        {
            KnifeComboStep step = comboSteps[i];
            CurrentStep = i;
            queuedNext = false;
            stepElapsed = 0f;

            PlayStepAnimation(owner, step);
            if (!string.IsNullOrEmpty(step.swingSound))
                SfxLibrary.Play(step.swingSound, attackTransform.position);
            OnComboStep?.Invoke(i);

            bool hitDone = false;
            float duration = Mathf.Max(step.duration, step.hitDelay);
            while (stepElapsed < duration)
            {
                stepElapsed += Time.deltaTime;
                if (!hitDone && stepElapsed >= step.hitDelay)
                {
                    hitDone = true;
                    Attack(attackTransform, step, i);
                }
                yield return null;
            }

            if (!hitDone)
                Attack(attackTransform, step, i);

            if (!queuedNext)
                break;
        }

        EndCombo();
        nextAttackTime = Time.time + attackRate;
    }

    private void EndCombo()
    {
        ResolveOwner()?.SetMovementLocked(this, false);
        comboRoutine = null;
        CurrentStep = -1;
        queuedNext = false;
    }

    private static void PlayStepAnimation(TopDownPlayerController owner, KnifeComboStep step)
    {
        Animator animator = owner != null ? owner.animator : null;
        if (animator == null || animator.runtimeAnimatorController == null || string.IsNullOrEmpty(step.animatorState))
            return;

        int hash = Animator.StringToHash(step.animatorState);
        if (animator.HasState(0, hash))
            animator.CrossFadeInFixedTime(hash, Mathf.Max(0f, step.crossFade), 0, 0f);
    }

    private InputAction ResolveAttackAction()
    {
        Transform owner = playerTransform != null ? playerTransform : transform.parent;

        if (resolvedAttackAction != null && resolvedFor == owner)
            return resolvedAttackAction;

        resolvedFor = owner;
        resolvedAttackAction = null;
        ownerController = null;

        // ใช้ PlayerInput ของผู้ถือก่อน (action map ของผู้เล่นเปิดใช้งานอยู่แน่นอน)
        PlayerInput playerInput = owner != null ? owner.GetComponentInParent<PlayerInput>() : null;
        if (playerInput != null && playerInput.actions != null)
            resolvedAttackAction = playerInput.actions.FindAction("Fire", false);

        if (resolvedAttackAction == null && attackAction != null && attackAction.action != null)
        {
            resolvedAttackAction = attackAction.action;
            resolvedAttackAction.Enable();
        }

        return resolvedAttackAction;
    }

    private TopDownPlayerController ResolveOwner()
    {
        if (ownerController == null)
        {
            ownerController = playerTransform != null
                ? playerTransform.GetComponent<TopDownPlayerController>()
                : GetComponentInParent<TopDownPlayerController>();
        }

        return ownerController;
    }

    // กำลังถูกล็อก (อ่านโน้ต, รัดคอ, ตาย, เปิดเมนู ฯลฯ) ห้ามฟัน
    private bool IsOwnerLocked()
    {
        TopDownPlayerController owner = ResolveOwner();
        return owner != null && owner.IsMovementLocked;
    }

    // ฟันตรงหน้าตัวละคร (ทิศที่ตัวละครหันอยู่ ไม่ใช่ทิศเมาส์)
    private void Attack(Transform attackTransform, KnifeComboStep step, int stepIndex)
    {
        Vector3 attackOrigin = attackTransform.position
                               + (attackTransform.right * raycastOffset.x)
                               + (attackTransform.up * raycastOffset.y)
                               + (attackTransform.forward * raycastOffset.z);

        float reach = Mathf.Max(0.1f, step.reachMultiplier);
        float range = attackRange * reach;
        float radius = hitRadius * reach;

        Vector3 attackDirection = attackTransform.forward;
        Debug.DrawRay(attackOrigin, attackDirection * range, Color.red, 2f);

        RaycastHit[] hits = Physics.SphereCastAll(attackOrigin, radius, attackDirection, range,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        // โดนศัตรูตัวที่ใกล้ที่สุดตัวเดียว (ข้ามตัวผู้เล่นเอง)
        EnemyHealth closest = null;
        float closestDistance = float.MaxValue;
        Vector3 hitPoint = attackOrigin;

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider.transform.IsChildOf(attackTransform))
                continue;

            EnemyHealth enemy = hits[i].collider.GetComponentInParent<EnemyHealth>();
            if (enemy == null || enemy.IsDead || hits[i].distance >= closestDistance)
                continue;

            closest = enemy;
            closestDistance = hits[i].distance;
            hitPoint = hits[i].point;
        }

        if (closest != null)
        {
            closest.TakeDamage(step.damage);
            SfxLibrary.Play("knife_hit", hitPoint);
            OnComboHit?.Invoke(stepIndex, closest);
        }
    }
}
