import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { RouteMeta } from '@analogjs/router';
import { notFoundCanMatch } from '../static-asset-paths';

export const routeMeta: RouteMeta = {
  // Refuse sitemap.xml, robots.txt, favicon, images, and other asset URLs.
  // Without this the ** catch-all renders the 404 page over files Analog and
  // the static host are supposed to serve.
  canMatch: [notFoundCanMatch],
  meta: [
    {
      property: 'og:title',
      content: 'Page Not Found — Race Element',
    },
    {
      property: 'og:description',
      content:
        'The page you are looking for does not exist. Return to the Race Element home page or search the guides.',
    },
    {
      property: 'twitter:title',
      content: 'Page Not Found — Race Element',
    },
    {
      property: 'twitter:description',
      content:
        'The page you are looking for does not exist. Return to the Race Element home page or search the guides.',
    },
  ],
};

@Component({
  selector: 'app-not-found',
  imports: [RouterLink],
  template: `
    <div class="mx-auto container max-w-4xl px-3 py-8 text-center select-none">
      <p class="font-['Conthrax'] text-6xl md:text-7xl text-[orangered] leading-none">404</p>
      <h1 class="font-['Conthrax'] text-2xl md:text-3xl text-white mt-3">Page Not Found</h1>
      <p class="mt-3 text-sm text-white/70">
        The page you're looking for doesn't exist — the link may be old, or the page may have moved.
      </p>
      <p class="mt-2 text-sm text-white/70">
        Try searching the guides, or head back to the home page.
      </p>
      <div class="mt-6 flex flex-wrap items-center justify-center gap-3">
        <a
          routerLink="/"
          class="inline-block px-6 py-3 bg-[orangered] text-white font-['Conthrax'] rounded-lg hover:bg-orange transition-colors"
        >
          Back to Home
        </a>
        <a
          routerLink="/guide"
          class="inline-block px-6 py-3 border border-white/15 text-white/80 font-['Conthrax'] rounded-lg hover:text-white hover:border-[orangered] transition-colors"
        >
          Search Guides
        </a>
      </div>
    </div>
  `,
  styles: [``],
})
export default class NotFoundPage {}
