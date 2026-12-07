using UnityEngine;

namespace WeaponLab
{
    public sealed partial class StageManager
    {
        [SerializeField] private TutorialGuide tutorial;
        private string tutorialId, tutorialRun, tutorialPhase, tutorialSession;
        private float tutorialTimeScale;
        private int tutorialBlockedThrough = -1;
        public bool TutorialOpen => tutorialId != null;
        public bool TutorialInputBlocked => TutorialOpen || Time.frameCount <= tutorialBlockedThrough;

        internal bool OpenTutorial(bool inShop, out string token)
        {
            token = null;
            if (!ownsControl || !isActiveAndEnabled || changing || releaseRequested || deathPending ||
                SettingsOpen || TutorialOpen || shop.IsBusy || health.IsDead ||
                (inShop ? State != RunStageState.Shop || !shop.IsOpen || !shop.IsVisible : State != RunStageState.Combat || StageNumber != 1)) return false;
            tutorialRun = RunId; tutorialPhase = PhaseId;
            tutorialSession = inShop ? shop.SessionId : null;
            tutorialTimeScale = Time.timeScale;
            tutorialId = token = NewIdentity();
            body.linearVelocity = Vector2.zero;
            Time.timeScale = 0;
            Notify();
            return true;
        }

        internal bool TutorialValid(string token) => token != null && token == tutorialId && ownsControl &&
            isActiveAndEnabled && RunId == tutorialRun && PhaseId == tutorialPhase && !health.IsDead &&
            (tutorialSession == null ? State == RunStageState.Combat : State == RunStageState.Shop && shop.IsOpen && shop.SessionId == tutorialSession);

        internal bool CloseTutorial(string token)
        {
            if (!TutorialValid(token)) return false;
            tutorialId = null;
            tutorialBlockedThrough = Time.frameCount + 1;
            Time.timeScale = tutorialTimeScale;
            lastCombatTime = Time.realtimeSinceStartupAsDouble;
            body.linearVelocity = Vector2.zero;
            Notify();
            return true;
        }

        // A stage transition owns the new time scale. An obsolete modal must never restore it.
        private void CancelTutorial()
        {
            tutorialId = null;
            tutorialBlockedThrough = Time.frameCount + 1;
            if (tutorial != null) tutorial.Invalidate();
        }
    }
}
