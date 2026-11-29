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
      property: 'twitter:title',
      content: 'Race Element',
    },
    {
      property: 'twitter:description',
      content: 'Solutions for Sim Racing | HUDs, Setups, Liveries, Streaming, Open Source',
    },
  ],
};

@Component({
  selector: 'app-index',
  imports: [RouterLink, DatePipe],
  template: `
  <div class="mx-auto container max-w-4xl px-3">
    <div class="text-center py-2 md:py-3">
      <a routerLink="/guide/how-to-get-started"
         class="inline-block mt-6 px-6 py-3 bg-[orangered] text-white font-['Conthrax'] rounded-lg hover:bg-orange transition-colors select-none">
        Download
      </a>
    </div>

    <div class="mt-8 md:mt-12">
      <h2 class="font-['Conthrax'] text-xl md:text-2xl text-white text-center mb-4">
        Key Features
      </h2>
      <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
        <div class="rounded-lg bg-white/5 border border-white/10 p-4 hover:border-[orangered] transition-colors">
          <h3 class="font-['Conthrax'] text-white text-lg">Custom HUDs &amp; Plugins</h3>
          <p class="text-sm text-white/70 mt-1">Speedometers, lap deltas, shift bars, input traces. Freely configurable.</p>
        </div>
        <div class="rounded-lg bg-white/5 border border-white/10 p-4 hover:border-[orangered] transition-colors">
          <h3 class="font-['Conthrax'] text-white text-lg">Multi-Sim</h3>
          <p class="text-sm text-white/70 mt-1">Support 21 simulators including ACC, iRacing, FH5/FH6, LMU, MSFS 2020 &amp; 2024.</p>
        </div>
        <div class="rounded-lg bg-white/5 border border-white/10 p-4 hover:border-[orangered] transition-colors">
          <h3 class="font-['Conthrax'] text-white text-lg">Adaptive Triggers</h3>
          <p class="text-sm text-white/70 mt-1">DSX support for many of your simulators.</p>
        </div>
        <div class="rounded-lg bg-white/5 border border-white/10 p-4 hover:border-[orangered] transition-colors">
          <h3 class="font-['Conthrax'] text-white text-lg">Setups</h3>
          <p class="text-sm text-white/70 mt-1">Share and compare car setups with SetupLinks for Assetto Corsa Competizione.</p>
        </div>
        <div class="rounded-lg bg-white/5 border border-white/10 p-4 hover:border-[orangered] transition-colors">
          <h3 class="font-['Conthrax'] text-white text-lg">Liveries</h3>
          <p class="text-sm text-white/70 mt-1">Apply custom liveries to your cars with full texture support, for Assetto Corsa Competizione.</p>
        </div>
        <div class="rounded-lg bg-white/5 border border-white/10 p-4 hover:border-[orangered] transition-colors">
          <h3 class="font-['Conthrax'] text-white text-lg">Open Source</h3>
          <p class="text-sm text-white/70 mt-1">Free, lightweight, privacy-focused. No registration, no data collection. Just 1 single exe.</p>
        </div>
      </div>
    </div>

    <div class="mt-8 md:mt-12">
      <h2 class="font-['Conthrax'] text-xl md:text-2xl text-white text-center mb-4">
        Recent News
      </h2>
      <div class="container mx-auto flex-wrap">
        @for (post of recentPosts; track post.attributes.slug) {
          <a [routerLink]="['/news/', post.attributes.slug]"
             class="block border-b border-white/10 border-l-[3px] border-l-transparent hover:border-l-[orangered] hover:bg-white/5 py-3 px-3 transition-colors">
            <p class="text-xs text-[orangered]">{{ post.attributes.date | date:'longDate' }}</p>
            <h3 class="font-['Conthrax'] text-lg md:text-xl text-white mt-0.5">{{ post.attributes.title }}</h3>
            <p class="text-sm text-white/70 mt-1">{{ post.attributes.description }}</p>
          </a>
        }
      </div>
      <div class="text-center mt-4">
        <a routerLink="/news" class="text-[orangered] hover:text-orange text-sm font-['Conthrax']">View all news →</a>
      </div>
    </div>
  </div>
  `,
  styles: [
    `
  `,
  ]
})
export default class IndexPageComponent {
  readonly recentPosts = injectContentFiles<PostAttributes>((contentFile) => {
    return contentFile.attributes.type === 'news';
  }).sort((a, b) => {
    if (a.attributes.date === undefined || b.attributes.date === undefined) {
      if (a.attributes.date !== undefined) return -1;
      if (b.attributes.date !== undefined) return 1;
      return b.attributes.title < a.attributes.title ? 1 : b.attributes.title > a.attributes.title ? -1 : 0;
    }
    return a.attributes.date < b.attributes.date ? 1 : -1;
  }).slice(0, 3);
}
