namespace RaceElement.HUD.Common.Overlays.Driving.NowPlaying;

// The CsWinRT projection of Windows.Media.Control references IRandomAccessStreamReference
// through the unused Thumbnail property of the media properties. Projecting the real
// Windows.Storage types would drag their entire dependency closure into the generated
// code, so this minimal stand-in keeps the projection small. The HUD never reads the
// thumbnail, so the type is never marshalled at runtime.
public interface IRandomAccessStreamReference
{
}