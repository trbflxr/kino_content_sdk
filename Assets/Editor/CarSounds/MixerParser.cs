using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Editor {
	public class MixerParser {
		private static readonly Regex LineRegex = new(
			@"^\s*\{(?<guid>[0-9a-fA-F\-]{36})\}\s+(?<path>.+?)\s*$",
			RegexOptions.Compiled | RegexOptions.CultureInvariant
		);

		public void Parse(TextAsset guids, List<BusMeta> mixer) {
			if (mixer == null) {
				throw new ArgumentNullException(nameof(mixer));
			}

			mixer.Clear();

			if (!guids) {
				return;
			}

			var text = guids.text;
			if (string.IsNullOrWhiteSpace(text)) {
				return;
			}

			using var sr = new StringReader(text);

			while (sr.ReadLine() is { } line) {
				if (string.IsNullOrWhiteSpace(line)) {
					continue;
				}

				var match = LineRegex.Match(line);
				if (!match.Success) {
					continue;
				}

				var guidText = match.Groups["guid"].Value;
				if (!Guid.TryParse(guidText, out _)) {
					continue;
				}

				var path = match.Groups["path"].Value.Trim();
				if (!path.StartsWith("bus:/", StringComparison.OrdinalIgnoreCase)) {
					continue;
				}

				var buss = new BusMeta {
					Guid = $"{{{guidText.ToLowerInvariant()}}}",
					Path = path
				};

				mixer.Add(buss);
			}
		}
	}
}