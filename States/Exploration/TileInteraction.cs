using System;
using System.Collections.Generic;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Patches;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>What a ranger does with the tile under the exploration cursor: use, examine, apply an item or a skill.</summary>
    public class TileInteraction
    {
        private readonly TileContents contents;
        private readonly ChoiceMenu choices;
        private readonly PartyInfoPanel partyInfo;

        public TileInteraction(TileContents contents, ChoiceMenu choices, PartyInfoPanel partyInfo)
        {
            this.contents = contents;
            this.choices = choices;
            this.partyInfo = partyInfo;
        }

        /// <summary>Enter without anything in hand: a ranger's details, an object's options, or a choice between them.</summary>
        /// <param name="chosen">What the scanner stands on, which then needs no choice; null without it.</param>
        public void Open(InteractableNexus chosen)
        {
            if (chosen != null && !chosen.isPC)
            {
                OpenOptions(chosen);
                return;
            }

            List<PC> pcs = contents.FindPCs();
            List<InteractableNexus> objects = contents.FindInteractables();

            if (pcs.Count + objects.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt(ExplorationTexts.NothingToInteractWith);
            }
            else if (pcs.Count == 1 && objects.Count == 0)
            {
                partyInfo.Open(pcs[0], ObjectNames.OfMob(pcs[0]));
            }
            else if (pcs.Count == 0 && objects.Count == 1)
            {
                OpenOptions(objects[0]);
            }
            else
            {
                choices.Clear();
                foreach (PC pc in pcs)
                {
                    PC ranger = pc;
                    string name = ObjectNames.OfMob(pc);
                    choices.Add(ExplorationTexts.PartyMember(name), () => partyInfo.Open(ranger, name));
                }

                foreach (InteractableNexus nexus in objects)
                {
                    InteractableNexus target = nexus;
                    choices.Add(ObjectNames.Of(nexus), () => OpenOptions(target));
                }

                choices.Open(ExplorationTexts.CountCount2ThingsOnTile(choices.Count, pcs.Count, choices.Current));
            }
        }

        /// <summary>Lists what can be done with an object. One possibility is done at once.</summary>
        private void OpenOptions(InteractableNexus target)
        {
            string name = ObjectNames.Of(target);
            choices.Clear();
            AddInteractions(target);
            AddMatchingItem(target);

            if ((target.drama != null && CanExamine(target.drama)) ||
                (choices.Count == 0 && HasPlainDescription(target)))
                choices.Add(CommonTexts.Examine, () => Examine(target));

            if (choices.Count == 0)
                Interact(target, null);
            else if (choices.Count == 1)
                choices.ChooseCurrent();
            else
                choices.Open(ExplorationTexts.NameCurrentCountOptions(name, choices.Current, choices.Count));
        }

        private void AddInteractions(InteractableNexus target)
        {
            // Looked at first, as the mouse would: until then a lock or a trap is not part of it.
            var looked = target.drama as InteractableObject;
            if (looked != null && !looked.HasBeenProdded()) looked.ProdIt();

            Dictionary<string, int> interactions = target.drama == null ? null : target.drama.GetAllowedInteractions();
            if (interactions == null) return;

            int poked;
            if (interactions.TryGetValue("Poked", out poked) && poked == 1)
                choices.Add(ExplorationTexts.Interact, () => Interact(target, null));

            // 1 is possible, 0 failed or used up, -1 not for this object, or for a trap nobody noticed.
            foreach (var interaction in interactions)
            {
                if (interaction.Key == "Poked" || interaction.Value != 1) continue;
                string asi = interaction.Key;
                choices.Add(SkillNames.Of(asi), () => Interact(target, asi));
            }
        }

        /// <summary>Offers the first item someone carries that the object is waiting for, such as a shovel.</summary>
        private void AddMatchingItem(InteractableNexus target)
        {
            foreach (var acceptor in target.gameObject.GetComponentsInChildren<ItemAcceptingObject>())
            {
                if (!acceptor.enabled || acceptor.desiredItemTemplate == null) continue;

                foreach (PC member in MonoBehaviourSingleton<Game>.GetInstance().party)
                {
                    if (!member.IsConscious) continue;
                    ItemInstance item = member.inventory.inventory.GetInstanceOfTemplate(acceptor.desiredItemTemplate);
                    if (item == null) continue;

                    choices.Add(ExplorationTexts.Use(UITextExtractor.CleanText(
                            Language.Localize(item.template.displayName, false, false, string.Empty))),
                        () => UseMatchingItem(target));
                    return;
                }
            }
        }

        private void UseMatchingItem(InteractableNexus target)
        {
            PC pc = Prepare(target);
            if (pc == null) return;
            if (!ExplorationState.TryUseItemOnObject(target, MonoBehaviourSingleton<InputManager>.GetInstance(), pc))
                Interact(target, null);
        }

        /// <summary>
        /// Tells the game what is being looked at, as the mouse passing over it would: until then a
        /// locked container reports its skills as unknown. Returns the ranger who acts, or null.
        /// </summary>
        private static PC Prepare(InteractableNexus target)
        {
            PC pc = Rangers.Selected();
            if (pc == null)
            {
                ScreenReaderManager.SpeakInterrupt(ExplorationTexts.NoPartyLeader);
                return null;
            }

            MonoBehaviourSingleton<InputManager>.GetInstance().selectedInteractable = target;
            var interactable = target.drama as InteractableObject;
            if (interactable != null && !interactable.HasBeenProdded()) interactable.ProdIt();
            return pc;
        }

        /// <param name="asi">The skill to use, or null to just use the object.</param>
        private static void Interact(InteractableNexus target, string asi)
        {
            PC pc = Prepare(target);
            if (pc == null || target.drama == null) return;

            // An object that only waits for an item shows no interaction of its own. One that has both,
            // like the flipped tortoise that can be buried or turned over, must not get the item unasked.
            if (!target.drama.InteractionAllowed() &&
                ExplorationState.TryUseItemOnObject(target, MonoBehaviourSingleton<InputManager>.GetInstance(), pc))
                return;

            string name = ObjectNames.Of(target);
            if (asi != null) UseASIManager.SetActiveASIName(asi);
            ScreenReaderManager.SpeakInterrupt(
                asi == null
                    ? ExplorationTexts.InteractingWith(name)
                    : ExplorationTexts.UsingThingOnName(SkillNames.Of(asi), name));

            if (target.drama.bInstigateBlocked)
            {
                ScreenReaderManager.SpeakInterrupt(ExplorationTexts.CannotInteractWith(name));
                if (asi != null) UseASIManager.SetActiveASIName(null);
                return;
            }

            // The ranger walks there and does it.
            Drama.CheckInstigate(target.drama, pc, false);
        }

        // ---------- examining

        public void ExamineFirst()
        {
            foreach (InteractableNexus nexus in contents.FindInteractables())
            {
                if ((nexus.drama != null && CanExamine(nexus.drama)) ||
                    (nexus.drama == null && HasPlainDescription(nexus)))
                {
                    int before = HUD_Controller_QueueTextDescription_Patch.AnnouncedCount;
                    Examine(nexus);
                    // An object without a script has a description only when the game knows its name.
                    if (nexus.drama == null && HUD_Controller_QueueTextDescription_Patch.AnnouncedCount == before)
                        ScreenReaderManager.Speak(CommonTexts.NoDescriptionAvailable);
                    return;
                }
            }

            foreach (Mob mob in contents.FindMobs())
            {
                Drama drama = mob is NPC ? mob.GetComponent<Drama>() : null;
                if (drama == null || !Drama.ExamineDrama(drama, Rangers.Selected(), dontExecute: true)) continue;

                ScreenReaderManager.SpeakInterrupt(ExplorationTexts.Examining(ObjectNames.OfMob(mob)));
                Drama.ExamineDrama(drama, Rangers.Selected(), dontExecute: false);
                return;
            }

            ScreenReaderManager.SpeakInterrupt(ExplorationTexts.NothingToExamine);
        }

        private static bool CanExamine(Drama drama)
        {
            var examine = drama.GetComponent<SkillObject_Examine>();
            return examine != null && !examine.hidden
                                   && Drama.ExamineDrama(drama, Rangers.Selected(), dontExecute: true);
        }

        /// <summary>Without a script of its own: anyone may read it, or someone already noticed it.</summary>
        private static bool HasPlainDescription(InteractableNexus nexus)
        {
            SkillObject_Examine examine = nexus.skobExamine;
            return examine != null && !examine.hidden
                                   && (examine.difficulty == SkillLevelCategory.None || examine.perceived);
        }

        private static void Examine(InteractableNexus target)
        {
            PC pc = Prepare(target);
            if (pc == null) return;

            ScreenReaderManager.SpeakInterrupt(ExplorationTexts.ExaminingThing(ObjectNames.Of(target)));
            if (target.drama != null)
                Drama.ExamineDrama(target.drama, pc, dontExecute: false);
            else
                MonoBehaviourSingleton<InputManager>.GetInstance().CheckExamineDrama(target.transform);
        }

        // ---------- an item or skill chosen beforehand

        public void UseItem()
        {
            string item = UITextExtractor.CleanText(Language.Localize(
                UseASIManager.GetActiveASIItem().template.displayName, false, false, string.Empty));
            var input = MonoBehaviourSingleton<InputManager>.GetInstance();

            if (UseOnCreature(ExplorationTexts.UseOn(item), item,
                    mob => input.HandleUsableItemClickOnTargetable(mob))) return;

            List<InteractableNexus> objects = contents.FindInteractables();
            if (objects.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt(ExplorationTexts.NoTargetHere);
                return;
            }

            foreach (InteractableNexus nexus in objects)
            {
                var targetable = nexus.gameObject.GetComponent<Targetable>();
                if (targetable == null) continue;
                SayUsing(item, ObjectNames.OfObject(nexus) ?? nexus.name);
                input.HandleUsableItemClickOnTargetable(targetable);
                return;
            }

            InteractableNexus first = objects[0];
            if (first.drama == null)
            {
                ScreenReaderManager.SpeakInterrupt(ExplorationTexts.CannotUseItemHere);
                return;
            }

            SayUsing(item, ObjectNames.OfObject(first) ?? first.name);
            InputManager.PrepareUseItemActions(first.transform, first.drama, null, false);
        }

        public void UseSkill(string asi)
        {
            string skill = SkillNames.Of(asi);
            var input = MonoBehaviourSingleton<InputManager>.GetInstance();

            if (UseOnCreature(ExplorationTexts.On(skill), skill,
                    mob => input.HandleSkillClick(mob.transform, doubleClick: false)))
                return;

            foreach (InteractableNexus nexus in contents.FindInteractables())
            {
                if (nexus.drama == null) continue;
                SayUsing(skill, ObjectNames.OfObject(nexus) ?? nexus.name);
                input.HandleSkillClick(nexus.transform, doubleClick: false);
                return;
            }

            ScreenReaderManager.SpeakInterrupt(ExplorationTexts.NoTargetOnThisTile);
        }

        /// <summary>Rangers first, with a choice when several share the tile, then anyone else alive. False without any.</summary>
        private bool UseOnCreature(string question, string what, Action<Mob> use)
        {
            List<PC> pcs = contents.FindPCs();
            if (pcs.Count > 1)
            {
                choices.Clear();
                foreach (PC pc in pcs)
                {
                    PC ranger = pc;
                    choices.Add(ObjectNames.OfMob(pc), () => UseOn(ranger, what, use));
                }

                choices.Open(ExplorationTexts.PartyMembers(question, choices.Current, pcs.Count));
                return true;
            }

            Mob target = pcs.Count == 1
                ? pcs[0]
                : contents.FindMobs().Find(mob => !(mob is PC) && mob.mobState != Mob.MobState.DEAD);
            if (target == null) return false;

            UseOn(target, what, use);
            return true;
        }

        private static void UseOn(Mob target, string what, Action<Mob> use)
        {
            SayUsing(what, ObjectNames.OfMob(target));
            use(target);
        }

        private static void SayUsing(string what, string target)
        {
            ScreenReaderManager.SpeakInterrupt(ExplorationTexts.UsingWhatOnTarget(what, target));
        }
    }
}
