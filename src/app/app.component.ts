import { Component, inject } from '@angular/core';
import { NavigationEnd, Router, RouterOutlet, RouterLink, RouterLinkActive } from '@angular/router';
import { SocialsComponent } from './components/socials/socials.component';
import { RouteMeta } from '@analogjs/router';

export const routeMeta: RouteMeta = {
  meta: [
    {
      property: 'og:title',
      content: 'Race Element',
    },
    {
      property: 'og:description',
      content: 'Solutions for Sim Racing',
    },
    {
      property: 'twitter:title',
      content: 'Race Element',
    },
  ],
};

@Component({
  selector: 'app-root',
  template: `
    <div class="h-1 w-full bg-[orangered]"></div>
    <div class="container mx-auto flex flex-col self-center pt-2 select-none">
      <div class="mx-auto mb-3">
        <a href="/" class="hud-title font-['Conthrax']"> Race Element </a>
        <p class="text-center font-['Conthrax'] -mt-3">Solutions for Simulators</p>
        <p class="text-xs uppercase tracking-wider text-white/60 mt-1 text-center">
          21 SIMS · HUDs & PLUGINS · OPEN SOURCE
        </p>
      </div>

      <div class="flex flex-col items-center gap-2 mt-3">
        <nav
          aria-label="Main navigation"
          class="font-['Conthrax'] text-xs sm:text-sm md:text-base uppercase tracking-wide flex flex-wrap justify-center gap-x-2 sm:gap-x-3 md:gap-x-4 gap-y-1"
        >
          <a
            routerLink="/news"
            routerLinkActive="border-b-2 border-[#00E000]"
            class="text-white/80 hover:text-[white]"
            >News</a
          >
          <a
            routerLink="/guide"
            routerLinkActive="border-b-2 border-[#00E000]"
            [routerLinkActiveOptions]="{ exact: true }"
            class="text-white/80 hover:text-[white]"
            >Guides</a
          >
          <a
            routerLink="/features"
            routerLinkActive="border-b-2 border-[#00E000]"
            class="text-white/80 hover:text-[white]"
            >Features</a
          >
          <a
            routerLink="/guide/how-to-get-started"
            routerLinkActive="border-b-2 border-[#00E000]"
            class="text-white/80 hover:text-[white]"
            >Download</a
          >
        </nav>
        <app-socials />
      </div>

      <router-outlet class="mt-4 md:mt-4"></router-outlet>

      <footer class="text-sm select-none mx-auto mt-2">
        <img
          alt="GitHub Downloads (specific asset, all releases)"
          src="https://img.shields.io/github/downloads/riddletime/race-element/RaceElement.exe?style=flat&label=Downloads&color=%23FF4500"
        />
        <p class="text-center">© 2022 - {{ ThisYear }} Reinier Klarenberg</p>
      </footer>
    </div>
  `,
  styles: [``],
  imports: [RouterOutlet, RouterLink, RouterLinkActive, SocialsComponent],
})
export class AppComponent {
  private readonly router = inject(Router);
  ThisYear: number = new Date().getFullYear();

  ngOnInit(): void {
    this.router.events.subscribe((event) => {
      if (event instanceof NavigationEnd && typeof window !== 'undefined') {
        window.scrollTo(0, 0);
      }
    });
  }
}
