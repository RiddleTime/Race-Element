using Newtonsoft.Json;
using RaceElement.Data.Common;
using RaceElement.Data.Games;
using RaceElement.HUD.Overlay.Configuration;
using RaceElement.HUD.Overlay.Internal;
using RaceElement.HUD.Overlay.OverlayUtil;
using RaceElement.HUD.Overlay.Util;
using System.Drawing;
using System.Drawing.Text;
using System.Text.RegularExpressions;

namespace RaceElement.HUD.Common.Overlays.Pitwall.LocalShipData;

[Overlay(
    Name = "Common LocalShipData",
    Description = "Provides info about the common local ship data (Star Citizen).",
    OverlayType = OverlayType.Pitwall,
    Authors = ["Reinier Klarenberg"],
    SupportedGames = Game.StarCitizen
)]
internal sealed partial class LocalShipDataOverlay : CommonAbstractOverlay
{
    private readonly LocalShipDataConfig _config = new();
    private sealed class LocalShipDataConfig : OverlayConfiguration
    {
        public LocalShipDataConfig() => this.GenericConfiguration.AllowRescale = false;

        [ConfigGrouping("Visible Members", "Adjust the members visible in the debug menu")]
        public VisibleMemberGrouping VisibleMember { get; init; } = new();
        public sealed class VisibleMemberGrouping
        {
            public bool General { get; init; } = true;
            public bool Physics { get; init; } = true;
            public bool Flight { get; init; } = true;
            public bool Shields { get; init; } = true;
            public bool Power { get; init; } = true;
            public bool Fuel { get; init; } = true;
            public bool Boost { get; init; } = true;
            public bool Quantum { get; init; } = true;
            public bool Weapons { get; init; } = true;
            public bool Player { get; init; } = true;
            public bool FlightSettings { get; init; } = true;
            public bool ForceFeedback { get; init; } = true;
            public bool Turret { get; init; } = true;
            public bool Game { get; init; } = true;
            public bool Events { get; init; } = true;
            public bool Header { get; init; } = true;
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
    public LocalShipDataOverlay(Rectangle rectangle) : base(rectangle, "Common LocalShipData")
    {
        RefreshRateHz = _config.Data.RefreshRateHz;
        Width = 450;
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

        if (_config.VisibleMember.General)
            currentY += DrawObject(SimDataProvider.LocalShip.General, "General", currentY, g).Height;

        if (_config.VisibleMember.Physics)
            currentY += DrawObject(SimDataProvider.LocalShip.Physics, "Physics", currentY, g).Height;

        if (_config.VisibleMember.Flight)
            currentY += DrawObject(SimDataProvider.LocalShip.Flight, "Flight", currentY, g).Height;

        if (_config.VisibleMember.Shields)
            currentY += DrawObject(SimDataProvider.LocalShip.Shields, "Shields", currentY, g).Height;

        if (_config.VisibleMember.Power)
            currentY += DrawObject(SimDataProvider.LocalShip.Power, "Power", currentY, g).Height;

        if (_config.VisibleMember.Fuel)
            currentY += DrawObject(SimDataProvider.LocalShip.Fuel, "Fuel", currentY, g).Height;

        if (_config.VisibleMember.Boost)
            currentY += DrawObject(SimDataProvider.LocalShip.Boost, "Boost", currentY, g).Height;

        if (_config.VisibleMember.Quantum)
            currentY += DrawObject(SimDataProvider.LocalShip.Quantum, "Quantum", currentY, g).Height;

        if (_config.VisibleMember.Weapons)
            currentY += DrawObject(SimDataProvider.LocalShip.Weapons, "Weapons", currentY, g).Height;

        if (_config.VisibleMember.Player)
            currentY += DrawObject(SimDataProvider.LocalShip.Player, "Player", currentY, g).Height;

        if (_config.VisibleMember.FlightSettings)
            currentY += DrawObject(SimDataProvider.LocalShip.Flight.Settings, "Flight Settings", currentY, g).Height;

        if (_config.VisibleMember.ForceFeedback)
            currentY += DrawObject(SimDataProvider.LocalShip.ForceFeedback, "Force Feedback", currentY, g).Height;

        if (_config.VisibleMember.Turret)
            currentY += DrawObject(SimDataProvider.LocalShip.Turret, "Turret", currentY, g).Height;

        if (_config.VisibleMember.Game)
            currentY += DrawObject(SimDataProvider.LocalShip.Game, "Game", currentY, g).Height;

        if (_config.VisibleMember.Events)
            currentY += DrawObject(SimDataProvider.LocalShip.Events, "Events", currentY, g).Height;

        if (_config.VisibleMember.Header)
            currentY += DrawObject(SimDataProvider.LocalShip.Header, "Header", currentY, g).Height;

        this.Height = (int)currentY;
    }

    private SizeF DrawObject(object obj, string header, float y, Graphics g)
    {
        if (_font == null) return new();

        string shipData = JsonConvert.SerializeObject(obj, Formatting.Indented);
        if (shipData.Length < 3) return new();
        shipData = $"{header}:\n{shipData.Remove(0, 3)}";
        shipData = shipData.Remove(shipData.Length - 1, 1);
        shipData = shipData.Replace("  },\r\n", "");
        shipData = shipData.Replace("  },\r\n", "");
        shipData = shipData.Replace(" {", "");
        shipData = shipData.Replace(":\n \r\n", ":\n");
        shipData = CommaBeforeNewLine().Replace(shipData, "");
        SizeF shipDataSize = g.MeasureString(shipData, _font, Width);
        g.DrawStringWithShadow(shipData, _font, Brushes.White, new RectangleF(0, y, shipDataSize.Width, shipDataSize.Height));

        return shipDataSize;
    }

    [GeneratedRegex(@",\s*$", RegexOptions.Multiline)]
    private static partial Regex CommaBeforeNewLine();
}