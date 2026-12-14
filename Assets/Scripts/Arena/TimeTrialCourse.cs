using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// 4-gate surf & bhop speedrun course built across the active arena during Time Trial mode.
    /// Saves per-map best time in PlayerPrefs and tracks peak horizontal u/s.
    /// </summary>
    public class TimeTrialCourse : MonoBehaviour
    {
        public bool isRunning { get; private set; }
        public bool finishedLastRun { get; private set; }
        public float currentTimer { get; private set; }
        public float lastFinishTime { get; private set; }
        public float peakRunUps { get; private set; }
        public int nextCheckpointIndex { get; private set; }
        public int totalCheckpoints => _checkpoints.Length;

        private Vector3[] _checkpoints = new Vector3[4];
        private GameObject[] _gateVisuals = new GameObject[4];
        private Renderer[] _gateRenderers = new Renderer[4];
        private ArenaMapId _mapId;
        private Transform _player;
        private QuakeMovement _move;

        private struct GhostSample { public float t; public Vector3 pos; public float yaw; }
        private readonly List<GhostSample> _runSamples = new List<GhostSample>(256);
        private readonly List<GhostSample> _pbSamples = new List<GhostSample>(256);
        private float _sampleTimer;
        private GameObject _ghostVisual;

        public float BestTimeSeconds => PlayerPrefs.GetFloat($"LowFi_TTBest_{(int)_mapId}", 0f);

        public void BuildCourse(ArenaMapBuilder map, Transform player, QuakeMovement move)
        {
            ClearCourse();
            _player = player;
            _move = move;
            _mapId = map != null ? map.currentMap : ArenaMapId.CyberArena;

            Vector3 sA = map != null && map.spawnA != null ? map.spawnA.position : new Vector3(0f, 0.5f, -20f);
            Vector3 sB = map != null && map.spawnB != null ? map.spawnB.position : new Vector3(0f, 0.5f, 20f);

            _checkpoints[0] = sA + new Vector3(-11f, 1.5f, 10f);
            _checkpoints[1] = new Vector3(0f, Mathf.Max(sA.y, sB.y) + 3.2f, 0f);
            _checkpoints[2] = sB + new Vector3(11f, 1.5f, -10f);
            _checkpoints[3] = sB + new Vector3(0f, 1.5f, -2f);

            for (int i = 0; i < _checkpoints.Length; i++)
            {
                GameObject gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                gate.name = $"TT_Gate_{i}";
                gate.transform.SetParent(transform, false);
                gate.transform.position = _checkpoints[i];
                gate.transform.localScale = new Vector3(3.2f, 4.2f, 0.45f);
                Destroy(gate.GetComponent<Collider>());
                Renderer r = gate.GetComponent<Renderer>();
                _gateVisuals[i] = gate;
                _gateRenderers[i] = r;
            }

            LoadBestGhost();
            ResetRun();
        }

        public void ResetRun()
        {
            isRunning = true;
            finishedLastRun = false;
            currentTimer = 0f;
            peakRunUps = 0f;
            nextCheckpointIndex = 0;
            _sampleTimer = 0f;
            _runSamples.Clear();
            EnsureGhostVisual();
            UpdateGateColors();
        }

        public void ClearCourse()
        {
            isRunning = false;
            if (_ghostVisual != null) { Destroy(_ghostVisual); _ghostVisual = null; }
            for (int i = 0; i < _gateVisuals.Length; i++)
            {
                if (_gateVisuals[i] != null) Destroy(_gateVisuals[i]);
                _gateVisuals[i] = null;
                _gateRenderers[i] = null;
            }
        }

        private void EnsureGhostVisual()
        {
            if (_pbSamples.Count < 2)
            {
                if (_ghostVisual != null) _ghostVisual.SetActive(false);
                return;
            }
            if (_ghostVisual == null)
            {
                _ghostVisual = new GameObject("TT_GhostRunner");
                Color ghostCol = new Color(0.25f, 0.95f, 1f);
                Material gMat = ProceduralTextures.CreateRetroMaterial(ghostCol, ProceduralTextures.SolidWhite, Vector2.one, ghostCol * 0.9f, 0f);
                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.transform.SetParent(_ghostVisual.transform, false);
                body.transform.localScale = new Vector3(0.68f, 1.15f, 0.42f);
                Destroy(body.GetComponent<Collider>());
                body.GetComponent<Renderer>().material = gMat;

                GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
                head.transform.SetParent(_ghostVisual.transform, false);
                head.transform.localPosition = new Vector3(0f, 0.78f, 0f);
                head.transform.localScale = new Vector3(0.42f, 0.42f, 0.42f);
                Destroy(head.GetComponent<Collider>());
                head.GetComponent<Renderer>().material = gMat;
            }
            _ghostVisual.SetActive(true);
        }

        private void LoadBestGhost()
        {
            _pbSamples.Clear();
            string raw = PlayerPrefs.GetString($"LowFi_TTGhost_{(int)_mapId}", "");
            if (string.IsNullOrEmpty(raw)) return;
            string[] entries = raw.Split(';');
            for (int i = 0; i < entries.Length; i++)
            {
                string[] parts = entries[i].Split(',');
                if (parts.Length == 5 &&
                    float.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float t) &&
                    float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x) &&
                    float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y) &&
                    float.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float z) &&
                    float.TryParse(parts[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float yaw))
                {
                    _pbSamples.Add(new GhostSample { t = t, pos = new Vector3(x, y, z), yaw = yaw });
                }
            }
        }

        private void SaveBestGhost()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder(_runSamples.Count * 28);
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            for (int i = 0; i < _runSamples.Count; i++)
            {
                if (i > 0) sb.Append(';');
                var s = _runSamples[i];
                sb.AppendFormat(inv, "{0:F2},{1:F2},{2:F2},{3:F2},{4:F0}", s.t, s.pos.x, s.pos.y, s.pos.z, s.yaw);
            }
            PlayerPrefs.SetString($"LowFi_TTGhost_{(int)_mapId}", sb.ToString());
        }

        private void UpdateGateColors()
        {
            for (int i = 0; i < _gateVisuals.Length; i++)
            {
                if (_gateVisuals[i] == null || _gateRenderers[i] == null) continue;
                bool active = i == nextCheckpointIndex;
                bool passed = i < nextCheckpointIndex;
                Color c = active ? new Color(0.25f, 1f, 0.55f) : (passed ? new Color(0.25f, 0.3f, 0.35f) : new Color(1f, 0.78f, 0.2f));
                _gateRenderers[i].material = ProceduralTextures.CreateRetroMaterial(
                    c, ProceduralTextures.SolidWhite, Vector2.one, c * (active ? 0.9f : 0.25f), 0f);
                _gateVisuals[i].SetActive(!passed);
            }
        }

        private void Update()
        {
            if (!isRunning || _player == null) return;

            currentTimer += Time.deltaTime;
            if (_move != null)
            {
                float ups = _move.HorizontalSpeed * 32f;
                if (ups > peakRunUps) peakRunUps = ups;
            }

            _sampleTimer += Time.deltaTime;
            if (_sampleTimer >= 0.08f && _runSamples.Count < 750)
            {
                _sampleTimer = 0f;
                _runSamples.Add(new GhostSample
                {
                    t = currentTimer,
                    pos = _player.position,
                    yaw = _move != null ? _move.yaw : _player.eulerAngles.y
                });
            }

            if (_ghostVisual != null && _ghostVisual.activeSelf && _pbSamples.Count >= 2)
            {
                int idx = 0;
                while (idx + 1 < _pbSamples.Count && _pbSamples[idx + 1].t <= currentTimer) idx++;
                if (idx + 1 < _pbSamples.Count)
                {
                    var a = _pbSamples[idx];
                    var b = _pbSamples[idx + 1];
                    float frac = Mathf.Clamp01((currentTimer - a.t) / Mathf.Max(0.001f, b.t - a.t));
                    _ghostVisual.transform.position = Vector3.Lerp(a.pos, b.pos, frac);
                    _ghostVisual.transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(a.yaw, b.yaw, frac), 0f);
                }
            }

            if (nextCheckpointIndex < _checkpoints.Length)
            {
                Vector3 gatePos = _checkpoints[nextCheckpointIndex];
                if (_gateVisuals[nextCheckpointIndex] != null)
                    _gateVisuals[nextCheckpointIndex].transform.Rotate(Vector3.up, 75f * Time.deltaTime, Space.Self);

                if (Vector3.Distance(_player.position, gatePos) <= 3.6f)
                {
                    nextCheckpointIndex++;
                    if (nextCheckpointIndex >= _checkpoints.Length)
                    {
                        lastFinishTime = currentTimer;
                        finishedLastRun = true;
                        float prevBest = BestTimeSeconds;
                        if (prevBest <= 0f || currentTimer < prevBest)
                        {
                            PlayerPrefs.SetFloat($"LowFi_TTBest_{(int)_mapId}", currentTimer);
                            SaveBestGhost();
                            _pbSamples.Clear();
                            _pbSamples.AddRange(_runSamples);
                            PlayerPrefs.Save();
                        }
                        ProceduralRetroAudio.PlayFrag();
                        UpdateGateColors();
                    }
                    else
                    {
                        ProceduralRetroAudio.PlayPickup();
                        UpdateGateColors();
                    }
                }
            }
        }
    }
}
