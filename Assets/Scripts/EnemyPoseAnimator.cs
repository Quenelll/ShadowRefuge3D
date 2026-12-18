using UnityEngine;

/// <summary>
/// Точна процедурна анімація Synty Humanoid кісток у координатах персонажа
/// (обертає кожну кістку строго навколо forward/right осей кореня персонажа —
/// ноги крокують строго вперед-назад, руки опущені вниз, замах строго вперед-вниз).
/// </summary>
public class EnemyPoseAnimator : MonoBehaviour
{
    public float walkCycleSpeed = 7.2f;

    private Transform shoulderL, shoulderR;
    private Transform elbowL, elbowR;
    private Transform spine;
    private Transform upperLegL, upperLegR;
    private Transform lowerLegL, lowerLegR;

    private Quaternion baseShoulderL, baseShoulderR;
    private Quaternion baseElbowL, baseElbowR;
    private Quaternion baseSpine;
    private Quaternion baseUpperLegL, baseUpperLegR;
    private Quaternion baseLowerLegL, baseLowerLegR;

    private float moveSpeed = 0f;
    private float attackTimer = 0f;
    private bool isDead = false;
    private float phase = 0f;

    void Start()
    {
        phase = Random.Range(0f, 10f);
        CacheBones();
    }

    private void CacheBones()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            switch (t.name)
            {
                case "Shoulder_L": shoulderL = t; baseShoulderL = t.localRotation; break;
                case "Shoulder_R": shoulderR = t; baseShoulderR = t.localRotation; break;
                case "Elbow_L": elbowL = t; baseElbowL = t.localRotation; break;
                case "Elbow_R": elbowR = t; baseElbowR = t.localRotation; break;
                case "Spine_02": spine = t; baseSpine = t.localRotation; break;
                case "UpperLeg_L": upperLegL = t; baseUpperLegL = t.localRotation; break;
                case "UpperLeg_R": upperLegR = t; baseUpperLegR = t.localRotation; break;
                case "LowerLeg_L": lowerLegL = t; baseLowerLegL = t.localRotation; break;
                case "LowerLeg_R": lowerLegR = t; baseLowerLegR = t.localRotation; break;
            }
        }
    }

    public void SetState(float speed, bool dead)
    {
        moveSpeed = speed;
        isDead = dead;
    }

    public void TriggerAttack()
    {
        attackTimer = 0.48f;
    }

    /// <summary>
    /// Застосовує обертання навколо світової осі (вираженої через корінь персонажа)
    /// поверх базової localRotation кістки.
    /// </summary>
    private void ApplyWorldAxisRotation(Transform bone, Quaternion baseLocalRot, Vector3 worldAxis, float angleDeg)
    {
        if (bone == null || bone.parent == null) return;
        // Перетворюємо світову вісь у локальні координати батька кістки
        Vector3 parentLocalAxis = bone.parent.InverseTransformDirection(worldAxis).normalized;
        bone.localRotation = Quaternion.AngleAxis(angleDeg, parentLocalAxis) * baseLocalRot;
    }

    private void ApplyTwoWorldAxes(Transform bone, Quaternion baseLocalRot, Vector3 axis1, float deg1, Vector3 axis2, float deg2)
    {
        if (bone == null || bone.parent == null) return;
        Vector3 a1 = bone.parent.InverseTransformDirection(axis1).normalized;
        Vector3 a2 = bone.parent.InverseTransformDirection(axis2).normalized;
        bone.localRotation = Quaternion.AngleAxis(deg2, a2) * Quaternion.AngleAxis(deg1, a1) * baseLocalRot;
    }

    void LateUpdate()
    {
        if (isDead) return;

        Vector3 fwd = transform.forward;
        Vector3 right = transform.right;
        Vector3 up = transform.up;

        float t = Time.time;
        bool walking = moveSpeed > 0.15f;
        float cycle = t * walkCycleSpeed + phase;
        float stride = walking ? Mathf.Sin(cycle) : 0f;
        float breathe = Mathf.Sin(t * 2.2f + phase);

        // 1. Спина рівна, лише легке дихання (жодного сильного нахилу грудьми вперед!)
        ApplyWorldAxisRotation(spine, baseSpine, right, walking ? 5f : breathe * 1.5f);

        // 2. Ліва рука: опускаємо з T-pose вниз (обертання навколо forward на +68°), легкий мах при кроці
        float leftArmPitch = walking ? stride * 20f : -12f + breathe * 2f;
        ApplyTwoWorldAxes(shoulderL, baseShoulderL, fwd, 68f, right, leftArmPitch);
        ApplyWorldAxisRotation(elbowL, baseElbowL, right, -28f);

        // 3. Права рука (зі зброєю): опускаємо з T-pose вниз (обертання навколо forward на -58°)
        // та тримаємо зброю трохи попереду; при атаці — замах вгору (-105°) і удар вперед (+25°)
        float rightArmPitch = walking ? (-28f - stride * 14f) : (-30f + breathe * 2f);
        if (attackTimer > 0f)
        {
            attackTimer -= Time.deltaTime;
            float p = 1f - Mathf.Clamp01(attackTimer / 0.48f);
            rightArmPitch = p < 0.35f
                ? Mathf.Lerp(-30f, -125f, p / 0.35f)
                : Mathf.Lerp(-125f, 30f, (p - 0.35f) / 0.65f);
        }
        ApplyTwoWorldAxes(shoulderR, baseShoulderR, fwd, -58f, right, rightArmPitch);
        ApplyWorldAxisRotation(elbowR, baseElbowR, right, -32f);

        // 4. Ноги: строго вперед-назад навколо осі right у протифазі + згин коліна на задньому кроці!
        float leftLegAngle = -stride * 28f;
        float rightLegAngle = stride * 28f;
        ApplyWorldAxisRotation(upperLegL, baseUpperLegL, right, leftLegAngle);
        ApplyWorldAxisRotation(upperLegR, baseUpperLegR, right, rightLegAngle);

        float leftKneeBend = walking ? Mathf.Max(0f, stride) * 32f : 0f;
        float rightKneeBend = walking ? Mathf.Max(0f, -stride) * 32f : 0f;
        ApplyWorldAxisRotation(lowerLegL, baseLowerLegL, right, leftKneeBend);
        ApplyWorldAxisRotation(lowerLegR, baseLowerLegR, right, rightKneeBend);
    }
}
