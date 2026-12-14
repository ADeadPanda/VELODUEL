using System;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Low-latency zero-dependency UDP Voice Chat (VOIP) using Unity Microphone capture,
    /// 8kHz G.711 mu-law compression (~8 KB/s), Push-to-Talk [Z] or Voice Activation, and jitter-buffered playback.
    /// </summary>
    public class VoipManager : MonoBehaviour
    {
        public static VoipManager Instance { get; private set; }

        public const int SampleRate = 8000;
        public const int ChunkSamples = 320; // 40ms frame
        private const int RingSamples = 16000; // 2.0s circular clip

        public static bool VoipEnabled { get; private set; } = true;
        public static bool PushToTalk { get; private set; } = true;
        public static float MicGain { get; private set; } = 1.25f;
        public static float VoiceVolume { get; private set; } = 0.95f;
        public static float VoiceThreshold { get; private set; } = 0.014f;
        public static int SelectedMicIdx { get; private set; }

        public bool LoopbackTest { get; set; }
        public bool IsLocalTransmitting { get; private set; }
        public float LocalMicLevel { get; private set; }
        public bool IsRemoteSpeaking => _remoteSpeakTimer > 0f;
        public float RemoteVoiceLevel { get; private set; }
        public string ActiveMicName { get; private set; } = "NONE";
        public bool HasMicrophone { get; private set; }

        private AudioClip _micClip;
        private AudioClip _outClip;
        private AudioSource _outSource;
        private int _micReadPos;
        private int _writeHead;
        private int _lastPlaySample;
        private float _remoteSpeakTimer;

        private readonly float[] _ringReadBuf = new float[SampleRate];
        private readonly float[] _chunkAcc = new float[ChunkSamples * 2];
        private int _chunkAccLen;
        private readonly byte[] _ulawOut = new byte[ChunkSamples];
        private readonly float[] _decodeBuf = new float[ChunkSamples];
        private const int ClearBlockSize = 160;
        private readonly float[] _zeroBlock = new float[ClearBlockSize];

        public static void EnsureInitialized()
        {
            if (Instance != null) return;
            VoipEnabled = PlayerPrefs.GetInt("LowFi_VoipOn", 1) == 1;
            PushToTalk = PlayerPrefs.GetInt("LowFi_VoipPtt", 1) == 1;
            MicGain = Mathf.Clamp(PlayerPrefs.GetFloat("LowFi_VoipGain", 1.25f), 0.3f, 3.0f);
            VoiceVolume = Mathf.Clamp(PlayerPrefs.GetFloat("LowFi_VoipVol", 0.95f), 0f, 1.5f);
            VoiceThreshold = Mathf.Clamp(PlayerPrefs.GetFloat("LowFi_VoipThresh", 0.014f), 0.002f, 0.08f);
            SelectedMicIdx = PlayerPrefs.GetInt("LowFi_VoipMicIdx", 0);

            GameObject go = new GameObject("VoipManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<VoipManager>();
            Instance.SetupAudio();
        }

        public static void SaveSettings(bool enabled, bool ptt, float gain, float volume, float threshold, int micIdx)
        {
            bool micChanged = micIdx != SelectedMicIdx || enabled != VoipEnabled;
            VoipEnabled = enabled;
            PushToTalk = ptt;
            MicGain = Mathf.Clamp(gain, 0.3f, 3.0f);
            VoiceVolume = Mathf.Clamp(volume, 0f, 1.5f);
            VoiceThreshold = Mathf.Clamp(threshold, 0.002f, 0.08f);
            SelectedMicIdx = Mathf.Max(0, micIdx);

            PlayerPrefs.SetInt("LowFi_VoipOn", VoipEnabled ? 1 : 0);
            PlayerPrefs.SetInt("LowFi_VoipPtt", PushToTalk ? 1 : 0);
            PlayerPrefs.SetFloat("LowFi_VoipGain", MicGain);
            PlayerPrefs.SetFloat("LowFi_VoipVol", VoiceVolume);
            PlayerPrefs.SetFloat("LowFi_VoipThresh", VoiceThreshold);
            PlayerPrefs.SetInt("LowFi_VoipMicIdx", SelectedMicIdx);
            PlayerPrefs.Save();

            if (Instance != null)
            {
                if (Instance._outSource != null)
                    Instance._outSource.volume = VoipEnabled && !ProceduralRetroAudio.IsMuted ? VoiceVolume : 0f;
                if (micChanged)
                    Instance.RestartMicCapture();
            }
        }

        private void SetupAudio()
        {
            _outClip = AudioClip.Create("VoipOutStream", RingSamples, 1, SampleRate, false);
            _outClip.SetData(new float[RingSamples], 0);

            _outSource = gameObject.AddComponent<AudioSource>();
            _outSource.clip = _outClip;
            _outSource.loop = true;
            _outSource.spatialBlend = 0f;
            _outSource.volume = VoipEnabled ? VoiceVolume : 0f;
            _outSource.Play();

            _writeHead = 480;
            RestartMicCapture();
        }

        public void RestartMicCapture()
        {
#if !UNITY_WEBGL
            if (!string.IsNullOrEmpty(ActiveMicName) && Microphone.IsRecording(ActiveMicName))
                Microphone.End(ActiveMicName);

            _chunkAccLen = 0;
            _micReadPos = 0;
            string[] devs = Microphone.devices;
            if (devs == null || devs.Length == 0 || !VoipEnabled)
            {
                HasMicrophone = devs != null && devs.Length > 0;
                ActiveMicName = devs != null && devs.Length > 0 ? devs[Mathf.Clamp(SelectedMicIdx, 0, devs.Length - 1)] : "NONE";
                _micClip = null;
                return;
            }

            HasMicrophone = true;
            int idx = Mathf.Clamp(SelectedMicIdx, 0, devs.Length - 1);
            SelectedMicIdx = idx;
            ActiveMicName = devs[idx];
            _micClip = Microphone.Start(ActiveMicName, true, 1, SampleRate);
#endif
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_remoteSpeakTimer > 0f)
            {
                _remoteSpeakTimer = Mathf.Max(0f, _remoteSpeakTimer - dt);
                if (_remoteSpeakTimer <= 0f)
                    RemoteVoiceLevel = 0f;
            }

            if (_outSource != null)
            {
                _outSource.volume = VoipEnabled && !ProceduralRetroAudio.IsMuted ? VoiceVolume : 0f;
                ClearPlayedAudioBehindHead();
            }

            if (!VoipEnabled || !HasMicrophone || _micClip == null)
            {
                IsLocalTransmitting = false;
                LocalMicLevel = Mathf.Lerp(LocalMicLevel, 0f, 12f * dt);
                return;
            }

#if !UNITY_WEBGL
            int pos = Microphone.GetPosition(ActiveMicName);
            if (pos < 0 || pos == _micReadPos) return;

            int available = pos >= _micReadPos ? (pos - _micReadPos) : (SampleRate - _micReadPos + pos);
            if (available <= 0) return;
            available = Mathf.Min(available, SampleRate);

            _micClip.GetData(_ringReadBuf, _micReadPos);
            for (int i = 0; i < available; i++)
            {
                if (_chunkAccLen < _chunkAcc.Length)
                    _chunkAcc[_chunkAccLen++] = _ringReadBuf[i];

                if (_chunkAccLen >= ChunkSamples)
                {
                    ProcessOutgoingChunk(_chunkAcc, ChunkSamples);
                    int rem = _chunkAccLen - ChunkSamples;
                    if (rem > 0) Array.Copy(_chunkAcc, ChunkSamples, _chunkAcc, 0, rem);
                    _chunkAccLen = rem;
                }
            }
            _micReadPos = pos;
#endif
        }

        private void ProcessOutgoingChunk(float[] samples, int count)
        {
            float sumSq = 0f;
            for (int i = 0; i < count; i++)
            {
                float s = Mathf.Clamp(samples[i] * MicGain, -1f, 1f);
                samples[i] = s;
                sumSq += s * s;
            }
            float rms = Mathf.Sqrt(sumSq / count);
            bool chatTyping = ArenaMatchManager.Instance != null && ArenaMatchManager.Instance.IsTypingChat;
            bool pttHeld = !chatTyping && KeybindsConfig.GetKey(GameBindAction.PushToTalkVoip);
            bool online = Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsConnected;
            bool inMenu = ArenaMatchManager.Instance != null && ArenaMatchManager.Instance.state == MatchState.Menu;

            if (!inMenu && LoopbackTest)
                LoopbackTest = false;

            bool wantsSend = PushToTalk ? pttHeld : (rms >= VoiceThreshold);
            bool canTestLoopback = inMenu && LoopbackTest;

            // Keep HUD mic bar quiet during PTT unless actively holding Push-to-Talk, in Open-Mic mode, or previewing in menu
            if (wantsSend || !PushToTalk || inMenu || canTestLoopback)
                LocalMicLevel = Mathf.Clamp01(rms * 4.5f);
            else
                LocalMicLevel = 0f;

            IsLocalTransmitting = (wantsSend && online) || canTestLoopback;
            if (!IsLocalTransmitting)
                return;

            for (int i = 0; i < count; i++)
                _ulawOut[i] = LinearToMuLaw(samples[i]);

            if (canTestLoopback)
                ReceiveRemoteAudio(_ulawOut, count);
            if (wantsSend && online)
                Net1v1Manager.Instance.SendVoipFrame(_ulawOut, count);
        }

        public void ReceiveRemoteAudio(byte[] ulawData, int length)
        {
            if (!VoipEnabled || _outClip == null || ulawData == null || length <= 0)
                return;

            int count = Mathf.Min(length, _decodeBuf.Length);
            float peak = 0f;
            for (int i = 0; i < count; i++)
            {
                float s = MuLawToLinear(ulawData[i]);
                _decodeBuf[i] = s;
                float a = Mathf.Abs(s);
                if (a > peak) peak = a;
            }

            _remoteSpeakTimer = 0.25f;
            RemoteVoiceLevel = Mathf.Clamp01(peak * 1.4f);

            // Keep jitter write head slightly ahead of current AudioSource playback head
            if (_outSource != null)
            {
                int playPos = _outSource.timeSamples;
                int lead = (_writeHead - playPos + RingSamples) % RingSamples;
                if (lead < 160 || lead > 3600)
                    _writeHead = (playPos + 480) % RingSamples;
            }

            WriteRingSamples(_decodeBuf, count);
        }

        private void WriteRingSamples(float[] data, int count)
        {
            int first = Mathf.Min(count, RingSamples - _writeHead);
            if (first == count && count == data.Length)
            {
                _outClip.SetData(data, _writeHead);
            }
            else
            {
                float[] partA = new float[first];
                Array.Copy(data, 0, partA, 0, first);
                _outClip.SetData(partA, _writeHead);

                int second = count - first;
                if (second > 0)
                {
                    float[] partB = new float[second];
                    Array.Copy(data, first, partB, 0, second);
                    _outClip.SetData(partB, 0);
                }
            }
            _writeHead = (_writeHead + count) % RingSamples;
        }

        private void ClearPlayedAudioBehindHead()
        {
            if (_outSource == null || _outClip == null) return;
            int playPos = _outSource.timeSamples;
            int played = (playPos - _lastPlaySample + RingSamples) % RingSamples;
            int blocks = Mathf.Min(8, (played - 64) / ClearBlockSize);
            for (int b = 0; b < blocks; b++)
            {
                int start = _lastPlaySample;
                int first = Mathf.Min(ClearBlockSize, RingSamples - start);
                if (first == ClearBlockSize)
                {
                    _outClip.SetData(_zeroBlock, start);
                }
                else
                {
                    _outClip.SetData(new float[first], start);
                    int sec = ClearBlockSize - first;
                    if (sec > 0) _outClip.SetData(new float[sec], 0);
                }
                _lastPlaySample = (start + ClearBlockSize) % RingSamples;
            }
        }

        private static byte LinearToMuLaw(float sample)
        {
            const int bias = 0x84;
            const int clip = 32635;
            int pcm = Mathf.Clamp(Mathf.RoundToInt(sample * 32767f), -32767, 32767);
            int sign = (pcm >> 8) & 0x80;
            if (sign != 0) pcm = -pcm;
            if (pcm > clip) pcm = clip;
            pcm += bias;

            int exp = 7;
            for (int mask = 0x4000; (pcm & mask) == 0 && exp > 0; mask >>= 1)
                exp--;

            int mantissa = (pcm >> (exp + 3)) & 0x0F;
            byte ulaw = (byte)~(sign | (exp << 4) | mantissa);
            return ulaw;
        }

        private static float MuLawToLinear(byte ulaw)
        {
            ulaw = (byte)~ulaw;
            int sign = ulaw & 0x80;
            int exp = (ulaw >> 4) & 0x07;
            int mantissa = ulaw & 0x0F;
            int sample = ((mantissa << 3) + 0x84) << exp;
            sample -= 0x84;
            int pcm = sign != 0 ? -sample : sample;
            return Mathf.Clamp(pcm / 32768f, -1f, 1f);
        }

        private void OnDestroy()
        {
#if !UNITY_WEBGL
            if (!string.IsNullOrEmpty(ActiveMicName) && Microphone.IsRecording(ActiveMicName))
                Microphone.End(ActiveMicName);
#endif
        }
    }
}
