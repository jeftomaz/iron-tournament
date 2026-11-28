using System;
using System.Collections;
using System.Collections.Generic;
using IronTournament.Core;
using UnityEngine;
using UnityEngine.UI;

namespace IronTournament.Presentation
{
    [DisallowMultipleComponent]
    public sealed class BattleEventPlayer : MonoBehaviour
    {
        [SerializeField] private BattleView view;
        [SerializeField] private BattleHud hud;
        [SerializeField] private ActionMenu menu;
        [SerializeField] private Text feedback;

        private Coroutine playback;
        private string previousStatus;
        private CombatantSide feedbackTarget;

        public bool IsPlaying { get; private set; }

        public void PlayEvents(IReadOnlyList<BattleEvent> events, BattleState state)
        {
            if (events == null) throw new ArgumentNullException(nameof(events));
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (state.Hero.Id == state.Opponent.Id)
                throw new ArgumentException("Combatant IDs must be distinct.", nameof(state));
            var effects = new List<IEnumerator>(events.Count);
            var guarding = new HashSet<CombatantSide>();
            var restored = false;
            for (var index = 0; index < events.Count; index++)
            {
                switch (events[index])
                {
                    case AbilityUsedEvent ability:
                        var actor = Participant(state, ability.Actor);
                        switch (ability.Ability)
                        {
                            case AbilityId.BasicAttack:
                                effects.Add(WithSound(ability, actor.Id == CombatantId.Mage
                                    ? AnimateMagicAttack(actor.Side)
                                    : Attack(actor.Side)));
                                break;
                            case AbilityId.Guard:
                                guarding.Add(actor.Side);
                                effects.Add(WithSound(ability, AnimateGuard(actor.Side, holdPose: true)));
                                break;
                            case AbilityId.RevertTurn:
                            case AbilityId.RevertBattle:
                                if (actor.Id != CombatantId.Mage)
                                    throw new NotSupportedException("Only the Mage can reverse a battle state.");

                                if (actor.Side != CombatantSide.Player || events.Count != 1 ||
                                    state.IsOver || view.HasOutcome)
                                    throw new ArgumentException("Reversal requires one event and an active restored state.", nameof(events));
                                restored = true;
                                break;
                            case AbilityId.Fury:
                                effects.Add(WithSound(ability, AnimateSpecial(actor.Side,
                                    actor.Side == CombatantSide.Player ? "Fúria" : "Fúria do inimigo", "Fúria",
                                    new Color(1, .4f, .25f))));
                                break;
                            default:
                                effects.Add(WithSound(ability, AnimateSpecial(actor.Side, AbilityName(actor, ability.Ability),
                                    AbilityName(actor, ability.Ability), new Color(.75f, .85f, 1))));
                                break;
                        }
                        break;
                    case DamageDealtEvent damage:
                        Participant(state, damage.Source);
                        var target = Participant(state, damage.Target);
                        if (damage.RemainingHealth > target.Stats.MaximumHealth)
                            throw new ArgumentOutOfRangeException(nameof(events), "Remaining health exceeds maximum health.");
                        effects.Add(PresentDamage(damage, target.Side, target.Stats.MaximumHealth, guarding.Contains(target.Side)));
                        break;
                    case HealthRestoredEvent restoredHealth:
                        var restoredTarget = Participant(state, restoredHealth.Target);
                        if (restoredHealth.CurrentHealth > restoredTarget.Stats.MaximumHealth)
                            throw new ArgumentOutOfRangeException(nameof(events), "Restored health exceeds maximum health.");
                        effects.Add(PresentHealing(restoredTarget.Side, restoredHealth.Amount, restoredHealth.CurrentHealth,
                            restoredTarget.Stats.MaximumHealth));
                        break;
                    case GuardianInterceptedEvent intercepted:
                        effects.Add(AnimateSpecial(Participant(state, intercepted.ProtectedCombatant).Side,
                            "Guardião intercepta", "Guardião", new Color(.95f, .8f, .35f)));
                        break;
                    case RiposteTriggeredEvent riposte:
                        effects.Add(AnimateSpecial(Participant(state, riposte.Actor).Side, "Riposta Secreta", "Desvio e contra-ataque", new Color(.75f, .85f, 1)));
                        break;
                    case BattleEndedEvent ended:
                        if (index != events.Count - 1)
                            throw new ArgumentException("The outcome must be the final event.", nameof(events));
                        effects.Add(End(ended));
                        break;
                    default:
                        throw new ArgumentException("Every event must have a supported type.", nameof(events));
                }
            }
            if (restored)
            {
                Cancel();
                StoryAudio.For(this).Play("Magic");
                view.ResetCombatantFeedback();
                hud.ShowHealth(CombatantSide.Player, state.Hero.CurrentHealth, state.Hero.Stats.MaximumHealth);
                hud.ShowHealth(CombatantSide.Enemy, state.Opponent.CurrentHealth, state.Opponent.Stats.MaximumHealth);
            }
            else Play(effects);
        }

        public void Play(IReadOnlyList<IEnumerator> effects)
        {
            if (effects == null) throw new ArgumentNullException(nameof(effects));
            if (IsPlaying) throw new InvalidOperationException("A visual sequence is already playing.");
            if (!isActiveAndEnabled) throw new InvalidOperationException("The event player must be active.");
            if (view.HasOutcome) throw new InvalidOperationException("The battle presentation has ended.");
            var sequence = new List<IEnumerator>(effects.Count);
            foreach (var effect in effects)
            {
                if (effect == null) throw new ArgumentException("Every visual effect is required.", nameof(effects));
                sequence.Add(effect);
            }
            if (sequence.Count == 0) return;
            previousStatus = hud.StatusMessage;
            IsPlaying = true;
            menu.SetPresentationBlocked(true);
            playback = StartCoroutine(PlaySequence(sequence));
        }

        public IEnumerator Attack(CombatantSide actor)
        {
            view.GetCombatantRect(actor);
            return AnimateAttack(actor);
        }

        public IEnumerator Guard(CombatantSide actor)
        {
            view.GetCombatantRect(actor);
            return AnimateGuard(actor);
        }

        public IEnumerator Damage(CombatantSide target, int amount, bool critical = false, bool piercing = false)
        {
            view.GetCombatantRect(target);
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            return AnimateDamage(target, amount, critical, piercing, false, false);
        }

        public void Cancel()
        {
            if (!IsPlaying) return;
            if (playback != null) StopCoroutine(playback);
            Finish();
        }

        public IEnumerator End(BattleEndedEvent result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            return PresentOutcome(result.Result);
        }

        private IEnumerator PresentOutcome(BattlePhase result)
        {
            view.ShowOutcome(result);
            yield break;
        }

        private IEnumerator WithSound(AbilityUsedEvent ability, IEnumerator animation)
        {
            StoryAudio.For(this).PlayAbility(ability.Actor, ability.Ability);
            yield return animation;
        }

        private void OnDisable() => Cancel();

        private void LateUpdate()
        {
            if (feedback != null && feedback.gameObject.activeSelf && feedbackTarget != CombatantSide.None)
                PositionFeedback();
        }

        private static CombatantState Participant(BattleState state, CombatantId id)
        {
            if (id == state.Hero.Id) return state.Hero;
            if (id == state.Opponent.Id) return state.Opponent;
            throw new ArgumentException("The event combatant does not belong to this battle.", nameof(id));
        }

        private static string AbilityName(CombatantState actor, AbilityId ability)
        {
            if (ability == AbilityId.ArcaneLightning) return "Relâmpago Arcano";
            if (ability == AbilityId.SecretRiposte) return "Riposta Secreta";
            foreach (var configuration in actor.Configuration.Abilities)
                if (configuration.Id == ability) return configuration.DisplayName;
            return ability.ToString();
        }

        private IEnumerator PresentDamage(DamageDealtEvent damage, CombatantSide target, int maximumHealth, bool guarding)
        {
            if (damage.Amount > 0) StoryAudio.For(this).Play("Hit");
            hud.ShowHealth(target, damage.RemainingHealth, maximumHealth);
            yield return AnimateDamage(target, damage.Amount, damage.IsCritical, damage.IsPiercing,
                damage.Kind == DamageKind.Reflection, damage.Kind == DamageKind.Fury,
                guarding && damage.RemainingHealth > 0 && damage.Kind == DamageKind.Attack, guarding && damage.RemainingHealth > 0);
        }

        private IEnumerator PresentHealing(CombatantSide target, int amount, int current, int maximum)
        {
            StoryAudio.For(this).Play("Heal");
            hud.ShowHealth(target, current, maximum);
            hud.SetStatus($"{amount} de vida restaurada");
            yield return AnimateSpecial(target, "", $"+{amount}", new Color(.45f, 1, .6f));
        }

        private IEnumerator PlaySequence(List<IEnumerator> sequence)
        {
            try
            {
                foreach (var effect in sequence)
                {
                    yield return effect;
                    if (view.HasOutcome) break;
                }
            }
            finally { Finish(); }
        }

        private void Finish()
        {
            if (!IsPlaying) return;
            if (view != null) view.ResetCombatantFeedback();
            if (view != null && !view.HasOutcome)
            {
                view.RestoreCombatantPose(CombatantSide.Player);
                view.RestoreCombatantPose(CombatantSide.Enemy);
            }
            if (feedback != null) feedback.gameObject.SetActive(false);
            feedbackTarget = CombatantSide.None;
            if (hud != null && !view.HasOutcome) hud.SetStatus(previousStatus);
            if (menu != null) menu.SetPresentationBlocked(false);
            playback = null;
            IsPlaying = false;
        }

        private IEnumerator AnimateAttack(CombatantSide actor)
        {
            view.ShowCombatantPose(actor, CombatantAnimationState.Attack);
            hud.SetStatus(actor == CombatantSide.Player ? "Ataque do herói" : "Ataque do inimigo");
            var direction = actor == CombatantSide.Player ? new Vector2(12, 6) : new Vector2(-12, -6);
            view.SetCombatantFeedback(actor, direction / 2, Color.white);
            yield return new WaitForSecondsRealtime(.09f);
            view.SetCombatantFeedback(actor, direction, Color.white);
            yield return new WaitForSecondsRealtime(.09f);
            view.SetCombatantFeedback(actor, Vector2.zero, Color.white);
            yield return new WaitForSecondsRealtime(.09f);
            view.RestoreCombatantPose(actor);
        }

        private IEnumerator AnimateGuard(CombatantSide actor, bool holdPose = false)
        {
            view.ShowDefensivePose(actor);
            hud.SetStatus(actor == CombatantSide.Player ? "Herói defende" : "Inimigo defende");
            ShowFeedback(actor, "Defesa", new Color32(175, 214, 240, 255));
            view.SetCombatantFeedback(actor, Vector2.zero, new Color(.6f, .8f, 1));
            yield return new WaitForSecondsRealtime(.35f);
            if (!holdPose) view.RestoreCombatantPose(actor);
            view.SetCombatantFeedback(actor, Vector2.zero, Color.white);
            feedback.gameObject.SetActive(false);
        }

        private IEnumerator AnimateMagicAttack(CombatantSide actor)
        {
            view.ShowCombatantPose(actor, CombatantAnimationState.Attack);
            yield return AnimateSpecial(actor, "Ataque mágico", "Magia", new Color(.65f, .6f, 1));
            view.RestoreCombatantPose(actor);
        }

        private IEnumerator AnimateSpecial(CombatantSide actor, string status, string message, Color color)
        {
            if (!string.IsNullOrEmpty(status)) hud.SetStatus(status);
            ShowFeedback(actor, message, color);
            view.SetCombatantFeedback(actor, Vector2.zero, color);
            yield return new WaitForSecondsRealtime(.35f);
            view.SetCombatantFeedback(actor, Vector2.zero, Color.white);
            feedback.gameObject.SetActive(false);
        }

        private IEnumerator AnimateDamage(CombatantSide target, int amount, bool critical, bool piercing, bool reflection, bool fury,
            bool blocked = false, bool returnToGuard = false)
        {
            if (blocked) view.ShowDefensivePose(target);
            else if (amount > 0) view.ShowCombatantPose(target, CombatantAnimationState.Hurt);
            var qualifiers = (critical ? " · Crítico" : "") + (piercing ? " · Penetração" : "");
            var prefix = fury ? "Fúria · " : reflection ? "Reflexão · " : "";
            hud.SetStatus($"{prefix}{amount} de dano{qualifiers}");
            ShowFeedback(target, amount == 0 ? "0" : $"−{amount}",
                fury ? new Color(1, .4f, .25f) : critical ? new Color32(245, 198, 82, 255) : Color.white);
            var tint = amount == 0 ? Color.white : new Color(1, .45f, .4f);
            view.SetCombatantFeedback(target, new Vector2(amount == 0 ? 0 : -3, 0), tint);
            yield return new WaitForSecondsRealtime(.12f);
            view.SetCombatantFeedback(target, new Vector2(amount == 0 ? 0 : 3, 0), tint);
            yield return new WaitForSecondsRealtime(.12f);
            view.SetCombatantFeedback(target, Vector2.zero, Color.white);
            yield return new WaitForSecondsRealtime(.16f);
            if (returnToGuard) view.ShowDefensivePose(target);
            else view.RestoreCombatantPose(target);
            feedback.gameObject.SetActive(false);
        }

        private void ShowFeedback(CombatantSide side, string message, Color color)
        {
            feedbackTarget = side;
            feedback.supportRichText = false;
            feedback.text = message;
            feedback.color = color;
            feedback.gameObject.SetActive(true);
            PositionFeedback();
        }

        private void PositionFeedback()
        {
            var combatant = view.GetCombatantRect(feedbackTarget);
            var arena = (RectTransform)combatant.parent;
            var rect = feedback.rectTransform;
            rect.anchoredPosition = new Vector2(
                Mathf.Clamp(combatant.anchoredPosition.x, rect.rect.width / 2, arena.rect.width - rect.rect.width / 2),
                Mathf.Min(combatant.anchoredPosition.y + combatant.rect.height + 8, arena.rect.height - rect.rect.height));
        }
    }
}
