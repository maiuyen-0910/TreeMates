using System.Collections;
using TMPro;
using UnityEngine;

namespace TreeMates
{
    public sealed class NpcView : MonoBehaviour
    {
        private Transform arm;
        private Transform characterArt;
        private Transform leftFoot;
        private Transform rightFoot;
        private Transform prop;
        private Coroutine speech;
        private GameObject bubble;

        /// <summary>Builds the farmer and the attachment point for their tools.</summary>
        public void Configure(bool isCoLua)
        {
            var character = ArtLibrary.Find(isCoLua ? "Characters/co_lua" : "Characters/chu_ma");
            arm = new GameObject("RightArmPivot").transform;
            arm.SetParent(transform, false);
            if (character)
            {
                characterArt = PrototypeArt.Part(transform, "CharacterArt", character, Color.white,
                    Vector2.up * .64f, new Vector2(1.28f * character.bounds.size.x / character.bounds.size.y, 1.28f), 26).transform;
                arm.localPosition = new Vector2(.22f, .65f);
                return;
            }

            var skin = PrototypeArt.Hex("F4C49D");
            var ink = PrototypeArt.Hex("5A3E2B");
            var shirt = PrototypeArt.Hex(isCoLua ? "BDE5A8" : "F6A65A");
            var apron = PrototypeArt.Hex(isCoLua ? "8A5A3B" : "7FA7C9");
            leftFoot = Part("LeftFoot", "Rounded", ink, -.16f, .07f, .25f, .15f, 20).transform;
            rightFoot = Part("RightFoot", "Rounded", ink, .16f, .07f, .25f, .15f, 20).transform;
            Part("Shirt", "Trapezoid", shirt, 0f, .32f, .75f, .62f, 21);
            if (!isCoLua)
            {
                var plaid = PrototypeArt.Hex("D88252");
                Part("PlaidVertical", "Rounded", plaid, -.18f, .35f, .05f, .49f, 22);
                Part("PlaidUpper", "Rounded", plaid, 0f, .44f, .50f, .045f, 22);
                Part("PlaidLower", "Rounded", plaid, 0f, .33f, .56f, .045f, 22);
                Part("LeftStrap", "Rounded", apron, -.11f, .44f, .058f, .26f, 23);
                Part("RightStrap", "Rounded", apron, .11f, .44f, .058f, .26f, 23);
            }

            Part("Apron", "Trapezoid", apron, 0f, .24f, .43f, .37f, 23);
            Part("LeftArm", "Rounded", shirt, -.30f, .36f, .16f, .32f, 22)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
            arm.localPosition = new Vector2(.24f, .44f);
            PrototypeArt.Stroke(arm, shirt, Vector2.zero, new Vector2(.22f, -.12f), .14f, 24);
            PrototypeArt.Part(arm, "Hand", "Circle", skin, new Vector2(.24f, -.13f), new Vector2(.13f, .13f), 25);
            Part("Head", "Circle", skin, 0f, .73f, .62f, .59f, 24);
            Part("LeftEye", "Circle", ink, -.09f, .73f, .045f, .064f, 25);
            Part("RightEye", "Circle", ink, .09f, .73f, .045f, .064f, 25);
            Part("Smile", "Circle", ink, 0f, .64f, .085f, .035f, 25);
            var hat = PrototypeArt.Hex(isCoLua ? "E4C695" : "E8C872");
            Part("Hat", isCoLua ? "Triangle" : "Rounded", hat, 0f, 1.03f, .83f, .38f, 26);
            Part("HatBrim", "Circle", hat, 0f, .90f, .86f, .12f, 27);
        }

        internal void Walk(float progress)
        {
            var frame = Mathf.FloorToInt(progress * 24f) % 6;
            var stride = Mathf.Sin(frame * Mathf.PI / 3f);
            if (characterArt)
            {
                characterArt.localPosition = Vector2.up * (.64f + .05f * Mathf.Abs(stride));
                return;
            }

            leftFoot.localPosition = new Vector2(-.16f + .08f * stride, .07f + .05f * Mathf.Max(0f, stride));
            rightFoot.localPosition = new Vector2(.16f - .08f * stride, .07f + .05f * Mathf.Max(0f, -stride));
        }

        internal void RaiseArm(float progress)
        {
            arm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 105f, progress));
        }

        internal void HoldTool(EnvironmentType environment)
        {
            if (prop)
            {
                prop.gameObject.SetActive(false);
                Destroy(prop.gameObject);
                prop = null;
            }

            if (environment != EnvironmentType.Rain && environment != EnvironmentType.Spray)
            {
                return;
            }

            prop = new GameObject("HeldTool").transform;
            prop.SetParent(arm, false);
            prop.localPosition = new Vector2(.26f, -.13f);
            if (environment == EnvironmentType.Rain)
            {
                prop.localPosition += Vector3.up * .20f;
                DrawUmbrella(prop, 27);
            }
            else
            {
                var can = ArtLibrary.Find("Pots/watering_can");
                if (can)
                {
                    PrototypeArt.Part(prop, "WateringCan", can, Color.white, Vector2.zero, new Vector2(.37f, .31f), 27);
                    return;
                }

                var blue = PrototypeArt.Hex("539EBB");
                PrototypeArt.Stroke(prop, blue, new Vector2(-.20f, -.25f), Vector2.zero, .08f, 27);
                PrototypeArt.Stroke(prop, blue, Vector2.zero, Vector2.right * .18f, .12f, 27);
            }
        }

        internal static void DrawUmbrella(Transform parent, int order)
        {
            PrototypeArt.Stroke(parent, PrototypeArt.Hex("5A3E2B"), Vector2.zero, Vector2.down * .18f, .032f, order);
            PrototypeArt.Part(parent, "UmbrellaCanopy", "Canopy", PrototypeArt.Hex("9CC8F0"),
                Vector2.up * .03f, new Vector2(.37f, .22f), order + 1);
        }

        /// <summary>Shows a localized line above the farmer for the requested duration.</summary>
        public void Say(string text, float seconds)
        {
            if (speech != null)
            {
                StopCoroutine(speech);
                speech = null;
            }

            if (string.IsNullOrEmpty(text) || seconds <= 0f)
            {
                if (bubble)
                {
                    bubble.SetActive(false);
                }

                return;
            }

            if (!bubble)
            {
                bubble = new GameObject("NpcSpeech");
                bubble.transform.SetParent(transform, false);
                bubble.transform.localPosition = Vector2.up * 1.65f;
                var speechArt = ArtLibrary.Find("Widgets/speech");
                if (speechArt)
                {
                    var background = PrototypeArt.Part(bubble.transform, "SpeechBackground", speechArt, Color.white,
                        Vector2.down * .08f, new Vector2(3.5f, 1.09f), 28);
                    background.transform.localScale = Vector3.one;
                    background.drawMode = SpriteDrawMode.Sliced;
                    background.size = new Vector2(3.5f, 1.09f);
                }
                else
                {
                    PrototypeArt.Part(bubble.transform, "SpeechBackground", "Rounded", PrototypeArt.Hex("FFF6E5"),
                        Vector2.zero, new Vector2(3.5f, .88f), 28);
                }
                var label = new GameObject("SpeechText").AddComponent<TextMeshPro>();
                label.transform.SetParent(bubble.transform, false);
                label.rectTransform.sizeDelta = new Vector2(3.1f, .77f);
                label.fontSize = 2.8f;
                label.enableAutoSizing = true;
                label.fontSizeMin = 1.2f;
                label.fontSizeMax = 2.8f;
                label.alignment = TextAlignmentOptions.Center;
                label.color = PrototypeArt.Hex("5A3E2B");
                label.GetComponent<MeshRenderer>().sortingOrder = 29;
            }

            bubble.GetComponentInChildren<TextMeshPro>(true).text = text;
            bubble.SetActive(true);
            speech = StartCoroutine(ShowSpeech(seconds));
        }

        private IEnumerator ShowSpeech(float seconds)
        {
            for (var elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            {
                var bob = Mathf.Repeat(elapsed, .36f) < .18f ? 0f : .035f;
                bubble.transform.localPosition = Vector2.up * (1.65f + bob);
                yield return null;
            }

            bubble.SetActive(false);
            speech = null;
        }

        private SpriteRenderer Part(string name, string shape, Color tint, float x, float y, float w, float h, int order)
        {
            return PrototypeArt.Part(transform, name, shape, tint, new Vector2(x, y), new Vector2(w, h), order);
        }
    }
}
