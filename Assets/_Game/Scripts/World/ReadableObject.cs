using System;
using System.Collections.Generic;
using Game.AI;
using Game.Core;
using Game.Dialogue;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Something the player reads (a ledger, a notice): E opens the dialogue window with no speaker, on the first of <c>_pages</c> whose facts
    /// are all true. The text and the answers are ordinary dialogue nodes, so an answer sets facts like any other; an answer with no next node
    /// puts the thing down. Nobody speaks, so a page can't use answers gated by a memory: write one page per case instead. Needs its own collider
    /// on the Interactable layer.
    /// </summary>
    public class ReadableObject : MonoBehaviour, IInteractable
    {
        private const string TAG = "[Readable]";

        [Serializable]
        private struct Page
        {
            [Tooltip("All of them must be true. Empty = always.")]
            public Fact[] onlyIf;
            public StartDialogueNode topic;
        }

        [Tooltip("Shown where the speaker's name goes.")]
        [SerializeField] private string _title = "Book";
        [SerializeField] private string _interactPrompt = "Read";
        [Tooltip("The first one allowed opens: the most particular first, the everyday one last.")]
        [SerializeField] private List<Page> _pages = new List<Page>();
        [Tooltip("Raised: OnNPCDialogueRequested.")]
        [SerializeField] private GameEventSO_NPCDialogueRequest _onDialogueRequested;

        public string InteractPrompt => _interactPrompt;
        public string NameTag => _title;
        public bool CanInteract => _onDialogueRequested != null && Current() != null;

        private void Awake()
        {
            if (_onDialogueRequested == null) GameLog.Error(TAG, $"{name}: needs _onDialogueRequested, it can't be read");
            if (_pages.Count == 0) GameLog.Error(TAG, $"{name}: no page");
        }

        public void Interact()
        {
            StartDialogueNode topic = Current();
            if (topic == null || _onDialogueRequested == null) return;
            _onDialogueRequested.Raise(new NPCDialogueRequestData { npcName = _title, forcedStartNode = topic });
        }

        /// <summary>The page the player would read now, or null.</summary>
        public StartDialogueNode Current()
        {
            WorldStateManager world = WorldStateManager.Instance;
            foreach (Page page in _pages)
                if (page.topic != null && Allowed(page.onlyIf, world)) return page.topic;
            return null;
        }

        private static bool Allowed(Fact[] facts, WorldStateManager world)
        {
            if (facts == null) return true;
            foreach (Fact fact in facts)
                if (fact == null || world == null || !world.GetFact(fact)) return false;   // an empty slot never opens a page
            return true;
        }
    }
}
