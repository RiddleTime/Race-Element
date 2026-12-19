using RaceElement.Data.Common.SimulatorData;
using RaceElement.Data.Games;
using RaceElement.Data.Games.AssettoCorsa;
using RaceElement.Data.Games.iRacing;
using RaceElement.Data.Games.RaceRoom;
using RaceElement.Data.Common.SimulatorData.LocalCar;
using RaceElement.Data.Games.Automobilista2;
using RaceElement.Data.Games.EuroTruckSimulator2;
using RaceElement.Data.Games.AssettoCorsaEvo;
using RaceElement.Graph;
using RaceElement.Data.Games.Forza;
using RaceElement.Data.Games.rFactor2;
using RaceElement.Data.Games.WRC_Generations;
using RaceElement.Data.Games.AssettoCorsaRally;
using RaceElement.Data.Games.ProjectMotorRacing;
using RaceElement.Data.Games.DirtRally2;
using RaceElement.Data.Games.BeamNG;
using RaceElement.Data.Games.RichardBurnsRally;
using RaceElement.Data.Common.SimulatorData.LocalPlane;
using RaceElement.Data.Common.SimulatorData.LocalShip;
using RaceElement.Data.Games.MicrosoftFlightSimulator;
using RaceElement.Data.Games.StarCitizen;

namespace RaceElement.Data.Common;

public static class SimDataProvider
{
    public static AbstractSimDataProvider? Instance { get; internal set; }

    #region Racing Games
    private static LocalCarData _localCarData = new();
    public static LocalCarData LocalCar { get => _localCarData; }

    internal static LocalCarEvents localCarEvents = new();
    public static LocalCarEvents LocalCarEvents { get => localCarEvents; }

    private static readonly LocalCarEventLoop _localCarEventLoop = new();

    private static GameData _gameData = new();
    public static GameData GameData { get => _gameData; }


    private static DataGraph _racingGraph = new();
    public static DataGraph RacingGraph { get => _racingGraph; }




    /// <summary>
    /// TODO, remove and replace with <see cref="RacingGraph"/>
    /// </summary>
    private static SessionData _session = new();
    /// <summary>
    /// TODO, remove and replace with <see cref="RacingGraph"/>
    /// </summary>
    public static SessionData Session { get => _session; }
    #endregion


    #region Flight Data

    private static LocalPlaneData _localPlane = new();
    public static LocalPlaneData LocalPlane { get => _localPlane; }
    #endregion


    #region Ship Data

    private static LocalShipData _localShip = new();
    public static LocalShipData LocalShip { get => _localShip; }
    #endregion


    public static void Update(bool clear = false)
    {
        if (clear) Clear();

        switch (GameManager.CurrentGame)
        {
            case Game.AssettoCorsa1:
                {
                    Instance ??= new AssettoCorsa1DataProvider();
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.AssettoCorsaCompetizione:
                {
                    //  -- ACC is currently still running it's own data updater mechanisms, so this is for commented for the time being.
                    //  AssettoCorsaCompetizioneDataProvider.Update(ref _localCarData, ref _session, ref _gameData);
                    break;
                }
            case Game.iRacing:
                {
                    Instance ??= new IRacingDataProvider();
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.RaceRoom:
                {
                    Instance ??= new RaceRoomDataProvider();
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.Automobilista2:
                {
                    Instance ??= new Automobilista2DataProvider();
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }

            case Game.EuroTruckSimulator2:
                {
                    Instance ??= new SCS2DataProvider(Game.EuroTruckSimulator2);
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }

            case Game.AmericanTruckSimulator:
                {
                    Instance ??= new SCS2DataProvider(Game.AmericanTruckSimulator);
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.AssettoCorsaEvo:
                {
                    Instance ??= new AssettoCorsaEvoDataProvider();
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.ForzaHorizon4:
                {
                    Instance ??= new ForzaDataProvider(Game.ForzaHorizon4);
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.ForzaHorizon5:
                {
                    Instance ??= new ForzaDataProvider(Game.ForzaHorizon5);
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.ForzaHorizon6:
                {
                    Instance ??= new ForzaDataProvider(Game.ForzaHorizon6);
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.ForzaMotorsport:
                {
                    Instance ??= new ForzaDataProvider(Game.ForzaMotorsport);
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.LeMansUltimate:
                {
                    Instance ??= new RFactor2DataProvider();
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.rFactor2:
                {
                    Instance ??= new RFactor2DataProvider();
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.WRC_Generations:
                {
                    Instance ??= new WrcGenerationsDataProvider();
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.AssettoCorsaRally:
                {
                    Instance ??= new AssettoCorsaRallyDataProvider();
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.ProjectMotorRacing:
                {
                    Instance ??= new ProjectMotorRacingDataProvider();
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.DirtRally2:
                {
                    Instance ??= new DirtRally2DataProvider();
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            case Game.MicrosoftFlightSimulator2020:
                {
                    Instance ??= new MicrosoftFlightSimulatorDataProvider();
                    ((MicrosoftFlightSimulatorDataProvider)Instance).UpdateFlightData(ref _localPlane);
                    break;
                }
            case Game.MicrosoftFlightSimulator2024:
                {
                    Instance ??= new MicrosoftFlightSimulatorDataProvider();
                    ((MicrosoftFlightSimulatorDataProvider)Instance).UpdateFlightData(ref _localPlane);
                    break;
                }
            case Game.StarCitizen:
                {
                    Instance ??= new StarCitizenDataProvider();
                    ((StarCitizenDataProvider)Instance).UpdateShipData(ref _localShip);
                    break;
                }
            //  case Game.BeamNG:
            //      {
            //          Instance ??= new BeamNGDataProvider();
            //          Instance.Update(ref _localCarData, ref _session, ref _gameData);
            //          _localCarEventLoop.Run();
            //          break;
            //      }
            case Game.RichardBurnsRally:
                {
                    Instance ??= new RBRDataProvider();
                    Instance.Update(ref _localCarData, ref _session, ref _gameData);
                    _localCarEventLoop.Run();
                    break;
                }
            default: { break; }
        }
    }

    internal static void Clear()
    {
        _localCarData = new LocalCarData();
        _session = new SessionData();
        _gameData = new GameData();
        _localShip = new LocalShipData();
    }

    internal static void Stop()
    {
        _localCarEventLoop?.CancelJoin();
        Instance?.Stop();
        Instance = null;
    }

    public static bool HasTelemetry()
    {
        return (Instance != null && Instance.HasTelemetry());
    }

    public static event EventHandler<RaceSessionType> OnSessionTypeChanged;
    public static event EventHandler<SessionPhase> OnSessionPhaseChanged;
    public static event EventHandler<Status> OnStatusChanged;

    internal static void CallSessionTypeChanged(AbstractSimDataProvider simDataProvider, RaceSessionType sessionType)
    {
        OnSessionTypeChanged?.Invoke(simDataProvider, SessionData.Instance.SessionType);
    }

    internal static void CallSessionPhaseChanged(AbstractSimDataProvider simDataProvider, SessionPhase sessionPhase)
    {
        OnSessionPhaseChanged?.Invoke(simDataProvider, SessionData.Instance.Phase);
    }
}
