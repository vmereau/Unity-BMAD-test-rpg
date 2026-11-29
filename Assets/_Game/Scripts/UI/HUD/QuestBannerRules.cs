using System.Collections.Generic;
using UnityEngine;

namespace Game.UI
{
    public enum QuestBannerKind { Started, Completed, Failed }

    /// <summary>One queued quest banner: what happened to which quest.</summary>
    public readonly struct QuestBannerEntry
    {
        public readonly QuestBannerKind Kind;
        public readonly Object Quest;

        public QuestBannerEntry(QuestBannerKind kind, Object quest)
        {
            Kind = kind;
            Quest = quest;
        }

        public bool SameAs(in QuestBannerEntry other) => Kind == other.Kind && Quest == other.Quest;
    }

    /// <summary>Banner look at one moment of its show.</summary>
    public struct QuestBannerFrame
    {
        public float Alpha;
        public float TitleScale;
        public float DividerWidth; // 0–1 fraction of the divider's full width
        public bool Done;
    }

    /// <summary>
    /// Pure rules of the quest banner (spec-quest-banner): label text, title fallback, queue dedup and the
    /// fade-in / hold / fade-out animation. Driven by <see cref="QuestBannerUI"/>.
    /// </summary>
    public static class QuestBannerRules
    {
        public const float FadeInSeconds = 0.45f;
        public const float HoldSeconds = 4f;
        public const float FadeOutSeconds = 0.8f;
        public const float GapSeconds = 0.3f;
        public const float TitleStartScale = 1.06f;
        /// <summary>Longest frame step the animation takes (unscaled delta is not capped by Unity).</summary>
        public const float MaxFrameSeconds = 0.1f;
        /// <summary>Queued banners kept at most; a burst past it drops the oldest (stale) ones.</summary>
        public const int MaxQueued = 4;

        public static float TotalSeconds => FadeInSeconds + HoldSeconds + FadeOutSeconds;

        public static string Label(QuestBannerKind kind)
        {
            switch (kind)
            {
                case QuestBannerKind.Completed: return "QUEST COMPLETED";
                case QuestBannerKind.Failed: return "QUEST FAILED";
                default: return "QUEST STARTED";
            }
        }

        /// <summary>The quest title, else its id, else empty (label only).</summary>
        public static string DisplayTitle(string title, string questId)
        {
            if (!string.IsNullOrWhiteSpace(title)) return title.Trim();
            if (!string.IsNullOrWhiteSpace(questId)) return questId.Trim();
            return string.Empty;
        }

        /// <summary>
        /// Adds <paramref name="entry"/> unless the same (kind, quest) is showing or already queued. When the queue
        /// already holds <see cref="MaxQueued"/> entries the oldest is dropped. Returns true when it was added.
        /// </summary>
        public static bool TryEnqueue(List<QuestBannerEntry> queue, in QuestBannerEntry entry, bool hasShowing,
            in QuestBannerEntry showing)
        {
            if (entry.Quest == null) return false;
            if (hasShowing && showing.SameAs(entry)) return false;
            for (int i = 0; i < queue.Count; i++)
                if (queue[i].SameAs(entry)) return false;
            while (queue.Count >= MaxQueued) queue.RemoveAt(0);
            queue.Add(entry);
            return true;
        }

        /// <summary>Banner state <paramref name="elapsed"/> seconds (unscaled) after it started showing.</summary>
        public static QuestBannerFrame Evaluate(float elapsed)
        {
            var f = new QuestBannerFrame { TitleScale = 1f, DividerWidth = 1f };
            if (elapsed < 0f) elapsed = 0f;

            if (elapsed < FadeInSeconds)
            {
                float t = elapsed / FadeInSeconds;
                float eased = 1f - (1f - t) * (1f - t); // ease-out
                f.Alpha = t;
                f.TitleScale = Mathf.Lerp(TitleStartScale, 1f, eased);
                f.DividerWidth = eased;
                return f;
            }

            float afterHold = elapsed - FadeInSeconds - HoldSeconds;
            if (afterHold < 0f)
            {
                f.Alpha = 1f;
                return f;
            }

            if (afterHold < FadeOutSeconds)
            {
                f.Alpha = 1f - afterHold / FadeOutSeconds;
                return f;
            }

            f.Alpha = 0f;
            f.Done = true;
            return f;
        }
    }
}
