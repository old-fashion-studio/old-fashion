using System.Collections.Generic;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>
    /// 音を鳴らす係。Resources/Audio/ に同じ名前の音声ファイルがあればそれを使い、
    /// なければコードで作った仮の音を鳴らす。
    ///  BGM : bgm_title / bgm_town_0〜3（町の段階） / bgm_ending
    ///        個別のファイルがなければ、もとの曲 bgm_main と、こもらせた bgm_main_soft を
    ///        同時に鳴らして混ぜる。町がにぎわうほど、曲がはっきり聞こえる（SongMix）。
    ///  効果音 : se_click / se_success / se_fail / se_buzz / se_stageup / se_bad / se_correct / se_wrong / se_collapse / se_page
    /// </summary>
    public class Sound : MonoBehaviour
    {
        const int Rate = 22050;
        static Sound instance;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        const float BgmVolume = 0.35f;
        AudioSource bgm, soft, se;
        float mix = 1f, mixTarget = 1f; // 1 = もとの曲だけ、0 = こもった曲だけ

        /// <summary>場面ごとの、もとの曲の割合</summary>
        static float SongMix(string name) => name switch
        {
            "bgm_town_0" => 0.15f,
            "bgm_town_1" => 0.45f,
            "bgm_town_2" => 0.75f,
            "bgm_title" => 0.6f,
            _ => 1f,
        };

        void Update()
        {
            if (soft.clip == null) return;
            mix = Mathf.MoveTowards(mix, mixTarget, Time.unscaledDeltaTime * 0.3f);
            bgm.volume = BgmVolume * mix;
            soft.volume = BgmVolume * (1f - mix);
        }

        public static bool Muted { get; private set; }

        static Sound Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("Sound");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<Sound>();
                    instance.bgm = go.AddComponent<AudioSource>();
                    instance.bgm.loop = true;
                    instance.bgm.volume = BgmVolume;
                    instance.soft = go.AddComponent<AudioSource>();
                    instance.soft.loop = true;
                    instance.se = go.AddComponent<AudioSource>();
                    instance.se.volume = 0.6f;
                }
                return instance;
            }
        }

        public static void Play(string name)
        {
            if (Muted) return;
            Instance.se.PlayOneShot(Get(name));
        }

        public static void PlayBgm(string name)
        {
            var src = Instance.bgm;
            var soft = Instance.soft;
            src.mute = soft.mute = Muted;

            var own = Resources.Load<AudioClip>("Audio/" + name);
            var song = Resources.Load<AudioClip>("Audio/bgm_main");
            var songSoft = Resources.Load<AudioClip>("Audio/bgm_main_soft");
            if (own == null && song != null && songSoft != null)
            {
                instance.mixTarget = SongMix(name);
                if (src.clip == song && src.isPlaying) return; // 曲は止めずに、混ぜぐあいだけ変える
                instance.mix = instance.mixTarget;
                src.clip = song;
                soft.clip = songSoft;
                instance.Update();
                double at = AudioSettings.dspTime + 0.1; // 2つをぴったり同時に鳴らす
                src.PlayScheduled(at);
                soft.PlayScheduled(at);
                return;
            }

            var clip = own != null ? own : Get(name);
            if (src.clip == clip && src.isPlaying) return;
            soft.Stop();
            soft.clip = null;
            src.volume = BgmVolume;
            src.clip = clip;
            src.Play();
        }

        public static void ToggleMute()
        {
            Muted = !Muted;
            Instance.bgm.mute = Instance.soft.mute = Muted;
        }

        static AudioClip Get(string name)
        {
            if (clips.TryGetValue(name, out var c) && c != null) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            if (c == null) c = Synth(name);
            clips[name] = c;
            return c;
        }

        // ===== ここから下は、本物の音ができるまでの仮の音 =====

        static AudioClip Synth(string name)
        {
            switch (name)
            {
                case "se_click": return Notes(name, 0.05f, 0.3f, 84);
                case "se_success": return Notes(name, 0.11f, 0.5f, 72, 76, 79, 84);
                case "se_fail": return Notes(name, 0.2f, 0.4f, 64, 60);
                case "se_buzz": return Notes(name, 0.08f, 0.5f, 79, 84, 88, 91, 88, 91);
                case "se_stageup": return Notes(name, 0.15f, 0.5f, 67, 72, 76, 79, 76, 84);
                case "se_correct": return Notes(name, 0.12f, 0.5f, 88, 84, 88, 84);
                case "se_wrong": return Notes(name, 0.22f, 0.5f, 46, 46);
                case "se_collapse": return Notes(name, 0.09f, 0.8f, 43, 38, 41, 34, 36, 31, 29, 28);
                case "se_page": return Rustle(name);
                case "se_bad": return Notes(name, 0.18f, 0.5f, 50, 47);
                case "bgm_title": return Music(name, 0.42f, 0);
                case "bgm_ending": return Music(name, 0.45f, 1);
                case "bgm_town_1": return Music(name, 0.36f, 1);
                case "bgm_town_2": return Music(name, 0.32f, 2);
                case "bgm_town_3": return Music(name, 0.28f, 3);
                default: return Music(name, 0.40f, 0);
            }
        }

        static AudioClip Notes(string name, float step, float volume, params int[] midi)
        {
            var data = new float[(int)((midi.Length * step + 0.3f) * Rate)];
            for (int i = 0; i < midi.Length; i++) Add(data, i * step, step + 0.25f, midi[i], volume);
            return ToClip(name, data);
        }

        /// <summary>紙をめくる「しゃっ」という音</summary>
        static AudioClip Rustle(string name)
        {
            var data = new float[(int)(0.38f * Rate)];
            var rnd = new System.Random(3);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / data.Length;
                float white = (float)rnd.NextDouble() * 2f - 1f;
                low += (white - low) * Mathf.Lerp(0.25f, 0.7f, t); // だんだん高い音にする
                data[i] = low * Mathf.Sin(t * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(t * 40f)) * 0.45f;
            }
            return ToClip(name, data);
        }

        /// <summary>やさしい4小節×2のくり返し。layers が大きいほど音が重なってにぎやかになる</summary>
        static AudioClip Music(string name, float beat, int layers)
        {
            int[][] chords =
            {
                new[] { 48, 60, 64, 67 }, new[] { 43, 59, 62, 67 }, new[] { 45, 60, 64, 69 }, new[] { 41, 60, 65, 69 },
            };
            // 0 は休み
            int[] melody =
            {
                76, 0, 79, 76, 74, 0, 71, 0, 72, 74, 76, 0, 72, 0, 69, 0,
                76, 0, 79, 81, 79, 0, 74, 0, 76, 74, 72, 0, 69, 72, 72, 0,
            };
            var data = new float[(int)(melody.Length * beat * Rate)];
            for (int i = 0; i < melody.Length; i++)
            {
                var ch = chords[i / 4 % 4];
                float t = i * beat;
                if (melody[i] != 0) Add(data, t, beat * 1.8f, melody[i], 0.22f);
                if (i % 4 == 0) Add(data, t, beat * 3.5f, ch[0], 0.25f);
                if (i % 2 == 0 || layers >= 1) Add(data, t, beat, ch[1 + i % 3], 0.1f);
                if (layers >= 2) Add(data, t + beat / 2f, beat * 0.6f, ch[1 + (i + 1) % 3] + 12, 0.08f);
                if (layers >= 3 && i % 2 == 1) Add(data, t, 0.08f, 96, 0.08f);
            }
            return ToClip(name, data);
        }

        /// <summary>三角波の音を1つ足す。最後にはみ出したぶんは先頭に回して、ループをなめらかにする</summary>
        static void Add(float[] data, float start, float length, int midi, float volume)
        {
            float freq = 440f * Mathf.Pow(2f, (midi - 69) / 12f);
            int from = (int)(start * Rate), n = (int)(length * Rate);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float phase = t * freq % 1f;
                float wave = 4f * Mathf.Abs(phase - 0.5f) - 1f;
                float env = Mathf.Min(1f, t * 100f) * (1f - (float)i / n);
                data[(from + i) % data.Length] += wave * env * env * volume;
            }
        }

        static AudioClip ToClip(string name, float[] data)
        {
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
