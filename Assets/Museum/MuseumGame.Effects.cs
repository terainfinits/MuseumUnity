using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class MuseumGame
{
    AudioSource musicSource, sfxSource, voiceoverSource;
    int musicIndex;
    bool musicStarted, musicMuted, sfxMuted, fading = true;
    float volume, musicGain, distanceSinceStep;
    Transform water;
    Vector4 waterNormalTransform;
    ParticleSystem petals;
    Renderer carving;
    MaterialPropertyBlock effectBlock;
    readonly List<LineRenderer> ripples = new();
    float rippleTime;

    void SetupAudioAndEffects()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        sfxSource = gameObject.AddComponent<AudioSource>();
        voiceoverSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = sfxSource.playOnAwake = voiceoverSource.playOnAwake = false;
        musicSource.spatialBlend = sfxSource.spatialBlend = voiceoverSource.spatialBlend = 0;
        musicIndex = Random.Range(0,music.Length);
        const float DefaultMasterVolume = 0.75f;
        if (PlayerPrefs.GetInt("Museum.AudioMixVer", 0) < 2)
        {
            volume = DefaultMasterVolume;
            PlayerPrefs.SetFloat("Museum.Volume", volume);
            PlayerPrefs.SetInt("Museum.AudioMixVer", 2);
            PlayerPrefs.Save();
        }
        else
        {
            volume = PlayerPrefs.GetFloat("Museum.Volume", DefaultMasterVolume);
        }
        musicMuted = PlayerPrefs.GetInt("Museum.MusicMuted",0) != 0;
        sfxMuted = PlayerPrefs.GetInt("Museum.SfxMuted",0) != 0;

        effectBlock = new MaterialPropertyBlock();
        water = Find("museum-water");
        if (water && water.TryGetComponent<Renderer>(out var waterRenderer) &&
            waterRenderer.sharedMaterial.HasProperty("normalTexture_ST"))
        {
            waterNormalTransform = waterRenderer.sharedMaterial.GetVector("normalTexture_ST");
        }
        var stone = Find("stone");
        if (stone)
            carving = stone.GetComponentsInChildren<Renderer>().FirstOrDefault(renderer =>
                renderer.sharedMaterials.Any(material => material && material.HasProperty("emissiveTexture") && material.GetTexture("emissiveTexture")));
        CreateParticles("Kunang-kunang taman tengah",new Vector3(0,1.25f,6),new Vector3(13,1.9f,11),
            new Color32(255,226,122,180),.18f,4.4f,22,true);
        CreateParticles("Kunang-kunang halaman",new Vector3(0,1.25f,-19.5f),new Vector3(40,1.9f,21),
            new Color32(255,226,122,180),.18f,11,55,true);
        petals = CreateParticles("Kelopak perayaan",player,new Vector3(6,1.2f,6),
            new Color32(232,118,156,255),.11f,20.5f,180,false);
        for (int index = 0; index < 4; index++)
        {
            var ring = new GameObject("Riak kolam").AddComponent<LineRenderer>();
            ring.transform.SetParent(world,false);
            ring.useWorldSpace = true;
            ring.loop = true;
            ring.positionCount = 48;
            ring.widthMultiplier = .012f;
            ring.material = new Material(Shader.Find("Sprites/Default"));
            ripples.Add(ring);
        }
    }

    ParticleSystem CreateParticles(string objectName,Vector3 center,Vector3 size,Color color,float scale,
        float emissionRate,int maxParticles,bool loop)
    {
        var obj = new GameObject(objectName);
        obj.transform.SetParent(world,false);
        obj.transform.position = center;
        var effect = obj.AddComponent<ParticleSystem>();
        effect.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = effect.main;
        main.loop = loop;
        main.duration = loop ? 5 : 7;
        main.startLifetime = loop ? 5f : 4.4f;
        main.startSpeed = loop ? .22f : 0;
        main.startColor = color;
        main.startSize = new ParticleSystem.MinMaxCurve(scale*.5f,scale);
        main.maxParticles = maxParticles;
        main.gravityModifier = 0;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        if (!loop)
        {
            main.startColor = new ParticleSystem.MinMaxGradient(color,new Color32(255,211,107,255));
            main.startRotation = new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
            var velocity = effect.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(-.2f,.2f);
            velocity.y = new ParticleSystem.MinMaxCurve(-.6f,-.35f);
            velocity.z = new ParticleSystem.MinMaxCurve(-.2f,.2f);
            var rotation = effect.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(1.5f,3.5f);
        }
        var shape = effect.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = size;
        var emission = effect.emission;
        emission.rateOverTime = emissionRate;
        var particleRenderer = obj.GetComponent<ParticleSystemRenderer>();
        particleRenderer.material = new Material(Shader.Find("Sprites/Default")) { mainTexture = ParticleTexture(loop) };
        var overLife = effect.colorOverLifetime;
        overLife.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1) },
            new[] { new GradientAlphaKey(0,0),new GradientAlphaKey(1,.2f),new GradientAlphaKey(.7f,.75f),new GradientAlphaKey(0,1) });
        overLife.color = gradient;
        if (loop) effect.Play();
        return effect;
    }

    static Texture2D ParticleTexture(bool glow)
    {
        const int size = 32;
        var texture = new Texture2D(size,size,TextureFormat.RGBA32,false);
        var pixels = new Color[size*size];
        for (int y=0; y<size; y++)
        for (int x=0; x<size; x++)
        {
            float dx = (x+.5f)/size*2-1;
            float dy = (y+.5f)/size*2-1;
            var edge = Mathf.Clamp01(1-Mathf.Sqrt(dx*dx+dy*dy*(glow?1:3)));
            var alpha = glow ? edge*edge : Mathf.Clamp01(edge*5);
            pixels[y*size+x] = new Color(1,1,1,alpha);
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    void UpdateEffects(float dt)
    {
        rippleTime += dt;
        if (water && water.TryGetComponent<Renderer>(out var waterRenderer))
        {
            effectBlock.Clear();
            waterRenderer.GetPropertyBlock(effectBlock);
            effectBlock.SetVector("normalTexture_ST",waterNormalTransform+new Vector4(0,0,rippleTime*.012f,-rippleTime*.008f));
            effectBlock.SetFloat("normalTexture_scale",.18f);
            waterRenderer.SetPropertyBlock(effectBlock);
        }
        if (carving)
        {
            for (int index = 0; index < carving.sharedMaterials.Length; index++)
            {
                var material = carving.sharedMaterials[index];
                if (!material || !material.HasProperty("emissiveTexture") || !material.GetTexture("emissiveTexture")) continue;
                carving.GetPropertyBlock(effectBlock,index);
                var amount = secretUnlocked ? .9f+Mathf.Sin(rippleTime*2)*.4f : 0;
                effectBlock.SetColor("emissiveFactor",new Color(1,.58f,.12f)*amount);
                carving.SetPropertyBlock(effectBlock,index);
            }
        }
        float centerX = data.water[0], centerZ = -data.water[1], y = data.water[2];
        for (int index = 0; index < ripples.Count; index++)
        {
            float phase = Mathf.Repeat(rippleTime*.46f+index/(float)ripples.Count,1);
            var ring = ripples[index];
            var color = new Color(.69f,.86f,.8f,(1-phase)*.26f);
            ring.startColor = ring.endColor = color;
            for (int point = 0; point < ring.positionCount; point++)
            {
                var angle = point * Mathf.PI * 2 / ring.positionCount;
                ring.SetPosition(point,new Vector3(centerX+Mathf.Cos(angle)*phase,y+.008f,centerZ+Mathf.Sin(angle)*phase));
            }
        }
    }

    void BurstPetals()
    {
        petals.transform.position = player+Vector3.up*1.3f;
        petals.Play();
        petals.Emit(60);
    }

    float MasterAudioScale() => Mathf.Clamp(volume / 0.75f, 0f, 1.4f);

    void PlaySound(string sound,float gain,float pitch = 1)
    {
        if (sfxMuted) return;
        var variants = sounds.Where(clip => clip.name == sound || clip.name.StartsWith(sound+"-",System.StringComparison.Ordinal)).ToArray();
        if (variants.Length == 0) return;
        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(variants[Random.Range(0,variants.Length)], Mathf.Clamp(gain * sfxMix * MasterAudioScale(), 0f, 1.25f));
    }

    void PlayFootstep(string surface, float gain, float pitch = 1f)
    {
        if (sfxMuted) return;
        var variants = sounds.Where(clip => clip.name == surface || clip.name.StartsWith(surface+"-",System.StringComparison.Ordinal)).ToArray();
        if (variants.Length == 0) return;
        float surfaceBalance = surface == "step-rumput" ? 1.35f : (surface == "step-kayu" ? 0.62f : 1.10f);
        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(variants[Random.Range(0,variants.Length)], Mathf.Clamp(gain * surfaceBalance * footstepMix * MasterAudioScale(), 0f, 1.35f));
    }

    void StartMusic()
    {
        if (musicStarted || music.Length == 0) return;
        musicStarted = true;
        PlayTrack();
    }

    void PlayTrack()
    {
        musicSource.clip = music[musicIndex];
        musicSource.volume = musicMuted ? 0 : Mathf.Clamp01(volume * musicMix * musicGain);
        musicSource.Play();
    }

    void PlayVoiceover(AudioClip clip)
    {
        if (!voiceoverSource || !clip || sfxMuted) return;
        voiceoverSource.Stop();
        voiceoverSource.clip = clip;
        voiceoverSource.volume = Mathf.Clamp01(voiceoverVolume * MasterAudioScale());
        voiceoverSource.Play();
    }

    void StopVoiceover()
    {
        if (voiceoverSource && voiceoverSource.isPlaying) voiceoverSource.Stop();
    }

    void UpdateAudio(float dt)
    {
        if (voiceoverSource && voiceoverSource.isPlaying)
            voiceoverSource.volume = sfxMuted ? 0f : Mathf.Clamp01(voiceoverVolume * MasterAudioScale());
        if (!musicStarted) return;
        if (!musicSource.isPlaying)
        {
            musicIndex = (musicIndex+1)%music.Length;
            PlayTrack();
        }
        var ducked = mode == Mode.Cutscene || mode == Mode.EnterInspect || mode == Mode.Inspect || mode == Mode.ExitInspect ||
            mode == Mode.Complete || mode == Mode.Secret;
        float target = mode == Mode.Cutscene ? .20f : (ducked ? .3f : 1f);
        musicGain = Mathf.MoveTowards(musicGain,target,dt*(fading?1f/3f:.7f/.6f));
        if (musicGain >= target) fading = false;
        musicSource.volume = musicMuted ? 0 : Mathf.Clamp01(volume * musicMix * musicGain);
    }

    void Footstep(Vector3 previous,bool wasGrounded,float previousVelocity,float dt)
    {
        var surface = SurfaceAt(player);
        var grounded = player.y <= 1.60001f;
        var distance = Vector2.Distance(new Vector2(player.x,player.z),new Vector2(previous.x,previous.z));
        var running = distance/Mathf.Max(dt,.001f)>4;
        if (wasGrounded && !grounded) { PlayFootstep(surface,.42f); distanceSinceStep=0; }
        if (!wasGrounded && grounded && previousVelocity < 0) { PlayFootstep(surface,running?.95f:.72f); distanceSinceStep=0; }
        if (!grounded) return;
        distanceSinceStep += distance;
        var stride = running ? 1.95f : 1.45f;
        if (distanceSinceStep >= stride)
        {
            distanceSinceStep -= stride;
            PlayFootstep(surface,(running?.88f:.65f)*Random.Range(.88f,1.12f),Random.Range(.92f,1.08f));
        }
    }

    string SurfaceAt(Vector3 point)
    {
        var room = data.floors.FirstOrDefault(entry=>entry.Contains(point));
        if (room?.floor == "wood") return "step-kayu";
        if (!string.IsNullOrWhiteSpace(room?.floor)) return "step-lantai";
        float ax = Mathf.Abs(point.x);
        // Front veranda & main walkway
        if (point.z <= -7f && ((point.z >= -9f && ax <= 11.8f) || ax <= 1.5f)) return "step-lantai";
        // Connected West/East stone cross-paths (z = [-22.2, -19.8], x = [-22.5, +22.5])
        if (point.z >= -22.2f && point.z <= -19.8f && ax <= 22.5f) return "step-lantai";
        // Perimeter stone walkways (West, East, North) & front street sidewalk
        if (ax >= 22.4f && ax <= 24.6f && point.z >= -32.5f && point.z <= 35.5f) return "step-lantai";
        if (point.z >= 33.3f && point.z <= 35.5f && ax <= 24.6f) return "step-lantai";
        if (point.z <= -35.0f) return "step-lantai";
        // Stone bench pads in front park
        if (ax >= 4.85f && ax <= 7.55f && ((point.z >= -19.55f && point.z <= -16.45f) || (point.z >= -25.55f && point.z <= -22.45f))) return "step-lantai";
        if (ax >= 17.15f && ax <= 19.85f && point.z >= -29.55f && point.z <= -26.45f) return "step-lantai";
        return "step-rumput";
    }
}

