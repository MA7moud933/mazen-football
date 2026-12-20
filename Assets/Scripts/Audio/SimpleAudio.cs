using UnityEngine;

namespace MazenFootball
{
    /// <summary>
    /// Procedural placeholder audio. Replace with licensed crowd, whistle,
    /// kick and commentary clips for the production build.
    /// </summary>
    public class SimpleAudio : MonoBehaviour
    {
        private AudioSource _fx;
        private AudioSource _crowd;

        private void Awake()
        {
            _fx = gameObject.AddComponent<AudioSource>();
            _crowd = gameObject.AddComponent<AudioSource>();
            _crowd.clip = MakeNoiseLoop(2f, 0.05f);
            _crowd.loop = true;
            _crowd.volume = 0.35f;
            _crowd.Play();
        }

        public void Kick(float power01) { Play(MakeTone(90f, 0.09f, 0.5f), 0.5f + power01 * 0.5f); }
        public void Whistle(int count = 1)
        {
            for (int i = 0; i < count; i++)
                Play(MakeTone(2200f, 0.22f, 0.22f), 1f, i * 0.3f);
        }
        public void Goal()
        {
            _crowd.volume = 0.9f;
            Play(MakeNoiseLoop(1.6f, 0.3f), 1f);
            Invoke(nameof(CalmCrowd), 2.5f);
        }
        private void CalmCrowd() { if (_crowd != null) _crowd.volume = 0.35f; }

        private void Play(AudioClip clip, float volume, float delay = 0f)
        {
            if (delay <= 0f) _fx.PlayOneShot(clip, volume);
            else StartCoroutine(PlayDelayed(clip, volume, delay));
        }

        private System.Collections.IEnumerator PlayDelayed(AudioClip clip, float volume, float delay)
        {
            yield return new WaitForSeconds(delay);
            _fx.PlayOneShot(clip, volume);
        }

        private static AudioClip MakeTone(float frequency, float seconds, float amplitude)
        {
            int rate = 22050;
            int samples = Mathf.CeilToInt(rate * seconds);
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float envelope = 1f - i / (float)samples;
                data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * amplitude * envelope;
            }
            AudioClip clip = AudioClip.Create("tone", samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeNoiseLoop(float seconds, float amplitude)
        {
            int rate = 22050;
            int samples = Mathf.CeilToInt(rate * seconds);
            var data = new float[samples];
            float smoothed = 0f;
            var random = new System.Random(7);
            for (int i = 0; i < samples; i++)
            {
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                smoothed = Mathf.Lerp(smoothed, white, 0.04f);
                data[i] = smoothed * amplitude;
            }
            AudioClip clip = AudioClip.Create("crowd", samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
