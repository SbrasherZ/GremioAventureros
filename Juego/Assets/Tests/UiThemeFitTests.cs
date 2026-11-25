using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    public class UiThemeFitTests
    {
        [Test]
        public void LongLabelInNarrowRect_ShrinksFontAndFitsRect()
        {
            GUIStyle baseStyle = UiTheme.Button;
            int baseSize = baseStyle.fontSize;
            float s = UiTheme.Scale;
            float width = Mathf.Round(120f * s);
            float height = Mathf.Round(36f * s);
            const string label = "Cabello largo con raya al costado";

            int chosen = UiTheme.FitFontSize(label, baseStyle, width, height, out bool wrap);
            GUIStyle fitted = UiTheme.PrepareFitStyle(label, baseStyle, width, height);
            var content = new GUIContent(label);

            Assert.Less(chosen, baseSize, "long label in a narrow rect must shrink below the base font size");
            Assert.GreaterOrEqual(chosen, UiTheme.MinScaledFitFontSize, "chosen font size must stay at or above the scaled minimum");
            if (wrap)
                Assert.LessOrEqual(fitted.CalcHeight(content, width), height + 1f, "wrapped two-line label must fit the rect height");
            else
                Assert.LessOrEqual(fitted.CalcSize(content).x, width, "single-line label must fit the rect width");
        }

        [Test]
        public void ShortLabelInRoomyRect_KeepsBaseFontSize()
        {
            GUIStyle baseStyle = UiTheme.Button;
            int baseSize = baseStyle.fontSize;
            float s = UiTheme.Scale;
            float width = Mathf.Round(180f * s);
            float height = Mathf.Round(44f * s);
            const string label = "Cara";

            int chosen = UiTheme.FitFontSize(label, baseStyle, width, height, out bool wrap);

            Assert.AreEqual(baseSize, chosen, "short label that already fits must keep the base font size");
            Assert.IsFalse(wrap, "short label that fits on one line must not wrap");
        }

        [Test]
        public void CompactBoardButton_FitsWithinFixedRect()
        {
            GUIStyle baseStyle = UiTheme.NoteButton;
            float s = UiTheme.Scale;
            float width = Mathf.Round(74f * s);
            float height = Mathf.Round(24f * s);
            const string label = "Romper";

            GUIStyle fitted = UiTheme.PrepareFitStyle(label, baseStyle, width, height);
            Vector2 measured = fitted.CalcSize(new GUIContent(label));

            Assert.LessOrEqual(measured.x, width, "contract button label must fit horizontally");
            Assert.LessOrEqual(measured.y, height, "contract button label must fit vertically");
        }
    }
}
