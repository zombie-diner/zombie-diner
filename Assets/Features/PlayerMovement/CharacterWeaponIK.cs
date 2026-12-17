using UnityEngine;

// Lives on the same GameObject as the Humanoid Animator so Unity invokes OnAnimatorIK.
// Independent left/right hand IK: supports two-handed guns (both hands) or carrying food
// overhead in the left hand while aiming/shooting the pistol one-handed with the right.
[RequireComponent(typeof(Animator))]
public class CharacterWeaponIK : MonoBehaviour
{
    public Transform RightHandTarget;
    [Range(0f, 1f)] public float RightHandWeight;
    public bool RightHandMatchRotation = true;

    public Transform LeftHandTarget;
    [Range(0f, 1f)] public float LeftHandWeight;
    public bool LeftHandMatchRotation = true;
    public Vector3 LeftHandOffset;
    public float LeftHandMaxReach;

    [Header("Elbow Hints")]
    [SerializeField] private Transform rightElbowHint;
    [SerializeField] private Transform leftElbowHint;
    [SerializeField, Range(0f, 1f)] private float elbowHintWeight = 1f;

    public bool StabilizeYaw;

    private Animator animator;
    private Transform spine;
    private Transform leftUpperArm;
    private Transform rightUpperArm;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (animator != null && animator.isHuman)
        {
            spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        }
    }

    private void LateUpdate()
    {
        if (!StabilizeYaw || spine == null || leftUpperArm == null || rightUpperArm == null) return;

        // Cancel only the horizontal yaw twist from jogging hips so shoulders & gun stay pointed straight ahead
        Vector3 shoulderRight = Vector3.ProjectOnPlane(rightUpperArm.position - leftUpperArm.position, Vector3.up);
        if (shoulderRight.sqrMagnitude < 0.0001f) return;

        float yawError = Vector3.SignedAngle(shoulderRight.normalized, transform.right, Vector3.up);
        spine.rotation = Quaternion.AngleAxis(yawError, Vector3.up) * spine.rotation;
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (animator == null) return;

        ApplyGoal(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, RightHandTarget, rightElbowHint,
            RightHandWeight, RightHandMatchRotation, Vector3.zero, 0f, null);
        ApplyGoal(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, LeftHandTarget, leftElbowHint,
            LeftHandWeight, LeftHandMatchRotation, LeftHandOffset, LeftHandMaxReach, leftUpperArm);
    }

    private void ApplyGoal(AvatarIKGoal goal, AvatarIKHint hintGoal, Transform target, Transform hint,
        float weight, bool matchRotation, Vector3 worldOffset, float maxReach, Transform shoulder)
    {
        if (target == null || weight <= 0.001f)
        {
            animator.SetIKPositionWeight(goal, 0f);
            animator.SetIKRotationWeight(goal, 0f);
            animator.SetIKHintPositionWeight(hintGoal, 0f);
            return;
        }

        Vector3 pos = target.position + worldOffset;
        if (maxReach > 0f && shoulder != null)
        {
            Vector3 toTarget = pos - shoulder.position;
            if (toTarget.magnitude > maxReach)
            {
                pos = shoulder.position + toTarget.normalized * maxReach;
            }
        }

        animator.SetIKPositionWeight(goal, weight);
        animator.SetIKPosition(goal, pos);
        animator.SetIKRotationWeight(goal, matchRotation ? weight : 0f);
        if (matchRotation) animator.SetIKRotation(goal, target.rotation);

        if (hint != null && elbowHintWeight > 0.001f)
        {
            animator.SetIKHintPositionWeight(hintGoal, weight * elbowHintWeight);
            animator.SetIKHintPosition(hintGoal, hint.position);
        }
        else
        {
            animator.SetIKHintPositionWeight(hintGoal, 0f);
        }
    }
}
