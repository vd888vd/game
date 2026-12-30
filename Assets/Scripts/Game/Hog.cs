using UnityEngine;
using UnityEngine.UI;

namespace Match3.Game
{
    public enum HogMood { Hello, Joy, Sad }

    /// <summary>Ёжик Тиша, садовник: моргает и машет лапой.</summary>
    public static class Hog
    {
        private const float Width = 200, Height = 220;

        public static RectTransform Create(Transform parent, HogMood mood, float x, float y, float width, bool touch = false)
        {
            float s = width / Width;
            var root = Ui.Node("hog", parent, x, y, width, Height * s);
            var body = Ui.Picture(root, mood == HogMood.Joy ? "hog_joy" : mood == HogMood.Sad ? "hog_sad" : "hog_body", 0, 0, width, Height * s, touch);
            if (mood != HogMood.Hello) return root;

            var eyes = Ui.Picture(root, "hog_eyes", 0, 0, width, Height * s).rectTransform;
            Ui.Pivot(eyes, .5f, 1 - 97 / Height);
            Tweens.Loop(eyes, 4200, p => eyes.localScale = new Vector3(1, p > .94f ? .08f + .92f * Mathf.Abs(p - .97f) / .03f : 1, 1));

            var arm = Ui.Picture(root, "hog_arm", 0, 0, width, Height * s).rectTransform;
            Ui.Pivot(arm, 136 / Width, 1 - 156 / Height);
            Tweens.Run(arm, 4200, p => arm.localRotation = Quaternion.Euler(0, 0, -8 + 8 * Mathf.Cos(p * Mathf.PI * 6)));
            body.name = "body";
            return root;
        }
    }
}
