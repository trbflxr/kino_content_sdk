using System;
using System.Text;

namespace Editor {
	public static class NameUtils {
		public static string Slugify(string input) {
			if (string.IsNullOrWhiteSpace(input)) {
				return "";
			}

			input = input.Trim().ToLowerInvariant();

			var sb = new StringBuilder(input.Length);
			bool prevUnderscore = false;

			foreach (char c in input) {
				bool isAz = c is >= 'a' and <= 'z';
				bool is09 = c is >= '0' and <= '9';

				if (isAz || is09) {
					sb.Append(c);
					prevUnderscore = false;
					continue;
				}

				if (!prevUnderscore) {
					sb.Append('_');
					prevUnderscore = true;
				}
			}

			return sb.ToString().Trim('_');
		}

		public static string MakeUnique(string desired, System.Collections.Generic.HashSet<string> used) {
			if (string.IsNullOrWhiteSpace(desired)) {
				desired = "sound";
			}

			var key = desired;
			int suffix = 2;

			while (used.Contains(key)) {
				key = desired + "_" + suffix;
				suffix++;
			}

			used.Add(key);
			return key;
		}

		public static bool IsGuidBraced(string s) {
			if (string.IsNullOrWhiteSpace(s)) {
				return false;
			}

			return Guid.TryParseExact(s.Trim(), "B", out _);
		}
	}
}