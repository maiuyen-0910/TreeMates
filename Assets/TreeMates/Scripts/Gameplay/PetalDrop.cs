using UnityEngine;

namespace TreeMates
{
    /// <summary>
    /// Cánh hoa rơi khi một cây vừa vui, dùng VẬT LÝ THẬT của Unity:
    /// mỗi cánh hoa có Rigidbody2D (Dynamic, chịu trọng lực) và CircleCollider2D (không phải trigger);
    /// mặt đất trong chậu là một BoxCollider2D tĩnh (<see cref="PetalGround"/>).
    /// Khi hai collider chạm nhau Unity gọi <see cref="OnCollisionEnter2D"/>: cánh hoa ghi nhận đã chạm đất,
    /// nảy theo PhysicsMaterial2D, nằm lại một lúc rồi mờ dần và tự hủy.
    /// Mọi con số (số cánh, cỡ, trọng lực, độ nảy, thời gian) nằm trong GameTuning, chỉnh được ở Inspector.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public sealed class PetalDrop : MonoBehaviour
    {
        /// <summary>
        /// Lớp "Ignore Raycast": cánh hoa và mặt đất không chặn cú chạm của người chơi và không lẫn vào các phép
        /// dò Physics2D mặc định của bàn chơi.
        /// </summary>
        public const int Layer = 2;
        private const int SortingOrder = 64;
        // Cánh hoa chưa chạm đất sau bấy nhiêu giây (bị văng ra ngoài) thì vẫn bắt đầu mờ để tự dọn.
        private const float MissedGroundSeconds = 3f;
        private static PhysicsMaterial2D material;
        private static readonly System.Collections.Generic.List<PetalDrop> alive =
            new System.Collections.Generic.List<PetalDrop>();

        private SpriteRenderer view;
        private Color color;
        private float born;
        private float landedAt = -1f;

        /// <summary>Đã chạm mặt đất ít nhất một lần.</summary>
        public bool Landed => landedAt >= 0f;

        /// <summary>Số lần va chạm với mặt đất (nảy lên rồi rơi lại thì tăng thêm).</summary>
        public int GroundHits { get; private set; }

        /// <summary>
        /// Thả vài cánh hoa từ điểm <paramref name="from"/> xuống mặt đất ở độ cao <paramref name="groundY"/>.
        /// </summary>
        public static PetalDrop[] Drop(Vector3 from, float groundY, float groundWidth, Color tint)
        {
            var tuning = GameTuning.Current;
            alive.RemoveAll(petal => !petal);
            if (!Application.isPlaying || tuning.cheerPetalCount <= 0 ||
                alive.Count + tuning.cheerPetalCount > tuning.cheerPetalMaxAlive)
            {
                return new PetalDrop[0];
            }

            // Mặt đất phải còn đến khi cánh hoa cuối cùng mờ hết (kể cả cánh chạm đất muộn nhất).
            var lifetime = MissedGroundSeconds + tuning.cheerPetalSeconds + tuning.cheerPetalFadeSeconds + .5f;
            PetalGround.Create(new Vector3(from.x, groundY, 0f), groundWidth, lifetime);

            // Cánh hoa trắng xám (cùng hình với cánh hoa hồng) để tô đúng màu của cây.
            var sprite = ArtLibrary.Find("Effects/petal_white", false) ?? PrototypeArt.Shape("Drop");
            var petals = new PetalDrop[tuning.cheerPetalCount];
            for (var i = 0; i < petals.Length; i++)
            {
                var side = petals.Length > 1 ? i / (petals.Length - 1f) * 2f - 1f : 0f;
                var start = from + Vector3.right * (side * groundWidth * .1f);
                petals[i] = Create(sprite, start, tint, tuning);
                var body = petals[i].GetComponent<Rigidbody2D>();
                // Tính vận tốc ngang để cánh hoa rơi trúng mặt đất trong chậu (không văng ra ngoài).
                var gravity = Mathf.Max(.1f, tuning.cheerPetalGravity * Mathf.Abs(Physics2D.gravity.y));
                var up = Random.Range(0f, .5f);
                var fall = (up + Mathf.Sqrt(up * up + 2f * gravity * Mathf.Max(.05f, start.y - groundY))) / gravity;
                var landX = from.x + side * groundWidth * .5f * Mathf.Clamp01(tuning.cheerPetalPush) * Random.Range(.6f, 1f);
                body.velocity = new Vector2((landX - start.x) / fall, up);
                body.angularVelocity = Random.Range(-200f, 200f);
            }

            return petals;
        }

        private static PetalDrop Create(Sprite sprite, Vector3 at, Color tint, GameTuning tuning)
        {
            var petal = new GameObject("CheerPetal");
            petal.layer = Layer;
            petal.transform.position = new Vector3(at.x, at.y, 0f);
            var height = Mathf.Max(.0001f, sprite.bounds.size.y);
            petal.transform.localScale = Vector3.one * (tuning.cheerPetalSize / height);

            var renderer = petal.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = tint;
            renderer.sortingOrder = SortingOrder;

            // Thân vật lý: Dynamic = chịu trọng lực và bị đẩy lại khi va chạm.
            var body = petal.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = tuning.cheerPetalGravity;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // Collider thường (không phải trigger) nên Unity tính va chạm thật và gọi OnCollisionEnter2D.
            var shape = petal.AddComponent<CircleCollider2D>();
            shape.radius = sprite.bounds.extents.y * .6f;
            shape.sharedMaterial = Material(tuning);
            // Lớp Ignore Raycast không va chạm với lớp cây (8) và chậu (9) theo bảng va chạm của dự án
            // (Project Settings > Physics 2D), nên cánh hoa đi xuyên qua cây và chậu, chỉ chạm mặt đất.

            var drop = petal.AddComponent<PetalDrop>();
            drop.view = renderer;
            drop.color = tint;
            drop.born = Time.time;
            alive.Add(drop);
            return drop;
        }

        /// <summary>Xóa mọi cánh hoa và mặt đất đang có (khi đổi màn / chơi lại).</summary>
        public static void ClearAll()
        {
            foreach (var petal in alive)
            {
                if (petal)
                {
                    Destroy(petal.gameObject);
                }
            }

            alive.Clear();
            PetalGround.ClearAll();
        }

        private static PhysicsMaterial2D Material(GameTuning tuning)
        {
            if (!material)
            {
                material = new PhysicsMaterial2D("CheerPetal") { friction = .6f };
            }

            material.bounciness = tuning.cheerPetalBounce;
            return material;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!collision.collider.GetComponent<PetalGround>())
            {
                return;
            }

            GroundHits++;
            if (!Landed)
            {
                landedAt = Time.time;
            }
        }

        private void Update()
        {
            var tuning = GameTuning.Current;
            var fade = Mathf.Max(.05f, tuning.cheerPetalFadeSeconds);
            // Chưa chạm đất (ví dụ bị văng ra ngoài) thì vẫn tự dọn sau một lúc.
            var restStart = Landed ? Mathf.Min(landedAt, born + MissedGroundSeconds) : born + MissedGroundSeconds;
            var t = Time.time - restStart - tuning.cheerPetalSeconds;
            if (t <= 0f)
            {
                return;
            }

            var faded = color;
            faded.a *= 1f - Mathf.Clamp01(t / fade);
            view.color = faded;
            if (t >= fade)
            {
                Destroy(gameObject);
            }
        }
    }

    /// <summary>Mặt đất vô hình trong chậu: BoxCollider2D tĩnh để cánh hoa chạm vào.</summary>
    public sealed class PetalGround : MonoBehaviour
    {
        private const float Thickness = .1f;
        private static readonly System.Collections.Generic.List<PetalGround> grounds =
            new System.Collections.Generic.List<PetalGround>();
        private float until;

        internal static void ClearAll()
        {
            foreach (var ground in grounds)
            {
                if (ground)
                {
                    Destroy(ground.gameObject);
                }
            }

            grounds.Clear();
        }

        internal static PetalGround Create(Vector3 surface, float width, float lifetime)
        {
            var ground = new GameObject("PetalGround");
            ground.layer = PetalDrop.Layer;
            // Mặt trên của hộp nằm đúng ở độ cao mặt đất.
            ground.transform.position = surface + Vector3.down * (Thickness * .5f);
            var box = ground.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, Thickness);
            var marker = ground.AddComponent<PetalGround>();
            marker.until = Time.time + lifetime;
            grounds.RemoveAll(item => !item);
            grounds.Add(marker);
            return marker;
        }

        private void Update()
        {
            if (Time.time >= until)
            {
                Destroy(gameObject);
            }
        }
    }
}
