using RaceElement.Data.Common;
using RaceElement.Data.Games;
using RaceElement.HUD.Overlay.Configuration;
using RaceElement.HUD.Overlay.Internal;
using RaceElement.HUD.Overlay.OverlayUtil;
using RaceElement.HUD.Overlay.Util;
using System.Drawing;
using System.Drawing.Text;

namespace RaceElement.HUD.Common.Overlays.Pitwall.LocalPlaneData;

[Overlay(
    Name = "Common LocalPlaneData",
    Description = "Provides info about the common local lane data.",
    OverlayType = OverlayType.Pitwall,
    Authors = ["Reinier Klarenberg"],
    SupportedGames = Game.MicrosoftFlightSimulator2020 | Game.MicrosoftFlightSimulator2024
)]
internal sealed class LocalPlaneDataOverlay : CommonAbstractOverlay
{
    private readonly LocalPlaneDataConfig _config = new();
    private sealed class LocalPlaneDataConfig : OverlayConfiguration
    {
        public LocalPlaneDataConfig() => this.GenericConfiguration.AllowRescale = false;

        [ConfigGrouping("Visible Members", "Adjust the members visible in the debug menu")]
        public VisibleMemberGrouping VisibleMember { get; init; } = new();
        public sealed class VisibleMemberGrouping
        {
            public bool General { get; init; } = true;
            public bool Physics { get; init; } = true;
            public bool Controls { get; init; } = true;
            public bool Engines { get; init; } = true;
            public bool Helicopter { get; init; } = true;
            public bool AirTrafficControl { get; init; } = true;
            public bool FlightModelGeneral { get; init; } = true;
            public bool FlightModelCOG { get; init; } = true;
            public bool FlightModelWeight { get; init; } = true;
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
    public LocalPlaneDataOverlay(Rectangle rectangle) : base(rectangle, "Common LocalPlaneData")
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
            currentY += DrawObject(SimDataProvider.LocalPlane.General, "General", currentY, g).Height;

        if (_config.VisibleMember.Physics)
            currentY += DrawObject(SimDataProvider.LocalPlane.Physics, "Physics", currentY, g).Height;

        if (_config.VisibleMember.Controls)
            currentY += DrawObject(SimDataProvider.LocalPlane.Controls, "Controls", currentY, g).Height;

        if (_config.VisibleMember.Engines)
            currentY += DrawObject(SimDataProvider.LocalPlane.Engines, "Engines", currentY, g).Height;

        if (_config.VisibleMember.Helicopter)
            currentY += DrawObject(SimDataProvider.LocalPlane.Helicopter, "Helicopter", currentY, g).Height;

        if (_config.VisibleMember.AirTrafficControl)
            currentY += DrawObject(SimDataProvider.LocalPlane.ATC, "Air Traffic Control", currentY, g).Height;

        if (_config.VisibleMember.FlightModelGeneral)
            currentY += DrawObject(SimDataProvider.LocalPlane.FlightModel.General, "Flight Model General", currentY, g).Height;

        if (_config.VisibleMember.FlightModelCOG)
            currentY += DrawObject(SimDataProvider.LocalPlane.FlightModel.CenterOfGravity, "Flight Model Center Of Gravity", currentY, g).Height;

        if (_config.VisibleMember.FlightModelWeight)
            currentY += DrawObject(SimDataProvider.LocalPlane.FlightModel.Weight, "Flight Model Weight", currentY, g).Height;



        this.Height = (int)currentY;
    }

    private SizeF DrawObject(object obj, string header, float y, Graphics g)
    {
        if (_font == null) return new();

        string planeData = DataSectionFormatter.Format(obj, header, fullRules: true);
        if (planeData.Length == 0) return new();
        SizeF planeDataSize = g.MeasureString(planeData, _font, Width);
        g.DrawStringWithShadow(planeData, _font, Brushes.White, new RectangleF(0, y, planeDataSize.Width, planeDataSize.Height));

        return planeDataSize;
    }
}
