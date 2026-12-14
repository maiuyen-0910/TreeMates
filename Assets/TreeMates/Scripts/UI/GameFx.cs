using System.Collections.Generic;
using UnityEngine;

namespace TreeMates
{
    /// <summary>
    /// GDD 9 sprite particles: soil dust when a plant lands, gold sparkles when it turns happy, the hint
    /// trail, falling petals on victory and slow pollen (day) / fireflies (night) over the garden.
    /// Every look-and-feel number comes from GameTuning so the owner can tune it in the Inspector.
    /// </summary>
    internal sealed class GameFx : MonoBehaviour
    {
        private const int DustOrder = 60;
        private const int SparkleOrder = 62;
        private const int PetalOrder = 105;
        private const int MoteOrder = -50;

        private enum Kind { Burst, Petal, Mote }

        private sealed class Particle
        {
            public SpriteRenderer Renderer;
            public Kind Kind;
            public Vector3 Position;
            public Vector3 Velocity;
            public float Gravity;
            public float Start;
            public float Life;
            public float StartSize;
            public float EndSize;
            public float Spin;
            public float Angle;
            public float Sway;
            public float Phase;
            public Color Color;
            public bool Blink;
        }

        private static GameFx instance;
        private readonly List<Particle> particles = new List<Particle>();
        private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
        private bool ambientOn;
        private bool ambientNight;
        private Rect ambientArea;

        private static GameFx Instance
        {
            get
            {
                if (!Application.isPlaying)
                {
                    return null;
                }

                if (!instance)
                {
                    instance = new GameObject("GameFx").AddComponent<GameFx>();
                }

                return instance;
            }
        }

        private static float Now => Time.unscaledTime;

        /// <summary>GDD 9 "Nảy khi vào chậu": a puff of soil at the plant's feet.</summary>
        internal static void Dust(Vector3 at, float width)
        {
            var fx = Instance;
            if (!fx)
            {
                return;
            }

            var tuning = GameTuning.Current;
            var life = Mathf.Max(.05f, tuning.dustSeconds);
            for (var i = 0; i < tuning.dustCount; i++)
            {
                var side = tuning.dustCount > 1 ? i / (tuning.dustCount - 1f) * 2f - 1f : 0f;
                var speed = tuning.dustSpeed * Random.Range(.6f, 1f);
                var particle = fx.Spawn(Kind.Burst, PrototypeArt.Shape("Circle"), tuning.dustColor, DustOrder,
                    at + Vector3.right * (side * width * .5f), tuning.dustSize, tuning.dustSize * .4f, life);
                particle.Velocity = new Vector3(side * speed, speed * Random.Range(.5f, 1f), 0f);
                particle.Gravity = 2f * tuning.dustSpeed / life;
            }
        }

        /// <summary>GDD 9 "Vui": gold sparkles burst around a plant that has just become happy.</summary>
        internal static void Sparkles(Vector3 at, float radius)
        {
            var fx = Instance;
            if (!fx)
            {
                return;
            }

            var tuning = GameTuning.Current;
            var offset = Random.value * Mathf.PI * 2f;
            for (var i = 0; i < tuning.sparkleCount; i++)
            {
                var angle = offset + i * Mathf.PI * 2f / Mathf.Max(1, tuning.sparkleCount);
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                var particle = fx.Spawn(Kind.Burst, PrototypeArt.Shape("Star"), tuning.sparkleColor, SparkleOrder,
                    at + direction * (radius * .5f), tuning.sparkleSize, 0f, tuning.sparkleSeconds);
                particle.Velocity = direction * (tuning.sparkleSpeed * Random.Range(.7f, 1f));
                particle.Spin = Random.Range(-1f, 1f) * 360f / tuning.sparkleSeconds;
            }
        }

        /// <summary>GDD 9 "Gợi ý": one glowing dot left behind the plant the hint is flying to its pot.</summary>
        internal static void Trail(Vector3 at)
        {
            var fx = Instance;
            if (!fx)
            {
                return;
            }

            var tuning = GameTuning.Current;
            var particle = fx.Spawn(Kind.Burst, PrototypeArt.Shape("Soft"), tuning.sparkleColor, SparkleOrder,
                at, tuning.hintTrailSize, 0f, tuning.sparkleSeconds);
            particle.Velocity = Vector3.up * (tuning.sparkleSpeed * .1f);
        }

        /// <summary>GDD 9 "Thắng màn": petals in the plant colours fall across the whole view.</summary>
        internal static void Petals(Rect view)
        {
            var fx = Instance;
            if (!fx)
            {
                return;
            }

            var tuning = GameTuning.Current;
            var sprite = ArtLibrary.Find("Effects/petal", false) ?? PrototypeArt.Shape("Drop");
            var life = Mathf.Max(.2f, tuning.petalSeconds);
            var fall = (view.height + tuning.petalSize * 2f) / life;
            for (var i = 0; i < tuning.petalCount; i++)
            {
                var tint = Color.Lerp(Color.white, PrototypeArt.PlantTint((PlantColor)Random.Range(0, 5)), .5f);
                var at = new Vector3(Random.Range(view.xMin, view.xMax), view.yMax + tuning.petalSize, 0f);
                var particle = fx.Spawn(Kind.Petal, sprite, tint, PetalOrder, at, tuning.petalSize, tuning.petalSize, life);
                particle.Start += Random.Range(0f, tuning.petalSpawnSeconds);
                particle.Velocity = Vector3.down * (fall * Random.Range(.85f, 1.15f));
                particle.Sway = tuning.petalSize * 1.5f;
                particle.Phase = Random.value * Mathf.PI * 2f;
                particle.Angle = Random.Range(0f, 360f);
                particle.Spin = Random.Range(-1f, 1f) * 240f;
                particle.Renderer.enabled = false;
            }
        }

        /// <summary>GDD 9 "Nền": slow pollen by day or blinking fireflies by night inside the board area.</summary>
        internal static void Ambient(Rect area, bool night)
        {
            if (GameTuning.Current.reduceUiMotion)
            {
                return;
            }
            var fx = Instance;
            if (!fx)
            {
                return;
            }

            if (fx.ambientOn && fx.ambientNight != night)
            {
                fx.ClearKind(Kind.Mote);
            }

            fx.ambientOn = true;
            fx.ambientNight = night;
            fx.ambientArea = area;
        }

        internal static void StopAmbient()
        {
            if (!instance)
            {
                return;
            }

            instance.ambientOn = false;
            instance.ClearKind(Kind.Mote);
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private Particle Spawn(Kind kind, Sprite sprite, Color color, int order, Vector3 at, float startSize,
            float endSize, float life)
        {
            var renderer = pool.Count > 0 ? pool.Pop() : CreateRenderer();
            renderer.gameObject.SetActive(true);
            renderer.enabled = true;
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.gameObject.name = kind == Kind.Petal ? "FxPetal" : kind == Kind.Mote ? "FxMote" :
                order == DustOrder ? "FxDust" : "FxSparkle";
            var particle = new Particle
            {
                Renderer = renderer,
                Kind = kind,
                Position = at,
                Start = Now,
                Life = Mathf.Max(.01f, life),
                StartSize = startSize,
                EndSize = endSize,
                Color = color
            };
            particles.Add(particle);
            Draw(particle, 0f);
            return particle;
        }

        private SpriteRenderer CreateRenderer()
        {
            var renderer = new GameObject("Fx").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            renderer.drawMode = SpriteDrawMode.Simple;
            return renderer;
        }

        private void Release(Particle particle)
        {
            particle.Renderer.gameObject.SetActive(false);
            pool.Push(particle.Renderer);
        }

        private void ClearKind(Kind kind)
        {
            for (var i = particles.Count - 1; i >= 0; i--)
            {
                if (particles[i].Kind == kind)
                {
                    Release(particles[i]);
                    particles.RemoveAt(i);
                }
            }
        }

        private void Update()
        {
            var delta = Time.unscaledDeltaTime;
            var now = Now;
            for (var i = particles.Count - 1; i >= 0; i--)
            {
                var particle = particles[i];
                var age = now - particle.Start;
                if (age < 0f)
                {
                    continue;
                }

                var progress = age / particle.Life;
                if (progress >= 1f)
                {
                    Release(particle);
                    particles.RemoveAt(i);
                    continue;
                }

                particle.Renderer.enabled = true;
                particle.Velocity += Vector3.down * (particle.Gravity * delta);
                particle.Position += particle.Velocity * delta;
                particle.Angle += particle.Spin * delta;
                Draw(particle, progress);
            }

            KeepAmbient(now);
        }

        private void KeepAmbient(float now)
        {
            if (!ambientOn || ambientArea.width <= 0f || ambientArea.height <= 0f)
            {
                return;
            }

            var tuning = GameTuning.Current;
            var motes = 0;
            foreach (var particle in particles)
            {
                motes += particle.Kind == Kind.Mote ? 1 : 0;
            }

            for (; motes < tuning.ambientCount; motes++)
            {
                var color = ambientNight ? tuning.fireflyColor : tuning.pollenColor;
                var at = new Vector3(Random.Range(ambientArea.xMin, ambientArea.xMax),
                    Random.Range(ambientArea.yMin, ambientArea.yMax), 0f);
                var particle = Spawn(Kind.Mote, PrototypeArt.Shape("Soft"), color, MoteOrder, at,
                    tuning.ambientSize, tuning.ambientSize, tuning.ambientSeconds * Random.Range(.7f, 1.3f));
                var angle = Random.value * Mathf.PI * 2f;
                particle.Velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * .5f + .5f, 0f) * tuning.ambientSpeed;
                particle.Sway = tuning.ambientSize * 2f;
                particle.Phase = Random.value * Mathf.PI * 2f;
                particle.Blink = ambientNight;
                // Stagger the first motes so they do not all fade in at once.
                particle.Start = now - Random.value * particle.Life * .5f;
            }
        }

        private void Draw(Particle particle, float progress)
        {
            var renderer = particle.Renderer;
            var age = Mathf.Max(0f, Now - particle.Start);
            var position = particle.Position;
            if (particle.Sway > 0f)
            {
                position.x += Mathf.Sin(particle.Phase + age * Mathf.PI) * particle.Sway;
            }

            renderer.transform.position = position;
            renderer.transform.rotation = Quaternion.Euler(0f, 0f, particle.Angle);
            var size = Mathf.Lerp(particle.StartSize, particle.EndSize, progress);
            var bounds = renderer.sprite ? renderer.sprite.bounds.size : Vector3.one;
            renderer.transform.localScale = Vector3.one * (size / Mathf.Max(.0001f, Mathf.Max(bounds.x, bounds.y)));

            // Fade in over the first 15% and out over the last 40% of the particle's life.
            var alpha = Mathf.Min(Mathf.Clamp01(progress / .15f), Mathf.Clamp01((1f - progress) / .4f));
            if (particle.Blink)
            {
                alpha *= .35f + .65f * Mathf.Abs(Mathf.Sin(particle.Phase + age * Mathf.PI * .8f));
            }

            var color = particle.Color;
            color.a *= alpha;
            renderer.color = color;
        }
    }
}
