using UnityEngine;

namespace WeaponLab
{
    public sealed partial class ActorAnimation
    {
        private void ApplyIdentityPose(EnemySkill skill, float unit, float charge, float dash, float recovery, float step)
        {
            if (skill == null) return;
            float facing = source.flipX ? -1 : 1;
            float progress = skill.VisualProgress;
            float lean = 0, lower = 0;
            switch (skill.archetype)
            {
                case EnemyArchetype.Patrol: lean = -release * 22; break;
                case EnemyArchetype.Cutter: lean = -movement * 9 - release * 24; break;
                case EnemyArchetype.Sentry: lower = charge * .018f; break;
                case EnemyArchetype.AcidCarrier: lean = -release * 12 + charge * 4; break;
                case EnemyArchetype.SplitShell: lower = movement * .025f; break;
                case EnemyArchetype.Bomber: lower = charge * progress * .10f; break;
                case EnemyArchetype.Charger: lean = -dash * 14 + recovery * Mathf.Sin(progress * Mathf.PI * 2) * 4; lower = charge * .07f + dash * .045f; break;
                case EnemyArchetype.Bastion: lower = charge * .035f; break;
                case EnemyArchetype.Engineer: lower = charge * .035f; break;
                case EnemyArchetype.Interdictor: lower = -Mathf.Sin(clock * 3.5f) * .018f; break;
                case EnemyArchetype.Courier: lean = -movement * 12; break;
                case EnemyArchetype.Breacher:
                    if (skill.VisualAction == EnemyVisualAction.Dash)
                    {
                        lean = -charge * progress * 5 - dash * 15 + recovery * Mathf.Sin(progress * Mathf.PI * 2) * 5;
                        lower = charge * progress * .055f + dash * .035f;
                    }
                    else if (skill.VisualAction == EnemyVisualAction.Slam)
                    {
                        lean = charge * progress * 7 - release * 25;
                        lower = -charge * progress * .025f + release * .22f;
                    }
                    break;
                case EnemyArchetype.Hive: lower = -Mathf.Sin(clock * 3) * .025f + release * .06f; break;
                case EnemyArchetype.Overseer:
                    lean = -dash * 13 + step * 1.5f;
                    lower = charge * .045f + release * .04f;
                    break;
                case EnemyArchetype.Drone: lower = Mathf.Abs(step) * -.025f; lean = -release * 20; break;
                case EnemyArchetype.Pod:
                    lower = skill.State == EnemySkillState.Starting ? Mathf.Sin(skill.BirthProgress * Mathf.PI) * .08f : 0;
                    break;
            }
            rig.localRotation *= Quaternion.Euler(0, 0, lean * facing);
            rig.localPosition += Vector3.down * lower * unit;
            if (skill.archetype == EnemyArchetype.Breacher && skill.VisualAction == EnemyVisualAction.Dash)
            {
                float frame = charge > 0 ? Mathf.Lerp(7, 30, progress) : dash > 0 ? Mathf.Lerp(31, 47, progress) : Mathf.Lerp(47, 60, progress);
                Vector4 pose = AcceptedBreacherPose.Sample(frame);
                rig.localRotation = Quaternion.Euler(0, 0, pose.x * facing);
                rig.localPosition = new Vector3(0, pose.y * unit, 0);
                rig.localScale = new Vector3(pose.z, pose.w, 1);
            }
        }

        private void ApplyIdentityPart(EnemySkill skill, ActorPartRole role, float side, int index, float step, float charge, float dash, float recovery, ref Vector3 offset, ref float angle)
        {
            if (skill == null) return;
            float progress = skill.VisualProgress;
            float impulse = release / .22f;
            switch (skill.archetype)
            {
                case EnemyArchetype.Patrol:
                    if (role == ActorPartRole.Arm) { offset.x += impulse * .055f; angle -= impulse * 18; }
                    break;
                case EnemyArchetype.Cutter:
                    if (role == ActorPartRole.Arm || role == ActorPartRole.Saw) { angle -= impulse * 55; offset.y += impulse * .035f; }
                    if (role == ActorPartRole.Drive) angle += step * side * 12;
                    break;
                case EnemyArchetype.AcidCarrier:
                    if (role == ActorPartRole.Pack) { angle += Mathf.Sin(clock * 5) * 3; offset.y -= charge * progress * .04f; }
                    if (role == ActorPartRole.Arm) angle -= charge * progress * 25 - impulse * 12;
                    break;
                case EnemyArchetype.SplitShell:
                    if (role == ActorPartRole.Drive) { angle += step * side * 9; offset.y -= .015f; }
                    break;
                case EnemyArchetype.Bomber:
                    if (role == ActorPartRole.Drive) angle += side * charge * progress * 18;
                    if (role == ActorPartRole.Lamp) offset.y += Mathf.Sin(clock * (5 + progress * charge * 35)) * .008f;
                    break;
                case EnemyArchetype.Charger:
                    if (role == ActorPartRole.Arm) { angle = -step * side * 2 - dash * side * 22; offset.y -= charge * .025f; }
                    break;
                case EnemyArchetype.Bastion:
                    if (role == ActorPartRole.Shell)
                    {
                        float open = skill.State == EnemySkillState.Warning ? Mathf.SmoothStep(0, 1, progress) : skill.DamageMultiplier >= 1 ? 1 : skill.State == EnemySkillState.Cooling ? Mathf.Clamp01(1 - progress * 8) : 0;
                        angle = side * open * 32; offset.x = side * open * .12f;
                    }
                    break;
                case EnemyArchetype.Engineer:
                    if (role == ActorPartRole.Arm) { angle = side * charge * 35 + Mathf.Sin(clock * 25) * charge * 4; offset.y -= charge * .075f; }
                    if (role == ActorPartRole.Drive) offset.x += side * charge * .03f;
                    break;
                case EnemyArchetype.Interdictor:
                    if (role == ActorPartRole.Coil) { angle = side * clock * 24; offset.x -= side * charge * progress * .04f; }
                    break;
                case EnemyArchetype.Courier:
                    if (role == ActorPartRole.Pack) { angle = Mathf.Sin(cycle + .8f) * movement * 16; offset.y += Mathf.Abs(step) * .03f; }
                    break;
                case EnemyArchetype.Breacher:
                    if (skill.VisualAction == EnemyVisualAction.Dash && (role == ActorPartRole.Arm || role == ActorPartRole.Drive))
                    {
                        float frame = charge > 0 ? Mathf.Lerp(7, 30, progress) : dash > 0 ? Mathf.Lerp(31, 47, progress) : Mathf.Lerp(47, 60, progress);
                        angle = AcceptedBreacherPose.PartAngle(frame, index);
                        offset = Vector3.zero;
                        break;
                    }
                    if (role == ActorPartRole.Arm)
                    {
                        if (skill.VisualAction == EnemyVisualAction.Slam) { angle = -side * charge * progress * 65 + side * impulse * 35; offset.y += charge * progress * .16f - impulse * .12f; }
                        else { angle = -side * dash * 24 + side * recovery * Mathf.Sin(progress * Mathf.PI) * 8; }
                    }
                    if (role == ActorPartRole.Drive) angle += Mathf.Sin(clock * 32) * dash * 3;
                    break;
                case EnemyArchetype.Hive:
                    if (role == ActorPartRole.Petal)
                    {
                        float sequential = Mathf.Clamp01(progress * 1.6f - index * .08f);
                        angle += side * (charge * sequential * 16 + impulse * 12);
                        offset += joints[index].normalized * (charge * sequential * .035f + impulse * .04f);
                        if (skill.Phase > 1) { offset += joints[index].normalized * .025f; angle += side * 6; }
                    }
                    if (role == ActorPartRole.Shell)
                    {
                        float open = skill.VisualAction == EnemyVisualAction.Summon ? charge * Mathf.SmoothStep(0, 1, progress) : 0;
                        angle = side * open * 35; offset.x = side * open * .045f;
                    }
                    break;
                case EnemyArchetype.Overseer:
                    if (role == ActorPartRole.Shell) { angle = skill.OverheatActive ? side * 28 : 0; offset.x = skill.OverheatActive ? side * .06f : 0; }
                    if (role == ActorPartRole.Pack) angle += charge * side * 12;
                    break;
                case EnemyArchetype.Drone:
                    if (role == ActorPartRole.Drive) { angle = step * side * 25; offset.y = Mathf.Abs(step) * .025f; }
                    break;
                case EnemyArchetype.Pod:
                    if (role == ActorPartRole.Shell) { angle = side * charge * progress * 35; offset.y += charge * progress * .07f; }
                    break;
            }
        }
    }
}
