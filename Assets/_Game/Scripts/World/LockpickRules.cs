namespace Game.World
{
    public enum LockpickResult
    {
        Success,
        Key,
        MissingSkill,
        MissingLockpick,
        MissingKey
    }

    /// <summary>
    /// Static, pure. The single lockpicking rule shared by DoorSystem and ContainerSystem:
    /// a locked Lockable needs the required skill AND at least one lockpick. The skill is checked
    /// first, so a player missing both only hears about the skill. Holding the lock's key beats both:
    /// Key opens with no skill and nothing consumed.
    /// </summary>
    public static class LockpickRules
    {
        public const string MissingSkillMessage = "You lack the skill to pick this lock";
        public const string MissingLockpickMessage = "You need a lockpick";
        public const string MissingKeyMessage = "This lock can't be picked. You need its key";
        public const string BarredMessage = "It is barred from the inside";

        /// <summary>As below, for a lock that may open with its key only (<see cref="Lockable.IsKeyOnly"/>).</summary>
        public static LockpickResult Evaluate(bool hasKey, bool isKeyOnly, bool hasSkill, int lockpickCount) =>
            isKeyOnly && !hasKey ? LockpickResult.MissingKey : Evaluate(hasKey, hasSkill, lockpickCount);

        public static LockpickResult Evaluate(bool hasKey, bool hasSkill, int lockpickCount)
        {
            if (hasKey) return LockpickResult.Key;
            return Evaluate(hasSkill, lockpickCount);
        }

        public static LockpickResult Evaluate(bool hasSkill, int lockpickCount)
        {
            if (!hasSkill) return LockpickResult.MissingSkill;
            if (lockpickCount < 1) return LockpickResult.MissingLockpick;
            return LockpickResult.Success;
        }

        /// <summary>Toast text for a failed attempt; null for Success / Key.</summary>
        public static string FailureMessage(LockpickResult result)
        {
            switch (result)
            {
                case LockpickResult.MissingSkill: return MissingSkillMessage;
                case LockpickResult.MissingLockpick: return MissingLockpickMessage;
                case LockpickResult.MissingKey: return MissingKeyMessage;
                default: return null;
            }
        }
    }
}
