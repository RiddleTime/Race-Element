import { Component, inject, OnInit, ViewEncapsulation } from '@angular/core';
import { injectContent, MarkdownComponent } from '@analogjs/content';
import { AsyncPipe, DatePipe } from '@angular/common';
import PostAttributes from '../../post-attributes';
import { Meta, Title } from '@angular/platform-browser';

@Component({
  selector: 'app-news-post',
  imports: [AsyncPipe, MarkdownComponent, DatePipe],
  template: `
    @if (post | async; as post) {
      <article class="container mx-auto max-w-4xl px-3 glass rounded-xl">
        <h1
          class="text-xl md:text-3xl font-['Conthrax'] select-none dark:text-gray-300 rounded-tl-xl border-l-2 pl-2 pr-2 pt-1 pb-1 border-red-800"
        >
          <a href="/news">News</a> > {{ post.attributes.title }}
        </h1>
        <div class="container pl-3 pr-4 pt-2 rounded-br-xl">
          <p class="select-none text-sm mb-3">
            {{
              post.attributes.date !== undefined ? (post.attributes.date | date: 'longDate') : ''
            }}
          </p>
          <analog-markdown [content]="post.content" />
        </div>
      </article>
    } @else {
      <div class="container mx-auto max-w-4xl px-3 glass rounded-xl" aria-busy="true">
        <div class="flex justify-center py-4">
          <div
            class="h-8 w-8 rounded-full border-2 border-[orangered] border-t-transparent animate-spin"
          ></div>
        </div>
        <div
          class="animate-pulse bg-white/10 rounded-tl-xl border-l-2 pl-2 pr-2 pt-1 pb-1 border-red-800 h-10"
        ></div>
        <div class="container pl-3 pr-4 pt-2 rounded-br-xl">
          <div class="h-3 bg-white/10 rounded w-32 mb-2 animate-pulse"></div>
          <div class="animate-pulse bg-white/5 space-y-3 py-3">
            <div class="h-4 bg-white/10 rounded w-3/4"></div>
            <div class="h-4 bg-white/10 rounded w-full"></div>
            <div class="h-4 bg-white/10 rounded w-5/6"></div>
            <div class="h-4 bg-white/10 rounded w-4/6"></div>
            <div class="h-4 bg-white/10 rounded w-full"></div>
          </div>
        </div>
      </div>
    }
  `,
  styles: [``],
  encapsulation: ViewEncapsulation.None,
})
export default class NewsSlugComponent implements OnInit {
  private readonly meta = inject(Meta);
  private readonly title = inject(Title);
  readonly post = injectContent<PostAttributes>({
    param: 'slug',
    subdirectory: 'news',
  });

  ngOnInit(): void {
    this.post.forEach((x) => {
      this.meta.updateTag({
        name: `og:url`,
        content: `https://race.elementfuture.com/news/${x.attributes.slug}`,
      });
      this.meta.updateTag({
        name: `og:title`,
        content: `Race Element - News | ${x.attributes.title}`,
      });
      this.title.setTitle(`Race Element - News | ${x.attributes.title}`);
      this.meta.updateTag({ name: `description`, content: `${x.attributes.description}` });
      this.meta.updateTag({ name: `og:description`, content: `${x.attributes.description}` });
      this.meta.updateTag({ name: `og:type`, content: `article` });
      this.meta.updateTag({
        name: `twitter:title`,
        content: `Race Element - News | ${x.attributes.title}`,
      });
      this.meta.updateTag({ name: `twitter:description`, content: `${x.attributes.description}` });
      this.meta.updateTag({
        name: `og:image`,
        content: `https://race.elementfuture.com/og-image.png`,
      });
      this.meta.updateTag({
        name: `twitter:image`,
        content: `https://race.elementfuture.com/og-image.png`,
      });
    });
  }
}
