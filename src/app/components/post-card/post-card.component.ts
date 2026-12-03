import { Component, Input } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-post-card',
  imports: [RouterLink, DatePipe],
  template: `
    <a
      [routerLink]="link"
      class="block border-b border-white/10 border-l-[3px] border-l-transparent hover:border-l-[orangered] hover:bg-white/5 py-3 px-3 transition-colors"
    >
      @if (date) {
        <p class="text-xs text-[orangered]">{{ date | date: 'longDate' }}</p>
      }
      <h2 class="font-['Conthrax'] text-lg md:text-xl text-white mt-1">{{ title }}</h2>
      <p class="text-sm text-white/70 mt-1">{{ description }}</p>
    </a>
  `,
  styles: [``],
})
export class PostCardComponent {
  @Input() title!: string;
  @Input() description!: string;
  @Input() date?: Date;
  @Input() link!: string[];
  @Input() type!: 'guide' | 'news';
}
