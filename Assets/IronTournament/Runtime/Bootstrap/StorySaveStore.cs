using System;
using System.Security.Cryptography;
using System.Text;
using IronTournament.Core;
using UnityEngine;

namespace IronTournament.Bootstrap
{
    public sealed class StorySaveStore
    {
        [Serializable] private sealed class Envelope { public int revision; public long savedAt; public string payload; public string checksum; }
        private const long RetentionSeconds = 7 * 24 * 60 * 60;
        private readonly Func<long> now;
        private readonly string prefix;
        private readonly Func<StoryRun, bool> validateContent;
        public StorySaveStore(string prefix = "iron.story.proof.v1", Func<StoryRun, bool> validateContent = null, Func<long> utcSeconds = null)
        { this.prefix = prefix; this.validateContent = validateContent; now = utcSeconds ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds()); }
        public string LastError { get; private set; }

        public bool TryLoad(out StoryRun run)
        {
            run = null; LastError = null;
            var a = Read(".a"); var b = Read(".b");
            var best = a == null ? b : b == null || a.revision >= b.revision ? a : b;
            if (best == null) return false;
            run = Deserialize(best.payload);
            run.MigrateShadowDepths();
            run.MigrateSecondCampaignBoundary();
            run.MigrateLegacyGrave();
            run.MigrateLegacyCages();
            return true;
        }

        public bool Save(StoryRun run)
        {
            try
            {
                run.Validate();
                if (validateContent != null && !validateContent(run)) throw new ArgumentException("Invalid story content.");
                var a = Read(".a"); var b = Read(".b");
                var next = Math.Max(a?.revision ?? 0, b?.revision ?? 0) + 1;
                var payload = JsonUtility.ToJson(run);
                var envelope = new Envelope { revision = next, payload = payload, savedAt = now() };
                envelope.checksum = Checksum(envelope);
                // Alternate slots keep the previous valid checkpoint available after a partial write.
                var slot = a == null || (b != null && a.revision <= b.revision) ? ".a" : ".b";
                PlayerPrefs.SetString(prefix + slot, JsonUtility.ToJson(envelope)); PlayerPrefs.Save();
                LastError = null; return true;
            }
            catch (Exception exception) { LastError = "Não foi possível salvar neste navegador: " + exception.GetType().Name; return false; }
        }

        private Envelope Read(string slot)
        {
            var raw = PlayerPrefs.GetString(prefix + slot, "");
            if (raw.Length == 0) return null;
            try
            {
                if (raw.Length > 16000) throw new ArgumentException();
                var envelope = JsonUtility.FromJson<Envelope>(raw);
                if (envelope == null || envelope.revision <= 0 || string.IsNullOrEmpty(envelope.payload) ||
                    envelope.checksum != Checksum(envelope)) throw new ArgumentException();
                var current = now();
                if (envelope.savedAt < 0 || envelope.savedAt > current) throw new ArgumentException();
                if (envelope.savedAt != 0 && current - envelope.savedAt >= RetentionSeconds)
                {
                    PlayerPrefs.DeleteKey(prefix + slot);
                    PlayerPrefs.Save();
                    return null;
                }
                var run = Deserialize(envelope.payload);
                if (run == null) throw new ArgumentException();
                run.MigrateLegacyCages();
                run.Validate();
                if (validateContent != null && !validateContent(run)) throw new ArgumentException();
                if (envelope.savedAt == 0)
                {
                    // Legacy checkpoints start their retention period on first valid read.
                    envelope.savedAt = current;
                    envelope.checksum = Checksum(envelope);
                    PlayerPrefs.SetString(prefix + slot, JsonUtility.ToJson(envelope));
                    PlayerPrefs.Save();
                }
                return envelope;
            }
            catch (Exception) { LastError = "Um salvamento inválido foi ignorado."; return null; }
        }

        private static string Checksum(Envelope envelope)
        {
            var value = envelope.savedAt == 0 ? envelope.payload :
                envelope.savedAt.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + envelope.payload;
            using (var sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
        }

        private static StoryRun Deserialize(string payload)
        {
            var run = JsonUtility.FromJson<StoryRun>(payload);
            if (run != null && payload.IndexOf("\"activeCrack\"", StringComparison.Ordinal) < 0) run.activeCrack = -1;
            if (run != null && payload.IndexOf("\"activeCell\"", StringComparison.Ordinal) < 0) run.activeCell = -1;
            if (run != null && payload.IndexOf("\"legionAllies\"", StringComparison.Ordinal) < 0) run.MigrateLegacyLegionAllies();
            return run;
        }
    }
}
