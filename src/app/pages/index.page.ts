import { Component } from '@angular/core';
import { DatePipe } from '@angular/common';
import { injectContentFiles } from '@analogjs/content';
import PostAttributes from '../post-attributes';
import { RouterLink } from '@angular/router';
import { RouteMeta } from '@analogjs/router';

export const routeMeta: RouteMeta = {
  meta: [
    {
      property: 'og:title',
      content: 'Race Element',
    },
    {
      property: 'og:description',
      content: 'Solutions for Sim Racing | HUDs, Setups, Liveries, Streaming, Open Source',
    },
    {
      property: 'og:url',
      content: 'https://race.elementfuture.com/',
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
      content: 'Race Element',
    },
    {
      name: 'twitter:description',
      content: 'Solutions for Sim Racing | HUDs, Setups, Liveries, Streaming, Open Source',
    },
    {
      name: 'twitter:image',
      content: 'https://race.elementfuture.com/og-image.png',
    },
  ],
};

@Component({
  selector: 'app-index',
  imports: [RouterLink, DatePipe],
  template: `
    <div class="mx-auto container max-w-4xl px-3">
      <div class="text-center py-2 md:py-3">
        <a
          routerLink="/guide/how-to-get-started"
          class="group relative inline-flex items-center justify-center gap-2 mt-6 px-6 py-3 text-white font-['Conthrax'] rounded-xl select-none
                bg-gradient-to-r from-[#ff4d1f] to-[#ff3300]
                ring-1 ring-white/10
                shadow-[0_0_22px_rgba(255,69,0,0.35)]
                transition-all duration-200 ease-out
                hover:from-[#ff5c2b] hover:to-[#00009] hover:shadow-[0_0_34px_rgba(255,69,0,0.55)] hover:-translate-y-0.5
                active:translate-y-0 active:shadow-[0_0_18px_rgba(255,69,0,0.45)]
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
        <p class="text-xs uppercase tracking-wider text-white/55 mt-3 py-2">
          Free & Open Source &middot; Windows &middot; One Single EXE
        </p>
      </div>

      <div class="mt-8 md:mt-12">
        <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          <div class="rounded-lg glass p-4 hover:border-[orangered] transition-colors">
            <h3 class="font-['Conthrax'] text-white text-lg">HUDs & Plugins</h3>
            <p class="text-sm text-white/70 mt-1">
              Speedometers, Altimeters, Lap Delta, Input Trace, Accelerometer. All Freely
              configurable.
            </p>
          </div>
          <div class="rounded-lg glass p-4 hover:border-[orangered] transition-colors">
            <h3 class="font-['Conthrax'] text-white text-lg">21 Simulators</h3>
            <p class="text-sm text-white/70 mt-1">
              Assetto Corsa Series, iRacing, Forza Series, Le Mans Ultimate, Microsoft Flight
              Simulator and a lot more!
            </p>
          </div>
          <div class="rounded-lg glass p-4 hover:border-[orangered] transition-colors">
            <h3 class="font-['Conthrax'] text-white text-lg">Adaptive Triggers</h3>
            <p class="text-sm text-white/70 mt-1">
              DSX support for many of your simulators. Based on game Telemetry. Bring your DualSense
              alive like never before!
            </p>
          </div>
          <div class="rounded-lg glass p-4 hover:border-[orangered] transition-colors">
            <h3 class="font-['Conthrax'] text-white text-lg">Setups</h3>
            <p class="text-sm text-white/70 mt-1">
              Share and compare car setups with SetupLinks for Assetto Corsa Competizione.
            </p>
          </div>
          <div class="rounded-lg glass p-4 hover:border-[orangered] transition-colors">
            <h3 class="font-['Conthrax'] text-white text-lg">Liveries</h3>
            <p class="text-sm text-white/70 mt-1">
              Apply custom liveries to your cars with full texture support, for Assetto Corsa
              Competizione.
            </p>
          </div>
          <div class="rounded-lg glass p-4 hover:border-[orangered] transition-colors">
            <h3 class="font-['Conthrax'] text-white text-lg">Open Source</h3>
            <p class="text-sm text-white/70 mt-1">
              Free, lightweight, privacy-focused. No registration, no data collection. Just 1 single
              exe.
            </p>
          </div>
        </div>
        <div class="text-center mt-4">
          <a
            routerLink="/features"
            class="text-[orangered] hover:text-orange text-sm font-['Conthrax']"
            >See all features &rarr;</a
          >
        </div>
      </div>

      <div class="mt-8 md:mt-12">
        <div class="container mx-auto flex-wrap">
          @for (post of recentPosts; track post.attributes.slug) {
            <a
              [routerLink]="['/news/', post.attributes.slug]"
              class="block border-b border-white/10 border-l-[3px] border-l-transparent hover:border-l-[orangered] hover:bg-white/5 py-3 px-3 transition-colors"
            >
              <p class="text-xs text-[orangered]">{{ post.attributes.date | date: 'longDate' }}</p>
              <h3 class="font-['Conthrax'] text-lg md:text-xl text-white mt-1">
                {{ post.attributes.title }}
              </h3>
              <p class="text-sm text-white/70 mt-1">{{ post.attributes.description }}</p>
            </a>
          }
        </div>
        <div class="text-center mt-4">
          <a routerLink="/news" class="text-[orangered] hover:text-orange text-sm font-['Conthrax']"
            >View all news →</a
          >
        </div>
      </div>
    </div>
  `,
  styles: [``],
})
export default class IndexPageComponent {
  readonly recentPosts = injectContentFiles<PostAttributes>((contentFile) => {
    return contentFile.attributes.type === 'news';
  })
    .sort((a, b) => {
      if (a.attributes.date === undefined || b.attributes.date === undefined) {
        if (a.attributes.date !== undefined) return -1;
        if (b.attributes.date !== undefined) return 1;
        return b.attributes.title < a.attributes.title
          ? 1
          : b.attributes.title > a.attributes.title
            ? -1
            : 0;
      }
      return a.attributes.date < b.attributes.date ? 1 : -1;
    })
    .slice(0, 3);
}
