import { RouteMeta } from '@analogjs/router';
import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

export const routeMeta: RouteMeta = {
  meta: [
    {
      property: 'og:title',
      content: 'Race Element - SetupLink',
    },
    {
      property: 'twitter:title',
      content: 'Race Element - SetupLink',
    },
    {
      name: 'robots',
      content: 'noindex',
    },
  ],
};

@Component({
  template: `
    <div class="container mx-auto text-center select-none">
      <h2>Trying to Open Race Element's Setup Importer</h2>
    </div>
  `,
  imports: [],
})
export default class SetupLinkPage implements OnInit {
  private readonly route = inject(ActivatedRoute);

  // https://race.elementfuture.com/setup?....

  setupLink: string = '';

  ngOnInit(): void {
    this.route.queryParams.subscribe((params: { [x: string]: any }) => {
      let link = params['link'];
      if (link !== undefined) {
        this.setupLink = link;
        console.log(this.setupLink);
        window.location.assign('RaceElement://setup=' + this.setupLink);
      }
    });
  }
}
