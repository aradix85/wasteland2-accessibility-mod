using System.Collections;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace Wasteland2AccessibilityMod.Core
{
    using Bubble = BubbleTextManager.BubbleTextInfo;

    /// <summary>
    /// Reads the lines of a conversation in the order they come, a voiced one after its voice. The game
    /// often shows two or three lines a frame apart behind one key press, so they wait for each other:
    /// the newest alone would lose the others.
    /// </summary>
    public static class ConversationReader
    {
        private const float LongestWaitSeconds = 30f;
        private const float SecondsBetweenLooks = 0.2f;
        private const float PauseAfterVoiceSeconds = 0.3f;
        private const float SameLineSeconds = 0.5f;

        // Many lines name a voice that never plays, and without voice files none does. The game starts a
        // real one in the frame the line appears, so after this long the line is read without it.
        private const float VoiceStartSeconds = 0.6f;

        private class Line
        {
            public string Text;
            public bool Voiced;
            public bool AfterVoice;
            public bool AsksForKey;
        }

        private static readonly Queue<Line> Waiting = new Queue<Line>();
        private static bool reading;
        private static int cancelled;
        private static string lastText;
        private static float lastTime;

        /// <summary>A line as it appears; <paramref name="bubble"/> is null for a remark of the game itself.</summary>
        public static void Add(string text, Bubble bubble)
        {
            if (text == lastText && Time.time - lastTime < SameLineSeconds) return;
            lastText = text;
            lastTime = Time.time;

            bool description = bubble != null && VoiceoverHelper.IsDescription(bubble);
            bool voiced = bubble != null && VoiceoverHelper.HasVoice(bubble);
            // The voice that is to come waits behind this description, so the description cannot wait for it.
            bool asksForKey = description && bubble.hasClickToContinue;
            Waiting.Enqueue(new Line
            {
                Text = text,
                Voiced = voiced,
                AsksForKey = asksForKey,
                AfterVoice = !asksForKey && (voiced || (description && VoiceIsNear()))
            });

            if (!reading) MelonCoroutines.Start(Read());
        }

        /// <summary>The player went on: what was still waiting is no longer said.</summary>
        public static void Cancel()
        {
            cancelled++;
            Waiting.Clear();
        }

        private static bool VoiceIsNear()
        {
            return VoiceoverHelper.IsVoiceoverPlaying() || VoiceoverHelper.HasPendingOrActiveVoicedAudio();
        }

        private static IEnumerator Read()
        {
            reading = true;
            try
            {
                while (Waiting.Count > 0)
                {
                    Line line = Waiting.Dequeue();
                    int before = cancelled;
                    if (line.AfterVoice)
                    {
                        float waited = 0f;
                        float silent = 0f;
                        while (waited < LongestWaitSeconds && before == cancelled && VoiceIsNear() &&
                               silent < VoiceStartSeconds)
                        {
                            yield return new WaitForSeconds(SecondsBetweenLooks);
                            waited += SecondsBetweenLooks;
                            silent = VoiceoverHelper.IsVoiceoverPlaying() ? 0f : silent + SecondsBetweenLooks;
                        }
                        if (before == cancelled) yield return new WaitForSeconds(PauseAfterVoiceSeconds);
                    }
                    if (before == cancelled) Say(line);
                }
            }
            finally
            {
                reading = false;
            }
        }

        private static void Say(Line line)
        {
            ScreenReaderManager.SpeakDirect(line.Text, false);

            bool waitsOnDescription = !line.Voiced && Drama.isConversationOn && !Drama.isCutsceneOn &&
                VoiceoverHelper.HasActiveDescriptionBubbles();
            if (line.AsksForKey || waitsOnDescription)
                ScreenReaderManager.SpeakDirect("Press Enter to continue", false);
        }
    }
}
