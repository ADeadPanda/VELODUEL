using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// True actor + shot replay Killcam system.
    /// Buffers ~2.5s of player/opponent transforms, aim angles, weapon slots, and fired shots/melee arcs,
    /// then replays the killing sequence using clean visual dummies, re-emitted tracers, slow-mo impact gibs,
    /// and a toggleable [C] Killer POV / Action Chase Camera.
    /// </summary>
    public class KillcamRecorder : MonoBehaviour
    {
        public static KillcamRecorder Instance { get; private set; }

        private struct FrameSample
        {
            public float time;
            public Vector3 localPos;
            public float localYaw;
            public float localPitch;
            public WeaponSlot localWeapon;
            public Vector3 oppPos;
            public float oppYaw;
            public WeaponSlot oppWeapon;
            public bool oppActive;
        }

        private struct ShotSample
        {
            public float time;
            public Vector3 start;
            public Vector3 end;
            public Color color;
            public float width;
            public float life;
            public bool played;
        }

        private readonly List<FrameSample> _buffer = new List<FrameSample>(120);
        private readonly List<ShotSample> _shots = new List<ShotSample>(64);
        private float _sampleTimer;

        private Transform _localPlayer;
        private QuakeMovement _localMove;
        private WeaponController _localWeapons;
        private Transform _opponent;
        private OpponentVisual _oppVisual;

        public bool IsPlaying { get; private set; }
        public bool KillerPovMode { get; private set; } = true;
        public float ProgressNormalized { get; private set; }
        public string BannerText { get; private set; } = "";
        public string SubLabelText { get; private set; } = "";

        private bool _localWasKilled;
        private bool _impactTriggered;
        private float _replayStartTime;
        private float _replayEndTime;
        private float _replayTime;
        private float _postImpactHold;
        private Vector3 _fallbackVictimPos;
        private Vector3 _fallbackKillerPos;

        private Transform _savedParent;
        private Vector3 _savedLocalPos;
        private Quaternion _savedLocalRot;
        private float _savedFov = 98f;
        private bool _wasViewmodelActive = true;

        private GameObject _localDummyGo;
        private OpponentVisual _localDummyVis;
        private GameObject _oppDummyGo;
        private OpponentVisual _oppDummyVis;

        private void Awake()
        {
            Instance = this;
        }

        public void Bind(
            Transform localPlayer,
            QuakeMovement localMove,
            WeaponController localWeapons,
            Transform opponent,
            OpponentVisual oppVisual)
        {
            _localPlayer = localPlayer;
            _localMove = localMove;
            _localWeapons = localWeapons;
            _opponent = opponent;
            _oppVisual = oppVisual;
            _buffer.Clear();
            _shots.Clear();
        }

        public void ResetBuffer()
        {
            StopPlayback();
            _buffer.Clear();
            _shots.Clear();
        }

        public void RecordShot(Vector3 start, Vector3 end, Color color, float width = 0.05f, float life = 0.22f)
        {
            if (IsPlaying || _localPlayer == null) return;
            _shots.Add(new ShotSample
            {
                time = Time.time,
                start = start,
                end = end,
                color = color,
                width = width,
                life = life,
                played = false
            });
            if (_shots.Count > 60)
                _shots.RemoveAt(0);
        }

        public void StartReplay(bool localWasKilled, Vector3 victimPos, Vector3 killerPos, string headline, string weaponTag)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            if (IsPlaying) StopPlayback();

            _localWasKilled = localWasKilled;
            _fallbackVictimPos = victimPos;
            _fallbackKillerPos = killerPos;
            BannerText = headline;
            SubLabelText = weaponTag;
            KillerPovMode = localWasKilled; // Watch the opponent's POV when you get killed, cinematic action cam on frags!

            _savedParent = cam.transform.parent;
            _savedLocalPos = cam.transform.localPosition;
            _savedLocalRot = cam.transform.localRotation;
            _savedFov = cam.fieldOfView;
            cam.transform.SetParent(null, true);

            if (_localWeapons != null && _localWeapons.viewmodel != null)
            {
                _wasViewmodelActive = _localWeapons.viewmodel.gameObject.activeSelf;
                _localWeapons.viewmodel.gameObject.SetActive(false);
            }
            if (_opponent != null)
                _opponent.gameObject.SetActive(false);

            SpawnReplayDummies();

            float now = Time.time;
            if (_buffer.Count >= 2)
            {
                _replayEndTime = _buffer[_buffer.Count - 1].time;
                _replayStartTime = Mathf.Max(_buffer[0].time, _replayEndTime - 2.0f);
            }
            else
            {
                _replayEndTime = now;
                _replayStartTime = now - 1.5f;
            }

            for (int i = 0; i < _shots.Count; i++)
            {
                ShotSample s = _shots[i];
                s.played = s.time < _replayStartTime - 0.05f;
                _shots[i] = s;
            }

            _replayTime = _replayStartTime;
            _postImpactHold = 0.65f;
            _impactTriggered = false;
            ProgressNormalized = 0f;
            IsPlaying = true;
        }

        public void StopPlayback()
        {
            if (!IsPlaying) return;
            IsPlaying = false;
            ProgressNormalized = 0f;

            DestroyReplayDummies();

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.fieldOfView = _savedFov;
                if (_savedParent != null)
                {
                    cam.transform.SetParent(_savedParent, false);
                    cam.transform.localPosition = _savedLocalPos;
                    cam.transform.localRotation = _savedLocalRot;
                }
            }

            if (_localWeapons != null && _localWeapons.viewmodel != null)
                _localWeapons.viewmodel.gameObject.SetActive(_wasViewmodelActive);
        }

        private void SpawnReplayDummies()
        {
            DestroyReplayDummies();

            // Local player dummy
            _localDummyGo = new GameObject("KC_LocalDummy");
            _localDummyVis = _localDummyGo.AddComponent<OpponentVisual>();
            _localDummyVis.BuildVisual(null, new Color(0.18f, 0.85f, 1f));
            foreach (var col in _localDummyGo.GetComponentsInChildren<Collider>(true))
                Destroy(col);
            bool localOwner = BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid);
            _localDummyVis.SetOwnerFlair(localOwner);
            _localDummyVis.SetCosmetics(ProgressionRegistry.SelectedVisorIdx, ProgressionRegistry.SelectedTrailIdx);
            if (_localWeapons != null)
            {
                _localDummyVis.SetWeaponColor(_localWeapons.currentSlot);
                _localDummyVis.SetBackMelee(_localWeapons.equippedMelee, localOwner);
                _localDummyVis.SetQuadAura(_localWeapons.IsQuadActive);
            }

            // Opponent dummy
            _oppDummyGo = new GameObject("KC_OppDummy");
            _oppDummyVis = _oppDummyGo.AddComponent<OpponentVisual>();
            _oppDummyVis.BuildVisual(null, new Color(0.95f, 0.22f, 0.26f));
            foreach (var col in _oppDummyGo.GetComponentsInChildren<Collider>(true))
                Destroy(col);
            if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession)
            {
                bool remOwner = BanRegistry.IsOwnerHwid(Net1v1Manager.Instance.RemoteUuid);
                _oppDummyVis.SetOwnerFlair(remOwner);
                _oppDummyVis.SetCosmetics(Net1v1Manager.Instance.RemoteVisorIdx, Net1v1Manager.Instance.RemoteTrailIdx);
                _oppDummyVis.SetQuadAura(Net1v1Manager.Instance.RemoteQuadActive);
            }
        }

        private void DestroyReplayDummies()
        {
            if (_localDummyGo != null) { Destroy(_localDummyGo); _localDummyGo = null; _localDummyVis = null; }
            if (_oppDummyGo != null) { Destroy(_oppDummyGo); _oppDummyGo = null; _oppDummyVis = null; }
        }

        private void Update()
        {
            if (IsPlaying)
            {
                UpdatePlayback();
                return;
            }

            if (_localPlayer == null) return;
            _sampleTimer += Time.deltaTime;
            if (_sampleTimer >= 0.025f)
            {
                _sampleTimer = 0f;
                WeaponSlot oppW = WeaponSlot.Pistol;
                if (_oppVisual != null)
                    oppW = _oppVisual.CurrentWeaponSlot;

                _buffer.Add(new FrameSample
                {
                    time = Time.time,
                    localPos = _localPlayer.position,
                    localYaw = _localMove != null ? _localMove.yaw : _localPlayer.eulerAngles.y,
                    localPitch = _localMove != null ? _localMove.pitch : 0f,
                    localWeapon = _localWeapons != null ? _localWeapons.currentSlot : WeaponSlot.Pistol,
                    oppPos = _opponent != null && _opponent.gameObject.activeInHierarchy ? _opponent.position : _fallbackVictimPos,
                    oppYaw = _opponent != null ? _opponent.eulerAngles.y : 0f,
                    oppWeapon = oppW,
                    oppActive = _opponent != null && _opponent.gameObject.activeInHierarchy
                });

                if (_buffer.Count > 110)
                    _buffer.RemoveAt(0);
            }
        }

        private void UpdatePlayback()
        {
            if (KeybindsConfig.GetKeyDown(GameBindAction.KillcamTogglePov))
                KillerPovMode = !KillerPovMode;

            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float totalSpan = Mathf.Max(0.25f, _replayEndTime - _replayStartTime);
            float frac = Mathf.Clamp01((_replayTime - _replayStartTime) / totalSpan);

            // Smooth playback ramp: 1.0x action lead-up, then 0.36x dramatic slow-mo right before impact
            if (!_impactTriggered)
            {
                float speedScale = frac > 0.68f ? 0.36f : 0.95f;
                _replayTime += udt * speedScale;
                if (_replayTime >= _replayEndTime)
                {
                    _replayTime = _replayEndTime;
                    TriggerImpactBurst();
                }
            }
            else
            {
                _postImpactHold -= udt;
                if (_postImpactHold <= 0f)
                {
                    StopPlayback();
                    return;
                }
            }

            ProgressNormalized = _impactTriggered
                ? Mathf.Lerp(0.78f, 1f, 1f - Mathf.Clamp01(_postImpactHold / 0.65f))
                : Mathf.Clamp01((_replayTime - _replayStartTime) / totalSpan) * 0.78f;

            // Replay recorded beams & tracer arcs as _replayTime passes them
            for (int i = 0; i < _shots.Count; i++)
            {
                ShotSample s = _shots[i];
                if (!s.played && s.time <= _replayTime && s.time >= _replayStartTime - 0.1f)
                {
                    s.played = true;
                    _shots[i] = s;
                    RailBeamEffect.Spawn(s.start, s.end, s.color, s.width, s.life);
                }
            }

            SampleInterpolatedPose(
                _replayTime,
                out Vector3 locPos, out float locYaw, out float locPitch, out WeaponSlot locW,
                out Vector3 oppPos, out float oppYaw, out WeaponSlot oppW);

            if (_localDummyGo != null && _localDummyGo.activeSelf)
            {
                _localDummyGo.transform.position = locPos;
                _localDummyGo.transform.rotation = Quaternion.Euler(0f, locYaw, 0f);
                _localDummyVis?.SetWeaponColor(locW);
            }
            if (_oppDummyGo != null && _oppDummyGo.activeSelf)
            {
                _oppDummyGo.transform.position = oppPos;
                _oppDummyGo.transform.rotation = Quaternion.Euler(0f, oppYaw, 0f);
                _oppDummyVis?.SetWeaponColor(oppW);
            }

            UpdateKillcamCamera(locPos, locYaw, locPitch, oppPos, oppYaw, frac, udt);
        }

        private void TriggerImpactBurst()
        {
            _impactTriggered = true;
            GameObject victimDummy = _localWasKilled ? _localDummyGo : _oppDummyGo;
            OpponentVisual vVis = _localWasKilled ? _localDummyVis : _oppDummyVis;
            GameObject killerDummy = _localWasKilled ? _oppDummyGo : _localDummyGo;

            if (victimDummy != null)
            {
                Color bodyC = vVis != null ? vVis.TeamColor : Color.red;
                Color visorC = vVis != null ? vVis.VisorColor : Color.yellow;
                Vector3 blast = killerDummy != null
                    ? (victimDummy.transform.position - killerDummy.transform.position)
                    : Vector3.up;
                VoxelGibFX.Spawn(victimDummy.transform.position, bodyC, visorC, blast);
                victimDummy.SetActive(false);
            }
        }

        private void UpdateKillcamCamera(
            Vector3 locPos, float locYaw, float locPitch,
            Vector3 oppPos, float oppYaw,
            float frac, float udt)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 killerPos = _localWasKilled ? oppPos : locPos;
            float killerYaw = _localWasKilled ? oppYaw : locYaw;
            float killerPitch = _localWasKilled ? 0f : locPitch;
            Vector3 victimPos = _localWasKilled ? locPos : oppPos;

            if (KillerPovMode && !_impactTriggered)
            {
                // Crisp slightly pulled-back killer over-the-shoulder / eye POV tracking the victim
                Quaternion kRot = Quaternion.Euler(killerPitch, killerYaw, 0f);
                Vector3 eyePos = killerPos + Vector3.up * 0.72f;
                Vector3 toVictim = (victimPos + Vector3.up * 0.25f) - eyePos;
                if (_localWasKilled && toVictim.sqrMagnitude > 0.1f)
                    kRot = Quaternion.LookRotation(toVictim.normalized);

                Vector3 desiredPos = eyePos - (kRot * Vector3.forward) * 1.35f + (kRot * Vector3.right) * 0.36f + Vector3.up * 0.18f;
                if (Physics.Linecast(eyePos, desiredPos, out RaycastHit wallHit, ~0, QueryTriggerInteraction.Ignore))
                    desiredPos = wallHit.point + wallHit.normal * 0.18f;

                cam.transform.position = Vector3.Lerp(cam.transform.position, desiredPos, 18f * udt);
                cam.transform.LookAt(victimPos + Vector3.up * 0.32f);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 84f, 10f * udt);
                return;
            }

            // Dramatic Cinematic Action Orbit focusing cleanly on the final blow & explosion
            float panAngle = (frac * 50f - 25f) * Mathf.Deg2Rad;
            Vector3 dirFromKiller = (victimPos - killerPos);
            dirFromKiller.y = 0f;
            Vector3 baseDir = dirFromKiller.sqrMagnitude > 0.1f ? dirFromKiller.normalized : Vector3.forward;
            Vector3 sideDir = Vector3.Cross(Vector3.up, baseDir);
            Vector3 focusPt = _impactTriggered ? victimPos + Vector3.up * 0.35f : Vector3.Lerp(killerPos, victimPos, 0.55f) + Vector3.up * 0.45f;

            Vector3 idealPos = victimPos - baseDir * (Mathf.Cos(panAngle) * 4.2f) + sideDir * (Mathf.Sin(panAngle) * 3.6f) + Vector3.up * 1.85f;
            if (Physics.Linecast(focusPt, idealPos, out RaycastHit camWall, ~0, QueryTriggerInteraction.Ignore))
                idealPos = camWall.point + camWall.normal * 0.22f;

            cam.transform.position = Vector3.Lerp(cam.transform.position, idealPos, 14f * udt);
            cam.transform.LookAt(focusPt);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 76f, 8f * udt);
        }

        private void SampleInterpolatedPose(
            float t,
            out Vector3 locPos, out float locYaw, out float locPitch, out WeaponSlot locW,
            out Vector3 oppPos, out float oppYaw, out WeaponSlot oppW)
        {
            if (_buffer.Count == 0)
            {
                locPos = _localWasKilled ? _fallbackVictimPos : _fallbackKillerPos;
                locYaw = 0f; locPitch = 0f; locW = WeaponSlot.Railgun;
                oppPos = _localWasKilled ? _fallbackKillerPos : _fallbackVictimPos;
                oppYaw = 0f; oppW = WeaponSlot.Railgun;
                return;
            }
            if (_buffer.Count == 1 || t <= _buffer[0].time)
            {
                var f = _buffer[0];
                locPos = f.localPos; locYaw = f.localYaw; locPitch = f.localPitch; locW = f.localWeapon;
                oppPos = f.oppPos; oppYaw = f.oppYaw; oppW = f.oppWeapon;
                return;
            }
            if (t >= _buffer[_buffer.Count - 1].time)
            {
                var f = _buffer[_buffer.Count - 1];
                locPos = f.localPos; locYaw = f.localYaw; locPitch = f.localPitch; locW = f.localWeapon;
                oppPos = f.oppPos; oppYaw = f.oppYaw; oppW = f.oppWeapon;
                return;
            }

            int idx = 0;
            while (idx + 1 < _buffer.Count && _buffer[idx + 1].time <= t)
                idx++;

            var a = _buffer[idx];
            var b = _buffer[idx + 1];
            float u = Mathf.Clamp01((t - a.time) / Mathf.Max(0.0001f, b.time - a.time));

            locPos = Vector3.Lerp(a.localPos, b.localPos, u);
            locYaw = Mathf.LerpAngle(a.localYaw, b.localYaw, u);
            locPitch = Mathf.LerpAngle(a.localPitch, b.localPitch, u);
            locW = b.localWeapon;
            oppPos = Vector3.Lerp(a.oppPos, b.oppPos, u);
            oppYaw = Mathf.LerpAngle(a.oppYaw, b.oppYaw, u);
            oppW = b.oppWeapon;
        }
    }
}
