using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Editor {
	[CustomPropertyDrawer(typeof(EngineSoundMeta))]
	public sealed class EngineSoundMetaDrawer : PropertyDrawer {
		private const float OFFSET = 2.0f;
		private const float DOUBLE_OFFSET = OFFSET * 2.0f;

		private static readonly Regex SplitRegex = new(@"[,\s;]+", RegexOptions.Compiled);

		private static readonly Dictionary<string, string> textCache_ = new();
		private static readonly Dictionary<string, string> errorCache_ = new();
		private static readonly Dictionary<string, string> infoCache_ = new();

		public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
			float line = EditorGUIUtility.singleLineHeight;

			if (!property.isExpanded) {
				return line;
			}

			var keyProp = property.FindPropertyRelative("Key");
			var rpmProp = property.FindPropertyRelative("Rpm");
			var limiterProp = property.FindPropertyRelative("Limiter");
			var idsProp = property.FindPropertyRelative("Targets");

			float h = line; // foldout
			h += OFFSET;

			h += EditorGUI.GetPropertyHeight(keyProp, true) + OFFSET;
			h += EditorGUI.GetPropertyHeight(rpmProp, true) + OFFSET;
			h += EditorGUI.GetPropertyHeight(limiterProp, true) + 6.0f;

			string key = MakeKey(property, idsProp);
			string text = GetOrBuildText(idsProp, key);

			float width = Mathf.Max(10.0f, EditorGUIUtility.currentViewWidth - 40.0f);
			float minTextHeight = line * 3.0f;
			float textHeight = Mathf.Max(minTextHeight, EditorStyles.textArea.CalcHeight(new GUIContent(text), width));

			h += line;
			h += OFFSET + textHeight;

			if (errorCache_.TryGetValue(key, out string err) && !string.IsNullOrEmpty(err)) {
				h += DOUBLE_OFFSET + line * 2.2f;
			}
			else if (infoCache_.TryGetValue(key, out string info) && !string.IsNullOrEmpty(info)) {
				h += DOUBLE_OFFSET + line * 2.0f;
			}

			return h;
		}

		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
			float line = EditorGUIUtility.singleLineHeight;

			EditorGUI.BeginProperty(position, label, property);

			var foldRect = new Rect(position.x, position.y, position.width, line);
			property.isExpanded = EditorGUI.Foldout(foldRect, property.isExpanded, label, true);

			if (!property.isExpanded) {
				EditorGUI.EndProperty();
				return;
			}

			EditorGUI.indentLevel++;

			var keyProp = property.FindPropertyRelative("Key");
			var rpmProp = property.FindPropertyRelative("Rpm");
			var limiterProp = property.FindPropertyRelative("Limiter");
			var idsProp = property.FindPropertyRelative("Targets");

			float y = foldRect.yMax + OFFSET;

			var keyRect = new Rect(position.x, y, position.width, EditorGUI.GetPropertyHeight(keyProp, true));
			EditorGUI.PropertyField(keyRect, keyProp, true);
			y = keyRect.yMax + OFFSET;

			var rpmRect = new Rect(position.x, y, position.width, EditorGUI.GetPropertyHeight(rpmProp, true));
			EditorGUI.PropertyField(rpmRect, rpmProp, true);
			y = rpmRect.yMax + OFFSET;

			var limiterRect = new Rect(position.x, y, position.width, EditorGUI.GetPropertyHeight(limiterProp, true));
			EditorGUI.PropertyField(limiterRect, limiterProp, true);
			y = limiterRect.yMax + 6.0f;

			var idsLabelRect = new Rect(position.x, y, position.width, line);
			EditorGUI.LabelField(idsLabelRect, "Targets (space / comma / semicolon)");
			y = idsLabelRect.yMax + OFFSET;

			string key = MakeKey(property, idsProp);
			string text = GetOrBuildText(idsProp, key);

			float minTextHeight = line * 3.0f;
			float textHeight = Mathf.Max(minTextHeight, EditorStyles.textArea.CalcHeight(new GUIContent(text), position.width));

			var textRect = new Rect(position.x, y, position.width, textHeight);

			EditorGUI.BeginChangeCheck();
			string newText = EditorGUI.TextArea(textRect, text);
			if (EditorGUI.EndChangeCheck()) {
				textCache_[key] = newText;

				if (TryParse(newText, 1, out var parsed, out string parseError, out string info)) {
					ApplyToProperty(idsProp, parsed);

					errorCache_[key] = string.Empty;
					infoCache_[key] = info ?? string.Empty;
					textCache_[key] = BuildTextFromProperty(idsProp);
				}
				else {
					errorCache_[key] = parseError ?? "Invalid input";
					infoCache_[key] = string.Empty;
				}
			}

			y = textRect.yMax + DOUBLE_OFFSET;

			if (errorCache_.TryGetValue(key, out string err) && !string.IsNullOrEmpty(err)) {
				var helpRect = new Rect(position.x, y, position.width, line * 2.2f);
				EditorGUI.HelpBox(helpRect, err, MessageType.Error);
			}
			else if (infoCache_.TryGetValue(key, out string info) && !string.IsNullOrEmpty(info)) {
				var helpRect = new Rect(position.x, y, position.width, line * 2.0f);
				EditorGUI.HelpBox(helpRect, info, MessageType.Info);
			}

			EditorGUI.indentLevel--;
			EditorGUI.EndProperty();
		}

		private static bool TryParse(string text, int minInclusive, out List<int> result, out string error, out string info) {
			result = new List<int>();
			error = string.Empty;
			info = string.Empty;

			string[] tokens = SplitRegex.Split(text ?? string.Empty);
			var seen = new HashSet<int>();
			int duplicatesRemoved = 0;

			foreach (string token in tokens) {
				if (string.IsNullOrWhiteSpace(token)) {
					continue;
				}

				if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)) {
					error = $"Bad token '{token}'. Use numbers separated by space, comma, or semicolon.";
					return false;
				}

				if (value < minInclusive) {
					error = $"All values must be >= {minInclusive}. Found {value}.";
					return false;
				}

				if (!seen.Add(value)) {
					duplicatesRemoved++;
					continue;
				}

				result.Add(value);
			}

			if (duplicatesRemoved > 0) {
				info = $"Removed {duplicatesRemoved} duplicate value(s).";
			}

			return true;
		}

		private static void ApplyToProperty(SerializedProperty property, List<int> values) {
			property.arraySize = values.Count;
			for (int i = 0; i < values.Count; i++) {
				property.GetArrayElementAtIndex(i).intValue = values[i];
			}
		}

		private static string MakeKey(SerializedProperty parent, SerializedProperty listProp) {
			int id = parent.serializedObject.targetObject != null ? parent.serializedObject.targetObject.GetInstanceID() : 0;
			return id.ToString(CultureInfo.InvariantCulture) + "|" + listProp.propertyPath;
		}

		private static string GetOrBuildText(SerializedProperty listProp, string key) {
			if (textCache_.TryGetValue(key, out string cached)) {
				return cached;
			}

			string built = BuildTextFromProperty(listProp);
			textCache_[key] = built;
			return built;
		}

		private static string BuildTextFromProperty(SerializedProperty listProp) {
			int n = listProp.arraySize;
			if (n <= 0) {
				return string.Empty;
			}

			string[] parts = new string[n];
			for (int i = 0; i < n; i++) {
				parts[i] = listProp.GetArrayElementAtIndex(i).intValue.ToString(CultureInfo.InvariantCulture);
			}

			return string.Join(", ", parts);
		}
	}
}