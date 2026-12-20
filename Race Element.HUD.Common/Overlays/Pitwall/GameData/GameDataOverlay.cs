using RaceElement.Data.Common;
using RaceElement.HUD.Overlay.Configuration;
using RaceElement.HUD.Overlay.Internal;
using RaceElement.HUD.Overlay.OverlayUtil;
using RaceElement.HUD.Overlay.Util;
using System.Drawing;
using System.Drawing.Text;

namespace RaceElement.HUD.Common.Overlays.Pitwall.GameData;

[Overlay(
    Name = "Common GameData",
    Description = "Provides info about the common local car data.",
    OverlayType = OverlayType.Pitwall,
    Authors = ["Reinier Klarenberg"],
    SupportedGames = Data.Games.Game.Any
)]
internal sealed class GameDataOverlay : CommonAbstractOverlay
{
    private readonly LocalCarDataConfig _config = new();
    private sealed class LocalCarDataConfig : OverlayConfiguration
    {
        public LocalCarDataConfig() => this.GenericConfiguration.AllowRescale = false;

        //[ConfigGrouping("Visible Members", "Adjust the members visible in the debug menu")]
        public VisibleMemberGrouping VisibleMember { get; init; } = new();
        public sealed class VisibleMemberGrouping
        {
            // add members here to show if we got inner objects for the game data...
        }

        [ConfigGrouping("Data", "Adjust the members visible in the debug menu")]
        public DataGrouping Data { get; init; } = new();
        public sealed class DataGrouping
        {
            [IntRange(1, 30, 1)]
            public int RefreshRateHz { get; init; } = 1;
        }
    }

    private Font? _font;
    public GameDataOverlay(Rectangle rectangle) : base(rectangle, "Common GameData")
    {
        RefreshRateHz = _config.Data.RefreshRateHz;
        Width = 330;
    }

    public sealed override void BeforeStart() => _font = FontUtil.FontSegoeMono(10);
    public sealed override void BeforeStop() => _font?.Dispose();
    public sealed override bool ShouldRender() => true;

    public sealed override void Render(Graphics g)
    {
        using SolidBrush blackBrush = new(Color.FromArgb(196, 0, 0, 0));
        g.FillRectangle(blackBrush, new() { X = 0, Y = 0, Width = Width, Height = Height });

        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        float currentY = 0;

        currentY += DrawObject(SimDataProvider.GameData, "Car Model", currentY, g).Height;


        this.Height = (int)currentY;
    }

    private SizeF DrawObject(object obj, string header, float y, Graphics g)
    {
        if (_font == null) return new();

        string gameData = DataSectionFormatter.Format(obj, header, fullRules: false);
        if (gameData.Length == 0) return new();
        SizeF gameDataSize = g.MeasureString(gameData, _font, Width);
        g.DrawStringWithShadow(gameData, _font, Brushes.White, new RectangleF(0, y, gameDataSize.Width, gameDataSize.Height));

        return gameDataSize;
    }
}
