using UnityEngine;

namespace MinoIsland
{
    /// <summary>Short, locally synthesised bell tones. No microphone or downloaded files.</summary>
    public sealed class IslandSound : MonoBehaviour
    {
        AudioSource source;
        readonly AudioClip[] notes = new AudioClip[5];
        public bool Muted { get => source.mute; set => source.mute = value; }

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = .33f;
            float[] frequencies = { 392f, 523.25f, 659.26f, 783.99f, 1046.5f };
            const int rate = 24000;
            var wave = new float[rate/2];
            for (int n=0; n<notes.Length; n++)
            {
                for (int j=0; j<wave.Length; j++)
                {
                    float t = j/(float)rate, phase = 2*Mathf.PI*t*frequencies[n];
                    float env = Mathf.Min(1,t*120)*Mathf.Exp(-10*t)*Mathf.Clamp01((.5f-t)*20);
                    wave[j] = (.75f*Mathf.Sin(phase)+.19f*Mathf.Sin(phase*2.01f))*env;
                }
                notes[n] = AudioClip.Create("Koy "+n,wave.Length,1,rate,false);
                notes[n].SetData(wave,0);
            }
        }
        public void Note(int n) { if (!Muted) source.PlayOneShot(notes[Mathf.Clamp(n,0,4)]); }
        void OnDestroy() { foreach (AudioClip note in notes) if (note != null) Destroy(note); }
    }
}
