using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    public sealed class Sound
    {
        readonly AudioSource music,sfx;
        readonly bool muted;
        readonly Dictionary<string,AudioClip> clips = new Dictionary<string,AudioClip>();
        public int Music { get; private set; }
        public int Effects { get; private set; }
        public Sound(GameObject host)
        {
#if STARFALL_QA
            muted=true;
#else
            muted=System.Array.Exists(System.Environment.GetCommandLineArgs(),arg=>arg=="-noaudio" || arg=="-mute");
#endif
            music=host.AddComponent<AudioSource>();
            sfx=host.AddComponent<AudioSource>();
            music.loop=true;
            music.clip=Resources.Load<AudioClip>("Audio/music");
            foreach (string key in new[]{"bolt","dash","hurt","fall","switch","upgrade","finish","warning","click",
                                         "spark","shatter","nova","cleave","ward","arrow","volley"})
                clips[key]=Resources.Load<AudioClip>("Audio/"+key);
            Set(PlayerPrefs.GetInt("music",3),PlayerPrefs.GetInt("fx",4));
            if (!muted) music.Play();
        }
        public void Set(int m,int fx)
        {
            Music=m%6;
            Effects=fx%6;
            music.volume=Music*.14f;
            sfx.volume=Effects*.19f;
            PlayerPrefs.SetInt("music",Music);
            PlayerPrefs.SetInt("fx",Effects);
        }
        public void Play(string key)
        {
            if (!muted && clips.TryGetValue(key,out var clip) && clip)
                sfx.PlayOneShot(clip,key switch { "bolt" or "arrow" => .53f, "cleave" => .74f, _ => 1f });
        }
    }
}
