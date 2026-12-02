import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { RouteMeta } from '@analogjs/router';
import { simulators as simulatorsData } from './simulators';

export const routeMeta: RouteMeta = {
  meta: [
    {
      property: 'og:title',
      content: 'Race Element - Features',
    },
    {
      property: 'og:description',
      content:
        'Race Element key capabilities: 21 simulators, 40+ HUDs, Adaptive Triggers, Setups, Liveries, Streaming, Race Weekend Data and more.',
    },
    {
      property: 'og:url',
      content: 'https://race.elementfuture.com/features',
    },
    {
      property: 'og:image',
      content: 'https://race.elementfuture.com/og-image.png',
    },
    {
      property: 'og:image:width',
      content: '512',
    },
    {
      property: 'og:image:height',
      content: '512',
    },
    {
      property: 'og:type',
      content: 'website',
    },
    {
      name: 'twitter:card',
      content: 'summary_large_image',
    },
    {
      name: 'twitter:title',
      content: 'Race Element - Features',
    },
    {
      name: 'twitter:description',
      content:
        'Race Element key capabilities: 21 simulators, 40+ HUDs, Adaptive Triggers, Setups, Liveries, Streaming, Race Weekend Data and more.',
    },
    {
      name: 'twitter:image',
      content: 'https://race.elementfuture.com/og-image.png',
    },
  ],
};

/**
 * A single feature card. Edit the `features` array below to add, remove, reorder,
 * or change any card.
 * - title / description: shown on the card.
 * - icon: inline SVG (24x24, stroke inherits the current color).
 * - link (optional): a "Learn more" guide link.
 * - badge (optional): a small pill (e.g. "40+", "21").
 */
export interface Feature {
  title: string;
  description: string;
  icon?: string;
  link?: string;
  badge?: string;
}

@Component({
  selector: 'app-features',
  imports: [RouterLink],
  styles: [
    `
      /* Size each inline feature icon to fill its 36px (h-9 w-9) container. */
      span[aria-hidden='true'] svg {
        width: 100%;
        height: 100%;
      }
    `,
  ],
  template: `
    <div class="mx-auto container max-w-5xl px-3">
      <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
        @for (feature of features; track feature.title) {
          <div
            class="glass rounded-lg p-4 hover:border-[orangered] transition-colors flex flex-col"
          >
            <!-- <div class="flex items-start justify-between">
            <span class="h-9 w-9 shrink-0 text-[orangered]" [innerHTML]="feature.icon" aria-hidden="true"></span>
          </div> -->
            <h2 class="font-['Conthrax'] text-white text-lg mt-3 select-none">
              {{ feature.title }}
            </h2>
            <p class="text-sm text-white/70 mt-2 select-none">{{ feature.description }}</p>
            @if (feature.link) {
              <a
                [routerLink]="feature.link"
                class="mt-auto pt-3 inline-flex items-center text-xs font-['Conthrax'] text-[orangered] hover:underline"
              >
                Learn more &rarr;
              </a>
            }
          </div>
        }
      </div>

      <div class="glass rounded-xl p-4 md:p-6 mt-6">
        <h2 class="font-['Conthrax'] text-white text-xl md:text-2xl text-center select-none">
          21 Simulators Supported
        </h2>
        <div class="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-6 gap-3 mt-5">
          @for (sim of simulators; track sim.name) {
            <div
              class="glass rounded-lg p-3 flex flex-col items-center hover:border-[orangered] transition-colors"
            >
              <img
                [src]="sim.logo"
                [alt]="sim.name"
                loading="lazy"
                class="h-22 w-22 object-contain mb-2"
              />
              <span class="text-xs text-white/70 text-center leading-tight select-none">{{
                sim.name
              }}</span>
            </div>
          }
        </div>
      </div>

      <div class="text-center mt-8 pb-4">
        <a
          routerLink="/guide/how-to-get-started"
          class="group relative inline-flex items-center justify-center gap-2 px-6 py-3 text-white font-['Conthrax'] rounded-xl select-none
                bg-gradient-to-r from-[#ff4d1f] to-[#ff3300]
                ring-1 ring-white/10
                shadow-[0_0_22px_rgba(255,69,0,0.35)]
                transition-all duration-200 ease-out
                hover:from-[#ff5c2b] hover:to-[#00009] hover:shadow-[0_0_34px_rgba(255,69,0,0.55)] hover:-translate-y-0.5
                focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-[#ff4d1f]"
        >
          <svg
            class="h-5 w-5"
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            stroke-width="2"
            stroke-linecap="round"
            stroke-linejoin="round"
            aria-hidden="true"
          >
            <path d="M12 4v11" />
            <path d="m7 13 5 5 5-5" />
            <path d="M5 21h14" />
          </svg>
          Download
        </a>
      </div>
    </div>
  `,
})
export default class FeaturesPageComponent {
  /**
   * Feature cards, in display order. Keep consistent with the cards on the home
   * page and include every capability the app has. Edit freely.
   */
  readonly features: Feature[] = [
    {
      title: '21 Simulators',
      description:
        'Assetto Corsa Series, iRacing, Forza Series, Le Mans Ultimate, Microsoft Flight Simulator and a lot more!',
      icon: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M19 17h2c.6 0 1-.4 1-1v-3c0-.9-.7-1.7-1.5-1.9L18 10l-2.5-4.5C15 4 14 4 13 4H7c-1 0-2 .5-2.5 1.5L3 10l-1 1.1c-.8.2-1.5 1-1.5 1.9v3c0 .5.4 1 1 1h2"/><circle cx="7" cy="17" r="2"/><circle cx="17" cy="17" r="2"/></svg>',
      link: '/guide/multi-sim',
    },
    {
      title: 'HUDs & Plugins',
      description:
        'Lightweight HUDs that only use your CPU to render, capable of running at 200 Hz+. Allowing the GPU to be fully used by your Simulator.',
      link: '/guide/how-to-use-huds',
    },
    {
      title: 'Adaptive Triggers',
      description:
        'DSX support for many simulators, driven by game telemetry and physics. Adaptive trigger FFB brings your PS5 DualSense alive like never before.',
      icon: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><line x1="6" y1="12" x2="10" y2="12"/><line x1="9" y1="9" x2="9" y2="15"/><line x1="15" y1="12" x2="19" y2="12"/><line x1="18" y1="9" x2="18" y2="15"/><path d="M17.32 5H6.68a4 4 0 0 0-4 4v6a4 4 0 0 0 4 4h10.64a4 4 0 0 0 4-4V9a4 4 0 0 0-4-4z"/></svg>',
      link: '/guide/DSX',
    },
    {
      title: 'Open Source',
      description:
        'Free, lightweight and privacy-focused. No registration, no data collection, built on GPL-3. Build with .NET, Signed By Signpath. Just 1 single .exe',
      icon: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="16 18 22 12 16 6"/><polyline points="8 6 2 12 8 18"/></svg>',
    },
    {
      title: 'Data & Race Weekends',
      description:
        'Assetto Corsa Competizione: Driving is recorded into Race Weekend Databases (RWDB). View lap- and sector times, fuel usage and the conditions of each lap in the Data tab.',
      icon: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><ellipse cx="12" cy="5" rx="9" ry="3"/><path d="M3 5v14a9 3 0 0 0 18 0V5"/><path d="M3 12a9 3 0 0 0 18 0"/></svg>',
    },
    {
      title: 'Setups & SetupLinks',
      description:
        'Assetto Corsa Competizione: View, browse, compare, copy and import car setups. Drag & drop from Discord, or share and import with unique SetupLinks for Assetto Corsa Competizione.',
      icon: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><line x1="21" y1="4" x2="14" y2="4"/><line x1="10" y1="4" x2="3" y2="4"/><line x1="21" y1="12" x2="12" y2="12"/><line x1="8" y1="12" x2="3" y2="12"/><line x1="21" y1="20" x2="16" y2="20"/><line x1="12" y1="20" x2="3" y2="20"/><line x1="14" y1="2" x2="14" y2="6"/><line x1="8" y1="10" x2="8" y2="14"/><line x1="16" y1="18" x2="16" y2="22"/></svg>',
      link: '/guide/how-to-use-setups',
    },
    {
      title: 'Liveries',
      description:
        'Assetto Corsa Competizione: Manage liveries automatically, Race Element scans the right folders and shows all your custom liveries. Create a base on the fly, drag & drop to import (.zip/.rar/.7z), export as a Zip and tag to categorize.',
      icon: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="m14 13-2.5 2.5"/><path d="M5 21a3 3 0 0 0 3 3h1"/><path d="m19 13 3-3 3 3-3 3z"/><path d="M14 6 9 1 2 8l5 5"/><path d="M9 6l3 3"/><path d="M7 14l3 3"/></svg>',
      link: '/guide/how-to-use-liveries',
    },
    {
      title: 'Streaming',
      description:
        'Setup Hider for OBS and Streamlabs, display HUDs on stream, a Twitch Chat HUD, and a Twitch Chat bot delivering game-specific information.',
      icon: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect width="20" height="14" x="2" y="7" rx="2" ry="2"/><polyline points="8 21 16 21"/><line x1="16" y1="14" x2="8" y2="21"/></svg>',
      link: '/guide/huds-and-streaming',
    },
    {
      title: 'Steering Lock',
      description:
        'Automatic steering lock in Assetto Corsa Competizione for supported wheelbases, sets the maximum steering lock based on the car you have chosen.',
      icon: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="9"/><circle cx="12" cy="12" r="3"/><path d="M12 9V3"/><path d="M9.5 13.5 3 19"/><path d="M14.5 13.5 21 19"/></svg>',
    },
  ];

  /** Simulators and their logo URLs, sourced from the dedicated data file. */
  readonly simulators = simulatorsData;
}
