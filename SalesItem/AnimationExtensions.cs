using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace SalesItem
{
    public static class AnimationExtensions
    {
        public static Task<bool> ColorTo(this BoxView boxView, Color color, uint length = 250, Easing easing = null)
        {
            var taskCompletionSource = new TaskCompletionSource<bool>();
            var startColor = boxView.Color;
            easing = easing ?? Easing.Linear;

            new Animation(v => boxView.Color = ColorInterpolate(startColor, color, v), 0, 1, easing)
                .Commit(boxView, "ColorAnimation", 16, length, null, (v, c) => taskCompletionSource.SetResult(c));

            return taskCompletionSource.Task;
        }

        public static Task<bool> ColorTo(this Label label, Color color, uint length = 250, Easing easing = null)
        {
            var taskCompletionSource = new TaskCompletionSource<bool>();
            var startColor = label.TextColor;
            easing = easing ?? Easing.Linear;

            new Animation(v => label.TextColor = ColorInterpolate(startColor, color, v), 0, 1, easing)
                .Commit(label, "ColorAnimation", 16, length, null, (v, c) => taskCompletionSource.SetResult(c));

            return taskCompletionSource.Task;
        }

        private static Color ColorInterpolate(Color startColor, Color endColor, double percentage)
        {
            var r = startColor.Red + (endColor.Red - startColor.Red) * percentage;
            var g = startColor.Green + (endColor.Green - startColor.Green) * percentage;
            var b = startColor.Blue + (endColor.Blue - startColor.Blue) * percentage;
            var a = startColor.Alpha + (endColor.Alpha - startColor.Alpha) * percentage;

            return new Color((float)r, (float)g, (float)b, (float)a);
        }
    }
}