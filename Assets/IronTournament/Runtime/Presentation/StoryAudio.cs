using System.Collections;
using System.Collections.Generic;
using IronTournament.Core;
using UnityEngine;

namespace IronTournament.Presentation
{
    [DisallowMultipleComponent]
    internal sealed class StoryAudio : MonoBehaviour
    {
        private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private const float MusicVolume = .22f;
        private const float FadeDuration = 3f;
        private const float SilenceDuration = 2f;
        private AudioSource effects, ambient;
        private AudioClip requestedAmbience;
        private Coroutine ambienceTransition;
        private double silentUntil;
        private static readonly float[] crystalFrequencies = { 523.25f, 293.66f, 329.63f, 349.23f, 392f, 440f, 493.88f, 231f };
        private static readonly AudioClip[] crystalNotes = new AudioClip[crystalFrequencies.Length];

        public static StoryAudio For(Component host) =>
            host.TryGetComponent<StoryAudio>(out var audio) ? audio : host.gameObject.AddComponent<StoryAudio>();

        private static AudioClip Clip(string name)
        {
            if (name == null) return null;
            if (!clips.TryGetValue(name, out var clip))
                clips[name] = clip = Resources.Load<AudioClip>("StoryAudio/" + name);
            return clip;
        }

        private AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        public void Play(string name)
        {
            var clip = Clip(name);
            if (clip == null) return;
            if (effects == null) effects = CreateSource();
            effects.PlayOneShot(clip, name == "UiClick" ? .22f : .34f);
        }

        public void PlayCrystalNote(int note)
        {
            if (note < 0 || note >= crystalNotes.Length) return;
            if (effects == null) effects = CreateSource();
            if (crystalNotes[note] == null)
            {
                const int rate = 22050;
                var samples = new float[rate];
                var frequency = crystalFrequencies[note];
                var bronze = note == crystalNotes.Length - 1;
                for (var i = 0; i < samples.Length; i++)
                {
                    var time = i / (float)rate;
                    var wave = 2 * Mathf.PI * frequency * time;
                    var attack = Mathf.Min(1, time * 180);
                    var decay = Mathf.Exp(-5f * time);
                    samples[i] = .36f * attack * decay *
                        (Mathf.Sin(wave) + .32f * Mathf.Sin((bronze ? 2.44f : 2f) * wave));
                }
                var clip = AudioClip.Create("CrystalNote" + note, samples.Length, 1, rate, false);
                clip.SetData(samples, 0);
                crystalNotes[note] = clip;
            }
            effects.PlayOneShot(crystalNotes[note], .55f);
        }

        public void SetAmbience(string name)
        {
            var clip = Clip(name);
            if (requestedAmbience == clip) return;
            requestedAmbience = clip;
            if (ambient == null)
            {
                ambient = CreateSource();
                ambient.loop = true;
                ambient.volume = 0;
            }
            if (ambienceTransition == null)
                ambienceTransition = StartCoroutine(PlayAmbience());
        }

        private IEnumerator PlayAmbience()
        {
            while (requestedAmbience != null)
            {
                while (requestedAmbience != null && Time.unscaledTimeAsDouble < silentUntil)
                    yield return null;
                var clip = requestedAmbience;
                if (clip == null) break;
                var started = Time.unscaledTimeAsDouble;
                ambient.clip = clip;
                ambient.Play();
                while (requestedAmbience == clip)
                {
                    ambient.volume = MusicVolume * Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - started) / FadeDuration);
                    yield return null;
                }
                var fadeOutStart = Time.unscaledTimeAsDouble;
                var volume = ambient.volume;
                while (Time.unscaledTimeAsDouble < fadeOutStart + FadeDuration)
                {
                    ambient.volume = volume * (1 - (float)(Time.unscaledTimeAsDouble - fadeOutStart) / FadeDuration);
                    yield return null;
                }
                ambient.volume = 0;
                ambient.Stop();
                ambient.clip = null;
                silentUntil = Time.unscaledTimeAsDouble + SilenceDuration;
            }
            ambienceTransition = null;
        }

        private void OnEnable() => silentUntil = Time.unscaledTimeAsDouble + SilenceDuration;

        private void OnDisable()
        {
            if (ambienceTransition != null) StopCoroutine(ambienceTransition);
            ambienceTransition = null;
            requestedAmbience = null;
            if (ambient == null) return;
            ambient.Stop();
            ambient.clip = null;
            ambient.volume = 0;
        }

        public void PlayAbility(CombatantId actor, AbilityId ability)
        {
            Play(ability switch
            {
                AbilityId.BasicAttack => Attack(actor),
                AbilityId.Guard or AbilityId.SecretRiposte => actor == CombatantId.Mage ? "Magic" : "Shield",
                AbilityId.IceBlast or AbilityId.RevertTurn or AbilityId.RevertBattle => "Magic",
                AbilityId.ArcaneLightning => "Lightning",
                AbilityId.ForbiddenGuillotine => "HeavyBlade",
                AbilityId.AncientFlash => "Magic",
                AbilityId.Fury or AbilityId.EagleScream or AbilityId.CrystalRoar => "Rage",
                AbilityId.MalignantMirror or AbilityId.StatueBarrier => "Shield",
                AbilityId.DemonicSpear or AbilityId.DeathReflection or AbilityId.VitalAbsorption => "Arcane",
                _ => null
            });
        }

        private static string Attack(CombatantId actor) => actor switch
        {
            CombatantId.Mage => "Arcane",
            CombatantId.Goblin => "GoblinAttack",
            CombatantId.Skeleton or CombatantId.PassageSkeletonFront or CombatantId.PassageSkeletonDiagonal or CombatantId.PassageSkeletonSide => "SkeletonAttack",
            CombatantId.Knight => "HeavyBlade",
            CombatantId.Werewolf => "WerewolfAttack",
            CombatantId.Vampire => "VampireAttack",
            CombatantId.Necromancer => "Lightning",
            CombatantId.DemonKing or CombatantId.DemonKingFinal => "Rage",
            CombatantId.GreaterSpecter => "SpecterAttack",
            CombatantId.Serpentarium => "SerpentAttack",
            CombatantId.HumanDevourer => "DevourerAttack",
            CombatantId.TreasureGuardian => "GuardianAttack",
            _ => "Blade"
        };
    }
}
