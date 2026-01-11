using System;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Editor {
	[CustomEditor(typeof(SoundsMeta))]
	public class SoundPackEditor : BaseMetaEditor<SoundsMeta> {
		private SerializedProperty idProp_;
		private SerializedProperty nameProp_;
		private SerializedProperty bankTypeProp_;
		private SerializedProperty bankProp_;
		private SerializedProperty guidsProp_;
		private SerializedProperty versionProp_;
		private SerializedProperty descriptionProp_;
		private SerializedProperty soundsProp_;

		private ReorderableList list_;

		private GUIStyle richBoldStyle_;

		public SoundPackEditor() : base(false) { }

		private void OnEnable() {
			if (targets == null || targets.Length == 0) {
				return;
			}

			foreach (var t in targets) {
				if (!t) {
					return;
				}
			}

			richBoldStyle_ = new GUIStyle(EditorStyles.boldLabel) {
				richText = true,
				wordWrap = true
			};

			idProp_ = serializedObject.FindProperty("Id");
			nameProp_ = serializedObject.FindProperty("Name");
			bankTypeProp_ = serializedObject.FindProperty("BankType");
			bankProp_ = serializedObject.FindProperty("SoundBank");
			guidsProp_ = serializedObject.FindProperty("Guids");
			versionProp_ = serializedObject.FindProperty("Version");
			descriptionProp_ = serializedObject.FindProperty("Description");
			soundsProp_ = serializedObject.FindProperty("Sounds");

			list_ = new ReorderableList(serializedObject, soundsProp_, true, true, true, true) {
				drawHeaderCallback = rect => {
					EditorGUI.LabelField(rect, "Sounds");
				},

				elementHeightCallback = index => {
					var el = soundsProp_.GetArrayElementAtIndex(index);
					return EditorGUI.GetPropertyHeight(el, true) + 6;
				},

				drawElementCallback = (rect, index, _, _) => {
					var el = soundsProp_.GetArrayElementAtIndex(index);

					const float OFFSET = 12f;
					rect.xMin += OFFSET;
					rect.width -= OFFSET;

					rect.height = EditorGUI.GetPropertyHeight(el, true);

					var label = el.managedReferenceValue is SoundMetaBase obj
						? $"{obj.Type}  |  Id: {obj.Key}"
						: $"#{index}";

					EditorGUI.PropertyField(rect, el, new GUIContent(label), true);
				},

				onAddDropdownCallback = (rect, _) => {
					var menu = new GenericMenu();

					foreach (SoundType t in Enum.GetValues(typeof(SoundType))) {
						menu.AddItem(new GUIContent(t.ToString()), false, () => AddSound(t));
					}

					menu.DropDown(rect);
				},

				onRemoveCallback = l => {
					if (l.index < 0 || l.index >= soundsProp_.arraySize) {
						return;
					}

					serializedObject.Update();

					var el = soundsProp_.GetArrayElementAtIndex(l.index);
					el.managedReferenceValue = null;

					soundsProp_.DeleteArrayElementAtIndex(l.index);
					if (l.index < soundsProp_.arraySize) {
						soundsProp_.DeleteArrayElementAtIndex(l.index);
					}

					serializedObject.ApplyModifiedProperties();
				}
			};
		}

		public override void OnInspectorGUI() {
			serializedObject.Update();

			EditorGUILayout.LabelField("Each field has a tooltip. Hold the cursor over it to see the tooltip.", EditorStyles.boldLabel);

			EditorGUILayout.PropertyField(idProp_);
			EditorGUILayout.PropertyField(nameProp_);
			EditorGUILayout.PropertyField(bankTypeProp_);

			if (bankTypeProp_.intValue != (int) SoundBankType.Kino) {
				EditorGUILayout.Space(8);

				var content = new GUIContent(
					"Sound conversions from other games are intended for <color=yellow>personal use</color> only.\n"
					+ "Sharing those sounds publicly is only allowed if you have permission from the original mod's author.\n"
					+ "If someone files a complaint about you sharing stolen content, you can get <color=red>banned</color> from sharing and(or) from the mod."
				);

				float width = EditorGUIUtility.currentViewWidth - 40f;
				float height = richBoldStyle_.CalcHeight(content, width);

				var rect = EditorGUILayout.GetControlRect(false, height);
				EditorGUI.LabelField(rect, content, richBoldStyle_);

				EditorGUILayout.Space(8);
			}

			EditorGUILayout.PropertyField(bankProp_);
			EditorGUILayout.PropertyField(guidsProp_);
			EditorGUILayout.PropertyField(versionProp_);
			EditorGUILayout.PropertyField(descriptionProp_);

			EditorGUILayout.Space(8);
			list_.DoLayoutList();

			EditorGUILayout.Space(12);

			base.OnInspectorGUI();
		}

		private void AddSound(SoundType type) {
			serializedObject.Update();

			var pack = (SoundsMeta) target;

			var instance = SoundMetaRegistry.Create(type);
			instance.Key = type.ToString();

			var index = soundsProp_.arraySize;
			soundsProp_.InsertArrayElementAtIndex(index);

			var element = soundsProp_.GetArrayElementAtIndex(index);
			element.managedReferenceValue = instance;

			serializedObject.ApplyModifiedProperties();

			EditorUtility.SetDirty(pack);
		}
	}
}