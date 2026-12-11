using System;
using Game.Core;
using UnityEngine;

namespace Game.Factions
{
    /// <summary>
    /// A bool a story fact can change at runtime: <see cref="BaseValue"/>, or <see cref="ValueWhenFactTrue"/> while
    /// <see cref="Fact"/> is true. Read live (nothing cached), so setting the fact flips the switch at once.
    /// Stored as "fact turns it off" so a zero-filled entry (a list element added in the Inspector) means "the fact
    /// turns the switch on" — the common case.
    /// </summary>
    [Serializable]
    public class FactSwitch
    {
        [Tooltip("Value with no fact, or while the fact is false.")]
        [SerializeField] private bool _baseValue;
        [Tooltip("Optional story fact. While it is true the switch is on (or off when 'Fact Turns Off' is ticked).")]
        [SerializeField] private Fact _fact;
        [Tooltip("Ticked: the switch is OFF while the fact is true. Unticked: ON while the fact is true.")]
        [SerializeField] private bool _factTurnsOff;

        public bool BaseValue => _baseValue;
        public Fact Fact => _fact;
        public bool ValueWhenFactTrue => !_factTurnsOff;

        /// <summary>True when a fact is set but can't change the value (its value equals the base value).</summary>
        public bool FactHasNoEffect => _fact != null && ValueWhenFactTrue == _baseValue;

        public FactSwitch() { }

        public FactSwitch(bool baseValue, Fact fact = null, bool valueWhenFactTrue = true)
        {
            _baseValue = baseValue;
            _fact = fact;
            _factTurnsOff = !valueWhenFactTrue;
        }

        /// <summary>The switch now. <paramref name="readFact"/> null, or no fact → the base value.</summary>
        public bool Evaluate(Func<Fact, bool> readFact)
        {
            if (_fact == null || readFact == null) return _baseValue;
            return readFact(_fact) ? ValueWhenFactTrue : _baseValue;
        }
    }
}
