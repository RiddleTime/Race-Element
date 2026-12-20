/**
 * Simulators supported by Race Element.
 *
 * The logos are referenced through their absolute raw GitHub URLs on the `dev`
 * branch. In the repository they live under the stable relative path:
 *
 *   `Race Element.Data/Games/Resources/Logos/`
 *
 * Add a new simulator below whenever a new game is supported (add its logo
 * file to the repo first, then append an entry here).
 */
export interface Simulator {
  /** Full, human-readable game name. */
  name: string;
  /** Absolute raw GitHub URL of the logo image. */
  logo: string;
}

/**
 * Base directory of the logos on GitHub (dev branch, URL-encoded).
 * Every simulator logo lives at `${LOGOS_BASE}<FileName>.jpg`.
 */
const LOGOS_BASE =
  'https://raw.githubusercontent.com/RiddleTime/Race-Element/dev/Race%20Element.Data/Games/Resources/Logos/';

/**
 * All supported simulators, in display order.
 * "22 simulators" counts Microsoft Flight Simulator as a single simulator,
 * although both the 2020 and 2024 builds are supported (hence two logo files).
 */
export const simulators: Simulator[] = [
  { name: 'Assetto Corsa', logo: `${LOGOS_BASE}AC.jpg` },
  { name: 'Assetto Corsa Competizione', logo: `${LOGOS_BASE}ACC.jpg` },
  { name: 'Assetto Corsa EVO', logo: `${LOGOS_BASE}ACE.jpg` },
  { name: 'Assetto Corsa Rally', logo: `${LOGOS_BASE}ACR.jpg` },
  { name: 'American Truck Simulator', logo: `${LOGOS_BASE}ATS.jpg` },
  { name: 'Automobilista 2', logo: `${LOGOS_BASE}AMS2.jpg` },
  { name: 'DiRT Rally 2.0', logo: `${LOGOS_BASE}DR2.jpg` },
  { name: 'Euro Truck Simulator 2', logo: `${LOGOS_BASE}ETS2.jpg` },
  { name: 'Forza Horizon 4', logo: `${LOGOS_BASE}FH4.jpg` },
  { name: 'Forza Horizon 5', logo: `${LOGOS_BASE}FH5.jpg` },
  { name: 'Forza Horizon 6', logo: `${LOGOS_BASE}FH6.jpg` },
  { name: 'Forza Motorsport 8', logo: `${LOGOS_BASE}FM.jpg` },
  { name: 'iRacing', logo: `${LOGOS_BASE}iRacing.jpg` },
  { name: 'Le Mans Ultimate', logo: `${LOGOS_BASE}LMU.jpg` },
  { name: 'Microsoft Flight Simulator 2020', logo: `${LOGOS_BASE}MFS2020.jpg` },
  { name: 'Microsoft Flight Simulator 2024', logo: `${LOGOS_BASE}MFS2024.jpg` },
  { name: 'Project Motor Racing', logo: `${LOGOS_BASE}PMR.jpg` },
  { name: 'RaceRoom', logo: `${LOGOS_BASE}RaceRoom.jpg` },
  { name: 'Richard Burns Rally', logo: `${LOGOS_BASE}RBR.jpg` },
  { name: 'rFactor 2', logo: `${LOGOS_BASE}rF2.jpg` },
  { name: 'Star Citizen', logo: `${LOGOS_BASE}SC.jpg` },
  { name: 'WRC Generations', logo: `${LOGOS_BASE}WRCG.jpg` },
];
