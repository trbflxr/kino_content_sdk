using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Editor {
	public static class SoundPackJson {
		private sealed class CarSoundMetaConverter : JsonConverter<SoundMetaBase> {
			private const string FIELD_TYPE = "__Type";
			private const string FIELD_DATA = "__Data";

			public override void WriteJson(JsonWriter writer, SoundMetaBase value, JsonSerializer serializer) {
				if (value == null) {
					writer.WriteNull();
					return;
				}

				var innerSerializer = JsonSerializer.Create(CreateSettings(includeConverter: false));

				var obj = new JObject {
					[FIELD_TYPE] = value.Type.ToString()
				};

				var data = JObject.FromObject(value, innerSerializer);
				obj[FIELD_DATA] = data;

				obj.WriteTo(writer);
			}

			public override SoundMetaBase ReadJson(JsonReader reader, Type objectType, SoundMetaBase existingValue, bool hasExistingValue, JsonSerializer serializer) {
				if (reader.TokenType == JsonToken.Null) {
					return null;
				}

				var obj = JObject.Load(reader);

				var typeStr = obj[FIELD_TYPE]?.Value<string>();
				if (string.IsNullOrWhiteSpace(typeStr)) {
					throw new JsonSerializationException($"Missing '{FIELD_TYPE}' field for sound meta entry");
				}

				if (!Enum.TryParse(typeStr, ignoreCase: true, out SoundType type)) {
					throw new JsonSerializationException($"Unknown sound meta type: '{typeStr}'");
				}

				var concreteType = SoundMetaRegistry.GetTypeFor(type);

				var dataToken = obj[FIELD_DATA];
				if (dataToken == null || dataToken.Type == JTokenType.Null) {
					return SoundMetaRegistry.Create(type);
				}

				var innerSerializer = JsonSerializer.Create(CreateSettings(includeConverter: false));
				var instance = (SoundMetaBase) dataToken.ToObject(concreteType, innerSerializer);

				return instance;
			}
		}

		[Serializable]
		private sealed class PackDto {
			public ulong Id;
			public int Version;
			public int Type;
			public string AuthorName;
			public string Description;

			public List<BusMeta> Mixer = new();
			public List<SoundMetaBase> Sounds = new();
		}

		private static JsonSerializerSettings CreateSettings(bool includeConverter = true) {
			var settings = new JsonSerializerSettings {
				Formatting = Formatting.None,
				NullValueHandling = NullValueHandling.Ignore,
			};

			if (includeConverter) {
				settings.Converters.Add(new CarSoundMetaConverter());
			}

			return settings;
		}

		public static string Export(SoundsMeta pack, AuthorMeta author) {
			var dto = new PackDto {
				Id = pack.Id,
				Version = pack.Version,
				Type = (int) pack.BankType,
				AuthorName = author.Name,
				Description = pack.Description,
				Mixer = pack.Mixer,
				Sounds = pack.Sounds,
			};

			return JsonConvert.SerializeObject(dto, CreateSettings(includeConverter: true));
		}
	}
}