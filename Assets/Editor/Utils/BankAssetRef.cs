using System;
using UnityEditor;
using UnityEngine;

namespace Editor {
	[Serializable]
	public class BankAssetRef {
		[SerializeField]
		private string guid_;

		public string Guid {
			get => guid_;
			set => guid_ = value;
		}
	}

	[CustomPropertyDrawer(typeof(BankAssetRef))]
	public class BankAssetRefDrawer : PropertyDrawer {
		private const string EXT = ".bank";

		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
			EditorGUI.BeginProperty(position, label, property);

			var guidProp = property.FindPropertyRelative("guid_");
			string guid = guidProp.stringValue;
			string path = string.IsNullOrEmpty(guid) ? null : AssetDatabase.GUIDToAssetPath(guid);

			DefaultAsset current = null;
			if (!string.IsNullOrEmpty(path)) {
				current = AssetDatabase.LoadAssetAtPath<DefaultAsset>(path);
			}

			EditorGUI.BeginChangeCheck();
			var newObj = EditorGUI.ObjectField(position, label, current, typeof(DefaultAsset), false) as DefaultAsset;
			if (EditorGUI.EndChangeCheck()) {
				if (newObj) {
					string newPath = AssetDatabase.GetAssetPath(newObj);
					if (IsValidFile(newPath)) {
						guidProp.stringValue = AssetDatabase.AssetPathToGUID(newPath);
					}
					else {
						Debug.LogWarning($"[Kino]: Only {EXT} are allowed: {newPath}");
					}
				}
				else {
					guidProp.stringValue = string.Empty;
				}
			}

			EditorGUI.EndProperty();
		}

		private bool IsValidFile(string assetPath) {
			return !string.IsNullOrEmpty(assetPath) && assetPath.EndsWith(EXT, StringComparison.OrdinalIgnoreCase);
		}
	}
}