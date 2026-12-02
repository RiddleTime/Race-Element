import { Component, computed, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { injectContentFiles } from '@analogjs/content';
import PostAttributes from '../../post-attributes';
import { RouterLink } from '@angular/router';
import { RouteMeta } from '@analogjs/router';

export const routeMeta: RouteMeta = {
  meta: [
    {
      property: 'og:title',
      content: 'Race Element - News',
    },
    {
      property: 'twitter:title',
      content: 'Race Element - News',
    },
  ],
};

@Component({
  selector: 'app-news',
  imports: [RouterLink, DatePipe],
  template: `
    <div class="mx-auto rounded-lg shadow-lg select-none container max-w-4xl px-3">
      <div class="container mx-auto flex-wrap">
        <div class="flex flex-col items-center gap-2 py-2 sm:flex-row sm:justify-between">
          <input
            id="news-search"
            aria-label="Search news articles by title and content"
            [value]="query()"
            (input)="query.set($event.target?.value ?? '')"
            placeholder="Search news..."
            class="w-full max-w-xs rounded-md border border-white/15 bg-black/40 px-3 py-1 text-sm text-white placeholder-white/40 focus:border-[orangered] focus:outline-none"
          />
          <p class="py-1 text-xs text-white/50">
            Showing {{ filteredPosts().length }} of {{ posts.length }} news article{{
              posts.length === 1 ? '' : 's'
            }}
          </p>
        </div>
        @for (post of filteredPosts(); track post.attributes.slug) {
          <a
            [routerLink]="['/news/', post.attributes.slug]"
            class="block border-b border-white/10 border-l-[3px] border-l-transparent hover:border-l-[orangered] hover:bg-white/5 py-3 px-3 transition-colors"
          >
            <p class="text-xs text-[orangered]">{{ post.attributes.date | date: 'longDate' }}</p>
            <h2 class="font-['Conthrax'] text-lg md:text-xl text-white mt-1">
              {{ post.attributes.title }}
            </h2>
            <p class="text-sm text-white/70 mt-1">{{ post.attributes.description }}</p>
          </a>
        }
        @if (filteredPosts().length === 0) {
          <div class="px-3 py-4">
            <p class="text-sm text-white/60">
              No news articles match "<span class="text-white">{{ query() }}</span
              >".
            </p>
            <button
              type="button"
              (click)="query.set('')"
              class="mt-1 text-sm text-[orangered] hover:underline focus-visible:underline"
            >
              Clear search
            </button>
          </div>
        }
      </div>
    </div>
  `,
  styles: [``],
})
export default class NewsIndexComponent {
  readonly posts = injectContentFiles<PostAttributes>((contentFile) => {
    return contentFile.attributes.type === 'news';
  }).sort((a, b) => {
    if (a.attributes.date === undefined || b.attributes.date === undefined) {
      if (a.attributes.date !== undefined) {
        return -1;
      }

      return b.attributes.title < a.attributes.title
        ? 1
        : b.attributes.title > a.attributes.title
          ? -1
          : 0;
    }

    return a.attributes.date < b.attributes.date ? 1 : -1;
  });

  readonly query = signal('');

  readonly filteredPosts = computed(() => {
    const needle = this.query().trim().toLowerCase();
    if (needle === '') {
      return this.posts;
    }

    return this.posts.filter((post) => {
      const haystack = [
        post.attributes.title ?? '',
        post.attributes.description ?? '',
        typeof post.content === 'string'
          ? post.content
          : post.content
            ? JSON.stringify(post.content)
            : '',
      ]
        .join(' ')
        .toLowerCase();

      return haystack.includes(needle);
    });
  });
}
