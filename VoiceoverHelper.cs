using System;
using System.Collections;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod
{
    using Bubble = BubbleTextManager.BubbleTextInfo;

    /// <summary>What the game shows and plays of conversations, so that speech does not talk through it.</summary>
    public static class VoiceoverHelper
    {
        private static readonly PrivateField<BubbleTextManager, List<Bubble>> BubbleTexts =
            new PrivateField<BubbleTextManager, List<Bubble>>("bubbleTextInfos");

        /// <summary>The texts on screen and those still waiting behind them.</summary>
        internal static List<Bubble> Bubbles
        {
            get
            {
                List<Bubble> shown = MonoBehaviourSingleton<BubbleTextManager>.HasInstance()
                    ? BubbleTexts.Get(MonoBehaviourSingleton<BubbleTextManager>.GetInstance())
                    : null;
                return shown ?? new List<Bubble>();
            }
        }

        /// <summary>
        /// Its voice sounds right now. One still to come does not count: it may wait many seconds behind
        /// others of the same speaker, and nothing would be said all that time.
        /// </summary>
        internal static bool IsPlaying(Bubble bubble)
        {
            AudioObject audio = bubble.audioRef == null ? null : bubble.audioRef.Get();
            return audio != null && audio.IsPlaying();
        }

        /// <summary>It names a voice the game knows. Whether that voice ever plays is another matter.</summary>
        internal static bool HasVoice(Bubble bubble)
        {
            return !string.IsNullOrEmpty(bubble.audioName) && bubble.audioName != "__" &&
                AudioManager.IsValidAudioID(bubble.audioName);
        }

        /// <summary>It describes someone or something in a conversation; nobody says it.</summary>
        internal static bool IsDescription(Bubble bubble)
        {
            return bubble.textKind == BubbleTextKind.DescConversation ||
                bubble.textKind == BubbleTextKind.DescPercConversation;
        }

        public static bool IsVoiceoverPlaying()
        {
            return Bubbles.Exists(IsPlaying);
        }

        /// <summary>A voiced line of a conversation that sounds or is still to come.</summary>
        public static bool HasPendingOrActiveVoicedAudio()
        {
            return Bubbles.Exists(bubble =>
                bubble.textKind == BubbleTextKind.AudioConversation && HasVoice(bubble));
        }

        /// <summary>
        /// A description is shown. Next to a voiced line it means that the text just added is the
        /// description, to be read at once, and not the subtitle of the voice to come.
        /// </summary>
        public static bool HasActiveDescriptionBubbles()
        {
            return Bubbles.Exists(IsDescription);
        }

        /// <summary>
        /// Someone calls out something. Scenes use this for talk among several people inside a
        /// conversation, which then waits without asking for a key, as it also does while loading.
        /// </summary>
        public static bool HasActiveBarkBubbles()
        {
            return Bubbles.Exists(bubble => bubble.isBarkText && bubble.textKind != BubbleTextKind.Label);
        }

        private static float RemainingTime()
        {
            float longest = 0f;
            foreach (Bubble bubble in Bubbles)
                longest = Math.Max(longest, bubble.AudioClipTime() - bubble.AudioTimeElapsed());
            return longest;
        }

        /// <summary>Queues a text for when the voice is done.</summary>
        public static void SpeakWithVoiceoverDelay(string text, float additionalDelay)
        {
            float delay = RemainingTime() + additionalDelay;
            if (delay > 0.1f) MelonCoroutines.Start(DelayedSpeak(text, delay));
            else ScreenReaderManager.Speak(text);
        }

        private static IEnumerator DelayedSpeak(string text, float delay)
        {
            yield return new WaitForSeconds(delay);
            ScreenReaderManager.Speak(text);
        }
    }
}
