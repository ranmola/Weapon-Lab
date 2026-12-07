using UnityEngine;
namespace WeaponLab
{
    public sealed class BuffCompanion : MonoBehaviour
    {
        private BuffRuntime owner;
        private string run, phase;
        private bool blade;
        private int index;
        private float nextShot;
        public void Initialize(BuffRuntime source, bool orbital, int number)
        {
            owner = source; run = source.Stage.RunId; blade = orbital; index = number;
        }
        private void LateUpdate()
        {
            if (owner == null || owner.Stage == null || !owner.isActiveAndEnabled || owner.Stage.RunId != run ||
                owner.Stage.State == RunStageState.Preparing || owner.Stage.State == RunStageState.Failed || owner.Stage.State == RunStageState.Victory)
            { Destroy(gameObject); return; }
            if (Time.timeScale <= 0) return;
            var tuning = owner.Tuning;
            if (blade)
            {
                float angle = owner.BladeAngle * Mathf.Deg2Rad;
                transform.position = owner.Body.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * tuning.bladeRadius;
                transform.rotation = Quaternion.Euler(0, 0, owner.BladeAngle);
                owner.BladeContact(transform.position);
                return;
            }
            Vector2 anchor = owner.Body.position + new Vector2(index == 0 ? -1 : 1, 1.1f);
            transform.position = Vector2.Lerp(transform.position, anchor, 1 - Mathf.Exp(-10 * Time.deltaTime));
            if (!owner.IsCombat) return;
            if (phase != owner.Stage.PhaseId) { phase = owner.Stage.PhaseId; nextShot = Time.time + tuning.droneInterval; }
            if (Time.time < nextShot) return;
            var target = owner.FindTarget(transform.position, tuning.droneRange);
            if (target == null) return;
            nextShot = Time.time + tuning.droneInterval;
            Vector2 direction = target.GetComponent<Rigidbody2D>().position - (Vector2)transform.position;
            GetComponent<SpriteRenderer>().flipX = direction.x < 0;
            owner.SpawnAuxiliary(transform.position, direction, owner.GetComponent<PlayerAutoWeapon>().Damage * .5);
            CombatPresentation.BuffPulse(this, Color.cyan, transform.position, .15f, .1f);
        }
    }
}
