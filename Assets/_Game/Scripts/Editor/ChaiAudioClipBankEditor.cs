using UnityEditor;
using UnityEngine;
using ChaiThela.Audio;

namespace ChaiThela.EditorTools
{
    /// <summary>
    /// Custom Inspector for ChaiAudioClipBankSO:
    /// - Drag-and-drop clips with per-entry Start/End trim sliders
    /// - Live Edit-Mode Preview / Stop buttons (plays strictly [Start -> End] without entering Play Mode!)
    /// </summary>
    [CustomEditor(typeof(ChaiAudioClipBankSO))]
    public class ChaiAudioClipBankEditor : Editor
    {
        private static AudioSource _previewSource;
        private static GameObject _previewGo;
        private static string _playingId;
        private static double _previewEndDsp;
        private static bool _updateHooked;

        private void OnDisable()
        {
            StopPreview();
        }

        [MenuItem("Chai Thela/Tools/Create Audio Clip Bank Asset", false, 52)]
        public static void CreateBankAsset()
        {
            const string folder = "Assets/_Game/Audio";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Game"))
                    AssetDatabase.CreateFolder("Assets", "_Game");
                AssetDatabase.CreateFolder("Assets/_Game", "Audio");
            }
            const string path = "Assets/_Game/Audio/ChaiAudioClipBank.asset";
            var existing = AssetDatabase.LoadAssetAtPath<ChaiAudioClipBankSO>(path);
            if (existing != null)
            {
                Selection.activeObject = existing;
                EditorGUIUtility.PingObject(existing);
                return;
            }
            var asset = ScriptableObject.CreateInstance<ChaiAudioClipBankSO>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            ChaiAudioClipBankSO bank = (ChaiAudioClipBankSO)target;

            EditorGUILayout.HelpBox(
                "Drag & drop AudioClips below. Set Start / End seconds to trim any clip, and hit Preview to hear ONLY that slice live in Edit Mode!",
                MessageType.Info);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Stop Preview", GUILayout.Height(24)))
                StopPreview();
            if (GUILayout.Button("+ Add Sound Slot", GUILayout.Height(24)))
            {
                Undo.RecordObject(bank, "Add Audio Slot");
                bank.Entries.Add(new TrimmedAudioEntry { Id = $"NewSound_{bank.Entries.Count}" });
                EditorUtility.SetDirty(bank);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6);

            for (int i = 0; i < bank.Entries.Count; i++)
            {
                var e = bank.Entries[i];
                if (e == null) continue;

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();

                EditorGUI.BeginChangeCheck();
                string newId = EditorGUILayout.TextField(e.Id, GUILayout.Width(150));
                AudioClip newClip = (AudioClip)EditorGUILayout.ObjectField(e.Clip, typeof(AudioClip), false);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(bank, "Edit Audio Entry");
                    e.Id = newId;
                    if (e.Clip != newClip)
                    {
                        e.Clip = newClip;
                        e.StartTime = 0f;
                        e.EndTime = newClip != null ? newClip.length : 0f;
                    }
                    EditorUtility.SetDirty(bank);
                }

                bool isThisPlaying = _playingId == e.Id && _previewSource != null && _previewSource.isPlaying;
                GUI.enabled = e.Clip != null;
                if (GUILayout.Button(isThisPlaying ? "■ Stop" : "▶ Preview", GUILayout.Width(76)))
                {
                    if (isThisPlaying) StopPreview();
                    else StartPreview(e);
                }
                GUI.enabled = true;

                if (GUILayout.Button("X", GUILayout.Width(22)))
                {
                    Undo.RecordObject(bank, "Remove Audio Slot");
                    if (_playingId == e.Id) StopPreview();
                    bank.Entries.RemoveAt(i);
                    EditorUtility.SetDirty(bank);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                if (e.Clip != null)
                {
                    float clipLen = Mathf.Max(0.01f, e.Clip.length);
                    float startVal = Mathf.Clamp(e.StartTime, 0f, clipLen);
                    float endVal = (e.EndTime > startVal + 0.01f && e.EndTime <= clipLen) ? e.EndTime : clipLen;

                    EditorGUI.BeginChangeCheck();
                    EditorGUILayout.MinMaxSlider(
                        $"Trim ({startVal:0.00}s → {endVal:0.00}s / {clipLen:0.00}s)",
                        ref startVal, ref endVal, 0f, clipLen);

                    EditorGUILayout.BeginHorizontal();
                    startVal = EditorGUILayout.FloatField("Start (s)", startVal);
                    endVal = EditorGUILayout.FloatField("End (s)", endVal);
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.BeginHorizontal();
                    float vol = EditorGUILayout.Slider("Vol", e.Volume, 0f, 1.5f);
                    bool loop = EditorGUILayout.ToggleLeft("Loop", e.Loop, GUILayout.Width(52));
                    EditorGUILayout.EndHorizontal();

                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(bank, "Edit Audio Trim");
                        e.StartTime = Mathf.Clamp(startVal, 0f, clipLen);
                        e.EndTime = Mathf.Clamp(endVal, e.StartTime + 0.01f, clipLen);
                        e.Volume = vol;
                        e.Loop = loop;
                        EditorUtility.SetDirty(bank);
                    }
                }

                EditorGUILayout.EndVertical();
            }

            serializedObject.ApplyModifiedProperties();
        }

        private static void StartPreview(TrimmedAudioEntry entry)
        {
            if (entry == null || entry.Clip == null) return;
            StopPreview();

            if (_previewGo == null)
            {
                _previewGo = new GameObject("__ChaiAudioPreview__")
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                _previewSource = _previewGo.AddComponent<AudioSource>();
                _previewSource.playOnAwake = false;
                _previewSource.spatialBlend = 0f;
            }

            float start = Mathf.Clamp(entry.StartTime, 0f, entry.Clip.length);
            float end = entry.EffectiveEndTime;
            float dur = Mathf.Max(0.05f, end - start);

            _previewSource.clip = entry.Clip;
            _previewSource.volume = Mathf.Clamp01(entry.Volume);
            _previewSource.pitch = 1f;
            _previewSource.loop = false;
            _previewSource.time = start;

            double now = AudioSettings.dspTime + 0.015;
            _previewSource.PlayScheduled(now);
            _previewSource.SetScheduledEndTime(now + dur);
            _previewEndDsp = now + dur;
            _playingId = entry.Id;

            if (!_updateHooked)
            {
                _updateHooked = true;
                EditorApplication.update += PollPreview;
            }
        }

        private static void PollPreview()
        {
            if (_previewSource == null || !_previewSource.isPlaying || AudioSettings.dspTime >= _previewEndDsp + 0.05)
                StopPreview();
        }

        private static void StopPreview()
        {
            if (_previewSource != null)
            {
                _previewSource.Stop();
                _previewSource.clip = null;
            }
            if (_previewGo != null)
            {
                DestroyImmediate(_previewGo);
                _previewGo = null;
                _previewSource = null;
            }
            _playingId = null;
            if (_updateHooked)
            {
                _updateHooked = false;
                EditorApplication.update -= PollPreview;
            }
        }
    }
}
