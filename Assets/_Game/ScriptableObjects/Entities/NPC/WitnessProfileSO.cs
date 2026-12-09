using Game.Core;
using Game.Dialogue;
using UnityEngine;

namespace Game.NPC
{
    /// <summary>
    /// Shared witness behaviour for non-hostile NPCs: how far they notice a <b>sneaking</b> player, how long they keep
    /// watching, and what they say. Referenced by <see cref="NPCEntity"/> assets — one profile (e.g.
    /// <c>WitnessProfile_Humanoid</c>) gives every humanoid the same base behaviour; tune one NPC by pointing it to
    /// another profile. Only used against stealth targets whose faction is not hostile to the NPC.
    /// Also covers <b>thefts</b>: the range at which the NPC notices the player stealing (standing or sneaking), the
    /// alert shouted when it starts chasing and the scold line said when it catches the thief.
    /// And <b>trespass</b> (owners of a <c>RestrictedArea</c>): the warning shouted when it spots the player inside and
    /// the scold line said when it catches them, and the line said when it keeps watch over them after the scold.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/NPC/Witness Profile", fileName = "WitnessProfile_")]
    public class WitnessProfileSO : ScriptableObject
    {
        private const string TAG = "[NPC]";

        [Tooltip("Sight range (m) against a SNEAKING non-hostile player. 0 = never reacts.")]
        [SerializeField] private float _witnessRange = 6f;
        [Tooltip("A watching witness keeps facing the player while closer than this (m). Never below WitnessRange.")]
        [SerializeField] private float _watchRange = 9f;
        [Tooltip("Lines said in a speech bubble when the player is spotted sneaking. Null = watches silently.")]
        [SerializeField] private BarkSetSO _barks;

        [Header("Theft")]
        [Tooltip("Range (m) at which the NPC notices a theft by a standing player; shortened by StealthConfigSO.sneakSightRangeMultiplier while sneaking. 0 = never notices thefts.")]
        [SerializeField] private float _theftSightRange = 10f;
        [Tooltip("Shouted in a speech bubble when the NPC starts chasing a thief. Null = chases silently.")]
        [SerializeField] private BarkSetSO _theftAlertBarks;
        [Tooltip("Forced-dialogue line said when the NPC catches a thief (any theft).")]
        [SerializeField] private BarkSetSO _theftScoldBarks;
        [Tooltip("Forced-dialogue line for item pickups. Null = falls back to _theftScoldBarks.")]
        [SerializeField] private BarkSetSO _itemTheftScoldBarks;

        [Header("Pickpocket")]
        [Tooltip("Speech bubble when this NPC catches the player with a hand in its pockets (spec-pickpocket-core). Null = falls back to _itemTheftScoldBarks, then _theftScoldBarks.")]
        [SerializeField] private BarkSetSO _pickpocketScoldBarks;

        [Header("Trespass")]
        [Tooltip("Warning shouted in a speech bubble when an owner spots the player inside its restricted area. Null = falls back to _theftAlertBarks.")]
        [SerializeField] private BarkSetSO _trespassAlertBarks;
        [Tooltip("Forced-dialogue line said when an owner catches a trespasser. Null = falls back to _theftScoldBarks.")]
        [SerializeField] private BarkSetSO _trespassScoldBarks;
        [Tooltip("Line shouted in a speech bubble when a chased trespasser leaves the area and the owner gives up. Null = gives up silently.")]
        [SerializeField] private BarkSetSO _trespassFledBarks;
        [Tooltip("Shouted in a speech bubble when an owner attacks a trespasser it already warned (repeat offence). Null = falls back to TrespassAlertBarks.")]
        [SerializeField] private BarkSetSO _trespassPunishBarks;
        [Tooltip("Said in a speech bubble when the owner that scolded a trespasser starts keeping watch over them (still inside the area after the scold). Null = watches silently.")]
        [SerializeField] private BarkSetSO _trespassWatchBarks;
        [Tooltip("Grumbled in a speech bubble when the player wakes this NPC from its sleep (noise or 'Wake'), outside a trespass. Null = wakes silently.")]
        [SerializeField] private BarkSetSO _wokenBarks;

        public float WitnessRange => _witnessRange;
        public float WatchRange => ResolveWatchRange(_witnessRange, _watchRange);
        public BarkSetSO Barks => _barks;
        public float TheftSightRange => _theftSightRange;
        public BarkSetSO TheftAlertBarks => _theftAlertBarks;
        public BarkSetSO TheftScoldBarks => _theftScoldBarks;
        public BarkSetSO ItemTheftScoldBarks => _itemTheftScoldBarks;
        public BarkSetSO PickpocketScoldBarks =>
            _pickpocketScoldBarks != null ? _pickpocketScoldBarks : _itemTheftScoldBarks != null ? _itemTheftScoldBarks : _theftScoldBarks;
        public BarkSetSO TrespassAlertBarks => _trespassAlertBarks != null ? _trespassAlertBarks : _theftAlertBarks;
        public BarkSetSO TrespassScoldBarks => _trespassScoldBarks != null ? _trespassScoldBarks : _theftScoldBarks;
        public BarkSetSO TrespassFledBarks => _trespassFledBarks;
        public BarkSetSO TrespassPunishBarks => _trespassPunishBarks != null ? _trespassPunishBarks : TrespassAlertBarks;
        public BarkSetSO TrespassWatchBarks => _trespassWatchBarks;
        public BarkSetSO WokenBarks => _wokenBarks;

        /// <summary>Watch range, never below the witness range (otherwise a witness would stop watching at once).</summary>
        public static float ResolveWatchRange(float witnessRange, float watchRange) =>
            Mathf.Max(Mathf.Max(0f, witnessRange), watchRange);

        /// <summary>True when <paramref name="profile"/> is assigned and has a positive range.</summary>
        public static bool IsEnabled(WitnessProfileSO profile) => profile != null && profile.WitnessRange > 0f;

#if UNITY_EDITOR
        private void OnValidate()
        {
            _witnessRange = Mathf.Max(0f, _witnessRange);
            _theftSightRange = Mathf.Max(0f, _theftSightRange);
            if (_watchRange < _witnessRange)
            {
                GameLog.Warn(TAG, $"'{name}': _watchRange ({_watchRange}) must be >= _witnessRange ({_witnessRange}) — clamped.");
                _watchRange = _witnessRange;
            }
        }
#endif
    }
}
