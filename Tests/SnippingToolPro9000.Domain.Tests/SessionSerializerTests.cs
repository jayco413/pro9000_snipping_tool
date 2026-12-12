using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class SessionSerializerTests
    {
        [Fact]
        public void RoundTrip_KeepsWindowsTabsAndShapes()
        {
            var manifest = new SessionManifest
            {
                Windows =
                {
                    new SessionWindow
                    {
                        Left = 10, Top = 20, Width = 800, Height = 600, Maximized = true, ActiveIndex = 1,
                        Tabs =
                        {
                            new SessionTab
                            {
                                Kind = DocumentKind.Picture, IsDirty = true, ImageFile = "1.png", InkFile = "1.isf",
                                Crop = new double[] { 1, 2, 3, 4 },
                                Shapes = { new ShapeSpec(ShapeKind.Arrow, 1, 2, 3, 4, "#FFFF0000", null, 4) },
                            },
                            new SessionTab { Kind = DocumentKind.Color, Color = "#FF0080" },
                            new SessionTab { Kind = DocumentKind.Text, Text = "hello\nworld" },
                            new SessionTab { Kind = DocumentKind.Video, VideoPath = "2.mp4", VideoInSession = true },
                        },
                    },
                },
            };

            var copy = SessionSerializer.Deserialize(SessionSerializer.Serialize(manifest));

            var window = Assert.Single(copy.Windows);
            Assert.Equal((10d, 20d, 800d, 600d, true, 1), (window.Left, window.Top, window.Width, window.Height, window.Maximized, window.ActiveIndex));
            Assert.Equal(new[] { DocumentKind.Picture, DocumentKind.Color, DocumentKind.Text, DocumentKind.Video }, window.Tabs.Select(t => t.Kind));
            Assert.Equal(manifest.Windows[0].Tabs[0].Shapes, window.Tabs[0].Shapes);
            Assert.Equal(new double[] { 1, 2, 3, 4 }, window.Tabs[0].Crop);
            Assert.True(window.Tabs[0].IsDirty);
            Assert.Equal("hello\nworld", window.Tabs[2].Text);
            Assert.True(window.Tabs[3].VideoInSession);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("{ not json")]
        [InlineData("null")]
        [InlineData("{\"Version\": 99, \"Windows\": [{\"Tabs\": [{}]}]}")]
        public void Deserialize_DamagedOrNewer_IsEmpty(string? json)
        {
            Assert.True(SessionSerializer.Deserialize(json).IsEmpty);
        }

        [Fact]
        public void Deserialize_DropsEmptyWindowsAndClampsActiveIndex()
        {
            var json = "{\"Windows\": [{\"Tabs\": []}, {\"ActiveIndex\": 7, \"Tabs\": [{\"Kind\": \"Text\", \"Shapes\": null}]}, null]}";
            var manifest = SessionSerializer.Deserialize(json);
            var window = Assert.Single(manifest.Windows);
            Assert.Equal(0, window.ActiveIndex);
            Assert.Empty(window.Tabs[0].Shapes);
        }

        [Theory]
        [InlineData("0", "500")]
        [InlineData("-10", "500")]
        [InlineData("800", "0")]
        public void Deserialize_UnusableWindowSize_FallsBackToDefaultSize(string width, string height)
        {
            var json = "{ \"Version\": 1, \"Windows\": [ { \"Left\": 5, \"Top\": 6, \"Width\": " + width + ", \"Height\": " + height + ", \"Tabs\": [ { \"Kind\": \"Empty\" } ] } ] }";
            var window = SessionSerializer.Deserialize(json).Windows.Single();
            Assert.Equal(SessionWindow.DefaultWidth, window.Width);
            Assert.Equal(SessionWindow.DefaultHeight, window.Height);
            Assert.Equal(5, window.Left);
        }

        [Fact]
        public void Deserialize_UsableWindowSize_IsKept()
        {
            var json = "{ \"Version\": 1, \"Windows\": [ { \"Width\": 640, \"Height\": 480, \"Tabs\": [ { \"Kind\": \"Empty\" } ] } ] }";
            var window = SessionSerializer.Deserialize(json).Windows.Single();
            Assert.Equal(640, window.Width);
            Assert.Equal(480, window.Height);
        }
    }
}
