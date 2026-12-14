using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.DevTools
{
    /// <summary>
    /// The JSON snapshot saved with each playtest note (<c>note-NNN.json</c>, written with <c>JsonUtility</c>).
    /// Read by the <c>perso:playtest-triage</c> command — rename a field there too. JsonUtility writes null strings as
    /// <c>""</c>: an empty string means none.
    /// </summary>
    [Serializable]
    public class PlaytestNoteContext
    {
        public int note;
        public string realTime;          // local ISO 8601, at the first press
        public float playSeconds;        // Time.realtimeSinceStartup at the first press
        public List<string> scenes = new();
        public bool hasPlayer;
        public Vector3 playerPosition;
        public float playerYaw;
        public bool hasCamera;
        public Vector3 cameraPosition;
        public Vector3 cameraForward;
        public string gameTime;          // "Day 4, 06:00", empty without a GameClock
        public List<PlaytestQuestEntry> activeQuests = new();
        public string focusPrompt;       // what the interaction prompt offers ("Talk", "Open"…)
        public string focusObject;       // the focused object's name
        public string dialogueNpc;       // the NPC in an open dialogue
        public bool menuOpen;            // the game menu (inventory / journal / map… tabs)
        public bool cursorUnlocked;      // any UI that frees the cursor
        public List<PlaytestLogEntry> recentLogs = new();
        public float audioSeconds;       // 0 = no clip (double tap, no microphone) or still recording
        public float audioPeak;          // highest sample level, 0–1; near 0 = the microphone delivered silence
        public string micDevice;         // "system default"; empty without a microphone
        public List<string> contextErrors = new(); // lookups that threw (their fields are empty)
    }

    [Serializable]
    public class PlaytestQuestEntry
    {
        public string id;
        public string title;
        public int stepsDone;
        public int stepsTotal;
    }

    [Serializable]
    public class PlaytestLogEntry
    {
        public string at;                // local HH:mm:ss when logged (the log callback may run off the main thread)
        public string type;              // Warning / Error / Exception / Assert
        public string message;           // first line only
    }
}
