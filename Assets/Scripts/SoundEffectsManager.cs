using UnityEngine;

namespace AppleCatch3D
{
    /// <summary>
    /// 程式化音效與 3D 接取噴發粒子管理器：
    /// 不需外部音檔即可在 Unity 內合成清脆接蘋果音效、炸彈爆炸音效、移動木聲、通關與失敗音效，
    /// 並在接到蘋果或炸彈瞬間於籐籃上方生成 3D 噴發特效動畫。
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SoundEffectsManager : MonoBehaviour
    {
        public static SoundEffectsManager Instance { get; private set; }

        [Range(0f, 1f)]
        [SerializeField] private float masterVolume = 0.85f;

        private AudioSource audioSource;
        private AudioClip appleCatchClip;
        private AudioClip bombHitClip;
        private AudioClip moveStepClip;
        private AudioClip levelClearClip;
        private AudioClip gameOverClip;

        private Material[] appleBurstMats;
        private Material[] bombBurstMats;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            appleCatchClip = BuildArpeggioClip("SfxAppleCatch", new float[] { 587.33f, 783.99f, 1046.5f }, 0.055f, 0.22f, 0.55f);
            bombHitClip = BuildExplosionClip("SfxBombHit", 0.34f);
            moveStepClip = BuildTapClip("SfxBasketMove", 310f, 165f, 0.045f, 0.28f);
            levelClearClip = BuildArpeggioClip("SfxLevelClear", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.085f, 0.48f, 0.60f);
            gameOverClip = BuildArpeggioClip("SfxGameOver", new float[] { 440f, 349.23f, 293.66f }, 0.13f, 0.45f, 0.45f);

            appleBurstMats = new Material[]
            {
                CreateFxMaterial(new Color(1.0f, 0.84f, 0.22f), true),
                CreateFxMaterial(new Color(0.28f, 0.84f, 0.42f), true),
                CreateFxMaterial(new Color(0.95f, 0.26f, 0.22f), true),
            };
            bombBurstMats = new Material[]
            {
                CreateFxMaterial(new Color(1.0f, 0.42f, 0.08f), true),
                CreateFxMaterial(new Color(1.0f, 0.82f, 0.18f), true),
                CreateFxMaterial(new Color(0.20f, 0.22f, 0.26f), false),
            };
        }

        public void PlayAppleCatch()
        {
            if (audioSource != null && appleCatchClip != null)
                audioSource.PlayOneShot(appleCatchClip, masterVolume);
        }

        public void PlayBombHit()
        {
            if (audioSource != null && bombHitClip != null)
                audioSource.PlayOneShot(bombHitClip, masterVolume);
        }

        public void PlayBasketMove()
        {
            if (audioSource != null && moveStepClip != null)
                audioSource.PlayOneShot(moveStepClip, masterVolume * 0.65f);
        }

        public void PlayLevelClear()
        {
            if (audioSource != null && levelClearClip != null)
                audioSource.PlayOneShot(levelClearClip, masterVolume);
        }

        public void PlayGameOver()
        {
            if (audioSource != null && gameOverClip != null)
                audioSource.PlayOneShot(gameOverClip, masterVolume);
        }

        public void SpawnCatchBurst(Vector3 worldPos, bool isBomb)
        {
            int count = isBomb ? 14 : 10;
            Material[] palette = isBomb ? bombBurstMats : appleBurstMats;
            if (palette == null || palette.Length == 0) return;

            for (int i = 0; i < count; i++)
            {
                GameObject piece = GameObject.CreatePrimitive(isBomb ? PrimitiveType.Sphere : PrimitiveType.Cube);
                piece.name = isBomb ? "BombBurstPiece" : "AppleSparklePiece";
                Destroy(piece.GetComponent<Collider>());

                piece.transform.position = worldPos + new Vector3(
                    Random.Range(-0.18f, 0.18f),
                    Random.Range(-0.05f, 0.15f),
                    Random.Range(-0.18f, 0.18f));

                float size = isBomb ? Random.Range(0.14f, 0.28f) : Random.Range(0.10f, 0.19f);
                piece.transform.localScale = Vector3.one * size;
                piece.GetComponent<Renderer>().sharedMaterial = palette[i % palette.Length];

                float angle = (Mathf.PI * 2f * i) / count + Random.Range(-0.25f, 0.25f);
                float horizSpeed = isBomb ? Random.Range(2.2f, 4.4f) : Random.Range(1.1f, 2.5f);
                float upSpeed = isBomb ? Random.Range(2.4f, 5.0f) : Random.Range(3.2f, 5.4f);

                CatchBurstPiece fx = piece.AddComponent<CatchBurstPiece>();
                fx.Initialize(
                    new Vector3(Mathf.Cos(angle) * horizSpeed, upSpeed, Mathf.Sin(angle) * horizSpeed),
                    isBomb ? 0.50f : 0.44f,
                    isBomb ? 8.5f : 11.5f);
            }
        }

        private static Material CreateFxMaterial(Color color, bool emissive)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.4f);
            }
            return mat;
        }

        private static AudioClip BuildArpeggioClip(string name, float[] notes, float noteStep, float duration, float gain)
        {
            int sampleRate = 44100;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float val = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float localT = t - n * noteStep;
                    if (localT < 0f) continue;
                    float env = Mathf.Exp(-localT * 14f) * Mathf.Min(1f, localT / 0.006f);
                    float freq = notes[n];
                    val += (Mathf.Sin(2f * Mathf.PI * freq * localT) + 0.35f * Mathf.Sin(4f * Mathf.PI * freq * localT)) * env;
                }
                data[i] = Mathf.Clamp(val * gain * 0.65f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildExplosionClip(string name, float duration)
        {
            int sampleRate = 44100;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;
            uint seed = 2463534242u;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float freq = Mathf.Lerp(155f, 36f, Mathf.Clamp01(t / (duration * 0.65f)));
                phase += 2f * Mathf.PI * freq / sampleRate;
                float boom = Mathf.Sin(phase) * Mathf.Exp(-t * 8.5f);

                seed ^= seed << 13;
                seed ^= seed >> 17;
                seed ^= seed << 5;
                float noise = ((seed & 0xFFFF) / 32768f - 1f) * Mathf.Exp(-t * 14f);

                data[i] = Mathf.Clamp((boom * 0.72f + noise * 0.45f), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildTapClip(string name, float startFreq, float endFreq, float duration, float gain)
        {
            int sampleRate = 44100;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float freq = Mathf.Lerp(startFreq, endFreq, t / duration);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = Mathf.Exp(-t * 65f);
                data[i] = Mathf.Clamp(Mathf.Sin(phase) * env * gain, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }

    public class CatchBurstPiece : MonoBehaviour
    {
        private Vector3 velocity;
        private Vector3 initialScale;
        private float lifetime;
        private float elapsed;
        private float gravity;
        private Vector3 spin;

        public void Initialize(Vector3 vel, float duration, float grav)
        {
            velocity = vel;
            initialScale = transform.localScale;
            lifetime = duration;
            gravity = grav;
            spin = new Vector3(Random.Range(-360f, 360f), Random.Range(-360f, 360f), Random.Range(-360f, 360f));
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            velocity.y -= gravity * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            transform.Rotate(spin * Time.deltaTime, Space.Self);

            float t = elapsed / lifetime;
            transform.localScale = initialScale * (1f - t * t);
        }
    }
}
