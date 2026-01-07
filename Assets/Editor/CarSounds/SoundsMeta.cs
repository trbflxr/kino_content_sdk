using System;
using System.Collections.Generic;
using UnityEngine;

namespace Editor {
	public enum SoundBankType {
		Kino = 1,
		AC = 2
	}

	[Flags]
	public enum SoundType {
		Engine = 1 << 0,
		Turbo = 1 << 1,
		Exhaust = 1 << 2,
		// Horn,
	}

	[Serializable]
	public struct BusMeta {
		public string Guid;
		public string Path;
	}

	[Serializable]
	public abstract class SoundEventRefBase {
		public string ExtEvent;

		[Range(0.5f, 2.0f)]
		[Tooltip("The base volume the event will play at.\nPlease set the volume so it’s comparable to the game’s default audio")]
		public float ExtBaseVolume = 1.0f;

		public string IntEvent;

		[Range(0.5f, 2.0f)]
		[Tooltip("The base volume the event will play at.\nPlease set the volume so it’s comparable to the game’s default audio")]
		public float IntBaseVolume = 1.0f;

		public virtual bool Validate(out string error) {
			error = null;

			ExtEvent = ExtEvent.Trim();
			IntEvent = IntEvent.Trim();

			if (!NameUtils.IsGuidBraced(ExtEvent)) {
				error = "EventExt is not a valid GUID";
				return false;
			}

			if (!string.IsNullOrWhiteSpace(IntEvent) && !NameUtils.IsGuidBraced(IntEvent)) {
				error = "Invalid GUID format for EventInt, have to be valid or empty";
				return false;
			}

			return true;
		}
	}

	[Serializable]
	public sealed class SoundEventRequiredRef : SoundEventRefBase { }

	[Serializable]
	public sealed class SoundEventOptionalRef : SoundEventRefBase {
		public override bool Validate(out string error) {
			if (!base.Validate(out error)) {
				if (!string.IsNullOrWhiteSpace(ExtEvent) || !string.IsNullOrWhiteSpace(IntEvent)) {
					error = $"{error}, Node is optional and have to be EMPTY or VALID";
					return false;
				}
			}

			return true;
		}
	}

	[Serializable]
	public abstract class SoundMetaBase {
		public string Key;
		public abstract SoundType Type { get; }

		public abstract bool Validate(out string error);

		protected bool ValidateNode(SoundEventRefBase node, string nodeName, out string error) {
			error = null;

			if (!node.Validate(out string e)) {
				error = $"Invalid '{nodeName}' node ({e})";
				return false;
			}

			return true;
		}
	}

	[Serializable]
	public sealed class EngineSoundMeta : SoundMetaBase {
		public override SoundType Type => SoundType.Engine;

		public SoundEventRequiredRef Rpm = new();
		public SoundEventOptionalRef Limiter = new();

		public List<int> Targets = new();

		public override bool Validate(out string error) {
			if (!ValidateNode(Rpm, "Rpm", out error)
			    || !ValidateNode(Limiter, "Limiter", out error)) {
				return false;
			}

			if (Targets.Count == 0) {
				error = $"Empty Targets list for '{Key}'";
				return false;
			}

			var seen = new HashSet<int>();
			for (int i = 0; i < Targets.Count; i++) {
				int v = Targets[i];
				if (v <= 0) {
					error = $"{Key} targets: value must be positive, got {v} at index {i}";
					return false;
				}
				if (!seen.Add(v)) {
					error = $"{Key} targets: duplicate value {v}";
					return false;
				}
			}

			error = string.Empty;
			return true;
		}
	}

	[Serializable]
	public sealed class TurboSoundMeta : SoundMetaBase {
		public override SoundType Type => SoundType.Turbo;

		public SoundEventRequiredRef Boost = new();
		public SoundEventOptionalRef Bov = new();

		public override bool Validate(out string error) {
			if (!ValidateNode(Boost, "Boost", out error)
			    || !ValidateNode(Bov, "Bov", out error)) {
				return false;
			}

			return true;
		}
	}

	[Serializable]
	public sealed class ExhaustSoundMeta : SoundMetaBase {
		public override SoundType Type => SoundType.Exhaust;

		public SoundEventRequiredRef Pop = new();
		public SoundEventOptionalRef FlatShift = new();
		public SoundEventOptionalRef Fire = new();

		public override bool Validate(out string error) {
			if (!ValidateNode(Pop, "Pop", out error)
			    || !ValidateNode(FlatShift, "FlatShift", out error)
			    || !ValidateNode(Fire, "Fire", out error)) {
				return false;
			}

			return true;
		}
	}


	public static class SoundMetaRegistry {
		private static readonly Dictionary<SoundType, Type> typeMap_ = new() {
			{ SoundType.Engine, typeof(EngineSoundMeta) },
			{ SoundType.Turbo, typeof(TurboSoundMeta) },
			{ SoundType.Exhaust, typeof(ExhaustSoundMeta) },
		};

		public static Type GetTypeFor(SoundType type) {
			if (!typeMap_.TryGetValue(type, out var t)) {
				throw new NotSupportedException($"No meta class mapped for SoundType.{type}");
			}
			return t;
		}

		public static SoundMetaBase Create(SoundType type) {
			return (SoundMetaBase) Activator.CreateInstance(GetTypeFor(type));
		}
	}


	[CreateAssetMenu(menuName = "Kino/Sound Pack", fileName = "__meta")]
	public class SoundsMeta : BaseEntryMeta<SoundsMeta> {
		[ReadOnly]
		[Tooltip("Pack unique ID")]
		public ulong Id = Utils.GenerateUniqueId();

		[Tooltip("Sound bank file")]
		public BankAssetRef SoundBank;

		[Tooltip("Sound bank GUIDs.txt")]
		public TextAsset Guids;

		[Tooltip("Sound bank type")]
		public SoundBankType BankType = SoundBankType.Kino;

		[Tooltip("Pack version")]
		public int Version = 100;

		[TextArea]
		[Tooltip("Description of the sound pack")]
		public string Description;

		[SerializeReference]
		public List<SoundMetaBase> Sounds = new();

		internal List<BusMeta> Mixer { get; } = new();

		private bool valid_;

		private readonly MixerParser mixerParser_ = new();

		public override bool Validate() {
			Debug.Log($"Kino: Validating sounds list {Name}");

			OnValidate();

			return valid_;
		}

		private void OnValidate() {
			ValidateAndFixKeys();
		}

		public void ValidateAndFixKeys() {
			valid_ = false;

			try {
				if (string.IsNullOrWhiteSpace(SoundBank?.Guid)) {
					throw new Exception("No sound bank file");
				}

				if (!Guids) {
					throw new Exception("Missing GUIDs.txt file");
				}

				mixerParser_.Parse(Guids, Mixer);
				if (Mixer.Count == 0) {
					throw new Exception("Unable to parse mixer channels from GUIDs.txt");
				}

				if (string.IsNullOrWhiteSpace(Description)) {
					throw new Exception("Empty pack description");
				}

				var used = new HashSet<string>();

				foreach (var sound in Sounds) {
					if (sound == null) {
						continue;
					}

					var source = sound.Key;
					if (string.IsNullOrWhiteSpace(source)) {
						source = sound.Type.ToString();
					}

					var slug = NameUtils.Slugify(source);
					sound.Key = NameUtils.MakeUnique(slug, used);

					if (!sound.Validate(out string error)) {
						throw new Exception(error);
					}
				}

				valid_ = true;
			}
			catch (Exception e) {
				Debug.LogWarning($"Kino: Sounds pack '{Id}' validation failed: {e.Message}");
				valid_ = false;
			}
		}
	}
}