using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TreeMates
{
    /// <summary>Cánh hoa rơi dùng va chạm vật lý thật (Rigidbody2D + Collider2D + OnCollisionEnter2D).</summary>
    public sealed class PetalCollisionTests
    {
        // Bài trước có thể để lại cảnh chơi (bàn cây, bộ điều khiển): chuyển sang một cảnh trống riêng và gỡ
        // mọi cảnh khác, để không có gì khác chạm vào cánh hoa hay mặt đất.
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var empty = SceneManager.CreateScene("PetalTest" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            for (var i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene != empty)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
            }

            PetalDrop.ClearAll();
            yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator PetalsFallOntoTheGroundAndCollide()
        {
            var tint = new Color(.97f, .85f, .47f);
            var petals = PetalDrop.Drop(new Vector3(0f, 2f, 0f), 0f, 2f, tint);
            Assert.That(petals.Length, Is.EqualTo(GameTuning.Current.cheerPetalCount));
            foreach (var petal in petals)
            {
                // Cánh hoa trắng xám được tô đúng màu của cây.
                var view = petal.GetComponent<SpriteRenderer>();
                Assert.That(view.color, Is.EqualTo(tint));
                Assert.That(view.sprite.name, Is.EqualTo("petal_white"));
                var body = petal.GetComponent<Rigidbody2D>();
                Assert.That(body.bodyType, Is.EqualTo(RigidbodyType2D.Dynamic));
                Assert.That(petal.GetComponent<Collider2D>().isTrigger, Is.False);
            }

            var waited = 0f;
            while (waited < 5f && !petals.All(petal => petal && petal.Landed))
            {
                waited += Time.deltaTime;
                yield return null;
            }

            Assert.That(petals.All(petal => petal.Landed), Is.True, "Mọi cánh hoa phải chạm đất (OnCollisionEnter2D). " +
                string.Join(" | ", petals.Select(petal => petal
                    ? petal.transform.position.ToString("F2") + " v=" + petal.GetComponent<Rigidbody2D>().velocity.ToString("F2") +
                      " sim=" + petal.GetComponent<Rigidbody2D>().simulated + " layer=" + petal.gameObject.layer
                    : "destroyed")) +
                " waited=" + waited + " scale=" + Time.timeScale + " fixed=" + Time.fixedDeltaTime +
                " ignore22=" + Physics2D.GetIgnoreLayerCollision(PetalDrop.Layer, PetalDrop.Layer) +
                " grounds=" + Object.FindObjectsOfType<PetalGround>().Length + " mode=" + Physics2D.simulationMode);
            yield return new WaitForSeconds(.5f);
            foreach (var petal in petals)
            {
                // Cánh hoa nằm trên mặt đất chứ không rơi xuyên qua.
                Assert.That(petal.transform.position.y, Is.GreaterThan(-.05f));
                Assert.That(petal.GroundHits, Is.GreaterThanOrEqualTo(1));
            }
        }

        [UnityTest]
        public IEnumerator PetalsDisappearAfterResting()
        {
            var tuning = GameTuning.Current;
            var petals = PetalDrop.Drop(new Vector3(0f, 1f, 0f), 0f, 2f, Color.white);
            yield return new WaitForSeconds(4f + tuning.cheerPetalSeconds + tuning.cheerPetalFadeSeconds);
            Assert.That(petals.All(petal => !petal), Is.True);
            Assert.That(Object.FindObjectsOfType<PetalGround>(), Is.Empty);
        }
    }
}
